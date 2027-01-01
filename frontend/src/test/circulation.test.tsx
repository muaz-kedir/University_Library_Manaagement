import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AppRoutes } from '../App';
import { AuthProvider } from '../contexts/AuthContext';
import { authService } from '../services/authService';
import { circulationService } from '../services/circulationService';
import { memberService } from '../services/memberService';
import type { StaffProfile } from '../types/auth';
import type {
  LoanReceipt,
  MemberDetail,
  OpenReturnItem,
  OverdueLoanItem,
  PagedResult,
  RenewalResult,
  ReturnResult,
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
  },
}));

vi.mock('../services/circulationService', () => ({
  circulationService: {
    searchCopies: vi.fn(),
    listLoans: vi.fn(),
    getLoanById: vi.fn(),
    checkout: vi.fn(),
    processRenewal: vi.fn(),
    listRenewals: vi.fn(),
    listOpenItems: vi.fn(),
    processReturn: vi.fn(),
    listOverdue: vi.fn(),
  },
}));

const mockedAuth = vi.mocked(authService);
const mockedMembers = vi.mocked(memberService);
const mockedCirculation = vi.mocked(circulationService);

const STAFF: StaffProfile = {
  staffId: 2,
  fullName: 'Hana Tadesse',
  username: 'hana.assistant',
  email: 'hana@haramaya.edu.et',
  role: 'Assistant',
  accountStatus: 'Active',
  createdAt: '2026-12-01T08:00:00Z',
};

