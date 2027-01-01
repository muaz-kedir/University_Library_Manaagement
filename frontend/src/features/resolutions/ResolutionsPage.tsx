import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { ApiError } from '../../types/auth';
import type { CopyResolution, PendingCopyResolution } from './resolutionTypes';
import { resolutionService } from './resolutionService';
import '../catalog/feature-pages.css';

function messageFor(error: unknown): string {
  return error instanceof ApiError ? error.message : 'The request could not be completed. Try again.';
}

export function ResolutionsPage() {
  const [pending, setPending] = useState<PendingCopyResolution[]>([]);
  const [selected, setSelected] = useState<PendingCopyResolution | null>(null);
  const [history, setHistory] = useState<CopyResolution[]>([]);
  const [decision, setDecision] = useState<'Repair' | 'Replace' | 'Write-off'>('Repair');
  const [reason, setReason] = useState('');
  const [barcode, setBarcode] = useState('');
  const [notes, setNotes] = useState('');
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const load = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      setPending(await resolutionService.pending());
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { void load(); }, [load]);

  const showHistory = async (item: PendingCopyResolution) => {
    setError('');
    setSuccess('');
    setSelected(item);
    setDecision(item.status === 'Damaged' ? 'Repair' : 'Replace');
    setReason('');
    setBarcode('');
    setNotes('');
    try {
      setHistory(await resolutionService.history(item.copyId));
    } catch (requestError) {
      setError(messageFor(requestError));
      setHistory([]);
    }
  };

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (!selected) return;
    if (!reason.trim()) return setError('A resolution reason is required.');
    if (selected.status === 'Damaged' && decision === 'Replace') return setError('Only Lost copies can be replaced.');
    if (selected.status === 'Lost' && decision === 'Repair') return setError('Only Damaged copies can be repaired.');
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      const saved = decision === 'Repair'
        ? await resolutionService.repair(selected.copyId, reason.trim())
        : decision === 'Replace'
          ? await resolutionService.replace(selected.copyId, {
            reason: reason.trim(),
            barcode: barcode.trim() || undefined,
            notes: notes.trim() || undefined,
          })
          : await resolutionService.writeOff(selected.copyId, reason.trim());
      setSuccess(`${saved.decision} recorded for copy #${saved.copyId}.`);
      setSelected(null);
      setHistory([]);
      setReason('');
      await load();
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  };

  return <div className="feature-page">
    <header className="page-header feature-page-header"><div><p className="eyebrow">Task 23 · Manager administration</p><h1>Damaged &amp; Lost</h1><p>Review unresolved copy cases and record approved repair, replacement, or write-off decisions.</p></div><button type="button" className="btn btn-secondary" onClick={() => void load()} disabled={loading}>Refresh queue</button></header>
    {error && <div className="alert alert-danger" role="alert">{error}</div>}
    {success && <div className="alert alert-success" role="status">{success}</div>}
    <section className="card"><div className="section-heading"><div><h2>Pending resolution cases</h2><p>Read-only copy and return context; status transitions happen only through resolution endpoints.</p></div><span className="pill pill-warning">{pending.length} pending</span></div>
      {loading ? <div className="inline-loading" role="status">Loading resolution queue…</div> : pending.length === 0 ? <div className="empty-state"><h3>No copies are awaiting resolution</h3><p>Damaged and Lost copy cases will appear here.</p></div> : <div className="table-scroll"><table className="data-table"><thead><tr><th>Copy / condition</th><th>Resource</th><th>Reported details</th><th>Latest return</th><th></th></tr></thead><tbody>{pending.map((item) => <tr key={item.copyId}><td>#{item.copyId}<span className={`pill ${item.status === 'Damaged' ? 'pill-warning' : 'pill-danger'}`}>{item.status}</span><span className="table-subtext">{item.barcode || 'No barcode'}</span></td><td>{item.resourceTitle}<span className="table-subtext">{item.resourceType} · resource #{item.resourceId}</span></td><td>{item.latestLoanItem?.returnNote ?? item.notes ?? 'No note provided'}</td><td>{item.latestLoanItem ? `${item.latestLoanItem.returnCondition ?? item.latestLoanItem.status} · ${item.latestLoanItem.returnedAt ? new Date(item.latestLoanItem.returnedAt).toLocaleString() : 'not returned'}` : 'No loan record'}</td><td><button className="btn btn-primary btn-small" type="button" onClick={() => void showHistory(item)}>Review</button></td></tr>)}</tbody></table></div>}
    </section>
    {selected && <section className="card detail-card"><div className="section-heading"><div><p className="eyebrow">Copy #{selected.copyId} · {selected.status}</p><h2>{selected.resourceTitle}</h2><p>{selected.resourceType} · barcode {selected.barcode ?? 'not assigned'}</p></div><button type="button" className="icon-button" aria-label="Close resolution details" onClick={() => setSelected(null)}>Close</button></div>
      <dl className="detail-grid"><div><dt>Current status</dt><dd>{selected.status}</dd></div><div><dt>Resource</dt><dd>#{selected.resourceId}</dd></div><div><dt>Copy notes</dt><dd>{selected.notes ?? '—'}</dd></div><div><dt>Latest loan</dt><dd>{selected.latestLoanItem ? `Loan #${selected.latestLoanItem.loanId} · item #${selected.latestLoanItem.loanItemId}` : '—'}</dd></div><div><dt>Return condition</dt><dd>{selected.latestLoanItem?.returnCondition ?? '—'}</dd></div><div><dt>Return note</dt><dd>{selected.latestLoanItem?.returnNote ?? '—'}</dd></div></dl>
      <h3>Resolution history</h3>{history.length === 0 ? <p className="field-hint">No prior resolutions for this copy.</p> : <div className="table-scroll"><table className="data-table"><thead><tr><th>Decision</th><th>Previous status</th><th>Reason</th><th>Resolved by</th><th>Date</th><th>Replacement</th></tr></thead><tbody>{history.map((entry) => <tr key={entry.resolutionId}><td>{entry.decision}</td><td>{entry.copyStatusBefore}</td><td>{entry.reason}</td><td>{entry.resolvedByName}</td><td>{new Date(entry.resolvedAt).toLocaleString()}</td><td>{entry.replacementCopyId ? `Copy #${entry.replacementCopyId}` : '—'}</td></tr>)}</tbody></table></div>}
      <form className="resolution-form" onSubmit={submit}><h3>Record resolution</h3><div className="form-grid form-grid-narrow"><div className="field"><label htmlFor="resolution-decision">Decision *</label><select id="resolution-decision" value={decision} onChange={(event) => setDecision(event.target.value as 'Repair' | 'Replace' | 'Write-off')}><option value="Repair" disabled={selected.status !== 'Damaged'}>Repair (Damaged only)</option><option value="Replace" disabled={selected.status !== 'Lost'}>Replace (Lost only)</option><option value="Write-off">Write-off</option></select></div><div className="field"><label htmlFor="resolution-reason">Reason *</label><textarea id="resolution-reason" maxLength={300} rows={3} value={reason} onChange={(event) => setReason(event.target.value)} /></div>{decision === 'Replace' && <><div className="field"><label htmlFor="replacement-barcode">Replacement barcode (optional)</label><input id="replacement-barcode" maxLength={50} value={barcode} onChange={(event) => setBarcode(event.target.value)} /></div><div className="field"><label htmlFor="replacement-notes">Replacement notes (optional)</label><input id="replacement-notes" maxLength={300} value={notes} onChange={(event) => setNotes(event.target.value)} /></div></>}<div className="field-wide"><button className="btn btn-primary" type="submit" disabled={saving}>{saving ? 'Recording…' : `Record ${decision.toLowerCase()}`}</button></div></div><p className="field-hint">The API validates the current copy state and records the decision atomically; this interface does not directly edit copy status.</p></form>
    </section>}
  </div>;
}
