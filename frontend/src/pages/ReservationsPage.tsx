import { useEffect, useState } from "react";
import type { ReservationDto } from "../services/reservationsService";
import {
  cancelReservation,
  collectReservation,
  createReservation,
  listReservations,
} from "../services/reservationsService";

const STATUS_OPTIONS = ["", "Waiting", "Allocated", "Collected", "Cancelled", "Expired"];

function formatDeadline(deadline: string | null): { label: string; isExpiringSoon: boolean } {
  if (!deadline) return { label: "—", isExpiringSoon: false };
  const date = new Date(deadline);
  const diffHours = (date.getTime() - Date.now()) / (1000 * 60 * 60);
  return {
    label: date.toLocaleString(),
    isExpiringSoon: diffHours <= 24,
  };
}

export function ReservationsPage() {
  const [items, setItems] = useState<ReservationDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;

  const [statusFilter, setStatusFilter] = useState("");
  const [memberIdFilter, setMemberIdFilter] = useState("");
  const [resourceIdFilter, setResourceIdFilter] = useState("");

  const [newMemberId, setNewMemberId] = useState("");
  const [newResourceId, setNewResourceId] = useState("");

  const [loading, setLoading] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  async function loadReservations(targetPage = page) {
    setLoading(true);
    setError(null);
    try {
      const result = await listReservations({
        page: targetPage,
        pageSize,
        status: statusFilter || undefined,
        memberId: memberIdFilter ? Number(memberIdFilter) : undefined,
        resourceId: resourceIdFilter ? Number(resourceIdFilter) : undefined,
      });
      setItems(result.items);
      setTotalCount(result.totalCount);
      setPage(result.page);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to load reservations.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadReservations(1);
  }, [statusFilter]);

  async function handleCreate(e: React.FormEvent) {
    e.preventDefault();
    const memberId = Number(newMemberId);
    const resourceId = Number(newResourceId);
    if (!memberId || !resourceId) {
      setError("Enter valid numeric Member ID and Resource ID values.");
      return;
    }

    setSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      const created = await createReservation({ memberId, resourceId });
      setNewMemberId("");
      setNewResourceId("");
      setNotice(`Reservation #${created.reservationId} created (status: ${created.status}).`);
      await loadReservations(1);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to create reservation.");
    } finally {
      setSubmitting(false);
    }
  }

  async function handleCollect(id: number) {
    setSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      const updated = await collectReservation(id);
      setNotice(`Reservation #${updated.reservationId} marked as collected.`);
      await loadReservations(page);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to collect reservation.");
    } finally {
      setSubmitting(false);
    }
  }

  async function handleCancel(id: number) {
    const reason = window.prompt("Enter cancellation reason (required):");
    if (!reason || !reason.trim()) return;

    setSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      const updated = await cancelReservation(id, reason.trim());
      setNotice(`Reservation #${updated.reservationId} cancelled.`);
      await loadReservations(page);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to cancel reservation.");
    } finally {
      setSubmitting(false);
    }
  }

  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

  return (
    <section>
      <h2>Reservations Queue, Allocation &amp; Expiry</h2>

      <form onSubmit={handleCreate}>
        <input
          type="number"
          min={1}
          placeholder="Member ID"
          value={newMemberId}
          onChange={(e) => setNewMemberId(e.target.value)}
        />
        <input
          type="number"
          min={1}
          placeholder="Resource ID"
          value={newResourceId}
          onChange={(e) => setNewResourceId(e.target.value)}
        />
        <button type="submit" disabled={submitting}>
          Create Reservation
        </button>
      </form>

      <div>
        <select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)}>
          {STATUS_OPTIONS.map((status) => (
            <option key={status || "all"} value={status}>
              {status || "All Statuses"}
            </option>
          ))}
        </select>
        <input
          type="number"
          min={1}
          placeholder="Filter Member ID"
          value={memberIdFilter}
          onChange={(e) => setMemberIdFilter(e.target.value)}
        />
        <input
          type="number"
          min={1}
          placeholder="Filter Resource ID"
          value={resourceIdFilter}
          onChange={(e) => setResourceIdFilter(e.target.value)}
        />
        <button type="button" onClick={() => void loadReservations(1)} disabled={loading}>
          Apply Filters
        </button>
      </div>

      {error && <p role="alert">{error}</p>}
      {notice && <p role="status">{notice}</p>}

      {loading ? (
        <p>Loading reservations...</p>
      ) : (
        <table>
          <thead>
            <tr>
              <th>ID</th>
              <th>Queue Pos</th>
              <th>Resource</th>
              <th>Member</th>
              <th>Status</th>
              <th>Allocated Copy</th>
              <th>Collection Deadline</th>
              <th>Notes / Closure</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            {items.length === 0 ? (
              <tr>
                <td colSpan={9}>No reservations found.</td>
              </tr>
            ) : (
              items.map((row) => {
                const deadline = formatDeadline(row.collectionDeadline);
                const canCollect = row.status === "Allocated";
                const canCancel = row.status === "Waiting" || row.status === "Allocated";

                return (
                  <tr key={row.reservationId}>
                    <td>#{row.reservationId}</td>
                    <td>{row.queuePosition ?? "—"}</td>
                    <td>
                      {row.resourceTitle} (#{row.resourceId})
                    </td>
                    <td>
                      {row.memberName} (#{row.memberId})
                    </td>
                    <td>{row.status}</td>
                    <td>{row.allocatedCopyId ? `Copy #${row.allocatedCopyId}` : "Unallocated"}</td>
                    <td>
                      {deadline.label}
                      {row.status === "Allocated" && deadline.isExpiringSoon ? " (Expiring soon)" : ""}
                    </td>
                    <td>
                      {row.cancelReason
                        ? `Cancelled: ${row.cancelReason}`
                        : row.closedAt
                          ? `Closed: ${new Date(row.closedAt).toLocaleDateString()}`
                          : "—"}
                    </td>
                    <td>
                      <button
                        type="button"
                        disabled={!canCollect || submitting}
                        onClick={() => void handleCollect(row.reservationId)}
                      >
                        Collect
                      </button>
                      <button
                        type="button"
                        disabled={!canCancel || submitting}
                        onClick={() => void handleCancel(row.reservationId)}
                      >
                        Cancel
                      </button>
                    </td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      )}

      <div>
        <button
          type="button"
          disabled={page <= 1 || loading}
          onClick={() => void loadReservations(page - 1)}
        >
          Previous
        </button>
        <span>
          Page {page} of {totalPages} ({totalCount} total)
        </span>
        <button
          type="button"
          disabled={page >= totalPages || loading}
          onClick={() => void loadReservations(page + 1)}
        >
          Next
        </button>
      </div>
    </section>
  );
}
