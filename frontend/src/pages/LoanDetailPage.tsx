import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { RenewalModal, type RenewalTarget } from '../components/circulation/RenewalModal';
import { ReturnModal, type ReturnTarget } from '../components/circulation/ReturnModal';
import { Pagination } from '../components/Pagination';
import { StatusPill } from '../components/StatusPill';
import { circulationService } from '../services/circulationService';
import { ApiError } from '../types/auth';
import type {
  LoanReceipt,
  PagedResult,
  RenewalHistoryItem,
  RenewalResult,
  ReturnResult,
} from '../types/library';
import { formatDateOnly, formatDateTime } from '../utils/format';

const RENEWAL_PAGE_SIZE = 10;

export function LoanDetailPage() {
  const { loanId } = useParams<{ loanId: string }>();
  const numericId = Number(loanId);

  const [loan, setLoan] = useState<LoanReceipt | null>(null);
  const [renewals, setRenewals] = useState<PagedResult<RenewalHistoryItem> | null>(null);
  const [renewalPage, setRenewalPage] = useState(1);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const [returnTarget, setReturnTarget] = useState<ReturnTarget | null>(null);
  const [renewalTarget, setRenewalTarget] = useState<RenewalTarget | null>(null);

  const loadLoan = useCallback(async () => {
    if (!Number.isInteger(numericId) || numericId <= 0) {
      setError('Invalid loan receipt ID.');
      setLoading(false);
      return;
    }

    setLoading(true);
    setError(null);
    try {
      const [receipt, history] = await Promise.all([
        circulationService.getLoanById(numericId),
        circulationService
          .listRenewals(numericId, { page: renewalPage, pageSize: RENEWAL_PAGE_SIZE })
          .catch(() => null),
      ]);
      setLoan(receipt);
      setRenewals(history);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Unable to load loan details.');
    } finally {
      setLoading(false);
    }
  }, [numericId, renewalPage]);

  useEffect(() => {
    void loadLoan();
  }, [loadLoan]);

  const handleReturnSuccess = (res: ReturnResult) => {
    setReturnTarget(null);
    setNotice(
      `Loan item #${res.loanItemId} returned as ${res.returnCondition}. Copy #${res.copyId} is now ${res.copyStatus}.` +
        (res.allocation
          ? ` Auto-allocated to Reservation #${res.allocation.reservationId} for Member #${res.allocation.memberId}.`
          : ''),
    );
    void loadLoan();
  };

  const handleRenewalSuccess = (res: RenewalResult) => {
    setRenewalTarget(null);
    if (res.renewal.decision === 'Approved') {
      setNotice(
        `Renewal approved for Item #${res.renewal.loanItemId}. New due date: ${formatDateOnly(res.dueDate)}.`,
      );
    } else {
      setNotice(
        `Renewal rejection recorded for Item #${res.renewal.loanItemId}: ${res.renewal.rejectionReason ?? ''}`,
      );
    }
    setRenewalPage(1);
    void loadLoan();
  };

  if (loading) {
    return (
      <div className="card empty-state">
        <div className="spinner" style={{ margin: '0 auto 0.75rem' }} />
        <p>Loading loan receipt…</p>
      </div>
    );
  }

  if (error || !loan) {
    return (
      <div className="card">
        <Link to="/circulation?tab=loans" className="breadcrumb-link">
          &larr; Back to Circulation
        </Link>
        <div className="alert alert-danger" role="alert" style={{ marginTop: '0.75rem' }}>
          {error ?? 'Loan receipt not found.'}
        </div>
      </div>
    );
  }

  const openItemsCount = loan.items.filter((i) => i.status !== 'Closed').length;

  return (
    <>
      <div>
        <Link to="/circulation?tab=loans" className="breadcrumb-link no-print">
          &larr; Back to All Loans
        </Link>
        <div className="page-header-row">
          <div className="page-header">
            <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem', flexWrap: 'wrap' }}>
              <h1>Loan Receipt #{loan.loanId}</h1>
              <span className={`pill ${openItemsCount > 0 ? 'pill-info' : 'pill-neutral'}`}>
                {openItemsCount > 0 ? `${openItemsCount} Open` : 'All Returned'}
              </span>
            </div>
            <p>
              Issued {formatDateTime(loan.checkoutAt)} by <strong>{loan.checkedOutByName}</strong>
            </p>
          </div>
          <div className="page-actions no-print">
            <button
              type="button"
              className="btn btn-secondary"
              onClick={() => window.print()}
            >
              Print Receipt
            </button>
          </div>
        </div>
      </div>

      {notice && (
        <div className="alert alert-success no-print" role="status">
          {notice}
        </div>
      )}

      <section className="card receipt-card" aria-label="Receipt summary">
        <div className="card-header">
          <h2>Borrower &amp; Policy Details</h2>
        </div>
        <dl className="info-list">
          <div className="info-item">
            <dt>Member</dt>
            <dd>
              <Link to={`/members/${loan.memberId}`}>{loan.memberName}</Link>
            </dd>
          </div>
          <div className="info-item">
            <dt>ID Number</dt>
            <dd className="cell-mono">
              {loan.memberIdNumber} ({loan.memberIdType})
            </dd>
          </div>
          <div className="info-item">
            <dt>Category</dt>
            <dd>{loan.memberCategoryName}</dd>
          </div>
          <div className="info-item">
            <dt>Loan Duration</dt>
            <dd>{loan.loanDurationDays} days</dd>
          </div>
          <div className="info-item">
            <dt>Checked Out By</dt>
            <dd>
              {loan.checkedOutByName} (Staff #{loan.checkedOutBy})
            </dd>
          </div>
          <div className="info-item">
            <dt>Total Items</dt>
            <dd>{loan.items.length}</dd>
          </div>
        </dl>
      </section>

      <section className="table-card" aria-label="Borrowed items">
        <div className="card-header" style={{ padding: '1.15rem 1.25rem 0.5rem', margin: 0 }}>
          <h2>Loan Items</h2>
        </div>
        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th>Item #</th>
                <th>Resource Title</th>
                <th>Copy / Barcode</th>
                <th>Due Date</th>
                <th>Renewals</th>
                <th>Status</th>
                <th className="no-print">Actions</th>
              </tr>
            </thead>
            <tbody>
              {loan.items.map((item) => (
                <tr key={item.loanItemId}>
                  <td className="cell-mono">#{item.loanItemId}</td>
                  <td className="cell-primary">{item.resourceTitle}</td>
                  <td className="cell-mono">
                    Copy #{item.copyId}
                    {item.barcode ? ` · ${item.barcode}` : ''}
                  </td>
                  <td>{formatDateOnly(item.dueDate)}</td>
                  <td>{item.renewalCount}</td>
                  <td>
                    <StatusPill value={item.status} />
                  </td>
                  <td className="no-print">
                    {item.status !== 'Closed' ? (
                      <div className="cell-actions">
                        <button
                          type="button"
                          className="btn btn-primary btn-sm"
                          onClick={() =>
                            setReturnTarget({
                              loanId: loan.loanId,
                              loanItemId: item.loanItemId,
                              copyId: item.copyId,
                              barcode: item.barcode,
                              resourceTitle: item.resourceTitle,
                              memberName: loan.memberName,
                              dueDate: item.dueDate,
                            })
                          }
                        >
                          Return
                        </button>
                        <button
                          type="button"
                          className="btn btn-secondary btn-sm"
                          onClick={() =>
                            setRenewalTarget({
                              loanId: loan.loanId,
                              loanItemId: item.loanItemId,
                              copyId: item.copyId,
                              barcode: item.barcode,
                              resourceTitle: item.resourceTitle,
                              dueDate: item.dueDate,
                              renewalCount: item.renewalCount,
                              status: item.status,
                            })
                          }
                        >
                          Renew
                        </button>
                      </div>
                    ) : (
                      <span className="cell-secondary">Closed</span>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      <section className="table-card" aria-label="Renewal decision history">
        <div className="card-header" style={{ padding: '1.15rem 1.25rem 0.5rem', margin: 0 }}>
          <div>
            <h2>Renewal History</h2>
            <p>Both approved and rejected renewal decisions recorded for this loan.</p>
          </div>
          {renewals && <span className="pill pill-neutral">{renewals.totalCount} records</span>}
        </div>

        {!renewals || renewals.items.length === 0 ? (
          <div className="empty-state" style={{ padding: '1.75rem 1rem' }}>
            <p>No renewal requests have been recorded for this loan.</p>
          </div>
        ) : (
          <>
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th>Renewal #</th>
                    <th>Item #</th>
                    <th>Requested At</th>
                    <th>Decision</th>
                    <th>Due Date Change</th>
                    <th>Reason / Staff</th>
                  </tr>
                </thead>
                <tbody>
                  {renewals.items.map((r) => (
                    <tr key={r.renewalId}>
                      <td className="cell-mono">#{r.renewalId}</td>
                      <td className="cell-mono">#{r.loanItemId}</td>
                      <td>{formatDateTime(r.requestedAt)}</td>
                      <td>
                        <StatusPill value={r.decision} />
                      </td>
                      <td>
                        {formatDateOnly(r.oldDueDate)}{' '}
                        {r.newDueDate ? (
                          <>
                            &rarr; <strong>{formatDateOnly(r.newDueDate)}</strong>
                          </>
                        ) : (
                          <span className="cell-secondary">(unchanged)</span>
                        )}
                      </td>
                      <td>
                        {r.rejectionReason ? (
                          <div>{r.rejectionReason}</div>
                        ) : (
                          <span className="cell-secondary">&mdash;</span>
                        )}
                        <div className="cell-secondary">Processed by Staff #{r.processedBy}</div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pagination
              page={renewals.page}
              pageSize={renewals.pageSize}
              totalCount={renewals.totalCount}
              totalPages={renewals.totalPages}
              onPageChange={setRenewalPage}
            />
          </>
        )}
      </section>

      <ReturnModal
        open={returnTarget !== null}
        target={returnTarget}
        onClose={() => setReturnTarget(null)}
        onSuccess={handleReturnSuccess}
      />

      <RenewalModal
        open={renewalTarget !== null}
        target={renewalTarget}
        onClose={() => setRenewalTarget(null)}
        onSuccess={handleRenewalSuccess}
      />
    </>
  );
}
