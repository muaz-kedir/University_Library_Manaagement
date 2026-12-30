import { apiClient } from '../../api/client';
import type {
  LoanReceipt,
  LoanSummary,
  OpenReturnItem,
  OverdueLoanItem,
  Paged,
  RenewalHistory,
  RenewalResult,
  ReturnResult,
} from './circulationTypes';

export const circulationService = {
  async listLoans(memberId: number | undefined, page: number, pageSize: number): Promise<Paged<LoanSummary>> {
    const { data } = await apiClient.get<Paged<LoanSummary>>('/loans', {
      params: { memberId, page, pageSize },
    });
    return data;
  },
  async getLoan(id: number): Promise<LoanReceipt> {
    const { data } = await apiClient.get<LoanReceipt>(`/loans/${id}`);
    return data;
  },
  async checkout(memberId: number, copyIds: number[], barcodes: string[]): Promise<LoanReceipt> {
    const { data } = await apiClient.post<LoanReceipt>('/loans', {
      memberId,
      copyIds: copyIds.length ? copyIds : null,
      barcodes: barcodes.length ? barcodes : null,
    });
    return data;
  },
  async processRenewal(loanId: number, loanItemId: number, decision: 'Approved' | 'Rejected', rejectionReason?: string): Promise<RenewalResult> {
    const { data } = await apiClient.post<RenewalResult>(`/loans/${loanId}/renewals`, {
      loanItemId,
      decision,
      rejectionReason: rejectionReason || null,
    });
    return data;
  },
  async renewalHistory(loanId: number, page: number, pageSize: number): Promise<Paged<RenewalHistory>> {
    const { data } = await apiClient.get<Paged<RenewalHistory>>(`/loans/${loanId}/renewals`, { params: { page, pageSize } });
    return data;
  },
  async listOpenReturns(params: {
    memberId?: number;
    copyId?: number;
    loanItemId?: number;
    barcode?: string;
    resourceTitle?: string;
    page: number;
    pageSize: number;
  }): Promise<Paged<OpenReturnItem>> {
    const { data } = await apiClient.get<Paged<OpenReturnItem>>('/returns/open-items', { params });
    return data;
  },
  async processReturn(loanItemId: number, returnCondition: string, returnNote: string | null): Promise<ReturnResult> {
    const { data } = await apiClient.post<ReturnResult>('/returns', { loanItemId, returnCondition, returnNote });
    return data;
  },
  async listOverdue(page: number, pageSize: number): Promise<Paged<OverdueLoanItem>> {
    const { data } = await apiClient.get<Paged<OverdueLoanItem>>('/overdue', {
      params: { page, pageSize, sortBy: 'overdueDays', sortDirection: 'desc' },
    });
    return data;
  },
};
