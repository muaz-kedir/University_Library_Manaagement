import { useEffect, useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { ApiError } from '../../types/auth';
import { catalogService } from '../catalog/catalogService';
import type { ResourceSummary } from '../catalog/catalogTypes';
import { copyService } from './copyService';
import type { Copy, CopyStatus, ResourceCopies } from './copyTypes';
import '../catalog/feature-pages.css';

const PAGE_SIZE = 10;
const COPY_STATUSES: CopyStatus[] = ['Available', 'Borrowed', 'Reserved', 'Damaged', 'Lost', 'Archived'];

function messageFor(error: unknown): string {
  return error instanceof ApiError
    ? error.message
    : 'The request could not be completed. Please try again.';
}

function statusClass(status: CopyStatus): string {
  switch (status) {
    case 'Available': return 'pill-success';
    case 'Borrowed': return 'pill-info';
    case 'Reserved':
    case 'Damaged': return 'pill-warning';
    case 'Lost': return 'pill-danger';
    case 'Archived': return 'pill-neutral';
  }
}

export function CopyManagementPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const initialResourceId = searchParams.get('resourceId') ?? '';
  const [query, setQuery] = useState({ search: '', resourceId: initialResourceId, status: '' });
  const [appliedQuery, setAppliedQuery] = useState(query);
  const [copies, setCopies] = useState<Copy[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(0);
  const [resourceOptions, setResourceOptions] = useState<ResourceSummary[]>([]);
  const [resourceSearch, setResourceSearch] = useState('');
  const [selectedCopy, setSelectedCopy] = useState<Copy | null>(null);
  const [resourceCopySummary, setResourceCopySummary] = useState<ResourceCopies | null>(null);
  const [showRegistration, setShowRegistration] = useState(searchParams.get('new') === '1');
  const [copyResourceId, setCopyResourceId] = useState(initialResourceId);
  const [barcode, setBarcode] = useState('');
  const [notes, setNotes] = useState('');
  const [loading, setLoading] = useState(true);
  const [resourcesLoading, setResourcesLoading] = useState(false);
  const [resourceOptionsError, setResourceOptionsError] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  useEffect(() => {
    let active = true;
    setResourcesLoading(true);
    setResourceOptionsError('');
    catalogService.listResources({
      search: resourceSearch.trim() || undefined,
      status: 'Active',
      page: 1,
      pageSize: 100,
    })
      .then(async (result) => {
        let options = result.items;
        const preselected = Number(copyResourceId);
        if (copyResourceId && Number.isInteger(preselected) && !options.some((resource) => resource.resourceId === preselected)) {
          try {
            const resource = await catalogService.getResource(preselected);
            if (resource.status === 'Active') {
              options = [resource, ...options];
            }
          } catch (requestError) {
            if (active) setResourceOptionsError(messageFor(requestError));
          }
        }
        if (active) setResourceOptions(options);
      })
      .catch((requestError: unknown) => {
        if (active) setResourceOptionsError(messageFor(requestError));
      })
      .finally(() => {
        if (active) setResourcesLoading(false);
      });
    return () => {
      active = false;
    };
  }, [resourceSearch, copyResourceId]);

  useEffect(() => {
    let active = true;
    setLoading(true);
    setError('');
    const statusFilter = COPY_STATUSES.find((status) => status === appliedQuery.status);
    copyService.listCopies({
      search: appliedQuery.search || undefined,
      resourceId: appliedQuery.resourceId ? Number(appliedQuery.resourceId) : undefined,
      status: statusFilter,
      page,
      pageSize: PAGE_SIZE,
    })
      .then((result) => {
        if (!active) return;
        setCopies(result.items);
        setTotalPages(result.totalPages);
      })
      .catch((requestError: unknown) => {
        if (active) setError(messageFor(requestError));
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [appliedQuery, page]);

  useEffect(() => {
    if (!selectedCopy) {
      setResourceCopySummary(null);
      return;
    }
    let active = true;
    copyService.listResourceCopies(selectedCopy.resourceId)
      .then((result) => {
        if (active) setResourceCopySummary(result);
      })
      .catch((requestError: unknown) => {
        if (active) setError(messageFor(requestError));
      });
    return () => {
      active = false;
    };
  }, [selectedCopy]);

  const submitSearch = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (query.resourceId && (!Number.isInteger(Number(query.resourceId)) || Number(query.resourceId) < 1)) {
      setError('Resource ID must be a positive whole number.');
      return;
    }
    setError('');
    setPage(1);
    setAppliedQuery(query);
  };

  const startRegistration = () => {
    setShowRegistration(true);
    setSuccess('');
    setError('');
    if (searchParams.get('new') !== '1') {
      const next = new URLSearchParams(searchParams);
      next.set('new', '1');
      setSearchParams(next, { replace: true });
    }
  };

  const closeRegistration = () => {
    setShowRegistration(false);
    setBarcode('');
    setNotes('');
    const next = new URLSearchParams(searchParams);
    next.delete('new');
    setSearchParams(next, { replace: true });
  };

  const submitRegistration = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const resourceId = Number(copyResourceId);
    if (!Number.isInteger(resourceId) || resourceId < 1) {
      setError('Select an active resource before registering a copy.');
      return;
    }
    if (barcode.trim().length > 50) {
      setError('Barcode must not exceed 50 characters.');
      return;
    }
    if (notes.trim().length > 300) {
      setError('Notes must not exceed 300 characters.');
      return;
    }

    setSaving(true);
    setError('');
    setSuccess('');
    try {
      const created = await copyService.createCopy(resourceId, barcode.trim() || null, notes.trim() || null);
      setSuccess(`Copy #${created.copyId} registered with status Available.`);
      setSelectedCopy(created);
      setShowRegistration(false);
      setPage(1);
      setAppliedQuery({ ...appliedQuery });
      closeRegistration();
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  };

  const saveMetadata = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!selectedCopy) return;
    if (barcode.trim().length > 50 || notes.trim().length > 300) {
      setError('Barcode must not exceed 50 characters and notes must not exceed 300 characters.');
      return;
    }
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      const updated = await copyService.updateCopy(selectedCopy.copyId, barcode.trim() || null, notes.trim() || null);
      setSelectedCopy(updated);
      setSuccess('Copy barcode and notes updated.');
      setAppliedQuery({ ...appliedQuery });
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  };

  const selectCopy = async (copyId: number) => {
    setError('');
    setSuccess('');
    try {
      const copy = await copyService.getCopy(copyId);
      setSelectedCopy(copy);
      setBarcode(copy.barcode ?? '');
      setNotes(copy.notes ?? '');
    } catch (requestError) {
      setError(messageFor(requestError));
    }
  };

  return (
    <div className="feature-page">
      <header className="page-header feature-page-header">
        <div>
          <p className="eyebrow">Task 20 · Staff workspace</p>
          <h1>Physical copy management</h1>
          <p>Register and locate individual copies; status changes remain in the circulation and resolution workflows.</p>
        </div>
        <div className="feature-actions">
          <Link className="btn btn-secondary" to="/catalog">Back to resources</Link>
          <button type="button" className="btn btn-primary" onClick={startRegistration}>Register copy</button>
        </div>
      </header>

      {error && <div className="alert alert-danger" role="alert">{error}</div>}
      {success && <div className="alert alert-success" role="status">{success}</div>}

      {showRegistration && (
        <section className="card form-card">
          <div className="section-heading">
            <div><h2>Register physical copy</h2><p>Each copy receives a system-generated Copy ID and starts as Available.</p></div>
          </div>
          <form className="form-grid form-grid-narrow" onSubmit={submitRegistration} noValidate>
            <div className="field field-wide">
              <label htmlFor="copy-resource">Active resource <span aria-hidden="true">*</span></label>
              <input
                id="resource-option-search"
                value={resourceSearch}
                onChange={(event) => setResourceSearch(event.target.value)}
                placeholder="Search resources by title"
                aria-label="Search resources by title"
              />
              <select id="copy-resource" value={copyResourceId} onChange={(event) => setCopyResourceId(event.target.value)} aria-invalid={!copyResourceId}>
                <option value="">{resourcesLoading ? 'Loading resources…' : 'Select resource'}</option>
                {resourceOptions.map((resource) => (
                  <option key={resource.resourceId} value={resource.resourceId}>{resource.title} · #{resource.resourceId}</option>
                ))}
              </select>
              {resourceOptionsError && <span className="field-error" role="alert">{resourceOptionsError}</span>}
              {resourceOptions.length === 0 && !resourcesLoading && <span className="field-hint">No active resources are available for copy registration.</span>}
            </div>
            <div className="field">
              <label htmlFor="copy-barcode">Barcode <span className="field-hint">(optional)</span></label>
              <input id="copy-barcode" maxLength={50} value={barcode} onChange={(event) => setBarcode(event.target.value)} />
              <span className="field-hint">Enter manually or scan using a USB keyboard barcode scanner.</span>
            </div>
            <div className="field">
              <label htmlFor="copy-notes">Notes</label>
              <input id="copy-notes" maxLength={300} value={notes} onChange={(event) => setNotes(event.target.value)} />
            </div>
            <div className="field-wide"><span className="pill pill-success">New copy status: Available</span></div>
            <div className="feature-actions field-wide">
              <button type="submit" className="btn btn-primary" disabled={saving || resourcesLoading || resourceOptions.length === 0}>{saving ? 'Registering…' : 'Register copy'}</button>
              <button type="button" className="btn btn-secondary" onClick={closeRegistration} disabled={saving}>Cancel</button>
            </div>
          </form>
        </section>
      )}

      <section className="card">
        <div className="section-heading">
          <div><h2>Copies</h2><p>Search by Copy ID, barcode, or resource title.</p></div>
          <span className="pill pill-neutral">{copies.length} on this page</span>
        </div>
        <form className="filter-grid copy-filter-grid" onSubmit={submitSearch}>
          <div className="field">
            <label htmlFor="copy-search">Search copies</label>
            <input id="copy-search" value={query.search} onChange={(event) => setQuery({ ...query, search: event.target.value })} placeholder="Copy ID, barcode, or title" />
          </div>
          <div className="field">
            <label htmlFor="copy-resource-filter">Resource ID</label>
            <input id="copy-resource-filter" inputMode="numeric" value={query.resourceId} onChange={(event) => setQuery({ ...query, resourceId: event.target.value })} placeholder="Any resource" />
          </div>
          <div className="field">
            <label htmlFor="copy-status-filter">Status</label>
            <select id="copy-status-filter" value={query.status} onChange={(event) => setQuery({ ...query, status: event.target.value })}>
              <option value="">All statuses</option>
              {COPY_STATUSES.map((status) => <option key={status} value={status}>{status}</option>)}
            </select>
          </div>
          <button type="submit" className="btn btn-primary filter-submit">Apply filters</button>
        </form>
        {loading ? <div className="inline-loading" role="status">Loading copies…</div> : copies.length === 0 ? (
          <div className="empty-state"><h3>No copies found</h3><p>Adjust your search or register a copy for an active resource.</p></div>
        ) : (
          <div className="table-scroll">
            <table className="data-table">
              <thead><tr><th>Copy</th><th>Resource</th><th>Barcode</th><th>Status</th><th><span className="sr-only">Actions</span></th></tr></thead>
              <tbody>
                {copies.map((copy) => (
                  <tr key={copy.copyId}>
                    <td><button type="button" className="text-button" onClick={() => void selectCopy(copy.copyId)}>#{copy.copyId}</button></td>
                    <td>{copy.resourceTitle}<span className="table-subtext">Resource #{copy.resourceId}</span></td>
                    <td>{copy.barcode || 'Not assigned'}</td>
                    <td><span className={`pill ${statusClass(copy.status)}`}>{copy.status}</span></td>
                    <td><button type="button" className="btn btn-secondary btn-small" onClick={() => void selectCopy(copy.copyId)}>View details</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        {totalPages > 1 && <div className="pagination">
          <button type="button" className="btn btn-secondary btn-small" disabled={page <= 1} onClick={() => setPage((value) => value - 1)}>Previous</button>
          <span>Page {page} of {totalPages}</span>
          <button type="button" className="btn btn-secondary btn-small" disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)}>Next</button>
        </div>}
      </section>

      {selectedCopy && (
        <section className="card detail-card" aria-label="Copy details">
          <div className="section-heading">
            <div><p className="eyebrow">Physical copy #{selectedCopy.copyId}</p><h2>{selectedCopy.resourceTitle}</h2><p>Resource #{selectedCopy.resourceId}</p></div>
            <button type="button" className="icon-button" aria-label="Close copy details" onClick={() => setSelectedCopy(null)}>Close</button>
          </div>
          <div className="copy-status-banner">
            <span className={`pill ${statusClass(selectedCopy.status)}`}>{selectedCopy.status}</span>
            <span>Status is read-only here and is changed by the approved circulation or Manager resolution workflows.</span>
          </div>
          <dl className="detail-grid">
            <div><dt>Barcode</dt><dd>{selectedCopy.barcode || 'Not assigned'}</dd></div>
            <div><dt>Shelf location</dt><dd>{selectedCopy.resourceShelfLocation || 'Not recorded'}</dd></div>
            <div><dt>Created</dt><dd>{new Date(selectedCopy.createdAt).toLocaleDateString()}</dd></div>
            {resourceCopySummary && <div><dt>Resource copies</dt><dd>{resourceCopySummary.availableCopies} available of {resourceCopySummary.totalCopies}</dd></div>}
          </dl>
          <form className="form-grid form-grid-narrow" onSubmit={saveMetadata}>
            <div className="field">
              <label htmlFor="edit-copy-barcode">Barcode</label>
              <input id="edit-copy-barcode" maxLength={50} value={barcode} onChange={(event) => setBarcode(event.target.value)} />
            </div>
            <div className="field">
              <label htmlFor="edit-copy-notes">Notes</label>
              <input id="edit-copy-notes" maxLength={300} value={notes} onChange={(event) => setNotes(event.target.value)} />
            </div>
            <div className="feature-actions field-wide">
              <button type="submit" className="btn btn-primary" disabled={saving}>{saving ? 'Saving…' : 'Save barcode and notes'}</button>
            </div>
          </form>
          {resourceCopySummary && <div className="status-counts" aria-label="Resource copy counts">
            {([
              ['Available', resourceCopySummary.availableCopies],
              ['Borrowed', resourceCopySummary.borrowedCopies],
              ['Reserved', resourceCopySummary.reservedCopies],
              ['Damaged', resourceCopySummary.damagedCopies],
              ['Lost', resourceCopySummary.lostCopies],
              ['Archived', resourceCopySummary.archivedCopies],
            ] as const).map(([status, count]) => <span key={status} className={`pill ${statusClass(status)}`}>{status}: {count}</span>)}
          </div>}
        </section>
      )}
    </div>
  );
}
