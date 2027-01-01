import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AppRoutes } from '../App';
import { AuthProvider } from '../contexts/AuthContext';
import { configurationService } from '../features/configuration/configurationService';
import { authService } from '../services/authService';
import { dashboardService } from '../services/dashboardService';
import { ApiError, type StaffProfile } from '../types/auth';
import { saveSession } from '../utils/token';

vi.mock('../services/authService', () => ({
  authService: {
    login: vi.fn(),
    getCurrentProfile: vi.fn(),
  },
}));

vi.mock('../services/dashboardService', () => ({
  dashboardService: {
    loadSnapshot: vi.fn(),
  },
}));

vi.mock('../features/configuration/configurationService', () => ({
  configurationService: {
    getLibrarySettings: vi.fn(),
    updateLibrarySettings: vi.fn(),
    listResourceTypes: vi.fn(),
    getResourceType: vi.fn(),
    createResourceType: vi.fn(),
    updateResourceType: vi.fn(),
    activateResourceType: vi.fn(),
    deactivateResourceType: vi.fn(),
    listSubjectCategories: vi.fn(),
    getSubjectCategory: vi.fn(),
    createSubjectCategory: vi.fn(),
    updateSubjectCategory: vi.fn(),
    activateSubjectCategory: vi.fn(),
    deactivateSubjectCategory: vi.fn(),
    listMemberCategories: vi.fn(),
    getMemberCategory: vi.fn(),
    createMemberCategory: vi.fn(),
    updateMemberCategory: vi.fn(),
  },
}));

const mockedAuth = vi.mocked(authService);
const mockedDashboard = vi.mocked(dashboardService);
const mockedConfig = vi.mocked(configurationService);

function seedAuth(role: 'Manager' | 'Assistant') {
  const profile: StaffProfile = {
    staffId: role === 'Manager' ? 1 : 2,
    fullName: role === 'Manager' ? 'Selamawit Bekele' : 'Hana Tadesse',
    username: role === 'Manager' ? 'manager.dev' : 'assistant.dev',
    email: role === 'Manager' ? 'manager.dev@haramaya.local' : 'assistant.dev@haramaya.local',
    role,
    accountStatus: 'Active',
    createdAt: '2026-12-01T08:00:00Z',
  };
  saveSession({
    accessToken: `${role.toLowerCase()}-token`,
    expiresAtUtc: new Date(Date.now() + 60 * 60_000).toISOString(),
  });
  mockedAuth.getCurrentProfile.mockResolvedValue(profile);
}

function renderAt(path: string) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <AuthProvider>
        <AppRoutes />
      </AuthProvider>
    </MemoryRouter>,
  );
}

