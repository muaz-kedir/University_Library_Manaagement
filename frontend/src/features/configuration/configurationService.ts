import { apiClient } from '../../api/client';
import type {
  LibrarySettings,
  LookupStatusFilter,
  MemberCategory,
  MemberCategoryRequest,
  ResourceType,
  ResourceTypeRequest,
  SubjectCategory,
  SubjectCategoryRequest,
  UpdateLibrarySettingsRequest,
} from './configurationTypes';

/** Maps UI filter to exact backend activeOnly semantics (omitted = all, true = active, false = inactive). */
function buildActiveOnlyParams(filter: LookupStatusFilter): { activeOnly?: boolean } {
  if (filter === 'active') return { activeOnly: true };
  if (filter === 'inactive') return { activeOnly: false };
  return {};
}

export const configurationService = {
  // Singleton Library Settings (SettingId = 1)
  async getLibrarySettings(): Promise<LibrarySettings> {
    const { data } = await apiClient.get<LibrarySettings>('/settings');
    return data;
  },

  async updateLibrarySettings(payload: UpdateLibrarySettingsRequest): Promise<LibrarySettings> {
    const { data } = await apiClient.put<LibrarySettings>('/settings', payload);
    return data;
  },

  // Resource Types
  async listResourceTypes(filter: LookupStatusFilter = 'all'): Promise<ResourceType[]> {
    const { data } = await apiClient.get<ResourceType[]>('/resource-types', {
      params: buildActiveOnlyParams(filter),
    });
    return data;
  },

  async getResourceType(id: number): Promise<ResourceType> {
    const { data } = await apiClient.get<ResourceType>(`/resource-types/${id}`);
    return data;
  },

  async createResourceType(payload: ResourceTypeRequest): Promise<ResourceType> {
    const { data } = await apiClient.post<ResourceType>('/resource-types', {
      typeName: payload.typeName.trim(),
    });
    return data;
  },

  async updateResourceType(id: number, payload: ResourceTypeRequest): Promise<ResourceType> {
    const { data } = await apiClient.put<ResourceType>(`/resource-types/${id}`, {
      typeName: payload.typeName.trim(),
    });
    return data;
  },

  async activateResourceType(id: number): Promise<ResourceType> {
    const { data } = await apiClient.put<ResourceType>(`/resource-types/${id}/activate`);
    return data;
  },

  async deactivateResourceType(id: number): Promise<ResourceType> {
    const { data } = await apiClient.put<ResourceType>(`/resource-types/${id}/deactivate`);
    return data;
  },

  // Subject Categories
  async listSubjectCategories(filter: LookupStatusFilter = 'all'): Promise<SubjectCategory[]> {
    const { data } = await apiClient.get<SubjectCategory[]>('/subject-categories', {
      params: buildActiveOnlyParams(filter),
    });
    return data;
  },

  async getSubjectCategory(id: number): Promise<SubjectCategory> {
    const { data } = await apiClient.get<SubjectCategory>(`/subject-categories/${id}`);
    return data;
  },

  async createSubjectCategory(payload: SubjectCategoryRequest): Promise<SubjectCategory> {
    const { data } = await apiClient.post<SubjectCategory>('/subject-categories', {
      subjectName: payload.subjectName.trim(),
    });
    return data;
  },

  async updateSubjectCategory(id: number, payload: SubjectCategoryRequest): Promise<SubjectCategory> {
    const { data } = await apiClient.put<SubjectCategory>(`/subject-categories/${id}`, {
      subjectName: payload.subjectName.trim(),
    });
    return data;
  },

  async activateSubjectCategory(id: number): Promise<SubjectCategory> {
    const { data } = await apiClient.put<SubjectCategory>(`/subject-categories/${id}/activate`);
    return data;
  },

  async deactivateSubjectCategory(id: number): Promise<SubjectCategory> {
    const { data } = await apiClient.put<SubjectCategory>(`/subject-categories/${id}/deactivate`);
    return data;
  },

  // Member Categories (no activate/deactivate/delete endpoints in approved schema)
  async listMemberCategories(): Promise<MemberCategory[]> {
    const { data } = await apiClient.get<MemberCategory[]>('/member-categories');
    return data;
  },

  async getMemberCategory(id: number): Promise<MemberCategory> {
    const { data } = await apiClient.get<MemberCategory>(`/member-categories/${id}`);
    return data;
  },

  async createMemberCategory(payload: MemberCategoryRequest): Promise<MemberCategory> {
    const { data } = await apiClient.post<MemberCategory>('/member-categories', {
      ...payload,
      categoryName: payload.categoryName.trim(),
    });
    return data;
  },

  async updateMemberCategory(id: number, payload: MemberCategoryRequest): Promise<MemberCategory> {
    const { data } = await apiClient.put<MemberCategory>(`/member-categories/${id}`, {
      ...payload,
      categoryName: payload.categoryName.trim(),
    });
    return data;
  },
};
