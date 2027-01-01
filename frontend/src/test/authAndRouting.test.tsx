import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AppRoutes } from '../App';
import { AuthProvider } from '../contexts/AuthContext';
import { authService } from '../services/authService';
import { dashboardService } from '../services/dashboardService';
import { ApiError, type LoginResponse, type StaffProfile } from '../types/auth';
import { saveSession } from '../utils/token';

vi.mock('../services/authService', () => ({
  authService: {
    login: vi.fn(),
    getCurrentProfile: vi.fn(),
  },
}));

vi.mock('../services/dashboardService', () => ({
  dashboardService: {
    loadSnapshot: vi.fn().mockResolvedValue({
      metrics: [],
      loadedAtIso: '2026-12-29T19:00:00Z',
      failedCount: 0,
    }),
  },
}));

const mockedAuthService = vi.mocked(authService);
const mockedDashboardService = vi.mocked(dashboardService);

function createProfile(role: 'Manager' | 'Assistant'): StaffProfile {
  return {
    staffId: role === 'Manager' ? 1 : 2,
    fullName: role === 'Manager' ? 'Selamawit Bekele' : 'Hana Tadesse',
    username: role === 'Manager' ? 'manager.admin' : 'assistant.desk',
    email: role === 'Manager' ? 'selam@haramaya.edu.et' : 'hana@haramaya.edu.et',
    role,
    accountStatus: 'Active',
    createdAt: '2026-12-01T08:00:00Z',
  };
}

function renderApp(initialEntries: string[] = ['/login']) {
  return render(
    <MemoryRouter initialEntries={initialEntries}>
      <AuthProvider>
        <AppRoutes />
      </AuthProvider>
    </MemoryRouter>,
  );
}

