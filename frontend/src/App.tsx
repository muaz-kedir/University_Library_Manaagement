import { Navigate, Route, Routes } from 'react-router-dom';
import { AuthorsPage } from './features/catalog/AuthorsPage';
import { PublicCatalogPage } from './features/catalog/PublicCatalogPage';
import { StaffCatalogPage } from './features/catalog/StaffCatalogPage';
import { ConfigurationPage } from './features/configuration/ConfigurationPage';
import { LookupFormPage } from './features/configuration/LookupFormPage';
import { MemberCategoryFormPage } from './features/configuration/MemberCategoryFormPage';
import { CopyManagementPage } from './features/copies/CopyManagementPage';
import { ReportsPage } from './features/reports/ReportsPage';
import { ReservationsPage } from './features/reservations/ReservationsPage';
import { ResolutionsPage } from './features/resolutions/ResolutionsPage';
import { StaffAccountsPage } from './features/staff/StaffAccountsPage';
import { AppLayout } from './layouts/AppLayout';
import { CirculationPage } from './pages/CirculationPage';
import { DashboardPage } from './pages/DashboardPage';
import { ForbiddenPage } from './pages/ForbiddenPage';
import { LoanDetailPage } from './pages/LoanDetailPage';
import { LoginPage } from './pages/LoginPage';
import { MemberDetailPage } from './pages/MemberDetailPage';
import { MembersPage } from './pages/MembersPage';
import { NotFoundPage } from './pages/NotFoundPage';
import { ProtectedRoute } from './routes/ProtectedRoute';

export function AppRoutes() {
  return (
    <Routes>
      <Route path="/" element={<PublicCatalogPage />} />
      <Route path="/login" element={<LoginPage />} />
      <Route path="/forbidden" element={<ForbiddenPage />} />
      <Route path="/public-catalog" element={<Navigate to="/" replace />} />

      {/* Staff-only routes (Manager or Assistant) */}
      <Route element={<ProtectedRoute allowedRoles={['Manager', 'Assistant']} />}>
        <Route element={<AppLayout />}>
          <Route path="/dashboard" element={<DashboardPage />} />
          <Route path="/catalog" element={<StaffCatalogPage />} />
          <Route path="/catalog/authors" element={<AuthorsPage />} />
          <Route path="/catalog/copies" element={<CopyManagementPage />} />
          <Route path="/members" element={<MembersPage />} />
          <Route path="/members/:memberId" element={<MemberDetailPage />} />
          <Route path="/circulation" element={<CirculationPage />} />
          <Route path="/circulation/loans/:loanId" element={<LoanDetailPage />} />
          <Route path="/reservations" element={<ReservationsPage />} />
          <Route path="/admin/settings" element={<ConfigurationPage />} />

          {/* Manager-only administrative routes */}
          <Route element={<ProtectedRoute allowedRoles={['Manager']} />}>
            <Route
              path="/admin/settings/resource-types/new"
              element={<LookupFormPage kind="resource-type" mode="create" />}
            />
            <Route
              path="/admin/settings/resource-types/:id/edit"
              element={<LookupFormPage kind="resource-type" mode="edit" />}
            />
            <Route
              path="/admin/settings/subject-categories/new"
              element={<LookupFormPage kind="subject-category" mode="create" />}
            />
            <Route
              path="/admin/settings/subject-categories/:id/edit"
              element={<LookupFormPage kind="subject-category" mode="edit" />}
            />
            <Route
              path="/admin/settings/member-categories/new"
              element={<MemberCategoryFormPage mode="create" />}
            />
            <Route
              path="/admin/settings/member-categories/:id/edit"
              element={<MemberCategoryFormPage mode="edit" />}
            />
            <Route path="/admin/resolutions" element={<ResolutionsPage />} />
            <Route path="/admin/reports" element={<ReportsPage />} />
            <Route path="/admin/staff" element={<StaffAccountsPage />} />
          </Route>
        </Route>
      </Route>

      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  );
}

export default AppRoutes;
