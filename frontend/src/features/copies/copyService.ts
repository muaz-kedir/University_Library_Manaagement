import { apiClient } from '../../api/client';
import type { Copy, CopyListQuery, CopyPage, ResourceCopies } from './copyTypes';

export const copyService = {
  async listCopies(query: CopyListQuery): Promise<CopyPage> {
    const response = await apiClient.get<CopyPage>('/copies', { params: query });
    return response.data;
  },

  async getCopy(copyId: number): Promise<Copy> {
    const response = await apiClient.get<Copy>(`/copies/${copyId}`);
    return response.data;
  },

  async listResourceCopies(resourceId: number, status?: string): Promise<ResourceCopies> {
    const response = await apiClient.get<ResourceCopies>(`/resources/${resourceId}/copies`, {
      params: status ? { status } : undefined,
    });
    return response.data;
  },

  async createCopy(resourceId: number, barcode: string | null, notes: string | null): Promise<Copy> {
    const response = await apiClient.post<Copy>(`/resources/${resourceId}/copies`, { barcode, notes });
    return response.data;
  },

  async updateCopy(copyId: number, barcode: string | null, notes: string | null): Promise<Copy> {
    const response = await apiClient.put<Copy>(`/copies/${copyId}`, { barcode, notes });
    return response.data;
  },
};
