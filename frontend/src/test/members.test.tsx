import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AppRoutes } from '../App';
import { AuthProvider } from '../contexts/AuthContext';
import { authService } from '../services/authService';
import { circulationService } from '../services/circulationService';
import { memberService } from '../services/memberService';
import { ApiError, type StaffProfile } from '../types/auth';
import type {
  MemberCategory,
  MemberDetail,
  MemberStatusHistoryItem,
  MemberSummary,
  PagedResult,
} from '../types/library';
import { saveSession } from '../utils/token';

vi.mock('../services/authService', () => ({
  authService: { login: vi.fn(), getCurrentProfile: vi.fn() },
}));

vi.mock('../services/memberService', () => ({
  memberService: {
    listCategories: vi.fn(),
    list: vi.fn(),
    getById: vi.fn(),
    register: vi.fn(),
    update: vi.fn(),
    suspend: vi.fn(),
    liftSuspension: vi.fn(),
    deactivate: vi.fn(),
    reactivate: vi.fn(),
    getStatusHistory: vi.fn(),
  },
}));

vi.mock('../services/circulationService', () => ({
  circulationService: {
    listLoans: vi.fn(),
    listOverdue: vi.fn(),
  },
}));

const mockedAuth = vi.mocked(authService);
const mockedMembers = vi.mocked(memberService);
const mockedCirculation = vi.mocked(circulationService);

const CATEGORIES: MemberCategory[] = [
  {
    memberCategoryId: 1,
    categoryName: 'Undergraduate Student',
    idType: 'University',
    maxLoans: 3,
    loanDurationDays: 14,
    maxRenewals: 2,
    renewalAllowed: true,
  },
  {
    memberCategoryId: 2,
    categoryName: 'External Researcher',
    idType: 'National',
    maxLoans: 2,
    loanDurationDays: 7,
    maxRenewals: 0,
    renewalAllowed: false,
  },
];

const ACTIVE_MEMBER_DETAIL: MemberDetail = {
  memberId: 10,
  idType: 'University',
  idNumber: 'HU/0784/15',
  fullName: 'Abebe Bikila',
  memberCategoryId: 1,
  memberCategoryName: 'Undergraduate Student',
  categoryIdType: 'University',
  maxLoans: 3,
  loanDurationDays: 14,
  maxRenewals: 2,
  renewalAllowed: true,
  email: 'abebe@haramaya.edu.et',
  phone: '+251911000001',
  status: 'Active',
  registeredAt: '2026-12-01T08:00:00Z',
  openLoansCount: 0,
};

const EMPTY_HISTORY: MemberStatusHistoryItem[] = [];

function createStaff(role: 'Manager' | 'Assistant'): StaffProfile {
  return {
    staffId: role === 'Manager' ? 1 : 2,
    fullName: role === 'Manager' ? 'Dawit Kebede' : 'Hana Tadesse',
    username: role === 'Manager' ? 'dawit.manager' : 'hana.assistant',
    email: `${role.toLowerCase()}@haramaya.edu.et`,
    role,
    accountStatus: 'Active',
    createdAt: '2026-12-01T08:00:00Z',
  };
}

function renderWithAuth(initialEntry: string, role: 'Manager' | 'Assistant' = 'Manager') {
  saveSession({
    accessToken: 'valid-token',
    expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString(),
  });
  mockedAuth.getCurrentProfile.mockResolvedValueOnce(createStaff(role));
  return render(
    <MemoryRouter initialEntries={[initialEntry]}>
      <AuthProvider>
        <AppRoutes />
      </AuthProvider>
    </MemoryRouter>,
  );
}

