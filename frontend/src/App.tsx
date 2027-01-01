import { Navigate, Route, Routes } from 'react-router-dom';
import { ConfigurationPage } from './features/configuration/ConfigurationPage';
import { LookupFormPage } from './features/configuration/LookupFormPage';
import { MemberCategoryFormPage } from './features/configuration/MemberCategoryFormPage';
import { AppLayout } from './layouts/AppLayout';
import { CirculationPage } from './pages/CirculationPage';
import { DashboardPage } from './pages/DashboardPage';
import { ForbiddenPage } from './pages/ForbiddenPage';
import { LoanDetailPage } from './pages/LoanDetailPage';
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
          <Route
            path="/members"
            element={
              <ModulePlaceholderPage
                title="Members"
                description="Register library members, update contact details, and manage suspensions."
              />
            }
          />
          <Route
            path="/circulation"
            element={
              <ModulePlaceholderPage
                title="Circulation"
                description="Process multi-copy checkouts, renewals, returns, and overdue follow-up."
              />
            }
          />
          <Route
            path="/reservations"
            element={
              <ModulePlaceholderPage
                title="Reservations"
                description="Administer FIFO reservation queues, hold allocations, collections, and cancellations."
              />
            }
          />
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
            <Route
              path="/admin/resolutions"
              element={
                <ModulePlaceholderPage
                  title="Damaged & Lost Resolutions"
                  description="Authorize repair, replacement, or write-off decisions for damaged and lost copies."
                  managerOnly
                />
              }
            />
            <Route
              path="/admin/reports"
              element={
                <ModulePlaceholderPage
                  title="Reports & Statistics"
                  description="Access the six Manager-only oversight reports across library operations."
                  managerOnly
                />
              }
            />
            <Route
              path="/admin/staff"
              element={
                <ModulePlaceholderPage
                  title="Staff Accounts"
                  description="Create staff accounts, assign roles, and manage activation status."
                  managerOnly
                />
              }
            />
          </Route>
        </Route>
      </Route>

      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  );
}

export default AppRoutes;
