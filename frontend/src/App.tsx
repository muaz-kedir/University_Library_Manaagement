import { Navigate, Route, Routes } from 'react-router-dom';
import { AppLayout } from './layouts/AppLayout';
import { DashboardPage } from './pages/DashboardPage';
import { ForbiddenPage } from './pages/ForbiddenPage';
import { LoginPage } from './pages/LoginPage';
import { AuthorsPage } from './features/catalog/AuthorsPage';
import { PublicCatalogPage } from './features/catalog/PublicCatalogPage';
import { StaffCatalogPage } from './features/catalog/StaffCatalogPage';
import { CopyManagementPage } from './features/copies/CopyManagementPage';
import { StaffAccountsPage } from './features/staff/StaffAccountsPage';
import { SettingsPage } from './features/settings/SettingsPage';
import { MembersPage } from './features/members/MembersPage';
import { CirculationPage } from './features/circulation/CirculationPage';
import { ReservationsPage } from './features/reservations/ReservationsPage';
import { ResolutionsPage } from './features/resolutions/ResolutionsPage';
import { ReportsPage } from './features/reports/ReportsPage';
import { NotFoundPage } from './pages/NotFoundPage';
import { ProtectedRoute } from './routes/ProtectedRoute';

export function AppRoutes() {
  return (
    <Routes>
      <Route path="/" element={<Navigate to="/dashboard" replace />} />
      <Route path="/login" element={<LoginPage />} />
      <Route path="/forbidden" element={<ForbiddenPage />} />
      <Route path="/public-catalog" element={<PublicCatalogPage />} />

      {/* Staff-only routes (Manager or Assistant) */}
      <Route element={<ProtectedRoute allowedRoles={['Manager', 'Assistant']} />}>
        <Route element={<AppLayout />}>
          <Route path="/dashboard" element={<DashboardPage />} />
          <Route path="/catalog" element={<StaffCatalogPage />} />
          <Route path="/catalog/authors" element={<AuthorsPage />} />
          <Route path="/catalog/copies" element={<CopyManagementPage />} />
          <Route path="/members" element={<MembersPage />} />
          <Route path="/circulation" element={<CirculationPage />} />
          <Route path="/reservations" element={<ReservationsPage />} />

          {/* Manager-only administrative routes */}
          <Route element={<ProtectedRoute allowedRoles={['Manager']} />}>
            <Route path="/admin/resolutions" element={<ResolutionsPage />} />
            <Route path="/admin/reports" element={<ReportsPage />} />
            <Route path="/admin/settings" element={<SettingsPage />} />
            <Route path="/admin/staff" element={<StaffAccountsPage />} />
          </Route>
        </Route>
      </Route>

      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  );
}

export default AppRoutes;
