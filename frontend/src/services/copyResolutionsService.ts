import { apiRequest } from "./apiClient";

export interface PendingCopyLoanItemDto {
  loanItemId: number;
  loanId: number;
  dueDate: string;
  status: string;
  returnedAt: string | null;
  returnCondition: string | null;
  returnNote: string | null;
}

export interface PendingCopyResolutionDto {
  copyId: number;
  barcode: string | null;
  resourceId: number;
  resourceTitle: string;
  resourceType: string;
  status: string;
  notes: string | null;
  latestLoanItem: PendingCopyLoanItemDto | null;
}

export interface ResolvedReplacementCopyDto {
  copyId: number;
  resourceId: number;
  barcode: string | null;
  status: string;
  createdAt: string;
}

export interface CopyResolutionResponseDto {
  resolutionId: number;
  copyId: number;
  copyStatusBefore: string;
  decision: string;
  reason: string;
  replacementCopyId: number | null;
  replacementCopy: ResolvedReplacementCopyDto | null;
  resolvedBy: number;
  resolvedByName: string;
  resolvedAt: string;
}

export interface ReplaceLostCopyRequestDto {
  reason: string;
  barcode?: string | null;
  notes?: string | null;
}

export function listPendingResolutions() {
  return apiRequest<PendingCopyResolutionDto[]>("/api/v1/copy-resolutions/pending");
}

export function getCopyResolutionHistory(copyId: number) {
  return apiRequest<CopyResolutionResponseDto[]>(`/api/v1/copy-resolutions/copies/${copyId}/history`);
}

export function repairCopy(copyId: number, reason: string) {
  return apiRequest<CopyResolutionResponseDto>(`/api/v1/copy-resolutions/copies/${copyId}/repair`, {
    method: "POST",
    body: JSON.stringify({ reason }),
  });
}

export function replaceLostCopy(copyId: number, payload: ReplaceLostCopyRequestDto) {
  return apiRequest<CopyResolutionResponseDto>(`/api/v1/copy-resolutions/copies/${copyId}/replace`, {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function writeOffCopy(copyId: number, reason: string) {
  return apiRequest<CopyResolutionResponseDto>(`/api/v1/copy-resolutions/copies/${copyId}/write-off`, {
    method: "POST",
    body: JSON.stringify({ reason }),
  });
}
