export interface LibrarySettings {
  settingId: number;
  collectionPeriodHours: number;
  updatedBy: number | null;
  updatedByName: string | null;
  updatedAt: string;
}

export interface ResourceTypeRecord {
  resourceTypeId: number;
  typeName: string;
  isActive: boolean;
}

export interface SubjectCategoryRecord {
  subjectCategoryId: number;
  subjectName: string;
  isActive: boolean;
}

export interface MemberCategoryRecord {
  memberCategoryId: number;
  categoryName: string;
  idType: 'University' | 'National';
  maxLoans: number;
  loanDurationDays: number;
  maxRenewals: number;
  renewalAllowed: boolean;
}

export interface MemberCategoryRequest {
  categoryName: string;
  idType: 'University' | 'National';
  maxLoans: number;
  loanDurationDays: number;
  maxRenewals: number;
  renewalAllowed: boolean;
}