describe('ULMS Task 18 — Configuration and Lookup Management', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    sessionStorage.clear();
    mockedDashboard.loadSnapshot.mockResolvedValue({
      metrics: [],
      loadedAtIso: '2026-12-29T19:00:00Z',
      failedCount: 0,
    });
    mockedConfig.getLibrarySettings.mockResolvedValue({
      settingId: 1,
      collectionPeriodHours: 24,
      updatedBy: 1,
      updatedByName: 'Selamawit Bekele',
      updatedAt: '2026-12-29T12:00:00Z',
    });
    mockedConfig.listResourceTypes.mockResolvedValue([
      { resourceTypeId: 1, typeName: 'Book', isActive: true },
      { resourceTypeId: 2, typeName: 'Microfilm', isActive: false },
    ]);
    mockedConfig.listSubjectCategories.mockResolvedValue([
      { subjectCategoryId: 1, subjectName: 'Computer Science', isActive: true },
    ]);
    mockedConfig.listMemberCategories.mockResolvedValue([
      {
        memberCategoryId: 1,
        categoryName: 'Students',
        idType: 'University',
        maxLoans: 4,
        loanDurationDays: 14,
        maxRenewals: 1,
        renewalAllowed: true,
      },
      {
        memberCategoryId: 2,
        categoryName: 'External Members',
        idType: 'National',
        maxLoans: 2,
        loanDurationDays: 14,
        maxRenewals: 0,
        renewalAllowed: false,
      },
    ]);
  });

  it('redirects anonymous users from configuration routes to login', async () => {
    renderAt('/admin/settings');
    expect(await screen.findByRole('heading', { name: 'Staff Sign In' })).toBeInTheDocument();
  });

  it('makes Settings & Lookups accessible from dashboard and sidebar for both roles', async () => {
    seedAuth('Assistant');
    renderAt('/dashboard');

    expect(await screen.findByRole('heading', { name: 'Welcome, Hana Tadesse' })).toBeInTheDocument();
    const modules = screen.getByLabelText('Workspace modules');
    expect(within(modules).getByRole('link', { name: /Settings & Lookups/i })).toHaveAttribute(
      'href',
      '/admin/settings',
    );
    expect(screen.queryByRole('heading', { name: 'Administration' })).not.toBeInTheDocument();
  });

  it('allows Manager to view, step, validate, cancel, and save Library Settings', async () => {
    seedAuth('Manager');
    mockedConfig.updateLibrarySettings.mockResolvedValue({
      settingId: 1,
      collectionPeriodHours: 25,
      updatedBy: 1,
      updatedByName: 'Selamawit Bekele',
      updatedAt: '2026-12-29T13:00:00Z',
    });

    const user = userEvent.setup();
    renderAt('/admin/settings');

    expect(await screen.findByRole('heading', { name: 'Reservation Collection Period' })).toBeInTheDocument();
    expect(screen.getByText('Expiry rules')).toBeInTheDocument();
    expect(screen.getByText(/subsequent reservation allocations only/i)).toBeInTheDocument();

    const input = screen.getByLabelText(/Collection period \(hours\)/i);
    await user.clear(input);
    await user.type(input, '0');
    await user.click(screen.getByRole('button', { name: 'Save changes' }));
    expect(await screen.findByText('Collection period must be at least 1 hour.')).toBeInTheDocument();
    expect(mockedConfig.updateLibrarySettings).not.toHaveBeenCalled();

    // Cancel reverts unsaved changes
    await user.click(screen.getByRole('button', { name: 'Cancel' }));
    expect(input).toHaveValue('24');

    // Stepper plus + Save
    await user.click(screen.getByRole('button', { name: 'Increase collection period by 1 hour' }));
    expect(input).toHaveValue('25');
    await user.click(screen.getByRole('button', { name: 'Save changes' }));

    await waitFor(() => {
      expect(mockedConfig.updateLibrarySettings).toHaveBeenCalledWith({ collectionPeriodHours: 25 });
    });
    expect(await screen.findByText('Collection period updated to 25 hours.')).toBeInTheDocument();
  });

  it('renders Assistant read-only Library Settings, lookups, and member categories with no write controls', async () => {
    seedAuth('Assistant');
    const user = userEvent.setup();
    renderAt('/admin/settings');

    expect(await screen.findByRole('heading', { name: 'Reservation Collection Period' })).toBeInTheDocument();
    expect(screen.getByText('Read-only')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Save changes' })).not.toBeInTheDocument();
    expect(screen.queryByLabelText(/Collection period \(hours\)/i)).not.toBeInTheDocument();

    // Resource Types read-only + filter
    await user.click(screen.getByRole('tab', { name: 'Resource Types' }));
    expect(await screen.findByText('Book')).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: /\+ Add Resource Type/i })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Deactivate' })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Edit' })).not.toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Inactive' }));
    await waitFor(() => {
      expect(mockedConfig.listResourceTypes).toHaveBeenCalledWith('inactive');
    });

    // Member Categories read-only
    await user.click(screen.getByRole('tab', { name: 'Member Categories' }));
    expect(await screen.findByText('Students')).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: /\+ Add Member Category/i })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Edit' })).not.toBeInTheDocument();
  });

  it('blocks Assistant from accessing Manager-only Create/Edit configuration routes directly', async () => {
    seedAuth('Assistant');

    for (const path of [
      '/admin/settings/resource-types/new',
      '/admin/settings/resource-types/1/edit',
      '/admin/settings/subject-categories/new',
      '/admin/settings/subject-categories/1/edit',
      '/admin/settings/member-categories/new',
      '/admin/settings/member-categories/1/edit',
    ]) {
      const { unmount } = renderAt(path);
      expect(await screen.findByRole('heading', { name: 'Access Forbidden' })).toBeInTheDocument();
      unmount();
    }
  });

  it('supports Manager Resource Types filtering, deactivate confirmation, and activate', async () => {
    seedAuth('Manager');
    mockedConfig.deactivateResourceType.mockResolvedValue({
      resourceTypeId: 1,
      typeName: 'Book',
      isActive: false,
    });
    mockedConfig.activateResourceType.mockResolvedValue({
      resourceTypeId: 2,
      typeName: 'Microfilm',
      isActive: true,
    });

    const user = userEvent.setup();
    renderAt('/admin/settings?tab=resource-types');

    expect(await screen.findByText('Book')).toBeInTheDocument();
    expect(screen.getByText('Microfilm')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Delete/i })).not.toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Active' }));
    await waitFor(() => expect(mockedConfig.listResourceTypes).toHaveBeenCalledWith('active'));

    // Deactivate with confirmation dialog
    await user.click(screen.getByRole('button', { name: 'Deactivate' }));
    const dialog = await screen.findByRole('dialog');
    expect(within(dialog).getByText(/Deactivate resource type/i)).toBeInTheDocument();
    await user.click(within(dialog).getByRole('button', { name: 'Deactivate' }));
    await waitFor(() => expect(mockedConfig.deactivateResourceType).toHaveBeenCalledWith(1));
    expect(await screen.findByText('Resource Type "Book" has been deactivated.')).toBeInTheDocument();

    // Activate
    await user.click(screen.getByRole('button', { name: 'Activate' }));
    await waitFor(() => expect(mockedConfig.activateResourceType).toHaveBeenCalledWith(2));
    expect(await screen.findByText('Resource Type "Microfilm" is now active.')).toBeInTheDocument();
  });

  it('handles Subject Category Create validation, duplicate 409 preserving input, and success', async () => {
    seedAuth('Manager');
    mockedConfig.createSubjectCategory
      .mockRejectedValueOnce(
        new ApiError({ message: "Subject category 'Computer Science' already exists.", status: 409 }),
      )
      .mockResolvedValueOnce({
        subjectCategoryId: 9,
        subjectName: 'Software Engineering',
        isActive: true,
      });

    const user = userEvent.setup();
    renderAt('/admin/settings/subject-categories/new');

    expect(await screen.findByRole('heading', { name: 'Subject category details' })).toBeInTheDocument();
    expect(screen.getByText('Where it appears')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Create subject category' }));
    expect(await screen.findByText('Subject category name is required.')).toBeInTheDocument();

    const input = screen.getByLabelText(/Subject category name/i);
    await user.type(input, 'Computer Science');
    await user.click(screen.getByRole('button', { name: 'Create subject category' }));
    expect(
      await screen.findByText("Subject category 'Computer Science' already exists."),
    ).toBeInTheDocument();
    // Preserves input on server rejection
    expect(input).toHaveValue('Computer Science');

    await user.clear(input);
    await user.type(input, 'Software Engineering');
    await user.click(screen.getByRole('button', { name: 'Create subject category' }));

    await waitFor(() => {
      expect(mockedConfig.createSubjectCategory).toHaveBeenLastCalledWith({
        subjectName: 'Software Engineering',
      });
    });
    expect(
      await screen.findByText('Subject category "Software Engineering" created.'),
    ).toBeInTheDocument();
  });

  it('validates Member Category fields independently and surfaces 409 ID type conflict on edit', async () => {
    seedAuth('Manager');
    mockedConfig.getMemberCategory.mockResolvedValue({
      memberCategoryId: 1,
      categoryName: 'Students',
      idType: 'University',
      maxLoans: 4,
      loanDurationDays: 14,
      maxRenewals: 2,
      renewalAllowed: true,
    });
    mockedConfig.updateMemberCategory.mockRejectedValueOnce(
      new ApiError({
        message: 'Cannot change IdType for a member category that already has registered members.',
        status: 409,
      }),
    );

    const user = userEvent.setup();
    renderAt('/admin/settings/member-categories/1/edit');

    expect(await screen.findByRole('heading', { name: 'Member category details' })).toBeInTheDocument();
    expect(screen.getByText('Required identification')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Deactivate|Delete/i })).not.toBeInTheDocument();

    // Independent renewal fields: Not allowed + MaxRenewals=2 MUST be accepted by client validation
    await user.selectOptions(screen.getByLabelText(/Renewal eligibility/i), 'false');
    await user.selectOptions(screen.getByLabelText(/ID type/i), 'National');
    await user.click(screen.getByRole('button', { name: 'Save changes' }));

    await waitFor(() => {
      expect(mockedConfig.updateMemberCategory).toHaveBeenCalledWith(1, {
        categoryName: 'Students',
        idType: 'National',
        maxLoans: 4,
        loanDurationDays: 14,
        maxRenewals: 2,
        renewalAllowed: false,
      });
    });
    expect(
      await screen.findByText(
        'Cannot change IdType for a member category that already has registered members.',
      ),
    ).toBeInTheDocument();
  });

  it('starts Member Category create form empty with explicit selections and enforces numeric boundaries', async () => {
    seedAuth('Manager');
    const user = userEvent.setup();
    renderAt('/admin/settings/member-categories/new');

    const nameInput = await screen.findByLabelText(/Category name/i);
    const idTypeSelect = screen.getByLabelText(/ID type/i);
    const maxLoans = screen.getByLabelText(/Maximum simultaneous loans/i);
    const duration = screen.getByLabelText(/Loan duration/i);
    const renewals = screen.getByLabelText(/Maximum renewals/i);
    const renewalSelect = screen.getByLabelText(/Renewal eligibility/i);

    // Defaults start empty with no premature validation errors.
    expect(nameInput).toHaveValue('');
    expect(idTypeSelect).toHaveValue('');
    expect(maxLoans).toHaveValue('');
    expect(duration).toHaveValue('');
    expect(renewals).toHaveValue('');
    expect(renewalSelect).toHaveValue('');
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();

    // No redundant technical notices on info card.
    const infoCard = screen.getByLabelText('Required identification');
    expect(infoCard).not.toHaveTextContent(/Not supported/i);

    // Submit empty triggers explicit required messages.
    await user.click(screen.getByRole('button', { name: 'Create category' }));
    expect(await screen.findByText('Category name is required.')).toBeInTheDocument();
    expect(screen.getByText('ID type is required.')).toBeInTheDocument();
    expect(screen.getByText('Renewal eligibility is required.')).toBeInTheDocument();

    // Numeric boundary validation.
    await user.type(nameInput, 'Postgraduates');
    await user.selectOptions(idTypeSelect, 'University');
    await user.selectOptions(renewalSelect, 'true');
    await user.type(maxLoans, '0');
    await user.type(duration, '0');
    await user.type(renewals, '-1');

    await user.click(screen.getByRole('button', { name: 'Create category' }));

    expect(await screen.findByText('Maximum simultaneous loans must be at least 1.')).toBeInTheDocument();
    expect(screen.getByText('Loan duration must be at least 1.')).toBeInTheDocument();
    expect(screen.getByText('Maximum renewals must be at least 0.')).toBeInTheDocument();
    expect(mockedConfig.createMemberCategory).not.toHaveBeenCalled();
  });

  it('shows error state with retry and empty state when lookup requests fail or return empty', async () => {
    seedAuth('Manager');
    mockedConfig.listResourceTypes
      .mockRejectedValueOnce(
        new ApiError({
          message: 'Unable to reach the library server. Please check your connection and try again.',
          status: 0,
          isNetworkError: true,
        }),
      )
      .mockResolvedValueOnce([]);

    const user = userEvent.setup();
    renderAt('/admin/settings?tab=resource-types');

    expect(
      await screen.findByText('Unable to reach the library server. Please check your connection and try again.'),
    ).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Retry' }));
    expect(await screen.findByText('No resource types found')).toBeInTheDocument();
  });
});
