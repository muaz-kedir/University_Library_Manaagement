import { useEffect, useState } from "react";
import { getStaffRole } from "../services/apiClient";
import type {
  CopyResolutionResponseDto,
  PendingCopyResolutionDto,
} from "../services/copyResolutionsService";
import {
  getCopyResolutionHistory,
  listPendingResolutions,
  repairCopy,
  replaceLostCopy,
  writeOffCopy,
} from "../services/copyResolutionsService";

export function CopyResolutionsPage() {
  const isManager = getStaffRole() === "Manager";

  const [pending, setPending] = useState<PendingCopyResolutionDto[]>([]);
  const [selectedCopyId, setSelectedCopyId] = useState<number | null>(null);
  const [history, setHistory] = useState<CopyResolutionResponseDto[]>([]);

  const [reason, setReason] = useState("");
  const [replacementBarcode, setReplacementBarcode] = useState("");
  const [replacementNotes, setReplacementNotes] = useState("");

  const [loading, setLoading] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  async function loadPending() {
    if (!isManager) return;
    setLoading(true);
    setError(null);
    try {
      const rows = await listPendingResolutions();
      setPending(rows);
      if (rows.length > 0 && selectedCopyId === null) {
        await loadHistory(rows[0].copyId);
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to load pending copy resolutions.");
    } finally {
      setLoading(false);
    }
  }

  async function loadHistory(copyId: number) {
    setSelectedCopyId(copyId);
    setError(null);
    try {
      const rows = await getCopyResolutionHistory(copyId);
      setHistory(rows);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to load resolution history.");
    }
  }

  useEffect(() => {
    void loadPending();
  }, [isManager]);

  if (!isManager) {
    return (
      <section role="alert">
        <h2>Damaged / Lost Copy Resolutions</h2>
        <p>Access restricted: Manager role is required to review or resolve copy cases.</p>
      </section>
    );
  }

  async function handleAction(action: "repair" | "replace" | "write-off") {
    if (!selectedCopyId) {
      setError("Select a copy first.");
      return;
    }
    if (!reason.trim()) {
      setError("A resolution reason is required.");
      return;
    }

    setSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      let result: CopyResolutionResponseDto;
      if (action === "repair") {
        result = await repairCopy(selectedCopyId, reason.trim());
      } else if (action === "replace") {
        result = await replaceLostCopy(selectedCopyId, {
          reason: reason.trim(),
          barcode: replacementBarcode.trim() || null,
          notes: replacementNotes.trim() || null,
        });
      } else {
        result = await writeOffCopy(selectedCopyId, reason.trim());
      }

      setReason("");
      setReplacementBarcode("");
      setReplacementNotes("");
      setNotice(`Resolution #${result.resolutionId} recorded (${result.decision}).`);
      await loadPending();
      await loadHistory(selectedCopyId);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to record copy resolution.");
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <section>
      <h2>Damaged / Lost Copy Resolutions (Manager Only)</h2>

      {error && <p role="alert">{error}</p>}
      {notice && <p role="status">{notice}</p>}

      {loading ? (
        <p>Loading pending cases...</p>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Copy</th>
              <th>Barcode</th>
              <th>Resource</th>
              <th>Status</th>
              <th>Latest Loan Return</th>
              <th>History</th>
            </tr>
          </thead>
          <tbody>
            {pending.length === 0 ? (
              <tr>
                <td colSpan={6}>No pending damaged or lost copies.</td>
              </tr>
            ) : (
              pending.map((row) => (
                <tr key={row.copyId}>
                  <td>#{row.copyId}</td>
                  <td>{row.barcode ?? "—"}</td>
                  <td>
                    {row.resourceTitle} ({row.resourceType})
                  </td>
                  <td>{row.status}</td>
                  <td>
                    {row.latestLoanItem
                      ? `${row.latestLoanItem.returnCondition ?? row.latestLoanItem.status} (Due ${row.latestLoanItem.dueDate})`
                      : "—"}
                  </td>
                  <td>
                    <button type="button" onClick={() => void loadHistory(row.copyId)}>
                      {selectedCopyId === row.copyId ? "Viewing" : "Inspect"}
                    </button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      )}

      <div>
        <h3>Resolve Copy {selectedCopyId ? `#${selectedCopyId}` : ""}</h3>
        <input
          type="text"
          placeholder="Resolution reason (required)"
          value={reason}
          onChange={(e) => setReason(e.target.value)}
        />
        <input
          type="text"
          placeholder="Replacement barcode (optional, for Replace)"
          value={replacementBarcode}
          onChange={(e) => setReplacementBarcode(e.target.value)}
        />
        <input
          type="text"
          placeholder="Replacement notes (optional)"
          value={replacementNotes}
          onChange={(e) => setReplacementNotes(e.target.value)}
        />
        <div>
          <button
            type="button"
            disabled={!selectedCopyId || submitting}
            onClick={() => void handleAction("repair")}
          >
            Repair
          </button>
          <button
            type="button"
            disabled={!selectedCopyId || submitting}
            onClick={() => void handleAction("replace")}
          >
            Replace Copy
          </button>
          <button
            type="button"
            disabled={!selectedCopyId || submitting}
            onClick={() => void handleAction("write-off")}
          >
            Write Off
          </button>
        </div>
      </div>

      <div>
        <h3>Resolution History {selectedCopyId ? `for Copy #${selectedCopyId}` : ""}</h3>
        {history.length === 0 ? (
          <p>No resolution records for the selected copy.</p>
        ) : (
          <ul>
            {history.map((item) => (
              <li key={item.resolutionId}>
                #{item.resolutionId} — {item.decision} (was {item.copyStatusBefore}) by{" "}
                {item.resolvedByName} on {new Date(item.resolvedAt).toLocaleString()}: {item.reason}
                {item.replacementCopy ? ` → Replacement Copy #${item.replacementCopy.copyId}` : ""}
              </li>
            ))}
          </ul>
        )}
      </div>
    </section>
  );
}
