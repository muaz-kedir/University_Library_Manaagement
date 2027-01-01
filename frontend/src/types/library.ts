export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export type IdType = 'University' | 'National';
export type MemberStatus = 'Active' | 'Suspended' | 'Inactive';
export type CopyStatus = 'Available' | 'Borrowed' | 'Reserved' | 'Damaged' | 'Lost' | 'Archived';
export type LoanItemStatus = 'Active' | 'Overdue' | 'Closed';
export type RenewalDecision = 'Approved' | 'Rejected';
export type ReturnCondition = 'Good' | 'Damaged' | 'Lost/Missing';

/* -------- Member Categories -------- */

export interface MemberCategory {
  memberCategoryId: number;
  categoryName: string;
  idType: IdType;
  maxLoans: number;
  loanDurationDays: number;
  maxRenewals: number;
  renewalAllowed: boolean;
}

/* -------- Members -------- */

export interface MemberListQuery {
  search?: string;
  memberCategoryId?: number;
  status?: MemberStatus;
  page?: number;
  pageSize?: number;
}

export interface MemberSummary {
  memberId: number;
  idType: IdType;
  idNumber: string;
  fullName: string;
  memberCategoryId: number;
  memberCategoryName: string;
  email: string;
  phone: string;
  status: MemberStatus;
  registeredAt: string;
}

export interface MemberDetail {
  memberId: number;
  idType: IdType;
  idNumber: string;
  fullName: string;
  memberCategoryId: number;
  memberCategoryName: string;
  categoryIdType: IdType;
  maxLoans: number;
  loanDurationDays: number;
  maxRenewals: number;
  renewalAllowed: boolean;
  email: string;
  phone: string;
  status: MemberStatus;
  registeredAt: string;
  openLoansCount: number;
}

export interface RegisterMemberRequest {
  idType: IdType;
  idNumber: string;
  fullName: string;
  memberCategoryId: number;
  email: string;
  phone: string;
}

export interface UpdateMemberRequest {
  fullName: string;
  memberCategoryId: number;
  email: string;
  phone: string;
}

export interface ChangeMemberStatusRequest {
  reason: string;
}

export interface MemberStatusHistoryItem {
  historyId: number;
  memberId: number;
  oldStatus: MemberStatus;
  newStatus: MemberStatus;
  reason: string;
  changedBy: number;
  changedByName: string;
  changedAt: string;
}

/* -------- Physical Copies (checkout lookup) -------- */

export interface CopyListQuery {
  search?: string;
  resourceId?: number;
  status?: CopyStatus;
  page?: number;
  pageSize?: number;
}

export interface CopySummary {
  copyId: number;
  resourceId: number;
  resourceTitle: string;
  resourceShelfLocation?: string | null;
  barcode?: string | null;
  status: CopyStatus;
  notes?: string | null;
  createdAt: string;
}

/* -------- Loans -------- */

export interface LoanListQuery {
  memberId?: number;
  page?: number;
  pageSize?: number;
}

export interface CheckoutRequest {
  memberId: number;
  copyIds?: number[];
  barcodes?: string[];
}

export interface LoanItem {
  loanItemId: number;
  copyId: number;
  resourceId: number;
  resourceTitle: string;
  barcode?: string | null;
  dueDate: string; // YYYY-MM-DD
  renewalCount: number;
  status: LoanItemStatus;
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

export interface LoanReceipt {
  loanId: number;
  memberId: number;
  memberName: string;
  memberIdType: IdType;
  memberIdNumber: string;
  memberCategoryName: string;
  loanDurationDays: number;
  checkedOutBy: number;
  checkedOutByName: string;
  checkoutAt: string;
  items: LoanItem[];
}

/* -------- Renewals -------- */

export interface RenewalRequest {
  loanItemId: number;
  decision: RenewalDecision;
  rejectionReason?: string;
}

export interface RenewalHistoryQuery {
  page?: number;
  pageSize?: number;
}

export interface RenewalHistoryItem {
  renewalId: number;
  loanItemId: number;
  requestedAt: string;
  decision: RenewalDecision;
  rejectionReason?: string | null;
  oldDueDate: string; // YYYY-MM-DD
  newDueDate?: string | null; // YYYY-MM-DD
  processedBy: number;
}

export interface RenewalResult {
  loanId: number;
  renewal: RenewalHistoryItem;
  dueDate: string;
  renewalCount: number;
  status: LoanItemStatus;
}

/* -------- Returns -------- */

export interface ReturnRequest {
  loanItemId: number;
  returnCondition: ReturnCondition;
  returnNote?: string;
}

export interface OpenReturnQuery {
  memberId?: number;
  idType?: IdType;
  idNumber?: string;
  copyId?: number;
  loanItemId?: number;
  barcode?: string;
  resourceTitle?: string;
  page?: number;
  pageSize?: number;
}

export interface OpenReturnItem {
  loanId: number;
  loanItemId: number;
  memberId: number;
  memberName: string;
  memberIdType: IdType;
  memberIdNumber: string;
  copyId: number;
  barcode?: string | null;
  resourceId: number;
  resourceTitle: string;
  checkoutAt: string;
  dueDate: string; // YYYY-MM-DD
  renewalCount: number;
  status: LoanItemStatus;
  overdueDays: number;
}

export interface ReturnAllocation {
  reservationId: number;
  memberId: number;
  copyId: number;
  allocatedAt: string;
  collectionDeadline: string;
}

export interface ReturnResult {
  loanId: number;
  loanItemId: number;
  memberId: number;
  copyId: number;
  resourceId: number;
  returnCondition: ReturnCondition;
  returnNote?: string | null;
  returnedAt: string;
  returnedBy: number;
  dueDate: string;
  overdueDays: number;
  status: LoanItemStatus;
  copyStatus: CopyStatus;
  allocation?: ReturnAllocation | null;
}

/* -------- Overdue -------- */

export type OverdueSortBy = 'overdueDays' | 'dueDate';
export type SortDirection = 'asc' | 'desc';

export interface OverdueQuery {
  memberCategoryId?: number;
  sortBy?: OverdueSortBy;
  sortDirection?: SortDirection;
  page?: number;
  pageSize?: number;
}

export interface OverdueLoanItem {
  loanId: number;
  loanItemId: number;
  memberId: number;
  memberName: string;
  memberIdType: IdType;
  memberIdNumber: string;
  memberCategoryId: number;
  memberCategoryName: string;
  copyId: number;
  barcode?: string | null;
  resourceId: number;
  resourceTitle: string;
  dueDate: string; // YYYY-MM-DD
  overdueDays: number;
  renewalCount: number;
  status: LoanItemStatus;
}
