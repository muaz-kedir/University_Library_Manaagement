import type { PagedResult } from '../catalog/catalogTypes';

export type StaffRoleName = 'Manager' | 'Assistant';
export type StaffAccountStatus = 'Active' | 'Inactive';

export interface StaffAccount {
  staffId: number;
  fullName: string;
  username: string;
  email: string;
  role: StaffRoleName;
  accountStatus: StaffAccountStatus;
  createdAt: string;
}

export interface StaffPage extends PagedResult<StaffAccount> {}

export interface CreateStaffRequest {
  fullName: string;
  username: string;
  email: string;
  password: string;
  role: StaffRoleName;
}

export interface UpdateStaffRequest {
  fullName: string;
  email: string;
}

export interface ChangeStaffRoleRequest {
  role: StaffRoleName;
}
