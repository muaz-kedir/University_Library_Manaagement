export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

const API_BASE = (import.meta.env?.VITE_API_BASE_URL as string | undefined) ?? "";

export function getAuthToken(): string | null {
  return localStorage.getItem("ulms_token");
}

export function getStaffRole(): string | null {
  return localStorage.getItem("ulms_role");
}

export async function apiRequest<T>(path: string, init: RequestInit = {}): Promise<T> {
  const token = getAuthToken();
  const headers = new Headers(init.headers);
  if (init.body && !headers.has("Content-Type")) {
    headers.set("Content-Type", "application/json");
  }
  if (token) {
    headers.set("Authorization", `Bearer ${token}`);
  }

  const res = await fetch(`${API_BASE}${path}`, { ...init, headers });
  if (!res.ok) {
    let message = `Request failed (${res.status})`;
    try {
      const err = (await res.json()) as ProblemDetails;
      message = err.detail || err.title || message;
    } catch {
      // ignore non-JSON error body
    }
    const error = new Error(message) as Error & { status?: number };
    error.status = res.status;
    throw error;
  }

  if (res.status === 204) return undefined as T;
  return (await res.json()) as T;
}
