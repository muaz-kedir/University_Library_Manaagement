import { useState } from "react";
import { getStaffRole } from "../services/apiClient";
import { CopyResolutionsPage } from "./CopyResolutionsPage";
import { ReservationsPage } from "./ReservationsPage";

type TabKey = "reservations" | "resolutions" | "notifications" | "reports";

export function OperationsWorkspacePage() {
  const role = getStaffRole();
  const isManager = role === "Manager";
  const [activeTab, setActiveTab] = useState<TabKey>("reservations");

  return (
    <main>
      <header>
        <h1>ULMS Staff Operations Workspace</h1>
        <p>Current Role: {role ?? "Unauthenticated"}</p>
        <nav aria-label="Operations sections">
          <button type="button" onClick={() => setActiveTab("reservations")}>
            Reservations (Task 23)
          </button>
          {isManager && (
            <button type="button" onClick={() => setActiveTab("resolutions")}>
              Copy Resolutions (Task 23)
            </button>
          )}
          <button type="button" onClick={() => setActiveTab("notifications")}>
            Notifications (Task 23)
          </button>
          {isManager && (
            <button type="button" onClick={() => setActiveTab("reports")}>
              Reports &amp; Analytics (Task 24)
            </button>
          )}
        </nav>
      </header>

      {activeTab === "reservations" && <ReservationsPage />}
      {activeTab === "resolutions" && <CopyResolutionsPage />}

      {activeTab === "notifications" && (
        <section>
          <h2>Notification History &amp; Monitoring</h2>
          <p>
            Backend API endpoint (<code>/api/v1/notifications</code>) is not yet exposed in{" "}
            <code>Library.Api/Controllers</code>. Add a read-only controller before wiring live
            history and retry telemetry.
          </p>
        </section>
      )}

      {activeTab === "reports" && (
        <section>
          <h2>Reports &amp; Administrative Analytics (Manager Only)</h2>
          {!isManager ? (
            <p role="alert">Manager role required.</p>
          ) : (
            <p>
              Backend reporting endpoints (<code>/api/v1/reports/*</code>) are not yet exposed in{" "}
              <code>Library.Api/Controllers</code>. Implement Task 14 controllers first, then bind
              borrowing, overdue, member, resource, and reservation charts here.
            </p>
          )}
        </section>
      )}
    </main>
  );
}
