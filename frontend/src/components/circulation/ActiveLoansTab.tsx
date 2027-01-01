import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { circulationService } from '../../services/circulationService';
import { ApiError } from '../../types/auth';
import type { OpenReturnItem, PagedResult, RenewalResult, ReturnResult } from '../../types/library';
import { formatDateOnly, formatDateTime } from '../../utils/format';
import { Pagination } from '../Pagination';
import { StatusPill } from '../StatusPill';
import { RenewalModal, type RenewalTarget } from './RenewalModal';
import { ReturnModal, type ReturnTarget } from './ReturnModal';

const PAGE_SIZE = 10;

export function ActiveLoansTab() {
  const [barcodeInput, setBarcodeInput] = useState('');
  const [titleInput, setTitleInput] = useState('');
  const [idNumberInput, setIdNumberInput] = useState('');
  const [filters, setFilters] = useState({ barcode: '', resourceTitle: '', idNumber: '' });
  const [page, setPage] = useState(1);

  const [result, setResult] = useState<PagedResult<OpenReturnItem> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const [returnTarget, setReturnTarget] = useState<ReturnTarget | null>(null);
  const [renewalTarget, setRenewalTarget] = useState<RenewalTarget | null>(null);

  const loadItems = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await circulationService.listOpenItems({
        barcode: filters.barcode || undefined,
        resourceTitle: filters.resourceTitle || undefined,
        idNumber: filters.idNumber || undefined,
        page,
        pageSize: PAGE_SIZE,
      });
      setResult(data);
    } catch (err) {
      setError(
        err instanceof ApiError ? err.message : 'Unable to load active loan items.',
      );
    } finally {
      setLoading(false);
    }
  }, [filters, page]);

  useEffect(() => {
    void loadItems();
  }, [loadItems]);

  const handleSearch = (event: FormEvent) => {
    event.preventDefault();
    setPage(1);
    setFilters({
      barcode: barcodeInput.trim(),
      resourceTitle: titleInput.trim(),
      idNumber: idNumberInput.trim(),
    });
  };

  const handleClear = () => {
    setBarcodeInput('');
    setTitleInput('');
    setIdNumberInput('');
    setFilters({ barcode: '', resourceTitle: '', idNumber: '' });
    setPage(1);
  };

  const handleReturnSuccess = (res: ReturnResult) => {
    setReturnTarget(null);
    setNotice(
      `Returned Loan Item #${res.loanItemId} (${res.returnCondition}). Copy #${res.copyId} is now ${res.copyStatus}.` +
        (res.allocation
          ? ` Auto-allocated to Reservation #${res.allocation.reservationId} for Member #${res.allocation.memberId}.`
          : ''),
    );
    void loadItems();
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
    void loadItems();
  };

  const hasFilters = Boolean(filters.barcode || filters.resourceTitle || filters.idNumber);

  return (
    <div className="form-stack">
      <section className="card" aria-label="Filter active loan items">
        <form className="toolbar" onSubmit={handleSearch}>
          <div className="field toolbar-grow">
            <label htmlFor="active-barcode">Copy Barcode</label>
            <input
              id="active-barcode"
              type="text"
              placeholder="Scan or enter barcode…"
              value={barcodeInput}
              onChange={(e) => setBarcodeInput(e.target.value)}
            />
          </div>
          <div className="field toolbar-grow">
            <label htmlFor="active-title">Resource Title</label>
            <input
              id="active-title"
              type="text"
              placeholder="Search by book title…"
              value={titleInput}
              onChange={(e) => setTitleInput(e.target.value)}
            />
          </div>
          <div className="field toolbar-filter">
            <label htmlFor="active-id-number">Member ID Number</label>
            <input
              id="active-id-number"
              type="text"
              placeholder="e.g. HU/0784/15"
              value={idNumberInput}
              onChange={(e) => setIdNumberInput(e.target.value)}
            />
          </div>
          <div className="page-actions">
            <button type="submit" className="btn btn-primary btn-sm" style={{ minHeight: 40 }}>
              Search
            </button>
            {hasFilters && (
              <button
                type="button"
                className="btn btn-secondary btn-sm"
                style={{ minHeight: 40 }}
                onClick={handleClear}
              >
                Clear
              </button>
            )}
          </div>
        </form>
      </section>

      {notice && (
        <div className="alert alert-success" role="status">
          {notice}
        </div>
      )}

      {error && (
        <div className="alert alert-danger" role="alert">
          {error}{' '}
          <button type="button" className="btn-link" onClick={() => void loadItems()}>
            Retry
          </button>
        </div>
      )}

      <section className="table-card" aria-label="Active loan items">
        {loading ? (
          <div className="empty-state">
            <div className="spinner" style={{ margin: '0 auto 0.75rem' }} />
            <p>Loading active loans…</p>
          </div>
        ) : !result || result.items.length === 0 ? (
          <div className="empty-state">
            <h3>No outstanding loan items found</h3>
            <p>
              {hasFilters
                ? 'Try clearing or modifying your search filters.'
                : 'All borrowed items have been returned.'}
            </p>
          </div>
        ) : (
          <>
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th>Loan / Item</th>
                    <th>Member</th>
                    <th>Resource &amp; Copy</th>
                    <th>Due Date</th>
                    <th>Renewals</th>
                    <th>Status</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {result.items.map((item) => (
                    <tr key={item.loanItemId}>
                      <td>
                        <Link
                          to={`/circulation/loans/${item.loanId}`}
                          className="cell-mono cell-primary"
                        >
                          Loan #{item.loanId}
                        </Link>
                        <div className="cell-secondary">Item #{item.loanItemId}</div>
                      </td>
                      <td>
                        <Link to={`/members/${item.memberId}`} className="cell-primary">
                          {item.memberName}
                        </Link>
                        <div className="cell-secondary cell-mono">{item.memberIdNumber}</div>
                      </td>
                      <td>
                        <div className="cell-primary">{item.resourceTitle}</div>
                        <div className="cell-secondary cell-mono">
                          Copy #{item.copyId}
                          {item.barcode ? ` · ${item.barcode}` : ''}
                        </div>
                      </td>
                      <td>
                        <div>{formatDateOnly(item.dueDate)}</div>
                        <div className="cell-secondary">
                          Out {formatDateTime(item.checkoutAt)}
                        </div>
                      </td>
                      <td>{item.renewalCount}</td>
                      <td>
                        <StatusPill value={item.status} />
                        {item.overdueDays > 0 && (
                          <div
                            className="cell-secondary"
                            style={{ color: 'var(--color-danger-text)', fontWeight: 600 }}
                          >
                            {item.overdueDays} {item.overdueDays === 1 ? 'day' : 'days'} overdue
                          </div>
                        )}
                      </td>
                      <td>
                        <div className="cell-actions">
                          <button
                            type="button"
                            className="btn btn-primary btn-sm"
                            onClick={() =>
                              setReturnTarget({
                                loanId: item.loanId,
                                loanItemId: item.loanItemId,
                                copyId: item.copyId,
                                barcode: item.barcode,
                                resourceTitle: item.resourceTitle,
                                memberName: item.memberName,
                                dueDate: item.dueDate,
                                overdueDays: item.overdueDays,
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
                                loanId: item.loanId,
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
    </div>
  );
}
