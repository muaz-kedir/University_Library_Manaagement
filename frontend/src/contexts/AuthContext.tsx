import {
  createContext,
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react';
import { configureApiAuth } from '../api/client';
import { authService } from '../services/authService';
import type { LoginRequest, StaffProfile, StaffRole } from '../types/auth';
import { clearSession, getExpirationMs, isSessionExpired, loadSession, saveSession } from '../utils/token';

export interface AuthContextValue {
  user: StaffProfile | null;
  accessToken: string | null;
  expiresAtUtc: string | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  sessionExpired: boolean;
  login: (credentials: LoginRequest) => Promise<StaffProfile>;
  logout: (options?: { expired?: boolean }) => void;
  clearSessionExpiredNotice: () => void;
  hasRole: (allowedRoles: StaffRole[]) => boolean;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<StaffProfile | null>(null);
  const [accessToken, setAccessToken] = useState<string | null>(null);
  const [expiresAtUtc, setExpiresAtUtc] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [sessionExpired, setSessionExpired] = useState<boolean>(false);

  const tokenRef = useRef<string | null>(null);
  tokenRef.current = accessToken;

  const logout = useCallback((options?: { expired?: boolean }) => {
    clearSession();
    tokenRef.current = null;
    setAccessToken(null);
    setExpiresAtUtc(null);
    setUser(null);
    setSessionExpired(Boolean(options?.expired));
  }, []);

  // Wire Axios auth header & centralized 401 handler.
  useEffect(() => {
    configureApiAuth({
      getToken: () => tokenRef.current,
      onUnauthorized: () => {
        if (tokenRef.current) {
          logout({ expired: true });
        }
      },
    });
  }, [logout]);

  // Restore session on mount and always validate authoritatively via GET /api/v1/auth/me.
  useEffect(() => {
    let active = true;

    async function bootstrapSession() {
      const stored = loadSession();
      if (!stored) {
        if (active) setIsLoading(false);
        return;
      }

      if (isSessionExpired(stored.expiresAtUtc)) {
        clearSession();
        if (active) {
          setSessionExpired(true);
          setIsLoading(false);
        }
        return;
      }

      tokenRef.current = stored.accessToken;
      setAccessToken(stored.accessToken);
      setExpiresAtUtc(stored.expiresAtUtc);

      try {
        const profile = await authService.getCurrentProfile();
        if (active) {
          setUser(profile);
          setSessionExpired(false);
        }
      } catch {
        clearSession();
        if (active) {
          tokenRef.current = null;
          setAccessToken(null);
          setExpiresAtUtc(null);
          setUser(null);
          setSessionExpired(true);
        }
      } finally {
        if (active) setIsLoading(false);
      }
    }

    void bootstrapSession();

    return () => {
      active = false;
    };
  }, []);

  // Proactive client-side expiration timer based on ExpiresAtUtc returned by login.
  useEffect(() => {
    if (!expiresAtUtc || !accessToken) return;

    const remainingMs = getExpirationMs(expiresAtUtc) - Date.now();
    if (remainingMs <= 0) {
      logout({ expired: true });
      return;
    }

    // Clamp timeout to max 32-bit signed int (~24.8 days) to satisfy setTimeout bounds.
    const timeoutMs = Math.min(remainingMs, 2_147_483_647);
    const timerId = window.setTimeout(() => {
      logout({ expired: true });
    }, timeoutMs);

    return () => window.clearTimeout(timerId);
  }, [expiresAtUtc, accessToken, logout]);

  const login = useCallback(async (credentials: LoginRequest): Promise<StaffProfile> => {
    const response = await authService.login(credentials);
    saveSession({
      accessToken: response.accessToken,
      expiresAtUtc: response.expiresAtUtc,
    });
    tokenRef.current = response.accessToken;
    setAccessToken(response.accessToken);
    setExpiresAtUtc(response.expiresAtUtc);
    setUser(response.staff);
    setSessionExpired(false);
    return response.staff;
  }, []);

  const clearSessionExpiredNotice = useCallback(() => {
    setSessionExpired(false);
  }, []);

  const hasRole = useCallback(
    (allowedRoles: StaffRole[]) => {
      if (!user) return false;
      return allowedRoles.includes(user.role);
    },
    [user],
  );

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      accessToken,
      expiresAtUtc,
      isAuthenticated: Boolean(user && accessToken),
      isLoading,
      sessionExpired,
      login,
      logout,
      clearSessionExpiredNotice,
      hasRole,
    }),
    [user, accessToken, expiresAtUtc, isLoading, sessionExpired, login, logout, clearSessionExpiredNotice, hasRole],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
