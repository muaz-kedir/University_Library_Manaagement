import { apiClient } from '../../api/client';
import type {
  Author,
  AuthorDetail,
  PagedResult,
  PublicCatalogDetail,
  PublicCatalogItem,
  PublicFilterOption,
  ResourceDetail,
  ResourceRequest,
  ResourceSummary,
  ResourceType,
  SubjectCategory,
} from './catalogTypes';

export interface ResourceListQuery {
  search?: string;
  resourceTypeId?: number;
  subjectCategoryId?: number;
  status?: string;
  page: number;
  pageSize: number;
}

export interface CatalogSearchQuery {
  search?: string;
  resourceTypeId?: number;
  subjectCategoryId?: number;
  page: number;
  pageSize: number;
}

export interface AuthorListQuery {
  search?: string;
  page: number;
  pageSize: number;
}

export const catalogService = {
  async listResources(query: ResourceListQuery): Promise<PagedResult<ResourceSummary>> {
    const response = await apiClient.get<PagedResult<ResourceSummary>>('/resources', { params: query });
    return response.data;
  },

  async getResource(resourceId: number): Promise<ResourceDetail> {
    const response = await apiClient.get<ResourceDetail>(`/resources/${resourceId}`);
    return response.data;
  },

  async createResource(request: ResourceRequest): Promise<ResourceDetail> {
    const response = await apiClient.post<ResourceDetail>('/resources', request);
    return response.data;
  },

  async updateResource(resourceId: number, request: Omit<ResourceRequest, 'authorIds'>): Promise<ResourceDetail> {
    const response = await apiClient.put<ResourceDetail>(`/resources/${resourceId}`, request);
    return response.data;
  },

  async archiveResource(resourceId: number): Promise<ResourceDetail> {
    const response = await apiClient.put<ResourceDetail>(`/resources/${resourceId}/archive`);
    return response.data;
  },

  async deleteResource(resourceId: number): Promise<void> {
    await apiClient.delete(`/resources/${resourceId}`);
  },

  async uploadCoverImage(file: File): Promise<{ coverImagePath: string }> {
    const formData = new FormData();
    formData.append('file', file);
    const response = await apiClient.post<{ coverImagePath: string }>(
      '/resources/cover-image',
      formData,
      { headers: { 'Content-Type': undefined } },
    );
    return response.data;
  },

  async replaceResourceAuthors(resourceId: number, authorIds: number[]): Promise<void> {
    await apiClient.put(`/resources/${resourceId}/authors`, { authorIds });
  },

  async listAuthors(query: AuthorListQuery): Promise<PagedResult<Author>> {
    const response = await apiClient.get<PagedResult<Author>>('/authors', { params: query });
    return response.data;
  },

  async getAuthor(authorId: number): Promise<AuthorDetail> {
    const response = await apiClient.get<AuthorDetail>(`/authors/${authorId}`);
    return response.data;
  },

  async createAuthor(fullName: string): Promise<Author> {
    const response = await apiClient.post<Author>('/authors', { fullName });
    return response.data;
  },

  async updateAuthor(authorId: number, fullName: string): Promise<Author> {
    const response = await apiClient.put<Author>(`/authors/${authorId}`, { fullName });
    return response.data;
  },

  async listResourceTypes(): Promise<ResourceType[]> {
    const response = await apiClient.get<ResourceType[]>('/resource-types', {
      params: { activeOnly: true },
    });
    return response.data;
  },

  async listSubjectCategories(): Promise<SubjectCategory[]> {
    const response = await apiClient.get<SubjectCategory[]>('/subject-categories', {
      params: { activeOnly: true },
    });
    return response.data;
  },

  async searchPublicCatalog(query: CatalogSearchQuery): Promise<PagedResult<PublicCatalogItem>> {
    const response = await apiClient.get<PagedResult<PublicCatalogItem>>('/catalog', { params: query });
    return response.data;
  },

  async getPublicResource(resourceId: number): Promise<PublicCatalogDetail> {
    const response = await apiClient.get<PublicCatalogDetail>(`/catalog/${resourceId}`);
    return response.data;
  },

  async listPublicResourceTypes(): Promise<PublicFilterOption[]> {
    const response = await apiClient.get<PublicFilterOption[]>('/catalog/resource-types');
    return response.data;
  },

  async listPublicSubjectCategories(): Promise<PublicFilterOption[]> {
    const response = await apiClient.get<PublicFilterOption[]>('/catalog/subject-categories');
    return response.data;
  },
};
