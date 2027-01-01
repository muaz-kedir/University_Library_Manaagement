import { apiClient } from '../../api/client';
import type {
  LibrarySettings,
  MemberCategoryRecord,
  MemberCategoryRequest,
  ResourceTypeRecord,
  SubjectCategoryRecord,
} from './settingsTypes';

export const settingsService = {
  async getSettings(): Promise<LibrarySettings> {
    const { data } = await apiClient.get<LibrarySettings>('/settings');
    return data;
  },
  async updateSettings(collectionPeriodHours: number): Promise<LibrarySettings> {
    const { data } = await apiClient.put<LibrarySettings>('/settings', { collectionPeriodHours });
    return data;
  },
  async listResourceTypes(activeOnly?: boolean): Promise<ResourceTypeRecord[]> {
    const { data } = await apiClient.get<ResourceTypeRecord[]>('/resource-types', {
      params: activeOnly === undefined ? undefined : { activeOnly },
    });
    return data;
  },
  async createResourceType(typeName: string): Promise<ResourceTypeRecord> {
    const { data } = await apiClient.post<ResourceTypeRecord>('/resource-types', { typeName });
    return data;
  },
  async updateResourceType(id: number, typeName: string): Promise<ResourceTypeRecord> {
    const { data } = await apiClient.put<ResourceTypeRecord>(`/resource-types/${id}`, { typeName });
    return data;
  },
  async setResourceTypeActive(id: number, active: boolean): Promise<ResourceTypeRecord> {
    const action = active ? 'activate' : 'deactivate';
    const { data } = await apiClient.put<ResourceTypeRecord>(`/resource-types/${id}/${action}`);
    return data;
  },
  async listSubjectCategories(activeOnly?: boolean): Promise<SubjectCategoryRecord[]> {
    const { data } = await apiClient.get<SubjectCategoryRecord[]>('/subject-categories', {
      params: activeOnly === undefined ? undefined : { activeOnly },
    });
    return data;
  },
  async createSubjectCategory(subjectName: string): Promise<SubjectCategoryRecord> {
    const { data } = await apiClient.post<SubjectCategoryRecord>('/subject-categories', { subjectName });
    return data;
  },
  async updateSubjectCategory(id: number, subjectName: string): Promise<SubjectCategoryRecord> {
    const { data } = await apiClient.put<SubjectCategoryRecord>(`/subject-categories/${id}`, { subjectName });
    return data;
  },
  async setSubjectCategoryActive(id: number, active: boolean): Promise<SubjectCategoryRecord> {
    const action = active ? 'activate' : 'deactivate';
    const { data } = await apiClient.put<SubjectCategoryRecord>(`/subject-categories/${id}/${action}`);
    return data;
  },
  async listMemberCategories(): Promise<MemberCategoryRecord[]> {
    const { data } = await apiClient.get<MemberCategoryRecord[]>('/member-categories');
    return data;
  },
  async createMemberCategory(request: MemberCategoryRequest): Promise<MemberCategoryRecord> {
    const { data } = await apiClient.post<MemberCategoryRecord>('/member-categories', request);
    return data;
  },
  async updateMemberCategory(id: number, request: MemberCategoryRequest): Promise<MemberCategoryRecord> {
    const { data } = await apiClient.put<MemberCategoryRecord>(`/member-categories/${id}`, request);
    return data;
  },
};
