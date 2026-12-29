/** Exact staff roles issued by the ULMS backend (Roles.RoleName). */
export type StaffRole = 'Manager' | 'Assistant';

export type StaffAccountStatus = 'Active' | 'Inactive';

/** Mirror of Library.Application.DTOs.Staff.StaffResponseDto. */
export interface StaffProfile {
  staffId: number;
  fullName: string;
  username: string;
  email: string;
  role: StaffRole;
  accountStatus: StaffAccountStatus;
  createdAt: string;
}

/** Mirror of Library.Application.DTOs.Auth.LoginRequestDto. */
export interface LoginRequest {
  username: string;
  password: string;
}

/** Mirror of Library.Application.DTOs.Auth.LoginResponseDto. */
export interface LoginResponse {
  accessToken: string;
  tokenType: string;
  expiresAtUtc: string;
  staff: StaffProfile;
}

/** Stored client-side session metadata (no password ever stored). */
export interface StoredSession {
  accessToken: string;
  expiresAtUtc: string;
}

/** Mirror of RFC 7807 ProblemDetails / ValidationProblemDetails from GlobalExceptionHandler. */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  errors?: Record<string, string[]>;
  correlationId?: string;
}

export class ApiError extends Error {
  readonly status: number;
  readonly fieldErrors: Record<string, string[]>;
  readonly isNetworkError: boolean;
  readonly correlationId?: string;

  constructor(options: {
    message: string;
    status: number;
    fieldErrors?: Record<string, string[]>;
    isNetworkError?: boolean;
    correlationId?: string;
  }) {
    super(options.message);
    this.name = 'ApiError';
    this.status = options.status;
    this.fieldErrors = options.fieldErrors ?? {};
    this.isNetworkError = options.isNetworkError ?? false;
    this.correlationId = options.correlationId;
  }
}
