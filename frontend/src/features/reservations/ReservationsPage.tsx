import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { memberService } from '../../services/memberService';
import { ApiError } from '../../types/auth';
import type { MemberSummary } from '../../types/library';
import { catalogService } from '../catalog/catalogService';
import type { ResourceSummary } from '../catalog/catalogTypes';
import '../catalog/feature-pages.css';
import { reservationService } from './reservationService';
import type { Reservation, ReservationStatus } from './reservationTypes';
import './reservation-workspace.css';

type WorkflowStep = 1 | 2 | 3;
type MemberIdMode = 'University' | 'National';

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

function memberPillClass(status: MemberSummary['status']): string {
  if (status === 'Active') return 'is-active';
  if (status === 'Suspended') return 'is-suspended';
  return 'is-inactive';
}

function SearchIcon() {
  return (
    <svg
      width="16"
      height="16"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <circle cx="11" cy="11" r="7" />
      <path d="m20 20-3.5-3.5" />
    </svg>
  );
}

function formatCopyBreakdown(resource: ResourceSummary): string {
  const total = resource.totalCopies;
  const avail = resource.availableCopies;
  if (total === 0) return `${resource.resourceTypeName} · 0 physical copies`;
  if (avail === 0) return `${resource.resourceTypeName} · ${total} physical ${total === 1 ? 'copy' : 'copies'}, none Available`;
  return `${resource.resourceTypeName} · ${total} physical ${total === 1 ? 'copy' : 'copies'}, ${avail} Available`;
}

