import { apiClient } from '../api/client';
import type { LoginRequest, LoginResponse, StaffProfile } from '../types/auth';

/**
 * Integrates with the actual ULMS backend authentication endpoints (AuthController):
 * - POST /api/v1/auth/login (AllowAnonymous)
 * - GET  /api/v1/auth/me    (StaffOnly)
 *
 * Note: The backend uses stateless JWT Bearer authentication and does not expose
 * a POST /api/v1/auth/logout endpoint; logout clears client session state.
 */
export const authService = {
  async login(payload: LoginRequest): Promise<LoginResponse> {
    const { data } = await apiClient.post<LoginResponse>('/auth/login', {
      username: payload.username.trim(),
      password: payload.password,
    });
    return data;
  },

  async getCurrentProfile(): Promise<StaffProfile> {
    const { data } = await apiClient.get<StaffProfile>('/auth/me');
    return data;
  },
};
