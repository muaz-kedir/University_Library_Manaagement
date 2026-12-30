import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { apiClient } from '../api/client';
import { AppRoutes } from '../App';
import { AuthProvider } from '../contexts/AuthContext';
import { authService } from '../services/authService';
import type { StaffProfile } from '../types/auth';
import * as navigation from '../utils/navigation';
import { saveSession } from '../utils/token';

vi.mock('../services/authService', () => ({
  authService: {
    login: vi.fn(),
    getCurrentProfile: vi.fn(),
  },
}));

vi.mock('../api/client', async () => {
  const actual = await vi.importActual<typeof import('../api/client')>('../api/client');
  return {
    ...actual,
    apiClient: {
      ...actual.apiClient,
      get: vi.fn(),
      post: vi.fn(),
      put: vi.fn(),
      interceptors: actual.apiClient.interceptors,
    },
  };
});

const mockedAuthService = vi.mocked(authService);
const mockedApiGet = vi.mocked(apiClient.get);

function createProfile(role: 'Manager' | 'Assistant'): StaffProfile {
  return {
    staffId: role === 'Manager' ? 1 : 2,
    fullName: role === 'Manager' ? 'Selamawit Bekele' : 'Hana Tadesse',
    username: role === 'Manager' ? 'manager.dev' : 'assistant.dev',
    email: role === 'Manager' ? 'manager.dev@haramaya.local' : 'assistant.dev@haramaya.local',
    role,
    accountStatus: 'Active',
    createdAt: '2026-12-01T08:00:00Z',
  };
}

function seedAuthenticatedSession(role: 'Manager' | 'Assistant') {
  saveSession({
    accessToken: `${role.toLowerCase()}-token`,
    expiresAtUtc: new Date(Date.now() + 60 * 60_000).toISOString(),
  });
  mockedAuthService.getCurrentProfile.mockResolvedValue(createProfile(role));
}

function mockBackendCounts(overrides: Partial<Record<string, unknown>> = {}) {
  const defaults: Record<string, unknown> = {
    '/resources': { items: [{ resourceId: 1 }], page: 1, pageSize: 1, totalCount: 142 },
    '/members': { items: [{ memberId: 1 }], page: 1, pageSize: 1, totalCount: 118 },
    '/returns/open-items': { items: [{ loanItemId: 1 }], page: 1, pageSize: 1, totalCount: 27 },
    '/overdue': { items: [{ loanItemId: 2 }], page: 1, pageSize: 1, totalCount: 5 },
    '/reservations': { items: [{ reservationId: 1 }], page: 1, pageSize: 1, totalCount: 9 },
    '/settings': { settingId: 1, collectionPeriodHours: 24, updatedAt: '2026-12-20T08:00:00Z' },
    '/copy-resolutions/pending': [{ copyId: 9 }, { copyId: 12 }],
    '/staff': { items: [{ staffId: 1 }], page: 1, pageSize: 1, totalCount: 4 },
    ...overrides,
  };

  mockedApiGet.mockImplementation(async (url: string) => {
    const value = defaults[url];
    if (value instanceof Error) {
      throw value;
    }
    return { data: value } as never;
  });
}

function renderDashboard() {
  return render(
    <MemoryRouter initialEntries={['/dashboard']}>
      <AuthProvider>
        <AppRoutes />
      </AuthProvider>
    </MemoryRouter>,
  );
}

