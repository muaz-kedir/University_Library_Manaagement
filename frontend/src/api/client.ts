import axios, { AxiosError, type AxiosInstance, type InternalAxiosRequestConfig } from 'axios';
import { ApiError, type ProblemDetails } from '../types/auth';

export const DEFAULT_API_BASE_URL = '/api/v1';

export function resolveApiBaseUrl(): string {
  const configured = import.meta.env.VITE_API_BASE_URL?.trim();
  if (!configured) return DEFAULT_API_BASE_URL;
  return configured.replace(/\/+$/, '');
}

let tokenGetter: () => string | null = () => null;
let unauthorizedHandler: (() => void) | null = null;

/** Wires auth token lookup and centralized 401 session-invalidation without circular imports. */
export function configureApiAuth(options: {
  getToken: () => string | null;
  onUnauthorized: () => void;
}): void {
  tokenGetter = options.getToken;
  unauthorizedHandler = options.onUnauthorized;
}

export function normalizeApiError(error: unknown): ApiError {
  if (error instanceof ApiError) return error;

  if (axios.isAxiosError(error)) {
    const axiosError = error as AxiosError<ProblemDetails>;

    if (!axiosError.response) {
      return new ApiError({
        message: 'Unable to reach the library server. Please check your connection and try again.',
        status: 0,
        isNetworkError: true,
      });
    }

    const { status, data } = axiosError.response;
    const fieldErrors = data?.errors ?? {};
    const firstFieldError = Object.values(fieldErrors).flat()[0];

    const hasSpecificDetail =
      Boolean(data?.detail) && data?.detail !== 'One or more validation errors occurred.';

    let message =
      (hasSpecificDetail ? data?.detail : undefined) ||
      firstFieldError ||
      data?.detail ||
      data?.title ||
      (status === 401
        ? 'Your session has expired or your credentials are invalid.'
        : status === 403
          ? 'You do not have permission to perform this action.'
          : 'The request could not be completed.');

    if (status === 401 && data?.detail === 'Invalid username or password.') {
      message = data.detail;
    }

    return new ApiError({
      message,
      status,
      fieldErrors,
      correlationId: data?.correlationId,
    });
  }

  return new ApiError({
    message: 'An unexpected error occurred.',
    status: 0,
  });
}

export const apiClient: AxiosInstance = axios.create({
  baseURL: resolveApiBaseUrl(),
  timeout: 15_000,
  headers: {
    'Content-Type': 'application/json',
    Accept: 'application/json',
  },
});

apiClient.interceptors.request.use((config: InternalAxiosRequestConfig) => {
  const token = tokenGetter();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

apiClient.interceptors.response.use(
  (response) => response,
  (error: unknown) => {
    const normalized = normalizeApiError(error);
    const requestUrl = axios.isAxiosError(error) ? error.config?.url ?? '' : '';
    const isLoginRequest = requestUrl.toLowerCase().includes('/auth/login');

    if (normalized.status === 401 && !isLoginRequest && unauthorizedHandler) {
      unauthorizedHandler();
    }

    return Promise.reject(normalized);
  },
);