describe('ULMS Frontend Auth, Routes & RBAC', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    mockedDashboardService.loadSnapshot.mockResolvedValue({
      metrics: [],
      loadedAtIso: '2026-12-29T19:00:00Z',
      failedCount: 0,
    });
    sessionStorage.clear();
  });

  it('serves the public catalog landing page at root without requiring login', async () => {
    renderApp(['/']);
    expect(await screen.findByRole('heading', { name: 'Explore the library collection.' })).toBeInTheDocument();
  });

  it('redirects unauthenticated users from protected routes to login', async () => {
    renderApp(['/dashboard']);
    expect(await screen.findByRole('heading', { name: 'Staff Sign In' })).toBeInTheDocument();
  });

  it('validates required fields and max lengths on the login form', async () => {
    const user = userEvent.setup();
    renderApp(['/login']);

    await user.click(await screen.findByRole('button', { name: 'Sign In' }));
    expect(await screen.findByText('Username is required.')).toBeInTheDocument();
    expect(screen.getByText('Password is required.')).toBeInTheDocument();
    expect(mockedAuthService.login).not.toHaveBeenCalled();

    await user.type(screen.getByLabelText('Username'), 'a'.repeat(51));
    await user.type(screen.getByLabelText('Password'), 'secret123');
    await user.click(screen.getByRole('button', { name: 'Sign In' }));
    expect(await screen.findByText('Username must not exceed 50 characters.')).toBeInTheDocument();
  });

  it('logs in successfully, persists session, and renders Manager navigation', async () => {
    const profile = createProfile('Manager');
    const loginResponse: LoginResponse = {
      accessToken: 'test-jwt-token',
      tokenType: 'Bearer',
      expiresAtUtc: new Date(Date.now() + 60 * 60_000).toISOString(),
      staff: profile,
    };
    mockedAuthService.login.mockResolvedValueOnce(loginResponse);

    const user = userEvent.setup();
    renderApp(['/login']);

    await user.type(await screen.findByLabelText('Username'), 'manager.admin');
    await user.type(screen.getByLabelText('Password'), 'Strong#Pass123');
    await user.click(screen.getByRole('button', { name: 'Sign In' }));

    expect(await screen.findByRole('heading', { name: 'Welcome, Selamawit Bekele' })).toBeInTheDocument();
    expect(screen.getAllByRole('link', { name: /Reports & Statistics/i }).length).toBeGreaterThan(0);
    expect(screen.getAllByRole('link', { name: /Staff Accounts/i }).length).toBeGreaterThan(0);
    expect(screen.getAllByRole('link', { name: /Catalog & Copies/i }).every((link) => !link.textContent?.includes('Soon'))).toBe(true);
    expect(sessionStorage.getItem('ulms.staff.session')).toContain('test-jwt-token');
  });

  it('displays API error message on failed authentication', async () => {
    mockedAuthService.login.mockRejectedValueOnce(
      new ApiError({ message: 'Invalid username or password.', status: 401 }),
    );

    const user = userEvent.setup();
    renderApp(['/login']);

    await user.type(await screen.findByLabelText('Username'), 'assistant.desk');
    await user.type(screen.getByLabelText('Password'), 'wrong');
    await user.click(screen.getByRole('button', { name: 'Sign In' }));

    expect(await screen.findByText('Invalid username or password.')).toBeInTheDocument();
    expect(sessionStorage.getItem('ulms.staff.session')).toBeNull();
  });

  it('blocks Assistant from Manager-only routes and hides admin navigation', async () => {
    saveSession({
      accessToken: 'assistant-token',
      expiresAtUtc: new Date(Date.now() + 60 * 60_000).toISOString(),
    });
    mockedAuthService.getCurrentProfile.mockResolvedValueOnce(createProfile('Assistant'));

    renderApp(['/admin/reports']);
    expect(await screen.findByRole('heading', { name: 'Access Forbidden' })).toBeInTheDocument();

    // Navigate back to dashboard
    const user = userEvent.setup();
    await user.click(screen.getByRole('link', { name: 'Go to Dashboard' }));
    expect(await screen.findByRole('heading', { name: 'Welcome, Hana Tadesse' })).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: /Reports & Statistics/i })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: /Staff Accounts/i })).not.toBeInTheDocument();
  });

  it('allows Manager to access the reports module and explains the missing detailed report API', async () => {
    saveSession({
      accessToken: 'manager-token',
      expiresAtUtc: new Date(Date.now() + 60 * 60_000).toISOString(),
    });
    mockedAuthService.getCurrentProfile.mockResolvedValueOnce(createProfile('Manager'));

    renderApp(['/admin/reports']);
    expect(await screen.findByRole('heading', { name: 'Reports & Statistics' })).toBeInTheDocument();
    expect(screen.getByText(/Detailed reports are not yet available/i)).toBeInTheDocument();
  });

  it('detects expired stored session and prompts re-authentication', async () => {
    saveSession({
      accessToken: 'expired-token',
      expiresAtUtc: new Date(Date.now() - 10_000).toISOString(),
    });

    renderApp(['/dashboard']);
    expect(await screen.findByRole('heading', { name: 'Staff Sign In' })).toBeInTheDocument();
    expect(screen.getByText(/Your session has expired or is no longer valid/i)).toBeInTheDocument();
    expect(mockedAuthService.getCurrentProfile).not.toHaveBeenCalled();
    expect(sessionStorage.getItem('ulms.staff.session')).toBeNull();
  });

  it('clears session and redirects to login when /auth/me rejects token', async () => {
    saveSession({
      accessToken: 'revoked-token',
      expiresAtUtc: new Date(Date.now() + 60 * 60_000).toISOString(),
    });
    mockedAuthService.getCurrentProfile.mockRejectedValueOnce(
      new ApiError({ message: 'Unauthorized', status: 401 }),
    );

    renderApp(['/dashboard']);
    expect(await screen.findByRole('heading', { name: 'Staff Sign In' })).toBeInTheDocument();
    expect(screen.getByText(/Your session has expired or is no longer valid/i)).toBeInTheDocument();
    expect(sessionStorage.getItem('ulms.staff.session')).toBeNull();
  });

  it('logs out cleanly and clears sessionStorage', async () => {
    saveSession({
      accessToken: 'active-token',
      expiresAtUtc: new Date(Date.now() + 60 * 60_000).toISOString(),
    });
    mockedAuthService.getCurrentProfile.mockResolvedValueOnce(createProfile('Assistant'));

    const user = userEvent.setup();
    renderApp(['/dashboard']);
    expect(await screen.findByRole('heading', { name: 'Welcome, Hana Tadesse' })).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Log out' }));
    await waitFor(() => {
      expect(screen.getByRole('heading', { name: 'Staff Sign In' })).toBeInTheDocument();
    });
    expect(sessionStorage.getItem('ulms.staff.session')).toBeNull();
  });

  it('renders 404 Not Found page for unknown routes', async () => {
    renderApp(['/does-not-exist']);
    expect(await screen.findByRole('heading', { name: 'Page Not Found' })).toBeInTheDocument();
  });
});