describe('Member Management Interface (Task 21)', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    mockedMembers.listCategories.mockResolvedValue(CATEGORIES);
    mockedCirculation.listLoans.mockResolvedValue({
      items: [],
      page: 1,
      pageSize: 5,
      totalCount: 0,
      totalPages: 0,
      hasPreviousPage: false,
      hasNextPage: false,
    });
  });

  it('lists members and filters by search query', async () => {
    const firstPage: PagedResult<MemberSummary> = {
      items: [
        {
          memberId: 10,
          idType: 'University',
          idNumber: 'HU/0784/15',
          fullName: 'Abebe Bikila',
          memberCategoryId: 1,
          memberCategoryName: 'Undergraduate Student',
          email: 'abebe@haramaya.edu.et',
          phone: '+251911000001',
          status: 'Active',
          registeredAt: '2026-12-01T08:00:00Z',
        },
      ],
      page: 1,
      pageSize: 10,
      totalCount: 1,
      totalPages: 1,
      hasPreviousPage: false,
      hasNextPage: false,
    };
    mockedMembers.list.mockResolvedValue(firstPage);

    const user = userEvent.setup();
    renderWithAuth('/members');

    expect(await screen.findByText('Abebe Bikila')).toBeInTheDocument();
    expect(screen.getByText('HU/0784/15')).toBeInTheDocument();
    expect(screen.getByText('Showing 1–1 of 1 member')).toBeInTheDocument();

    await user.type(screen.getByLabelText('Search members'), 'Bikila');
    await user.click(screen.getByRole('button', { name: 'Search' }));

    await waitFor(() => {
      expect(mockedMembers.list).toHaveBeenLastCalledWith(
        expect.objectContaining({ search: 'Bikila', page: 1, pageSize: 10 }),
      );
    });
  });

  it('registers a new member matching the selected category IdType and navigates to details', async () => {
    mockedMembers.list.mockResolvedValue({
      items: [],
      page: 1,
      pageSize: 10,
      totalCount: 0,
      totalPages: 0,
      hasPreviousPage: false,
      hasNextPage: false,
    });
    mockedMembers.register.mockResolvedValueOnce(ACTIVE_MEMBER_DETAIL);
    mockedMembers.getById.mockResolvedValueOnce(ACTIVE_MEMBER_DETAIL);
    mockedMembers.getStatusHistory.mockResolvedValueOnce(EMPTY_HISTORY);

    const user = userEvent.setup();
    renderWithAuth('/members');

    await user.click(await screen.findByRole('button', { name: 'Register member' }));
    const dialog = screen.getByRole('dialog');

    // Switching category automatically updates immutable ID Type
    await user.selectOptions(within(dialog).getByLabelText('Member Category'), '2');
    expect(within(dialog).getByLabelText('ID Type')).toHaveValue('National');

    await user.selectOptions(within(dialog).getByLabelText('Member Category'), '1');
    expect(within(dialog).getByLabelText('ID Type')).toHaveValue('University');

    await user.type(within(dialog).getByLabelText('ID Number'), 'HU/0784/15');
    await user.type(within(dialog).getByLabelText('Full Name'), 'Abebe Bikila');
    await user.type(within(dialog).getByLabelText('Email Address'), 'abebe@haramaya.edu.et');
    await user.type(within(dialog).getByLabelText('Phone Number'), '+251911000001');
    await user.click(within(dialog).getByRole('button', { name: 'Register Member' }));

    await waitFor(() => {
      expect(mockedMembers.register).toHaveBeenCalledWith({
        memberCategoryId: 1,
        idType: 'University',
        idNumber: 'HU/0784/15',
        fullName: 'Abebe Bikila',
        email: 'abebe@haramaya.edu.et',
        phone: '+251911000001',
      });
    });

    expect(await screen.findByRole('heading', { name: 'Abebe Bikila' })).toBeInTheDocument();
  });

  it('enforces RBAC on status actions: Assistant sees Suspend only, Manager also sees Deactivate', async () => {
    mockedMembers.getById.mockResolvedValue(ACTIVE_MEMBER_DETAIL);
    mockedMembers.getStatusHistory.mockResolvedValue(EMPTY_HISTORY);

    const assistantRender = renderWithAuth('/members/10', 'Assistant');
    expect(await screen.findByRole('button', { name: 'Suspend Member' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Deactivate Member' })).not.toBeInTheDocument();
    assistantRender.unmount();

    vi.clearAllMocks();
    mockedMembers.listCategories.mockResolvedValue(CATEGORIES);
    mockedMembers.getById.mockResolvedValue(ACTIVE_MEMBER_DETAIL);
    mockedMembers.getStatusHistory.mockResolvedValue(EMPTY_HISTORY);
    mockedCirculation.listLoans.mockResolvedValue({
      items: [],
      page: 1,
      pageSize: 5,
      totalCount: 0,
      totalPages: 0,
      hasPreviousPage: false,
      hasNextPage: false,
    });

    renderWithAuth('/members/10', 'Manager');
    expect(await screen.findByRole('button', { name: 'Suspend Member' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Deactivate Member' })).toBeInTheDocument();
  });

  it('suspends a member with required reason and refreshes status history', async () => {
    const suspendedDetail: MemberDetail = { ...ACTIVE_MEMBER_DETAIL, status: 'Suspended' };
    const historyAfter: MemberStatusHistoryItem[] = [
      {
        historyId: 5,
        memberId: 10,
        oldStatus: 'Active',
        newStatus: 'Suspended',
        reason: 'Repeated overdue returns',
        changedBy: 1,
        changedByName: 'Dawit Kebede',
        changedAt: '2026-12-30T09:00:00Z',
      },
    ];
    mockedMembers.getById.mockResolvedValueOnce(ACTIVE_MEMBER_DETAIL);
    mockedMembers.getStatusHistory
      .mockResolvedValueOnce(EMPTY_HISTORY)
      .mockResolvedValueOnce(historyAfter);
    mockedMembers.suspend.mockResolvedValueOnce(suspendedDetail);

    const user = userEvent.setup();
    renderWithAuth('/members/10', 'Manager');

    await user.click(await screen.findByRole('button', { name: 'Suspend Member' }));
    const dialog = screen.getByRole('dialog');

    // Submitting without reason shows client validation
    await user.click(within(dialog).getByRole('button', { name: 'Confirm Suspension' }));
    expect(within(dialog).getByText(/A reason is required/i)).toBeInTheDocument();
    expect(mockedMembers.suspend).not.toHaveBeenCalled();

    await user.type(
      within(dialog).getByLabelText(/Reason/i),
      'Repeated overdue returns',
    );
    await user.click(within(dialog).getByRole('button', { name: 'Confirm Suspension' }));

    await waitFor(() => {
      expect(mockedMembers.suspend).toHaveBeenCalledWith(10, {
        reason: 'Repeated overdue returns',
      });
    });

    expect(await screen.findByText('Repeated overdue returns')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Lift Suspension' })).toBeInTheDocument();
  });

  it('surfaces backend conflict errors when suspending fails', async () => {
    mockedMembers.getById.mockResolvedValueOnce({ ...ACTIVE_MEMBER_DETAIL, openLoansCount: 1 });
    mockedMembers.getStatusHistory.mockResolvedValueOnce(EMPTY_HISTORY);
    mockedMembers.suspend.mockRejectedValueOnce(
      new ApiError({ message: 'Member has unreturned loans and cannot be suspended.', status: 409 }),
    );

    const user = userEvent.setup();
    renderWithAuth('/members/10', 'Assistant');

    await user.click(await screen.findByRole('button', { name: 'Suspend Member' }));
    const dialog = screen.getByRole('dialog');
    expect(within(dialog).getByText(/unreturned loan/i)).toBeInTheDocument();

    await user.type(within(dialog).getByLabelText(/Reason/i), 'Desk review');
    await user.click(within(dialog).getByRole('button', { name: 'Confirm Suspension' }));

    expect(
      await within(dialog).findByText('Member has unreturned loans and cannot be suspended.'),
    ).toBeInTheDocument();
  });
});