const MEMBER: MemberDetail = {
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

const RECEIPT: LoanReceipt = {
  loanId: 42,
  memberId: 10,
  memberName: 'Abebe Bikila',
  memberIdType: 'University',
  memberIdNumber: 'HU/0784/15',
  memberCategoryName: 'Undergraduate Student',
  loanDurationDays: 14,
  checkedOutBy: 2,
  checkedOutByName: 'Hana Tadesse',
  checkoutAt: '2026-12-30T09:00:00Z',
  items: [
    {
      loanItemId: 101,
      copyId: 5,
      resourceId: 1,
      resourceTitle: 'Clean Architecture',
      barcode: 'BC-1005',
      dueDate: '2027-01-13',
      renewalCount: 0,
      status: 'Active',
    },
  ],
};

function renderWithAuth(initialEntry: string) {
  saveSession({
    accessToken: 'valid-token',
    expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString(),
  });
  mockedAuth.getCurrentProfile.mockResolvedValueOnce(STAFF);
  return render(
    <MemoryRouter initialEntries={[initialEntry]}>
      <AuthProvider>
        <AppRoutes />
      </AuthProvider>
    </MemoryRouter>,
  );
}

describe('Circulation Interface (Task 22)', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    mockedMembers.listCategories.mockResolvedValue([]);
    mockedCirculation.listOverdue.mockResolvedValue({
      items: [],
      page: 1,
      pageSize: 1,
      totalCount: 0,
      totalPages: 0,
      hasPreviousPage: false,
      hasNextPage: false,
    });
  });

  it('completes a barcode checkout and renders the loan receipt', async () => {
    mockedMembers.list.mockResolvedValueOnce({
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
      pageSize: 8,
      totalCount: 1,
      totalPages: 1,
      hasPreviousPage: false,
      hasNextPage: false,
    });
    mockedMembers.getById.mockResolvedValue(MEMBER);
    mockedCirculation.listOpenItems.mockResolvedValueOnce({
      items: [],
      page: 1,
      pageSize: 50,
      totalCount: 0,
      totalPages: 0,
      hasPreviousPage: false,
      hasNextPage: false,
    });
    mockedCirculation.checkout.mockResolvedValueOnce(RECEIPT);

    const user = userEvent.setup();
    renderWithAuth('/circulation?tab=checkout');

    await user.type(await screen.findByLabelText('University ID or National ID'), 'Bikila');
    await user.click(screen.getByRole('button', { name: 'Search' }));
    await user.click(await screen.findByRole('button', { name: 'Select' }));

    expect(await screen.findByText('Eligible to borrow')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Select copies' }));

    await user.type(await screen.findByLabelText('Scan or Enter Barcode'), 'BC-1005');
    await user.click(screen.getByRole('button', { name: 'Add Barcode' }));
    expect(screen.getByText('Barcode: BC-1005')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Review & confirm' }));
    await user.click(screen.getByRole('button', { name: /Complete Checkout \(1 copy\)/i }));

    await waitFor(() => {
      expect(mockedCirculation.checkout).toHaveBeenCalledWith({
        memberId: 10,
        barcodes: ['BC-1005'],
      });
    });

    expect(await screen.findByRole('heading', { name: 'Checkout Receipt #42' })).toBeInTheDocument();
    expect(screen.getByText('Clean Architecture')).toBeInTheDocument();
  });

  it('requires condition note for Damaged return and displays auto-allocated hold notice', async () => {
    const openPage: PagedResult<OpenReturnItem> = {
      items: [
        {
          loanId: 42,
          loanItemId: 101,
          memberId: 10,
          memberName: 'Abebe Bikila',
          memberIdType: 'University',
          memberIdNumber: 'HU/0784/15',
          copyId: 5,
          barcode: 'BC-1005',
          resourceId: 1,
          resourceTitle: 'Clean Architecture',
          checkoutAt: '2026-12-01T09:00:00Z',
          dueDate: '2026-12-15',
          renewalCount: 0,
          status: 'Overdue',
          overdueDays: 15,
        },
      ],
      page: 1,
      pageSize: 10,
      totalCount: 1,
      totalPages: 1,
      hasPreviousPage: false,
      hasNextPage: false,
    };
    const returnRes: ReturnResult = {
      loanId: 42,
      loanItemId: 101,
      memberId: 10,
      copyId: 5,
      resourceId: 1,
      returnCondition: 'Good',
      returnNote: null,
      returnedAt: '2026-12-30T10:00:00Z',
      returnedBy: 2,
      dueDate: '2026-12-15',
      overdueDays: 15,
      status: 'Closed',
      copyStatus: 'Reserved',
      allocation: {
        reservationId: 77,
        memberId: 25,
        copyId: 5,
        allocatedAt: '2026-12-30T10:00:00Z',
        collectionDeadline: '2026-12-31T10:00:00Z',
      },
    };
    mockedCirculation.listOpenItems.mockResolvedValue(openPage);
    mockedCirculation.processReturn.mockResolvedValueOnce(returnRes);

    const user = userEvent.setup();
    renderWithAuth('/circulation?tab=active');

    expect(await screen.findByText('15 days overdue')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Return' }));
    const dialog = screen.getByRole('dialog');

    // Selecting Damaged requires a return note
    await user.click(within(dialog).getByLabelText(/Damaged/i));
    await user.click(within(dialog).getByRole('button', { name: 'Confirm Return' }));
    expect(within(dialog).getByText(/return note is required/i)).toBeInTheDocument();
    expect(mockedCirculation.processReturn).not.toHaveBeenCalled();

    // Switch back to Good and submit
    await user.click(within(dialog).getByLabelText(/^Good/i));
    await user.click(within(dialog).getByRole('button', { name: 'Confirm Return' }));

    expect(
      await within(dialog).findByText(/Reservation Hold Automatically Allocated/i),
    ).toBeInTheDocument();
    expect(within(dialog).getByText(/Reservation #77/i)).toBeInTheDocument();
  });

  it('processes an approved renewal without rejectionReason and renders renewal history on LoanDetailPage', async () => {
    const renewalRes: RenewalResult = {
      loanId: 42,
      renewal: {
        renewalId: 9,
        loanItemId: 101,
        requestedAt: '2026-12-30T10:00:00Z',
        decision: 'Approved',
        rejectionReason: null,
        oldDueDate: '2027-01-13',
        newDueDate: '2027-01-27',
        processedBy: 2,
      },
      dueDate: '2027-01-27',
      renewalCount: 1,
      status: 'Active',
    };
    mockedCirculation.getLoanById.mockResolvedValue(RECEIPT);
    mockedCirculation.listRenewals.mockResolvedValue({
      items: [renewalRes.renewal],
      page: 1,
      pageSize: 10,
      totalCount: 1,
      totalPages: 1,
      hasPreviousPage: false,
      hasNextPage: false,
    });
    mockedCirculation.processRenewal.mockResolvedValueOnce(renewalRes);

    const user = userEvent.setup();
    renderWithAuth('/circulation/loans/42');

    expect(await screen.findByRole('heading', { name: 'Loan Receipt #42' })).toBeInTheDocument();
    expect(screen.getByText('#9')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Renew' }));
    const dialog = screen.getByRole('dialog');
    await user.click(within(dialog).getByRole('button', { name: 'Approve Renewal' }));

    await waitFor(() => {
      expect(mockedCirculation.processRenewal).toHaveBeenCalledWith(42, {
        loanItemId: 101,
        decision: 'Approved',
      });
    });
  });

  it('renders overdue loan items with sorting controls', async () => {
    const overduePage: PagedResult<OverdueLoanItem> = {
      items: [
        {
          loanId: 50,
          loanItemId: 201,
          memberId: 10,
          memberName: 'Abebe Bikila',
          memberIdType: 'University',
          memberIdNumber: 'HU/0784/15',
          memberCategoryId: 1,
          memberCategoryName: 'Undergraduate Student',
          copyId: 9,
          barcode: 'BC-9001',
          resourceId: 3,
          resourceTitle: 'Designing Data-Intensive Applications',
          dueDate: '2026-12-10',
          overdueDays: 20,
          renewalCount: 1,
          status: 'Overdue',
        },
      ],
      page: 1,
      pageSize: 10,
      totalCount: 1,
      totalPages: 1,
      hasPreviousPage: false,
      hasNextPage: false,
    };
    mockedCirculation.listOverdue.mockResolvedValue(overduePage);

    const user = userEvent.setup();
    renderWithAuth('/circulation?tab=overdue');

    expect(
      await screen.findByText('Designing Data-Intensive Applications'),
    ).toBeInTheDocument();
    expect(screen.getByText('20 days')).toBeInTheDocument();

    await user.selectOptions(screen.getByLabelText('Sort By'), 'dueDate');
    await waitFor(() => {
      expect(mockedCirculation.listOverdue).toHaveBeenLastCalledWith(
        expect.objectContaining({ sortBy: 'dueDate', sortDirection: 'desc' }),
      );
    });
  });
});
