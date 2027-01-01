import { apiClient } from '../../api/client';
import type {
  ChangeStaffRoleRequest,
  CreateStaffRequest,
  StaffAccount,
  StaffPage,
  UpdateStaffRequest,
} from './staffTypes';

export const staffService = {
  async list(page: number, pageSize: number): Promise<StaffPage> {
    const { data } = await apiClient.get<StaffPage>('/staff', { params: { page, pageSize } });
    return data;
  },
  async get(staffId: number): Promise<StaffAccount> {
    const { data } = await apiClient.get<StaffAccount>(`/staff/${staffId}`);
    return data;
  },
  async create(request: CreateStaffRequest): Promise<StaffAccount> {
    const { data } = await apiClient.post<StaffAccount>('/staff', request);
    return data;
  },
  async update(staffId: number, request: UpdateStaffRequest): Promise<StaffAccount> {
    const { data } = await apiClient.put<StaffAccount>(`/staff/${staffId}`, request);
    return data;
  },
  async changeRole(staffId: number, request: ChangeStaffRoleRequest): Promise<StaffAccount> {
    const { data } = await apiClient.put<StaffAccount>(`/staff/${staffId}/role`, request);
    return data;
  },
  async activate(staffId: number): Promise<StaffAccount> {
    const { data } = await apiClient.put<StaffAccount>(`/staff/${staffId}/activate`);
    return data;
  },
  async deactivate(staffId: number): Promise<StaffAccount> {
    const { data } = await apiClient.put<StaffAccount>(`/staff/${staffId}/deactivate`);
    return data;
  },
};
