/** Mirror of Library.Application.DTOs.Configuration.LibrarySettingsResponseDto. */
export interface LibrarySettings {
  settingId: number;
  collectionPeriodHours: number;
  updatedBy: number | null;
  updatedByName: string | null;
  updatedAt: string;
}

/** Mirror of UpdateLibrarySettingsRequestDto. */
export interface UpdateLibrarySettingsRequest {
  collectionPeriodHours: number;
}

/** Mirror of ResourceTypeResponseDto. */
export interface ResourceType {
  resourceTypeId: number;
  typeName: string;
  isActive: boolean;
}

export interface ResourceTypeRequest {
  typeName: string;
}

/** Mirror of SubjectCategoryResponseDto. */
export interface SubjectCategory {
  subjectCategoryId: number;
  subjectName: string;
  isActive: boolean;
}

export interface SubjectCategoryRequest {
  subjectName: string;
}

export type MemberIdType = 'University' | 'National';

/** Mirror of MemberCategoryResponseDto (no IsActive column in approved schema). */
export interface MemberCategory {
  memberCategoryId: number;
  categoryName: string;
  idType: MemberIdType;
  maxLoans: number;
  loanDurationDays: number;
  maxRenewals: number;
  renewalAllowed: boolean;
}

export interface MemberCategoryRequest {
  categoryName: string;
  idType: MemberIdType;
  maxLoans: number;
  loanDurationDays: number;
  maxRenewals: number;
  renewalAllowed: boolean;
}

/** Filter values mapped to the backend activeOnly query parameter. */
export type LookupStatusFilter = 'all' | 'active' | 'inactive';

export type ConfigurationTab =
  | 'settings'
  | 'resource-types'
  | 'subject-categories'
  | 'member-categories';
