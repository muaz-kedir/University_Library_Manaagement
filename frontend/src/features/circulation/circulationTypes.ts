import type { PagedResult } from '../catalog/catalogTypes';

export interface LoanItem {
  loanItemId: number;
  copyId: number;
  resourceId: number;
  resourceTitle: string;
  barcode: string | null;
  dueDate: string;
  renewalCount: number;
  status: string;
}

export interface LoanSummary {
  loanId: number;
  memberId: number;
  memberName: string;
  memberIdNumber: string;
  checkedOutBy: number;
  checkedOutByName: string;
  checkoutAt: string;
  itemCount: number;
}

export interface LoanReceipt extends LoanSummary {
  memberIdType: string;
  memberCategoryName: string;
  loanDurationDays: number;
  items: LoanItem[];
}

export interface OpenReturnItem {
  loanId: number;
  loanItemId: number;
  memberId: number;
  memberName: string;
  memberIdType: string;
  memberIdNumber: string;
  copyId: number;
  barcode: string | null;
  resourceId: number;
  resourceTitle: string;
  checkoutAt: string;
  dueDate: string;
  renewalCount: number;
  status: string;
  overdueDays: number;
}

export interface ReturnResult {
  loanId: number;
  loanItemId: number;
  memberId: number;
  copyId: number;
  resourceId: number;
  returnCondition: string;
  returnNote: string | null;
  returnedAt: string;
  returnedBy: number;
  dueDate: string;
  overdueDays: number;
  status: string;
  copyStatus: string;
}

export interface RenewalResult {
  loanId: number;
  renewal: {
    renewalId: number;
    loanItemId: number;
    requestedAt: string;
    decision: 'Approved' | 'Rejected';
    rejectionReason: string | null;
    oldDueDate: string;
    newDueDate: string | null;
    processedBy: number;
  };
  dueDate: string;
  renewalCount: number;
  status: string;
}

export interface RenewalHistory {
  renewalId: number;
  loanItemId: number;
  requestedAt: string;
  decision: 'Approved' | 'Rejected';
  rejectionReason: string | null;
  oldDueDate: string;
  newDueDate: string | null;
  processedBy: number;
}

export interface OverdueLoanItem {
  loanId: number;
  loanItemId: number;
  memberId: number;
  memberName: string;
  memberIdType: string;
  memberIdNumber: string;
  memberCategoryId: number;
  memberCategoryName: string;
  copyId: number;
  barcode: string | null;
  resourceId: number;
  resourceTitle: string;
  dueDate: string;
  overdueDays: number;
  renewalCount: number;
  status: string;
}

export type Paged<T> = PagedResult<T>;
