import { apiClient } from '../api/client';
import type {
  ChangeMemberStatusRequest,
  MemberCategory,
  MemberDetail,
  MemberListQuery,
  MemberStatusHistoryItem,
  MemberSummary,
  PagedResult,
  RegisterMemberRequest,
  UpdateMemberRequest,
} from '../types/library';
import { cleanParams } from '../utils/format';

export const memberService = {
  async listCategories(): Promise<MemberCategory[]> {
    const response = await apiClient.get<MemberCategory[]>('/member-categories');
    return response.data;
  },

  async list(query: MemberListQuery = {}): Promise<PagedResult<MemberSummary>> {
    const response = await apiClient.get<PagedResult<MemberSummary>>('/members', {
      params: cleanParams(query),
    });
    return response.data;
  },

  async getById(id: number): Promise<MemberDetail> {
    const response = await apiClient.get<MemberDetail>(`/members/${id}`);
    return response.data;
  },

  async register(payload: RegisterMemberRequest): Promise<MemberDetail> {
    const response = await apiClient.post<MemberDetail>('/members', payload);
    return response.data;
  },

  async update(id: number, payload: UpdateMemberRequest): Promise<MemberDetail> {
    const response = await apiClient.put<MemberDetail>(`/members/${id}`, payload);
    return response.data;
  },

  async suspend(id: number, payload: ChangeMemberStatusRequest): Promise<MemberDetail> {
    const response = await apiClient.put<MemberDetail>(`/members/${id}/suspend`, payload);
    return response.data;
  },

  async liftSuspension(id: number, payload: ChangeMemberStatusRequest): Promise<MemberDetail> {
    const response = await apiClient.put<MemberDetail>(`/members/${id}/lift-suspension`, payload);
    return response.data;
  },

  async deactivate(id: number, payload: ChangeMemberStatusRequest): Promise<MemberDetail> {
    const response = await apiClient.put<MemberDetail>(`/members/${id}/deactivate`, payload);
    return response.data;
  },

  async reactivate(id: number, payload: ChangeMemberStatusRequest): Promise<MemberDetail> {
    const response = await apiClient.put<MemberDetail>(`/members/${id}/reactivate`, payload);
    return response.data;
  },

  async getStatusHistory(id: number): Promise<MemberStatusHistoryItem[]> {
    const response = await apiClient.get<MemberStatusHistoryItem[]>(
      `/members/${id}/status-history`,
    );
    return response.data;
  },
};
