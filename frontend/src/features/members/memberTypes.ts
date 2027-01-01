import type { PagedResult } from '../catalog/catalogTypes';

export type MemberStatus = 'Active' | 'Suspended' | 'Inactive';
export type IdentityType = 'University' | 'National';

export interface MemberCategoryOption {
  memberCategoryId: number;
  categoryName: string;
  idType: IdentityType;
  maxLoans: number;
  loanDurationDays: number;
  maxRenewals: number;
  renewalAllowed: boolean;
}

export interface MemberSummary {
  memberId: number;
  idType: IdentityType;
  idNumber: string;
  fullName: string;
  memberCategoryId: number;
  memberCategoryName: string;
  email: string;
  phone: string;
  status: MemberStatus;
  registeredAt: string;
}

export interface MemberDetail extends MemberSummary {
  categoryIdType: IdentityType;
  maxLoans: number;
  loanDurationDays: number;
  maxRenewals: number;
  renewalAllowed: boolean;
  openLoansCount: number;
}

export interface MemberPage extends PagedResult<MemberSummary> {}

export interface MemberStatusHistory {
  historyId: number;
  memberId: number;
  oldStatus: MemberStatus;
  newStatus: MemberStatus;
  reason: string;
  changedBy: number;
  changedByName: string;
  changedAt: string;
}
