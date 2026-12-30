import { apiClient } from '../api/client';
import type {
  CheckoutRequest,
  CopyListQuery,
  CopySummary,
  LoanListQuery,
  LoanReceipt,
  LoanSummary,
  OpenReturnItem,
  OpenReturnQuery,
  OverdueLoanItem,
  OverdueQuery,
  PagedResult,
  RenewalHistoryItem,
  RenewalHistoryQuery,
  RenewalRequest,
  RenewalResult,
  ReturnRequest,
  ReturnResult,
} from '../types/library';
import { cleanParams } from '../utils/format';

export const circulationService = {
  async searchCopies(query: CopyListQuery = {}): Promise<PagedResult<CopySummary>> {
    const response = await apiClient.get<PagedResult<CopySummary>>('/copies', {
      params: cleanParams(query),
    });
    return response.data;
  },

  async listLoans(query: LoanListQuery = {}): Promise<PagedResult<LoanSummary>> {
    const response = await apiClient.get<PagedResult<LoanSummary>>('/loans', {
      params: cleanParams(query),
    });
    return response.data;
  },

  async getLoanById(loanId: number): Promise<LoanReceipt> {
    const response = await apiClient.get<LoanReceipt>(`/loans/${loanId}`);
    return response.data;
  },

  async checkout(payload: CheckoutRequest): Promise<LoanReceipt> {
    const response = await apiClient.post<LoanReceipt>('/loans', payload);
    return response.data;
  },

  async processRenewal(loanId: number, payload: RenewalRequest): Promise<RenewalResult> {
    const body: RenewalRequest =
      payload.decision === 'Approved'
        ? { loanItemId: payload.loanItemId, decision: 'Approved' }
        : {
            loanItemId: payload.loanItemId,
            decision: 'Rejected',
            rejectionReason: payload.rejectionReason?.trim(),
          };
    const response = await apiClient.post<RenewalResult>(`/loans/${loanId}/renewals`, body);
    return response.data;
  },

  async listRenewals(
    loanId: number,
    query: RenewalHistoryQuery = {},
  ): Promise<PagedResult<RenewalHistoryItem>> {
    const response = await apiClient.get<PagedResult<RenewalHistoryItem>>(
      `/loans/${loanId}/renewals`,
      { params: cleanParams(query) },
    );
    return response.data;
  },

  async listOpenItems(query: OpenReturnQuery = {}): Promise<PagedResult<OpenReturnItem>> {
    const response = await apiClient.get<PagedResult<OpenReturnItem>>('/returns/open-items', {
      params: cleanParams(query),
    });
    return response.data;
  },

  async processReturn(payload: ReturnRequest): Promise<ReturnResult> {
    const note = payload.returnNote?.trim();
    const body: ReturnRequest = note
      ? { loanItemId: payload.loanItemId, returnCondition: payload.returnCondition, returnNote: note }
      : { loanItemId: payload.loanItemId, returnCondition: payload.returnCondition };
    const response = await apiClient.post<ReturnResult>('/returns', body);
    return response.data;
  },

  async listOverdue(query: OverdueQuery = {}): Promise<PagedResult<OverdueLoanItem>> {
    const response = await apiClient.get<PagedResult<OverdueLoanItem>>('/overdue', {
      params: cleanParams(query),
    });
    return response.data;
  },
};
