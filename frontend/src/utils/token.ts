import type { StoredSession } from '../types/auth';

const SESSION_STORAGE_KEY = 'ulms.staff.session';

/**
 * Stores the JWT session in sessionStorage (tab-scoped, cleared when the tab closes)
 * rather than localStorage to limit persistence exposure while still surviving page refreshes.
 *
 * Security note: neither sessionStorage nor localStorage protects against XSS; server-side
 * authorization (GET /api/v1/auth/me + JWT validation on every protected endpoint) remains
 * authoritative. Tokens are never written to console logs.
 */
export function saveSession(session: StoredSession): void {
  try {
    sessionStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
  } catch {
    // Ignore storage quota/privacy-mode errors; caller keeps session in memory.
  }
}

export function loadSession(): StoredSession | null {
  try {
    const raw = sessionStorage.getItem(SESSION_STORAGE_KEY);
    if (!raw) return null;
    const parsed = JSON.parse(raw) as Partial<StoredSession>;
    if (
      typeof parsed.accessToken !== 'string' ||
      parsed.accessToken.trim().length === 0 ||
      typeof parsed.expiresAtUtc !== 'string'
    ) {
      clearSession();
      return null;
    }
    return {
      accessToken: parsed.accessToken,
      expiresAtUtc: parsed.expiresAtUtc,
    };
  } catch {
    clearSession();
    return null;
  }
}

export function clearSession(): void {
  try {
    sessionStorage.removeItem(SESSION_STORAGE_KEY);
  } catch {
    // Ignore storage errors on clear.
  }
}

export function getExpirationMs(expiresAtUtc: string): number {
  const parsed = Date.parse(expiresAtUtc);
  return Number.isFinite(parsed) ? parsed : 0;
}

export function isSessionExpired(expiresAtUtc: string, nowMs = Date.now()): boolean {
  const expMs = getExpirationMs(expiresAtUtc);
  return expMs <= nowMs;
}