export function ReservationsPage() {
  const [step, setStep] = useState<WorkflowStep>(1);

  // Step 1: Member Lookup
  const [idMode, setIdMode] = useState<MemberIdMode>('University');
  const [memberSearch, setMemberSearch] = useState('');
  const [memberResults, setMemberResults] = useState<MemberSummary[]>([]);
  const [searchingMembers, setSearchingMembers] = useState(false);
  const [selectedMember, setSelectedMember] = useState<MemberSummary | null>(null);

  // Step 1: Resource Lookup
  const [resourceSearch, setResourceSearch] = useState('');
  const [resourceResults, setResourceResults] = useState<ResourceSummary[]>([]);
  const [searchingResources, setSearchingResources] = useState(false);
  const [selectedResource, setSelectedResource] = useState<ResourceSummary | null>(null);

  // Live Duplicate Check (BR-16) & Queue Preview
  const [checkingDuplicate, setCheckingDuplicate] = useState(false);
  const [hasActiveDuplicate, setHasActiveDuplicate] = useState(false);
  const [waitingQueueCount, setWaitingQueueCount] = useState<number | null>(null);

  // Step 3: Manage Queue
  const [reservations, setReservations] = useState<Reservation[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(0);
  const [filters, setFilters] = useState({ memberId: '', resourceId: '', status: '' });
  const [applied, setApplied] = useState(filters);
  const [selected, setSelected] = useState<Reservation | null>(null);
  const [cancelReason, setCancelReason] = useState('');
  const [loading, setLoading] = useState(false);

  // Shared Feedback
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  // Load initial sample of recent members & resources for quick desk selection
  useEffect(() => {
    let active = true;
    memberService
      .list({ page: 1, pageSize: 4 })
      .then((res) => {
        if (active && res?.items) {
          setMemberResults(res.items);
        }
      })
      .catch(() => {});
    catalogService
      .listResources({ status: 'Active', page: 1, pageSize: 4 })
      .then((res) => {
        if (active && res?.items) {
          setResourceResults(res.items);
        }
      })
      .catch(() => {});
    return () => {
      active = false;
    };
  }, []);

  // Load duplicate-check and waiting queue count whenever member/resource selection changes
  useEffect(() => {
    if (!selectedResource) {
      setWaitingQueueCount(null);
      setHasActiveDuplicate(false);
      return;
    }
    let active = true;

    reservationService
      .list({ resourceId: selectedResource.resourceId, status: 'Waiting', page: 1, pageSize: 1 })
      .then((res) => {
        if (active) setWaitingQueueCount(res.totalCount);
      })
      .catch(() => {
        if (active) setWaitingQueueCount(null);
      });

    if (!selectedMember) {
      setHasActiveDuplicate(false);
      return () => {
        active = false;
      };
    }

    setCheckingDuplicate(true);
    reservationService
      .list({
        memberId: selectedMember.memberId,
        resourceId: selectedResource.resourceId,
        page: 1,
        pageSize: 20,
      })
      .then((res) => {
        if (!active) return;
        const dup = res.items.some(
          (item) => item.status === 'Waiting' || item.status === 'Allocated',
        );
        setHasActiveDuplicate(dup);
      })
      .catch(() => {
        if (active) setHasActiveDuplicate(false);
      })
      .finally(() => {
        if (active) setCheckingDuplicate(false);
      });

    return () => {
      active = false;
    };
  }, [selectedMember, selectedResource]);

  const loadQueue = useCallback(async () => {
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

  useEffect(() => {
    if (step === 3) {
      void loadQueue();
    }
  }, [step, loadQueue]);

  const handleMemberSearch = async (event: FormEvent) => {
    event.preventDefault();
    setError('');
    setSearchingMembers(true);
    try {
      const result = await memberService.list({
        search: memberSearch.trim() || undefined,
        page: 1,
        pageSize: 6,
      });
      setMemberResults(result.items);
      if (result.items.length === 0) {
        setError('No matching members found.');
      }
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSearchingMembers(false);
    }
  };

  const handleResourceSearch = async (event: FormEvent) => {
    event.preventDefault();
    setError('');
    setSearchingResources(true);
    try {
      const result = await catalogService.listResources({
        search: resourceSearch.trim() || undefined,
        status: 'Active',
        page: 1,
        pageSize: 6,
      });
      setResourceResults(result.items);
      if (result.items.length === 0) {
        setError('No matching active resources found.');
      }
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSearchingResources(false);
    }
  };

  const openDetails = async (id: number) => {
    setError('');
    try {
      setSelected(await reservationService.get(id));
    } catch (requestError) {
      setError(messageFor(requestError));
    }
  };

  const handleCreateReservation = async () => {
    if (!selectedMember || !selectedResource) return;
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      const created = await reservationService.create(
        selectedMember.memberId,
        selectedResource.resourceId,
      );
      setSelected(created);
      setSuccess(
        `Reservation #${created.reservationId} created with status ${created.status}` +
          (created.queuePosition !== null ? ` (Queue position ${created.queuePosition}).` : '.'),
      );
      setFilters({ memberId: '', resourceId: String(selectedResource.resourceId), status: '' });
      setApplied({ memberId: '', resourceId: String(selectedResource.resourceId), status: '' });
      setPage(1);
      setStep(3);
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
      await loadQueue();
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
      await loadQueue();
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  };

  // Eligibility evaluation mirroring BR-06 & BR-16
  const memberActive = selectedMember?.status === 'Active';
  const noAvailableCopies =
    selectedResource !== null && selectedResource.availableCopies === 0;
  const noDuplicate = Boolean(selectedMember && selectedResource && !hasActiveDuplicate);
  const allReady = Boolean(selectedMember && selectedResource && !checkingDuplicate);
  const isEligible = Boolean(allReady && memberActive && noAvailableCopies && noDuplicate);

  const displayedMembers = memberResults.filter((m) => m.idType === idMode);
  const memberListToRender =
    displayedMembers.length > 0 ? displayedMembers : memberResults;

  const steps: Array<{ id: WorkflowStep; label: string }> = [
    { id: 1, label: 'Find member and resource' },
    { id: 2, label: 'Review and confirm' },
    { id: 3, label: 'Manage queue' },
  ];

  const canGoToStep = (target: WorkflowStep): boolean => {
    if (target === 1 || target === 3) return true;
    return isEligible;
  };

  return (
    <div className="rw-page">
      <header className="rw-header">
        <div>
          <nav className="rw-breadcrumb" aria-label="Breadcrumb">
            <button type="button" className="rw-breadcrumb-link" onClick={() => setStep(1)}>
              Reservations
            </button>
            <span className="rw-breadcrumb-sep" aria-hidden="true">&rsaquo;</span>
            <span className="rw-breadcrumb-current">
              {step === 1 ? 'Workspace' : step === 2 ? 'Review' : 'Queue'}
            </span>
          </nav>
          <h1>Reservation workspace</h1>
          <p>Find a member and resource, then check whether a reservation can be created.</p>
        </div>
      </header>

      {/* 3-Step Horizontal Stepper */}
      <nav className="rw-stepper" aria-label="Reservation workflow steps">
        {steps.map((item) => {
          const active = step === item.id;
          const completed = step > item.id;
          return (
            <button
              key={item.id}
              type="button"
              className={`rw-step${active ? ' is-active' : ''}${completed ? ' is-complete' : ''}`}
              aria-current={active ? 'step' : undefined}
              aria-label={`Step ${item.id}: ${item.label}`}
              disabled={!canGoToStep(item.id)}
              onClick={() => setStep(item.id)}
            >
              <span className="rw-step-num" aria-hidden="true">
                {item.id}
              </span>
              <span>{item.label}</span>
            </button>
          );
        })}
      </nav>

      {error && (
        <div className="alert alert-danger" role="alert">
          {error}
        </div>
      )}
      {success && (
        <div className="alert alert-success" role="status">
          {success}
        </div>
      )}

      {/* Step 1: Find member and resource */}
      {step === 1 && (
        <div className="rw-layout">
          <div className="rw-left-stack">
            {/* Find a member card */}
            <section className="rw-card" aria-label="Find a member">
              <div className="rw-card-head">
                <h2>Find a member</h2>
                <div className="rw-id-toggle" role="group" aria-label="Member ID type">
                  <button
                    type="button"
                    className={`rw-toggle-btn${idMode === 'University' ? ' is-active' : ''}`}
                    onClick={() => setIdMode('University')}
                  >
                    University ID
                  </button>
                  <button
                    type="button"
                    className={`rw-toggle-btn${idMode === 'National' ? ' is-active' : ''}`}
                    onClick={() => setIdMode('National')}
                  >
                    National ID
                  </button>
                </div>
              </div>

              <form onSubmit={handleMemberSearch}>
                <label htmlFor="rw-member-search" className="rw-field-label">
                  {idMode === 'University' ? 'University ID' : 'National ID'}
                </label>
                <div className="rw-search-row">
                  <div className="rw-search-wrap">
                    <span className="rw-search-icon">
                      <SearchIcon />
                    </span>
                    <input
                      id="rw-member-search"
                      type="search"
                      className="rw-search-input"
                      placeholder={
                        idMode === 'University'
                          ? 'e.g. HU-ST-241087 or member name'
                          : 'Enter National ID or member name'
                      }
                      value={memberSearch}
                      onChange={(e) => setMemberSearch(e.target.value)}
                    />
                  </div>
                  <button type="submit" className="rw-btn-sage" disabled={searchingMembers}>
                    {searchingMembers ? 'Searching…' : 'Search'}
                  </button>
                </div>
              </form>

              <p className="rw-sub-label">
                {memberSearch.trim() ? 'Matching members' : 'Recent member lookups'}
              </p>

              {memberListToRender.length === 0 ? (
                <div className="rw-empty-hint">
                  Search above by ID number or name to select a member.
                </div>
              ) : (
                <div className="rw-member-grid">
                  {memberListToRender.map((member) => {
                    const isSelected = selectedMember?.memberId === member.memberId;
                    return (
                      <button
                        key={member.memberId}
                        type="button"
                        className={`rw-select-tile${isSelected ? ' is-selected' : ''}`}
                        onClick={() => setSelectedMember(member)}
                      >
                        <div>
                          <div className="rw-tile-name">{member.fullName}</div>
                          <div className="rw-tile-sub">
                            {member.memberCategoryName} &middot; {member.idNumber}
                          </div>
                        </div>
                        <span className={`rw-pill ${memberPillClass(member.status)}`}>
                          <span className="rw-pill-dot" aria-hidden="true" />
                          <span>{member.status}</span>
                        </span>
                      </button>
                    );
                  })}
                </div>
              )}
            </section>

            {/* Find a resource card */}
            <section className="rw-card" aria-label="Find a resource">
              <div className="rw-card-head">
                <h2>Find a resource</h2>
              </div>

              <form onSubmit={handleResourceSearch}>
                <label htmlFor="rw-resource-search" className="rw-field-label">
                  Title, author, ISBN, or subject
                </label>
                <div className="rw-search-row">
                  <div className="rw-search-wrap">
                    <span className="rw-search-icon">
                      <SearchIcon />
                    </span>
                    <input
                      id="rw-resource-search"
                      type="search"
                      className="rw-search-input"
                      placeholder="e.g. Soil"
                      value={resourceSearch}
                      onChange={(e) => setResourceSearch(e.target.value)}
                    />
                  </div>
                  <button type="submit" className="rw-btn-sage" disabled={searchingResources}>
                    {searchingResources ? 'Searching…' : 'Search'}
                  </button>
                </div>
              </form>

              {resourceResults.length === 0 ? (
                <div className="rw-empty-hint">
                  Search above by title, author, or ISBN/ISSN to select a resource.
                </div>
              ) : (
                <div className="rw-resource-list">
                  {resourceResults.map((resource) => {
                    const isSelected = selectedResource?.resourceId === resource.resourceId;
                    const zeroAvail = resource.availableCopies === 0;
                    return (
                      <button
                        key={resource.resourceId}
                        type="button"
                        className={`rw-select-tile${isSelected ? ' is-selected' : ''}`}
                        onClick={() => setSelectedResource(resource)}
                      >
                        <div>
                          <div className="rw-tile-name">{resource.title}</div>
                          <div className="rw-tile-sub">{formatCopyBreakdown(resource)}</div>
                        </div>
                        <span
                          className={`rw-avail-pill ${zeroAvail ? 'is-zero' : 'is-some'}`}
                        >
                          {resource.availableCopies} available
                        </span>
                      </button>
                    );
                  })}
                </div>
              )}
            </section>
          </div>

          {/* Right Panel: Reservation eligibility */}
          <aside className="rw-card rw-eligibility-card" aria-label="Reservation eligibility">
            <div className="rw-elig-head">
              <h2>Reservation eligibility</h2>
              <span
                className={`rw-elig-badge ${
                  !selectedMember || !selectedResource
                    ? 'is-pending'
                    : checkingDuplicate
                      ? 'is-pending'
                      : isEligible
                        ? 'is-eligible'
                        : 'is-blocked'
                }`}
              >
                {!selectedMember || !selectedResource
                  ? 'Pending'
                  : checkingDuplicate
                    ? 'Checking…'
                    : isEligible
                      ? 'Eligible'
                      : 'Not eligible'}
              </span>
            </div>

            <p className="rw-elig-intro">
              All three requirements must pass before staff can continue.
            </p>

            <div className="rw-check-list">
              <div
                className={`rw-check-box${selectedMember && !memberActive ? ' is-fail' : ''}`}
              >
                <div className="rw-check-title">Active membership</div>
                <div className="rw-check-desc">
                  {selectedMember
                    ? `${selectedMember.fullName} is ${selectedMember.status}.`
                    : 'Select a member to verify status.'}
                </div>
              </div>

              <div
                className={`rw-check-box${
                  selectedResource && !noAvailableCopies ? ' is-fail' : ''
                }`}
              >
                <div className="rw-check-title">No physical copies available</div>
                <div className="rw-check-desc">
                  {selectedResource
                    ? `${selectedResource.availableCopies} of ${selectedResource.totalCopies} physical ${
                        selectedResource.totalCopies === 1 ? 'copy is' : 'copies are'
                      } Available.`
                    : 'Select a resource to check available copies.'}
                </div>
              </div>

              <div
                className={`rw-check-box${
                  selectedMember && selectedResource && hasActiveDuplicate ? ' is-fail' : ''
                }`}
              >
                <div className="rw-check-title">No active duplicate</div>
                <div className="rw-check-desc">
                  {!selectedMember || !selectedResource
                    ? 'Select both a member and resource to check.'
                    : checkingDuplicate
                      ? 'Checking existing reservations…'
                      : hasActiveDuplicate
                        ? 'This member already has a Waiting or Allocated reservation for this resource.'
                        : 'No active reservation for this member and resource.'}
                </div>
              </div>
            </div>

            <div className="rw-elig-actions">
              <button
                type="button"
                className="rw-btn-primary"
                disabled={!isEligible}
                onClick={() => setStep(2)}
              >
                Review reservation
              </button>
              <button
                type="button"
                className="rw-btn-outline"
                onClick={() => setStep(3)}
              >
                View reservation queue
              </button>
            </div>
          </aside>
        </div>
      )}

      {/* Step 2: Review and confirm */}
      {step === 2 && selectedMember && selectedResource && (
        <section className="rw-card" aria-label="Review reservation">
          <div className="rw-card-head">
            <div>
              <h2>Review and confirm</h2>
              <p className="rw-elig-intro" style={{ marginTop: '0.2rem' }}>
                Confirm details before adding this member to the FIFO reservation queue.
              </p>
            </div>
            <span className="rw-elig-badge is-eligible">Eligible</span>
          </div>

          <dl className="rw-review-grid">
            <div className="rw-review-item">
              <dt>Member</dt>
              <dd>{selectedMember.fullName}</dd>
              <span>
                {selectedMember.memberCategoryName} &middot; {selectedMember.idNumber}
              </span>
            </div>
            <div className="rw-review-item">
              <dt>Resource</dt>
              <dd>{selectedResource.title}</dd>
              <span>{formatCopyBreakdown(selectedResource)}</span>
            </div>
            <div className="rw-review-item">
              <dt>Current waiting queue</dt>
              <dd>
                {waitingQueueCount === null
                  ? 'Server-assigned on creation'
                  : `${waitingQueueCount} waiting`}
              </dd>
              <span>FIFO ordering is enforced atomically by the backend (BR-17).</span>
            </div>
            <div className="rw-review-item">
              <dt>Initial status</dt>
              <dd>Waiting</dd>
              <span>Member is emailed automatically when a copy is allocated (BR-18).</span>
            </div>
          </dl>

          <div className="rw-footer-actions">
            <button
              type="button"
              className="rw-btn-outline rw-btn-auto"
              onClick={() => setStep(1)}
              disabled={saving}
            >
              Back to workspace
            </button>
            <button
              type="button"
              className="rw-btn-primary rw-btn-auto"
              onClick={() => void handleCreateReservation()}
              disabled={saving || !isEligible}
            >
              {saving ? 'Creating…' : 'Create reservation'}
            </button>
          </div>
        </section>
      )}

      {/* Step 3: Manage queue */}
      {step === 3 && (
        <>
          <section className="card">
            <div className="section-heading">
              <div>
                <h2>Reservation queue &amp; records</h2>
                <p>Queue position, allocation, and collection deadlines are managed by the server.</p>
              </div>
              <div className="feature-actions">
                <button type="button" className="btn btn-secondary" onClick={() => setStep(1)}>
                  New reservation
                </button>
                <button
                  type="button"
                  className="btn btn-secondary"
                  onClick={() => void loadQueue()}
                  disabled={loading}
                >
                  Refresh
                </button>
              </div>
            </div>

            <form
              className="filter-grid reservation-filter-grid"
              onSubmit={(event) => {
                event.preventDefault();
                setPage(1);
                setApplied(filters);
              }}
            >
              <div className="field">
                <label htmlFor="reservation-member-filter">Member ID</label>
                <input
                  id="reservation-member-filter"
                  inputMode="numeric"
                  value={filters.memberId}
                  onChange={(event) => setFilters({ ...filters, memberId: event.target.value })}
                />
              </div>
              <div className="field">
                <label htmlFor="reservation-resource-filter">Resource ID</label>
                <input
                  id="reservation-resource-filter"
                  inputMode="numeric"
                  value={filters.resourceId}
                  onChange={(event) => setFilters({ ...filters, resourceId: event.target.value })}
                />
              </div>
              <div className="field">
                <label htmlFor="reservation-status-filter">Status</label>
                <select
                  id="reservation-status-filter"
                  value={filters.status}
                  onChange={(event) => setFilters({ ...filters, status: event.target.value })}
                >
                  <option value="">All statuses</option>
                  <option>Waiting</option>
                  <option>Allocated</option>
                  <option>Collected</option>
                  <option>Expired</option>
                  <option>Cancelled</option>
                </select>
              </div>
              <button type="submit" className="btn btn-primary filter-submit">
                Apply filters
              </button>
            </form>

            {loading ? (
              <div className="inline-loading" role="status">
                Loading reservations…
              </div>
            ) : reservations.length === 0 ? (
              <div className="empty-state">
                <h3>No reservations found</h3>
                <p>Adjust filters or create a reservation for an eligible member and resource.</p>
              </div>
            ) : (
              <div className="table-scroll">
                <table className="data-table">
                  <thead>
                    <tr>
                      <th>Reservation</th>
                      <th>Member</th>
                      <th>Resource</th>
                      <th>Status / queue</th>
                      <th>Collection deadline</th>
                      <th />
                    </tr>
                  </thead>
                  <tbody>
                    {reservations.map((item) => (
                      <tr key={item.reservationId}>
                        <td>
                          #{item.reservationId}
                          <span className="table-subtext">{dateTime(item.createdAt)}</span>
                        </td>
                        <td>
                          {item.memberName}
                          <span className="table-subtext">
                            {item.memberIdType} &middot; {item.memberIdNumber} &middot; #
                            {item.memberId}
                          </span>
                        </td>
                        <td>
                          {item.resourceTitle}
                          <span className="table-subtext">Resource #{item.resourceId}</span>
                        </td>
                        <td>
                          <span className={`pill ${statusClass(item.status)}`}>{item.status}</span>
                          {item.queuePosition !== null && (
                            <span className="table-subtext">
                              Queue position {item.queuePosition}
                            </span>
                          )}
                        </td>
                        <td>{dateTime(item.collectionDeadline)}</td>
                        <td>
                          <button
                            className="btn btn-secondary btn-small"
                            type="button"
                            onClick={() => void openDetails(item.reservationId)}
                          >
                            Details
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}

            {totalPages > 1 && (
              <div className="pagination">
                <button
                  className="btn btn-secondary btn-small"
                  type="button"
                  disabled={page <= 1}
                  onClick={() => setPage((value) => value - 1)}
                >
                  Previous
                </button>
                <span>
                  Page {page} of {totalPages}
                </span>
                <button
                  className="btn btn-secondary btn-small"
                  type="button"
                  disabled={page >= totalPages}
                  onClick={() => setPage((value) => value + 1)}
                >
                  Next
                </button>
              </div>
            )}
          </section>

          {selected && (
            <section className="card detail-card">
              <div className="section-heading">
                <div>
                  <p className="eyebrow">Reservation #{selected.reservationId}</p>
                  <h2>{selected.resourceTitle}</h2>
                  <p>
                    {selected.memberName} &middot; {selected.memberIdType}{' '}
                    {selected.memberIdNumber}
                  </p>
                </div>
                <button
                  className="icon-button"
                  type="button"
                  aria-label="Close reservation details"
                  onClick={() => setSelected(null)}
                >
                  Close
                </button>
              </div>
              <dl className="detail-grid">
                <div>
                  <dt>Status</dt>
                  <dd>
                    <span className={`pill ${statusClass(selected.status)}`}>
                      {selected.status}
                    </span>
                  </dd>
                </div>
                <div>
                  <dt>Queue position</dt>
                  <dd>{selected.queuePosition ?? 'Not queued / unavailable'}</dd>
                </div>
                <div>
                  <dt>Created</dt>
                  <dd>{dateTime(selected.createdAt)}</dd>
                </div>
                <div>
                  <dt>Allocated copy</dt>
                  <dd>{selected.allocatedCopyId ? `Copy #${selected.allocatedCopyId}` : '—'}</dd>
                </div>
                <div>
                  <dt>Allocated at</dt>
                  <dd>{dateTime(selected.allocatedAt)}</dd>
                </div>
                <div>
                  <dt>Collection deadline</dt>
                  <dd>{dateTime(selected.collectionDeadline)}</dd>
                </div>
                <div>
                  <dt>Loan receipt</dt>
                  <dd>{selected.loanId ? `#${selected.loanId}` : '—'}</dd>
                </div>
                <div>
                  <dt>Closed</dt>
                  <dd>{dateTime(selected.closedAt)}</dd>
                </div>
                <div>
                  <dt>Cancellation reason</dt>
                  <dd>{selected.cancelReason ?? '—'}</dd>
                </div>
              </dl>
              <div className="feature-actions detail-actions">
                {selected.status === 'Allocated' && (
                  <button
                    className="btn btn-primary"
                    type="button"
                    onClick={() => void collect()}
                    disabled={saving}
                  >
                    {saving ? 'Collecting…' : 'Collect and create loan'}
                  </button>
                )}
              </div>
              {(selected.status === 'Waiting' || selected.status === 'Allocated') && (
                <form className="status-reason-form" onSubmit={cancel}>
                  <div className="field">
                    <label htmlFor="reservation-cancel-reason">Cancellation reason *</label>
                    <input
                      id="reservation-cancel-reason"
                      maxLength={200}
                      value={cancelReason}
                      onChange={(event) => setCancelReason(event.target.value)}
                    />
                  </div>
                  <button className="btn btn-danger" type="submit" disabled={saving}>
                    {saving ? 'Cancelling…' : 'Cancel reservation'}
                  </button>
                </form>
              )}
              <p className="field-hint">
                The backend determines FIFO order, eligibility, copy allocation, and hold
                expiration. This interface does not allocate or expire reservations locally.
              </p>
            </section>
          )}
        </>
      )}
    </div>
  );
}
