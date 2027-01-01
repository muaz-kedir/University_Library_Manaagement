export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export interface ResourceAuthor {
  resourceAuthorId: number;
  authorId: number;
  fullName: string;
  authorOrder: number;
}

export interface ResourceSummary {
  resourceId: number;
  title: string;
  resourceTypeId: number;
  resourceTypeName: string;
  subjectCategoryId: number;
  subjectCategoryName: string;
  publicationYear: number;
  publisher: string | null;
  isbnIssn: string | null;
  shelfLocation: string | null;
  coverImagePath: string | null;
  status: string;
  authors: ResourceAuthor[];
  totalCopies: number;
  availableCopies: number;
}

export interface ResourceDetail extends ResourceSummary {
  publisher: string | null;
  isbnIssn: string | null;
  archivedAt: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface ResourceRequest {
  title: string;
  resourceTypeId: number;
  subjectCategoryId: number;
  publicationYear: number;
  publisher: string | null;
  isbnIssn: string | null;
  shelfLocation: string | null;
  coverImagePath: string | null;
  authorIds?: number[];
}

export interface Author {
  authorId: number;
  fullName: string;
}

export interface AuthorDetail extends Author {
  resources: Array<{
    resourceId: number;
    title: string;
    publicationYear: number;
    status: string;
    authorOrder: number;
  }>;
}

export interface ResourceType {
  resourceTypeId: number;
  typeName: string;
  isActive: boolean;
}

export interface SubjectCategory {
  subjectCategoryId: number;
  subjectName: string;
  isActive: boolean;
}

export interface PublicCatalogItem {
  resourceId: number;
  title: string;
  authors: string[];
  resourceTypeName: string;
  subjectCategoryName: string;
  publicationYear: number;
  coverImagePath: string | null;
  availabilityStatus: string;
}

export interface PublicCatalogDetail extends PublicCatalogItem {
  publisher: string | null;
  isbnIssn: string | null;
}

export interface PublicFilterOption {
  id: number;
  name: string;
}
