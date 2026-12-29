export type CopyStatus = 'Available' | 'Borrowed' | 'Reserved' | 'Damaged' | 'Lost' | 'Archived';

export interface Copy {
  copyId: number;
  resourceId: number;
  resourceTitle: string;
  resourceShelfLocation: string | null;
  barcode: string | null;
  status: CopyStatus;
  notes: string | null;
  createdAt: string;
}

export interface ResourceCopies {
  resourceId: number;
  resourceTitle: string;
  shelfLocation: string | null;
  resourceStatus: string;
  totalCopies: number;
  availableCopies: number;
  borrowedCopies: number;
  reservedCopies: number;
  damagedCopies: number;
  lostCopies: number;
  archivedCopies: number;
  copies: Copy[];
}

export interface CopyPage {
  items: Copy[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export interface CopyListQuery {
  search?: string;
  resourceId?: number;
  status?: CopyStatus;
  page: number;
  pageSize: number;
}
