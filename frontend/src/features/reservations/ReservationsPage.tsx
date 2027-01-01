import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { ApiError } from '../../types/auth';
import type { Reservation, ReservationStatus } from './reservationTypes';
import { reservationService } from './reservationService';
import '../catalog/feature-pages.css';

const PAGE_SIZE = 10;

function messageFor(error: unknown): string {
  return error instanceof ApiError ? error.message : 'The request could not be completed. Try again.';
}

function dateTime(value: string | null): string {
  return value ? new Date(value).toLocaleString() : '—';
}

function statusClass(status: ReservationStatus): string {
  if (status === 'Allocated') return 'pill-info';
  if (status === 'Waiting') return 'pill-warning';
  if (status === 'Collected') return 'pill-success';
  return 'pill-neutral';
}

export function ReservationsPage() {
  const [reservations, setReservations] = useState<Reservation[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(0);
  const [filters, setFilters] = useState({ memberId: '', resourceId: '', status: '' });
  const [applied, setApplied] = useState(filters);
  const [selected, setSelected] = useState<Reservation | null>(null);
  const [createForm, setCreateForm] = useState(false);
  const [memberId, setMemberId] = useState('');
  const [resourceId, setResourceId] = useState('');
  const [cancelReason, setCancelReason] = useState('');
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const load = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const result = await reservationService.list({
        memberId: applied.memberId ? Number(applied.memberId) : undefined,
        resourceId: applied.resourceId ? Number(applied.resourceId) : undefined,
        status: (applied.status || undefined) as ReservationStatus | undefined,
        page,
        pageSize: PAGE_SIZE,
      });
      setReservations(result.items);
      setTotalPages(result.totalPages);
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setLoading(false);
    }
  }, [applied, page]);

  useEffect(() => { void load(); }, [load]);

  const openDetails = async (id: number) => {
    setError('');
    try {
      setSelected(await reservationService.get(id));
    } catch (requestError) {
      setError(messageFor(requestError));
    }
  };

  const create = async (event: FormEvent) => {
    event.preventDefault();
    const member = Number(memberId);
    const resource = Number(resourceId);
    if (!Number.isInteger(member) || member <= 0 || !Number.isInteger(resource) || resource <= 0) {
      setError('Enter valid member and resource IDs.');
      return;
    }
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      const created = await reservationService.create(member, resource);
      setSelected(created);
      setCreateForm(false);
      setMemberId('');
      setResourceId('');
      setSuccess(`Reservation #${created.reservationId} created with status ${created.status}.`);
      setPage(1);
      await load();
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  };

  const cancel = async (event: FormEvent) => {
    event.preventDefault();
    if (!selected || !cancelReason.trim()) {
      setError('A cancellation reason is required.');
      return;
    }
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      const updated = await reservationService.cancel(selected.reservationId, cancelReason.trim());
      setSelected(updated);
      setCancelReason('');
      setSuccess(`Reservation #${updated.reservationId} cancelled.`);
      await load();
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  };

  const collect = async () => {
    if (!selected) return;
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      const result = await reservationService.collect(selected.reservationId);
      setSelected(result.reservation);
      setSuccess(`Reservation collected. Loan receipt #${result.receipt.loanId} created.`);
      await load();
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  };

  return <div className="feature-page">
    <header className="page-header feature-page-header"><div><p className="eyebrow">Task 23 · Staff operations</p><h1>Reservations</h1><p>Review server-managed reservation queues, allocations, collections, and expirations.</p></div><button type="button" className="btn btn-primary" onClick={() => { setCreateForm((open) => !open); setError(''); }}>Create reservation</button></header>
    {error && <div className="alert alert-danger" role="alert">{error}</div>}
    {success && <div className="alert alert-success" role="status">{success}</div>}
    {createForm && <section className="card form-card"><div className="section-heading"><div><h2>Create a reservation</h2><p>The server verifies member and resource eligibility and manages allocation.</p></div></div><form className="form-grid form-grid-narrow" onSubmit={create}><div className="field"><label htmlFor="reservation-member-id">Member ID *</label><input id="reservation-member-id" inputMode="numeric" value={memberId} onChange={(event) => setMemberId(event.target.value)} /></div><div className="field"><label htmlFor="reservation-resource-id">Resource ID *</label><input id="reservation-resource-id" inputMode="numeric" value={resourceId} onChange={(event) => setResourceId(event.target.value)} /></div><div className="feature-actions field-wide"><button className="btn btn-primary" type="submit" disabled={saving}>{saving ? 'Creating…' : 'Create reservation'}</button><button className="btn btn-secondary" type="button" onClick={() => setCreateForm(false)}>Cancel</button></div></form></section>}
    <section className="card"><div className="section-heading"><div><h2>Reservation records</h2><p>Queue position and allocation details are returned by the reservation API.</p></div><button type="button" className="btn btn-secondary" onClick={() => void load()} disabled={loading}>Refresh</button></div>
      <form className="filter-grid reservation-filter-grid" onSubmit={(event) => { event.preventDefault(); setPage(1); setApplied(filters); }}><div className="field"><label htmlFor="reservation-member-filter">Member ID</label><input id="reservation-member-filter" inputMode="numeric" value={filters.memberId} onChange={(event) => setFilters({ ...filters, memberId: event.target.value })} /></div><div className="field"><label htmlFor="reservation-resource-filter">Resource ID</label><input id="reservation-resource-filter" inputMode="numeric" value={filters.resourceId} onChange={(event) => setFilters({ ...filters, resourceId: event.target.value })} /></div><div className="field"><label htmlFor="reservation-status-filter">Status</label><select id="reservation-status-filter" value={filters.status} onChange={(event) => setFilters({ ...filters, status: event.target.value })}><option value="">All statuses</option><option>Waiting</option><option>Allocated</option><option>Collected</option><option>Expired</option><option>Cancelled</option></select></div><button type="submit" className="btn btn-primary filter-submit">Apply filters</button></form>
      {loading ? <div className="inline-loading" role="status">Loading reservations…</div> : reservations.length === 0 ? <div className="empty-state"><h3>No reservations found</h3><p>Adjust filters or create a reservation for an eligible member and resource.</p></div> : <div className="table-scroll"><table className="data-table"><thead><tr><th>Reservation</th><th>Member</th><th>Resource</th><th>Status / queue</th><th>Collection deadline</th><th></th></tr></thead><tbody>{reservations.map((item) => <tr key={item.reservationId}><td>#{item.reservationId}<span className="table-subtext">{dateTime(item.createdAt)}</span></td><td>{item.memberName}<span className="table-subtext">{item.memberIdType} · {item.memberIdNumber} · #{item.memberId}</span></td><td>{item.resourceTitle}<span className="table-subtext">Resource #{item.resourceId}</span></td><td><span className={`pill ${statusClass(item.status)}`}>{item.status}</span>{item.queuePosition !== null && <span className="table-subtext">Queue position {item.queuePosition}</span>}</td><td>{dateTime(item.collectionDeadline)}</td><td><button className="btn btn-secondary btn-small" type="button" onClick={() => void openDetails(item.reservationId)}>Details</button></td></tr>)}</tbody></table></div>}
      {totalPages > 1 && <div className="pagination"><button className="btn btn-secondary btn-small" type="button" disabled={page <= 1} onClick={() => setPage((value) => value - 1)}>Previous</button><span>Page {page} of {totalPages}</span><button className="btn btn-secondary btn-small" type="button" disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)}>Next</button></div>}
    </section>
    {selected && <section className="card detail-card"><div className="section-heading"><div><p className="eyebrow">Reservation #{selected.reservationId}</p><h2>{selected.resourceTitle}</h2><p>{selected.memberName} · {selected.memberIdType} {selected.memberIdNumber}</p></div><button className="icon-button" type="button" aria-label="Close reservation details" onClick={() => setSelected(null)}>Close</button></div>
      <dl className="detail-grid"><div><dt>Status</dt><dd><span className={`pill ${statusClass(selected.status)}`}>{selected.status}</span></dd></div><div><dt>Queue position</dt><dd>{selected.queuePosition ?? 'Not queued / unavailable'}</dd></div><div><dt>Created</dt><dd>{dateTime(selected.createdAt)}</dd></div><div><dt>Allocated copy</dt><dd>{selected.allocatedCopyId ? `Copy #${selected.allocatedCopyId}` : '—'}</dd></div><div><dt>Allocated at</dt><dd>{dateTime(selected.allocatedAt)}</dd></div><div><dt>Collection deadline</dt><dd>{dateTime(selected.collectionDeadline)}</dd></div><div><dt>Loan receipt</dt><dd>{selected.loanId ? `#${selected.loanId}` : '—'}</dd></div><div><dt>Closed</dt><dd>{dateTime(selected.closedAt)}</dd></div><div><dt>Cancellation reason</dt><dd>{selected.cancelReason ?? '—'}</dd></div></dl>
      <div className="feature-actions detail-actions">{selected.status === 'Allocated' && <button className="btn btn-primary" type="button" onClick={() => void collect()} disabled={saving}>{saving ? 'Collecting…' : 'Collect and create loan'}</button>}</div>
      {(selected.status === 'Waiting' || selected.status === 'Allocated') && <form className="status-reason-form" onSubmit={cancel}><div className="field"><label htmlFor="reservation-cancel-reason">Cancellation reason *</label><input id="reservation-cancel-reason" maxLength={200} value={cancelReason} onChange={(event) => setCancelReason(event.target.value)} /></div><button className="btn btn-danger" type="submit" disabled={saving}>{saving ? 'Cancelling…' : 'Cancel reservation'}</button></form>}
      <p className="field-hint">The backend determines FIFO order, eligibility, copy allocation, and hold expiration. This interface does not allocate or expire reservations locally.</p>
    </section>}
  </div>;
}
