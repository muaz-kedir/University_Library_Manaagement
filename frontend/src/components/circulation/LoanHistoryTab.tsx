import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { circulationService } from '../../services/circulationService';
import { ApiError } from '../../types/auth';
import type { LoanSummary, PagedResult } from '../../types/library';
import { formatDateTime } from '../../utils/format';
import { Pagination } from '../Pagination';

const PAGE_SIZE = 10;

interface LoanHistoryTabProps {
  initialMemberId?: number;
}

export function LoanHistoryTab({ initialMemberId }: LoanHistoryTabProps) {
  const navigate = useNavigate();

  const [memberIdInput, setMemberIdInput] = useState(
    initialMemberId ? String(initialMemberId) : '',
  );
  const [appliedMemberId, setAppliedMemberId] = useState<number | undefined>(initialMemberId);
  const [jumpLoanId, setJumpLoanId] = useState('');
  const [jumpError, setJumpError] = useState<string | null>(null);
  const [page, setPage] = useState(1);

  const [result, setResult] = useState<PagedResult<LoanSummary> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const loadLoans = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await circulationService.listLoans({
        memberId: appliedMemberId,
        page,
        pageSize: PAGE_SIZE,
      });
      setResult(data);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Unable to load loan receipts.');
    } finally {
      setLoading(false);
    }
  }, [appliedMemberId, page]);

  useEffect(() => {
    void loadLoans();
  }, [loadLoans]);

  const handleFilterSubmit = (event: FormEvent) => {
    event.preventDefault();
    const trimmed = memberIdInput.trim();
    if (!trimmed) {
      setAppliedMemberId(undefined);
      setPage(1);
      return;
    }
    const parsed = Number(trimmed);
    if (!Number.isInteger(parsed) || parsed <= 0) {
      setError('Member ID filter must be a positive integer.');
      return;
    }
    setError(null);
    setAppliedMemberId(parsed);
    setPage(1);
  };

  const handleJump = (event: FormEvent) => {
    event.preventDefault();
    const parsed = Number(jumpLoanId.trim());
    if (!Number.isInteger(parsed) || parsed <= 0) {
      setJumpError('Enter a valid Loan / Receipt number.');
      return;
    }
    setJumpError(null);
    navigate(`/circulation/loans/${parsed}`);
  };

  return (
    <div className="form-stack">
      <div className="detail-grid">
        <section className="card" aria-label="Filter loan history by member">
          <form className="toolbar" onSubmit={handleFilterSubmit}>
            <div className="field toolbar-grow">
              <label htmlFor="loans-member-id">Filter by Member ID</label>
              <input
                id="loans-member-id"
                type="number"
                min={1}
                placeholder="e.g. 12 (leave blank for all)"
                value={memberIdInput}
                onChange={(e) => setMemberIdInput(e.target.value)}
              />
            </div>
            <div className="page-actions">
              <button type="submit" className="btn btn-primary btn-sm" style={{ minHeight: 40 }}>
                Apply
              </button>
              {appliedMemberId !== undefined && (
                <button
                  type="button"
                  className="btn btn-secondary btn-sm"
                  style={{ minHeight: 40 }}
                  onClick={() => {
                    setMemberIdInput('');
                    setAppliedMemberId(undefined);
                    setPage(1);
                  }}
                >
                  Clear
                </button>
              )}
            </div>
          </form>
        </section>

        <section className="card" aria-label="Open loan by receipt number">
          <form className="toolbar" onSubmit={handleJump}>
            <div className="field toolbar-grow">
              <label htmlFor="loans-jump-id">Open Receipt # (Loan ID)</label>
              <input
                id="loans-jump-id"
                type="number"
                min={1}
                placeholder="Enter Loan ID…"
                value={jumpLoanId}
                onChange={(e) => {
                  setJumpLoanId(e.target.value);
                  setJumpError(null);
                }}
              />
            </div>
            <button type="submit" className="btn btn-secondary btn-sm" style={{ minHeight: 40 }}>
              Open Loan
            </button>
          </form>
          {jumpError && (
            <span className="field-error" style={{ display: 'block', marginTop: '0.35rem' }}>
              {jumpError}
            </span>
          )}
        </section>
      </div>

      {error && (
        <div className="alert alert-danger" role="alert">
          {error}{' '}
          <button type="button" className="btn-link" onClick={() => void loadLoans()}>
            Retry
          </button>
        </div>
      )}

      <section className="table-card" aria-label="Loan receipts list">
        {loading ? (
          <div className="empty-state">
            <div className="spinner" style={{ margin: '0 auto 0.75rem' }} />
            <p>Loading loan receipts…</p>
          </div>
        ) : !result || result.items.length === 0 ? (
          <div className="empty-state">
            <h3>No loan receipts found</h3>
            <p>
              {appliedMemberId
                ? `No checkout receipts exist for Member #${appliedMemberId}.`
                : 'Completed checkouts will appear here.'}
            </p>
          </div>
        ) : (
          <>
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th>Receipt #</th>
                    <th>Member</th>
                    <th>Checked Out By</th>
                    <th>Checkout Date</th>
                    <th>Items</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {result.items.map((loan) => (
                    <tr key={loan.loanId}>
                      <td className="cell-mono cell-primary">#{loan.loanId}</td>
                      <td>
                        <Link to={`/members/${loan.memberId}`} className="cell-primary">
                          {loan.memberName}
                        </Link>
                        <div className="cell-secondary cell-mono">{loan.memberIdNumber}</div>
                      </td>
                      <td>{loan.checkedOutByName}</td>
                      <td>{formatDateTime(loan.checkoutAt)}</td>
                      <td>{loan.itemCount}</td>
                      <td>
                        <Link
                          to={`/circulation/loans/${loan.loanId}`}
                          className="btn btn-secondary btn-sm"
                        >
                          View Details
                        </Link>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pagination
              page={result.page}
              pageSize={result.pageSize}
              totalCount={result.totalCount}
              totalPages={result.totalPages}
              onPageChange={setPage}
              disabled={loading}
            />
          </>
        )}
      </section>
    </div>
  );
}
