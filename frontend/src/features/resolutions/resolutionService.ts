import { apiClient } from '../../api/client';
import type { CopyResolution, PendingCopyResolution } from './resolutionTypes';

export const resolutionService = {
  async pending(): Promise<PendingCopyResolution[]> {
    const { data } = await apiClient.get<PendingCopyResolution[]>('/copy-resolutions/pending');
    return data;
  },
  async history(copyId: number): Promise<CopyResolution[]> {
    const { data } = await apiClient.get<CopyResolution[]>(`/copy-resolutions/copies/${copyId}/history`);
    return data;
  },
  async repair(copyId: number, reason: string): Promise<CopyResolution> {
    const { data } = await apiClient.post<CopyResolution>(`/copy-resolutions/copies/${copyId}/repair`, { reason });
    return data;
  },
  async replace(copyId: number, payload: { reason: string; barcode?: string; notes?: string }): Promise<CopyResolution> {
    const { data } = await apiClient.post<CopyResolution>(`/copy-resolutions/copies/${copyId}/replace`, payload);
    return data;
  },
  async writeOff(copyId: number, reason: string): Promise<CopyResolution> {
    const { data } = await apiClient.post<CopyResolution>(`/copy-resolutions/copies/${copyId}/write-off`, { reason });
    return data;
  },
};