describe('ULMS Task 17 — Staff Dashboard & Role-Aware Overview', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    vi.resetAllMocks();
    sessionStorage.clear();
  });

  it('uses 4-column grid with accurate nonzero paginated counts for Manager and omits developer text', async () => {
    seedAuthenticatedSession('Manager');
    mockBackendCounts();

    renderDashboard();

    expect(await screen.findByRole('heading', { name: 'Welcome, Selamawit Bekele' })).toBeInTheDocument();
    expect(await screen.findByText('142')).toBeInTheDocument();
    expect(screen.getByText('118')).toBeInTheDocument();
    expect(screen.getByText('27')).toBeInTheDocument();
    expect(screen.getByText('5')).toBeInTheDocument();
    expect(screen.getByText('9')).toBeInTheDocument();
    expect(screen.getByText('24h')).toBeInTheDocument();
    expect(screen.getByText('2')).toBeInTheDocument();
    expect(screen.getByText('4')).toBeInTheDocument();

    const overview = screen.getByLabelText('Library overview');
    expect(within(overview).getByRole('heading', { name: 'Library Overview' })).toBeInTheDocument();
    expect(within(overview).getByText(/Updated /i)).toBeInTheDocument();
    expect(overview.querySelector('.dashboard-metrics-grid-4')).toBeInTheDocument();

    // No developer-facing jargon or tokens leaked to the UI.
    expect(document.body.textContent).not.toMatch(/Task 14|route guards|approved APIs|Live Library Snapshot|Not yet implemented/i);
    expect(document.body.textContent).not.toContain('manager-token');

    // Minimal pageSize=1 queries verified (uses totalCount, not items.length).
    expect(mockedApiGet).toHaveBeenCalledWith('/resources', { params: { page: 1, pageSize: 1, status: 'Active' } });
    expect(mockedApiGet).toHaveBeenCalledWith('/members', { params: { page: 1, pageSize: 1, status: 'Active' } });
    expect(mockedApiGet).toHaveBeenCalledWith('/returns/open-items', { params: { page: 1, pageSize: 1 } });
    expect(mockedApiGet).toHaveBeenCalledWith('/overdue', { params: { page: 1, pageSize: 1 } });
    expect(mockedApiGet).toHaveBeenCalledWith('/reservations', { params: { page: 1, pageSize: 1, status: 'Waiting' } });
    expect(mockedApiGet).toHaveBeenCalledWith('/settings');
    expect(mockedApiGet).toHaveBeenCalledWith('/copy-resolutions/pending');
    expect(mockedApiGet).toHaveBeenCalledWith('/staff', { params: { page: 1, pageSize: 1 } });
  });

  it('uses 3-column grid for Assistant and never calls Manager-only endpoints', async () => {
    seedAuthenticatedSession('Assistant');
    mockBackendCounts();

    renderDashboard();

    expect(await screen.findByRole('heading', { name: 'Welcome, Hana Tadesse' })).toBeInTheDocument();
    expect(await screen.findByText('142')).toBeInTheDocument();

    const overview = screen.getByLabelText('Library overview');
    expect(overview.querySelector('.dashboard-metrics-grid-3')).toBeInTheDocument();

    const calledUrls = mockedApiGet.mock.calls.map(([url]) => url);
    expect(calledUrls).not.toContain('/copy-resolutions/pending');
    expect(calledUrls).not.toContain('/staff');

    expect(screen.queryByText('Pending Resolutions')).not.toBeInTheDocument();
    expect(screen.queryByText(/Staff Accounts/i)).not.toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Administration' })).not.toBeInTheDocument();
  });

  it('shows honest zero counts when no operational records exist', async () => {
    seedAuthenticatedSession('Assistant');
    mockBackendCounts({
      '/resources': { items: [], page: 1, pageSize: 1, totalCount: 0 },
      '/members': { items: [], page: 1, pageSize: 1, totalCount: 0 },
      '/returns/open-items': { items: [], page: 1, pageSize: 1, totalCount: 0 },
      '/overdue': { items: [], page: 1, pageSize: 1, totalCount: 0 },
      '/reservations': { items: [], page: 1, pageSize: 1, totalCount: 0 },
      '/settings': { settingId: 1, collectionPeriodHours: 24, updatedAt: '2026-12-20T08:00:00Z' },
    });

    renderDashboard();

    expect(await screen.findByRole('heading', { name: 'Welcome, Hana Tadesse' })).toBeInTheDocument();
    await waitFor(() => {
      expect(screen.getAllByText('0')).toHaveLength(5);
    });
    expect(screen.getByText('24h')).toBeInTheDocument();
  });

  it('shows loading skeleton while overview requests are pending', async () => {
    seedAuthenticatedSession('Assistant');
    mockedApiGet.mockImplementation(() => new Promise(() => {}));

    renderDashboard();

    expect(await screen.findByText('Loading library overview…')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /Refreshing/i })).toBeDisabled();
  });

  it('handles partial API failure gracefully and allows retrying via Refresh or Retry', async () => {
    seedAuthenticatedSession('Assistant');
    mockBackendCounts({
      '/overdue': new Error('Network timeout'),
    });

    const user = userEvent.setup();
    renderDashboard();

    expect(await screen.findByText('Unavailable')).toBeInTheDocument();
    expect(screen.getByText(/1 count could not be loaded/i)).toBeInTheDocument();
    expect(screen.getByText('142')).toBeInTheDocument();

    mockBackendCounts();
    await user.click(screen.getByRole('button', { name: 'Retry' }));
    await waitFor(() => {
      expect(screen.queryByText('Unavailable')).not.toBeInTheDocument();
    });
    expect(screen.getByText('5')).toBeInTheDocument();
  });

  it('renders error alert when all overview requests fail', async () => {
    seedAuthenticatedSession('Assistant');
    mockedApiGet.mockRejectedValue(new Error('Server unreachable'));

    renderDashboard();

    expect(await screen.findByText(/Unable to load library counts/i)).toBeInTheDocument();
    expect(screen.getAllByText('Unavailable')).toHaveLength(6);
  });

  it('links dashboard cards to implemented modules without coming-soon labels', async () => {
    seedAuthenticatedSession('Assistant');
    mockBackendCounts();

    const originalGetNav = navigation.getAuthorizedNavItems;
    vi.spyOn(navigation, 'getAuthorizedNavItems').mockImplementation((role) =>
      originalGetNav(role).map((item) =>
        item.key === 'catalog' ? { ...item, implemented: true } : item,
      ),
    );

    renderDashboard();

    expect(await screen.findByRole('heading', { name: 'Welcome, Hana Tadesse' })).toBeInTheDocument();
    const modulesSection = screen.getByLabelText('Workspace modules');

    const catalogLink = within(modulesSection).getByRole('link', { name: /Catalog & Copies/i });
    expect(catalogLink).toHaveAttribute('href', '/catalog');
    expect(within(catalogLink).queryByText('Coming soon')).not.toBeInTheDocument();

    expect(within(modulesSection).getByRole('link', { name: /Members/i })).toHaveAttribute('href', '/members');
    expect(within(modulesSection).getByRole('link', { name: /Circulation/i })).toHaveAttribute('href', '/circulation');
    expect(within(modulesSection).queryByText('Coming soon')).not.toBeInTheDocument();

    const overviewSection = screen.getByLabelText('Library overview');
    expect(within(overviewSection).getByRole('link', { name: /Active Resources/i })).toHaveAttribute('href', '/catalog');
  });
});
