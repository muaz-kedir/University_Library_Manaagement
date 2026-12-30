import type { PagedResult } from "./apiClient";
import { apiRequest } from "./apiClient";

export interface ReservationDto {
  reservationId: number;
  resourceId: number;
  resourceTitle: string;
  memberId: number;
  memberName: string;
  createdAt: string;
  status: string;
  allocatedCopyId: number | null;
  allocatedAt: string | null;
  collectionDeadline: string | null;
  loanItemId: number | null;
  cancelReason: string | null;
  closedAt: string | null;
  queuePosition: number | null;
}

export interface ReservationQuery {
  memberId?: number;
  resourceId?: number;
  status?: string;
  page?: number;
  pageSize?: number;
}

export function listReservations(query: ReservationQuery = {}) {
  const params = new URLSearchParams();
  if (query.memberId) params.set("memberId", String(query.memberId));
  if (query.resourceId) params.set("resourceId", String(query.resourceId));
  if (query.status) params.set("status", query.status);
  params.set("page", String(query.page ?? 1));
  params.set("pageSize", String(query.pageSize ?? 10));
  return apiRequest<PagedResult<ReservationDto>>(`/api/v1/reservations?${params.toString()}`);
}

export function createReservation(payload: { memberId: number; resourceId: number }) {
  return apiRequest<ReservationDto>("/api/v1/reservations", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function cancelReservation(id: number, reason: string) {
  return apiRequest<ReservationDto>(`/api/v1/reservations/${id}/cancel`, {
    method: "PUT",
    body: JSON.stringify({ reason }),
  });
}

export function collectReservation(id: number) {
  return apiRequest<ReservationDto>(`/api/v1/reservations/${id}/collect`, {
    method: "POST",
  });
}
