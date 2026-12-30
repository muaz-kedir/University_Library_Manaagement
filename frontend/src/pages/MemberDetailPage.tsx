import { useCallback, useEffect, useState } from 'react';
import { Link, useLocation, useParams } from 'react-router-dom';
import { EditMemberModal } from '../components/members/EditMemberModal';
import {
  MemberStatusModal,
  type MemberStatusAction,
} from '../components/members/MemberStatusModal';
import { StatusPill } from '../components/StatusPill';
import { useAuth } from '../hooks/useAuth';
import { circulationService } from '../services/circulationService';
import { memberService } from '../services/memberService';
import { ApiError } from '../types/auth';
import type {
  LoanSummary,
  MemberCategory,
  MemberDetail,
  MemberStatusHistoryItem,
} from '../types/library';
import { formatDate, formatDateTime } from '../utils/format';

export function MemberDetailPage() {
  const { memberId } = useParams<{ memberId: string }>();
  const location = useLocation();
  const { user } = useAuth();
  const isManager = user?.role === 'Manager';
  const numericId = Number(memberId);

  const [member, setMember] = useState<MemberDetail | null>(null);
  const [categories, setCategories] = useState<MemberCategory[]>([]);
  const [history, setHistory] = useState<MemberStatusHistoryItem[]>([]);
  const [recentLoans, setRecentLoans] = useState<LoanSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [flash, setFlash] = useState<string | null>(
    (location.state as { flash?: string } | null)?.flash ?? null,
  );

  const [editOpen, setEditOpen] = useState(false);
  const [statusAction, setStatusAction] = useState<MemberStatusAction | null>(null);

  const loadAll = useCallback(async () => {
    if (!Number.isInteger(numericId) || numericId <= 0) {
      setError('Invalid member ID.');
      setLoading(false);
      return;
    }

    setLoading(true);
    setError(null);
    try {
      const [detail, statusHistory, categoryList, loansPage] = await Promise.all([
        memberService.getById(numericId),
        memberService.getStatusHistory(numericId),
        memberService.listCategories().catch(() => [] as MemberCategory[]),
        circulationService
          .listLoans({ memberId: numericId, page: 1, pageSize: 5 })
          .catch(() => null),
      ]);
      setMember(detail);
      setHistory(statusHistory);
      setCategories(categoryList);
      setRecentLoans(loansPage?.items ?? []);
    } catch (err) {
      setError(
        err instanceof ApiError ? err.message : 'Unable to load member details.',
      );
    } finally {
      setLoading(false);
    }
  }, [numericId]);

  useEffect(() => {
    void loadAll();
  }, [loadAll]);

  const handleUpdated = (updated: MemberDetail) => {
    setEditOpen(false);
    setMember(updated);
    setFlash(`Updated profile and category for ${updated.fullName}.`);
  };

  const handleStatusSuccess = async (updated: MemberDetail, action: MemberStatusAction) => {
    setStatusAction(null);
    setMember(updated);
    const messages: Record<MemberStatusAction, string> = {
      suspend: `${updated.fullName} has been suspended.`,
      'lift-suspension': `Suspension lifted for ${updated.fullName}.`,
      deactivate: `${updated.fullName} has been deactivated.`,
      reactivate: `${updated.fullName} has been reactivated.`,
    };
    setFlash(messages[action]);
    try {
      const latestHistory = await memberService.getStatusHistory(updated.memberId);
      setHistory(latestHistory);
    } catch {
      // Keep existing history visible if refresh fails.
    }
  };

  if (loading) {
    return (
      <div className="card empty-state">
        <div className="spinner" style={{ margin: '0 auto 0.75rem' }} />
        <p>Loading member profile…</p>
      </div>
    );
  }

  if (error || !member) {
    return (
      <div className="card">
        <Link to="/members" className="breadcrumb-link">
          &larr; Back to Members
        </Link>
        <div className="alert alert-danger" role="alert" style={{ marginTop: '0.75rem' }}>
          {error ?? 'Member not found.'}
        </div>
      </div>
    );
  }

  return (
    <>
      <div>
        <Link to="/members" className="breadcrumb-link">
          &larr; Back to Members
        </Link>
        <div className="page-header-row">
          <div className="page-header">
            <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem', flexWrap: 'wrap' }}>
              <h1>{member.fullName}</h1>
              <StatusPill value={member.status} />
            </div>
            <p>
              <span className="cell-mono">{member.idNumber}</span> &middot; {member.idType} ID
              &middot; {member.memberCategoryName}
            </p>
          </div>
          <div className="page-actions">
            {member.status === 'Active' && (
              <Link
                to={`/circulation?tab=checkout&memberId=${member.memberId}`}
                className="btn btn-primary"
              >
                Checkout for Member
              </Link>
            )}
            <button
              type="button"
              className="btn btn-secondary"
              onClick={() => setEditOpen(true)}
            >
              Edit / Change Category
            </button>
          </div>
        </div>
      </div>

      {flash && (
        <div className="alert alert-success" role="status">
          {flash}
        </div>
      )}

      <div className="detail-grid">
        <section className="card" aria-label="Member profile">
          <div className="card-header">
            <h2>Member Profile</h2>
            <span className="pill pill-neutral">Member #{member.memberId}</span>
          </div>
          <dl className="info-list">
            <div className="info-item">
              <dt>ID Type</dt>
              <dd>{member.idType}</dd>
            </div>
            <div className="info-item">
              <dt>ID Number</dt>
              <dd className="cell-mono">{member.idNumber}</dd>
            </div>
            <div className="info-item">
              <dt>Email</dt>
              <dd>{member.email}</dd>
            </div>
            <div className="info-item">
              <dt>Phone</dt>
              <dd>{member.phone}</dd>
            </div>
            <div className="info-item">
              <dt>Registered</dt>
              <dd>{formatDate(member.registeredAt)}</dd>
            </div>
            <div className="info-item">
              <dt>Open Loans</dt>
              <dd>
                <strong>{member.openLoansCount}</strong> / {member.maxLoans}
              </dd>
            </div>
          </dl>
        </section>

        <section className="card" aria-label="Assigned category policy">
          <div className="card-header">
            <h2>Category Policy</h2>
            <span className="pill pill-info">{member.memberCategoryName}</span>
          </div>
          <dl className="info-list">
            <div className="info-item">
              <dt>Category ID Type</dt>
              <dd>{member.categoryIdType}</dd>
            </div>
            <div className="info-item">
              <dt>Max Concurrent Loans</dt>
              <dd>{member.maxLoans}</dd>
            </div>
            <div className="info-item">
              <dt>Loan Duration</dt>
              <dd>{member.loanDurationDays} days</dd>
            </div>
            <div className="info-item">
              <dt>Renewals Allowed</dt>
              <dd>{member.renewalAllowed ? 'Yes' : 'No'}</dd>
            </div>
            <div className="info-item">
              <dt>Max Renewals / Item</dt>
              <dd>{member.maxRenewals}</dd>
            </div>
          </dl>
        </section>
      </div>

      <section className="card" aria-label="Status administration">
        <div className="card-header">
          <div>
            <h2>Status Administration</h2>
            <p>
              All status transitions require a reason and are permanently logged in the audit
              history.
            </p>
          </div>
        </div>
        <div className="page-actions">
          {member.status === 'Active' && (
            <>
              <button
                type="button"
                className="btn btn-warning"
                onClick={() => setStatusAction('suspend')}
              >
                Suspend Member
              </button>
              {isManager && (
                <button
                  type="button"
                  className="btn btn-danger"
                  onClick={() => setStatusAction('deactivate')}
                >
                  Deactivate Member
                </button>
              )}
            </>
          )}

          {member.status === 'Suspended' && (
            <>
              <button
                type="button"
                className="btn btn-primary"
                onClick={() => setStatusAction('lift-suspension')}
              >
                Lift Suspension
              </button>
              {isManager && (
                <button
                  type="button"
                  className="btn btn-danger"
                  onClick={() => setStatusAction('deactivate')}
                >
                  Deactivate Member
                </button>
              )}
            </>
          )}

          {member.status === 'Inactive' &&
            (isManager ? (
              <button
                type="button"
                className="btn btn-primary"
                onClick={() => setStatusAction('reactivate')}
              >
                Reactivate Member
              </button>
            ) : (
              <div className="alert alert-info" style={{ width: '100%' }}>
                Only a Library Manager can reactivate an Inactive member account.
              </div>
            ))}
        </div>
      </section>

      <div className="detail-grid">
        <section className="card" aria-label="Member status history">
          <div className="card-header">
            <div>
              <h2>Status History</h2>
              <p>Immutable audit log of status changes (newest first).</p>
            </div>
            <span className="pill pill-neutral">{history.length} records</span>
          </div>

          {history.length === 0 ? (
            <div className="empty-state" style={{ padding: '1.5rem 0.5rem' }}>
              <p>No status changes have been recorded for this member.</p>
            </div>
          ) : (
            <ol className="timeline">
              {history.map((entry) => (
                <li key={entry.historyId} className="timeline-item">
                  <div className="timeline-top">
                    <div className="timeline-transition">
                      <StatusPill value={entry.oldStatus} />
                      <span aria-hidden="true">&rarr;</span>
                      <StatusPill value={entry.newStatus} />
                    </div>
                    <span className="timeline-meta">{formatDateTime(entry.changedAt)}</span>
                  </div>
                  <p className="timeline-reason">{entry.reason}</p>
                  <div className="timeline-meta">
                    Changed by <strong>{entry.changedByName}</strong> (Staff #{entry.changedBy})
                  </div>
                </li>
              ))}
            </ol>
          )}
        </section>

        <section className="card" aria-label="Recent loans">
          <div className="card-header">
            <div>
              <h2>Recent Loans</h2>
              <p>Latest checkout receipts for this member.</p>
            </div>
            <Link
              to={`/circulation?tab=loans&memberId=${member.memberId}`}
              className="btn-link"
            >
              View all
            </Link>
          </div>

          {recentLoans.length === 0 ? (
            <div className="empty-state" style={{ padding: '1.5rem 0.5rem' }}>
              <p>No loan receipts found for this member yet.</p>
            </div>
          ) : (
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th>Receipt</th>
                    <th>Checkout Date</th>
                    <th>Items</th>
                    <th>Action</th>
                  </tr>
                </thead>
                <tbody>
                  {recentLoans.map((loan) => (
                    <tr key={loan.loanId}>
                      <td className="cell-mono cell-primary">#{loan.loanId}</td>
                      <td>{formatDateTime(loan.checkoutAt)}</td>
                      <td>{loan.itemCount}</td>
                      <td>
                        <Link
                          to={`/circulation/loans/${loan.loanId}`}
                          className="btn btn-secondary btn-sm"
                        >
                          Details
                        </Link>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      </div>

      <EditMemberModal
        open={editOpen}
        member={member}
        categories={categories}
        onClose={() => setEditOpen(false)}
        onSuccess={handleUpdated}
      />

      <MemberStatusModal
        open={statusAction !== null}
        action={statusAction}
        member={member}
        onClose={() => setStatusAction(null)}
        onSuccess={handleStatusSuccess}
      />
    </>
  );
}
