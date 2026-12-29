import type { StaffRole } from '../types/auth';

export interface NavItem {
  key: string;
  label: string;
  path: string;
  section: 'Operations' | 'Administration';
  allowedRoles: StaffRole[];
  description: string;
  implemented: boolean;
}

/**
 * Role-aware navigation matching backend RBAC policies (StaffOnly vs ManagerOnly).
 * Only the Dashboard shell is active in Prompt 15; domain modules land in later prompts.
 */
export const NAV_ITEMS: NavItem[] = [
  {
    key: 'dashboard',
    label: 'Dashboard',
    path: '/dashboard',
    section: 'Operations',
    allowedRoles: ['Manager', 'Assistant'],
    description: 'Overview of your authorized library workspace and session status.',
    implemented: true,
  },
  {
    key: 'catalog',
    label: 'Catalog & Copies',
    path: '/catalog',
    section: 'Operations',
    allowedRoles: ['Manager', 'Assistant'],
    description: 'Bibliographic resources, authors, and individual physical copies.',
    implemented: false,
  },
  {
    key: 'members',
    label: 'Members',
    path: '/members',
    section: 'Operations',
    allowedRoles: ['Manager', 'Assistant'],
    description: 'Member registration, contact updates, and suspension workflow.',
    implemented: false,
  },
  {
    key: 'circulation',
    label: 'Circulation',
    path: '/circulation',
    section: 'Operations',
    allowedRoles: ['Manager', 'Assistant'],
    description: 'Multi-copy borrowing, renewals, returns, and overdue follow-up.',
    implemented: false,
  },
  {
    key: 'reservations',
    label: 'Reservations',
    path: '/reservations',
    section: 'Operations',
    allowedRoles: ['Manager', 'Assistant'],
    description: 'FIFO reservation queues, hold collection, and cancellations.',
    implemented: false,
  },
  {
    key: 'resolutions',
    label: 'Damaged & Lost',
    path: '/admin/resolutions',
    section: 'Administration',
    allowedRoles: ['Manager'],
    description: 'Manager-authorized repair, replacement, and write-off decisions.',
    implemented: false,
  },
  {
    key: 'reports',
    label: 'Reports & Statistics',
    path: '/admin/reports',
    section: 'Administration',
    allowedRoles: ['Manager'],
    description: 'Six oversight reports covering inventory, members, circulation, holds, overdue, and resolutions.',
    implemented: false,
  },
  {
    key: 'configuration',
    label: 'Settings & Lookups',
    path: '/admin/settings',
    section: 'Operations',
    allowedRoles: ['Manager', 'Assistant'],
    description: 'Resource types, subject categories, member categories, and collection window.',
    implemented: true,
  },
  {
    key: 'staff',
    label: 'Staff Accounts',
    path: '/admin/staff',
    section: 'Administration',
    allowedRoles: ['Manager'],
    description: 'Staff provisioning, role assignments, and account activation.',
    implemented: false,
  },
];

export function getAuthorizedNavItems(role: StaffRole): NavItem[] {
  return NAV_ITEMS.filter((item) => item.allowedRoles.includes(role));
}
