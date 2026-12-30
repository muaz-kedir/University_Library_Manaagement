import { apiClient } from '../../api/client';
import type { PagedResult } from '../catalog/catalogTypes';
import type {
  MemberCategoryOption,
  MemberDetail,
  MemberStatusHistory,
  MemberSummary,
} from './memberTypes';

export interface MemberListQuery {
  search?: string;
  memberCategoryId?: number;
  status?: string;
  page: number;
  pageSize: number;
}

export const memberService = {
  async list(query: MemberListQuery): Promise<PagedResult<MemberSummary>> {
    const { data } = await apiClient.get<PagedResult<MemberSummary>>('/members', { params: query });
    return data;
  },
  async get(id: number): Promise<MemberDetail> {
    const { data } = await apiClient.get<MemberDetail>(`/members/${id}`);
    return data;
  },
  async categories(): Promise<MemberCategoryOption[]> {
    const { data } = await apiClient.get<MemberCategoryOption[]>('/member-categories');
    return data;
  },
  async register(request: {
    idType: string;
    idNumber: string;
    fullName: string;
    memberCategoryId: number;
    email: string;
    phone: string;
  }): Promise<MemberDetail> {
    const { data } = await apiClient.post<MemberDetail>('/members', request);
    return data;
  },
  async update(id: number, request: {
    fullName: string;
    memberCategoryId: number;
    email: string;
    phone: string;
  }): Promise<MemberDetail> {
    const { data } = await apiClient.put<MemberDetail>(`/members/${id}`, request);
    return data;
  },
  async setStatus(
    id: number,
    operation: 'suspend' | 'lift-suspension' | 'deactivate' | 'reactivate',
    reason: string,
  ): Promise<MemberDetail> {
    const { data } = await apiClient.put<MemberDetail>(`/members/${id}/${operation}`, { reason });
    return data;
  },
  async history(id: number): Promise<MemberStatusHistory[]> {
    const { data } = await apiClient.get<MemberStatusHistory[]>(`/members/${id}/status-history`);
    return data;
  },
};
