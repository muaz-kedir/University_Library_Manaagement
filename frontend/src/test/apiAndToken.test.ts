import { describe, expect, it } from 'vitest';
import { AxiosError, AxiosHeaders, type InternalAxiosRequestConfig } from 'axios';
import { normalizeApiError } from '../api/client';
import { clearSession, isSessionExpired, loadSession, saveSession } from '../utils/token';

describe('API error normalization & token utilities', () => {
  it('normalizes RFC 7807 ProblemDetails and ValidationProblemDetails', () => {
    const config = { headers: new AxiosHeaders() } as InternalAxiosRequestConfig;

    const invalidLogin = new AxiosError(
      'Request failed',
      'ERR_BAD_REQUEST',
      config,
      {},
      {
        status: 401,
        statusText: 'Unauthorized',
        headers: {},
        config,
        data: { detail: 'Invalid username or password.', title: 'Unauthorized', status: 401 },
      },
    );
    const normalized401 = normalizeApiError(invalidLogin);
    expect(normalized401.status).toBe(401);
    expect(normalized401.message).toBe('Invalid username or password.');

    const validationError = new AxiosError(
      'Request failed',
      'ERR_BAD_REQUEST',
      config,
      {},
      {
        status: 400,
        statusText: 'Bad Request',
        headers: {},
        config,
        data: {
          title: 'Validation Failed',
          status: 400,
          errors: { Username: ['Username is required.'] },
        },
      },
    );
    const normalized400 = normalizeApiError(validationError);
    expect(normalized400.status).toBe(400);
    expect(normalized400.fieldErrors.Username).toEqual(['Username is required.']);
  });

  it('normalizes network failures cleanly', () => {
    const config = { headers: new AxiosHeaders() } as InternalAxiosRequestConfig;
    const netError = new AxiosError('Network Error', 'ERR_NETWORK', config);
    const normalized = normalizeApiError(netError);
    expect(normalized.status).toBe(0);
    expect(normalized.isNetworkError).toBe(true);
    expect(normalized.message).toMatch(/Unable to reach the library server/i);
  });

  it('saves, loads, rejects malformed, and clears sessionStorage session', () => {
    const future = new Date(Date.now() + 60_000).toISOString();
    saveSession({ accessToken: 'jwt-abc', expiresAtUtc: future });
    expect(loadSession()).toEqual({ accessToken: 'jwt-abc', expiresAtUtc: future });
    expect(isSessionExpired(future)).toBe(false);
    expect(isSessionExpired(new Date(Date.now() - 1000).toISOString())).toBe(true);

    sessionStorage.setItem('ulms.staff.session', '{not-json');
    expect(loadSession()).toBeNull();

    saveSession({ accessToken: 'jwt-abc', expiresAtUtc: future });
    clearSession();
    expect(loadSession()).toBeNull();
  });
});
