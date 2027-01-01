import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { circulationService } from '../../services/circulationService';
import { memberService } from '../../services/memberService';
import { ApiError } from '../../types/auth';
import type {
  MemberCategory,
  OverdueLoanItem,
  OverdueSortBy,
  PagedResult,
  ReturnResult,
  SortDirection,
} from '../../types/library';
import { formatDateOnly } from '../../utils/format';
import { Pagination } from '../Pagination';
import { StatusPill } from '../StatusPill';
import { ReturnModal, type ReturnTarget } from './ReturnModal';

const PAGE_SIZE = 10;

interface OverdueTabProps {
  onCountChange?: (count: number) => void;
}

export function OverdueTab({ onCountChange }: OverdueTabProps) {
  const [categories, setCategories] = useState<MemberCategory[]>([]);
  const [categoryFilter, setCategoryFilter] = useState('');
  const [sortBy, setSortBy] = useState<OverdueSortBy>('overdueDays');
  const [sortDirection, setSortDirection] = useState<SortDirection>('desc');
  const [page, setPage] = useState(1);

  const [result, setResult] = useState<PagedResult<OverdueLoanItem> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [returnTarget, setReturnTarget] = useState<ReturnTarget | null>(null);

  useEffect(() => {
    let active = true;
    memberService
      .listCategories()
      .then((items) => {
        if (active) setCategories(items);
      })
      .catch(() => {});
    return () => {
      active = false;
    };
  }, []);

  const loadOverdue = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await circulationService.listOverdue({
        memberCategoryId: categoryFilter ? Number(categoryFilter) : undefined,
        sortBy,
        sortDirection,
        page,
        pageSize: PAGE_SIZE,
      });
      setResult(data);
      if (!categoryFilter && onCountChange) {
        onCountChange(data.totalCount);
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Unable to load overdue loan items.');
    } finally {
      setLoading(false);
    }
  }, [categoryFilter, sortBy, sortDirection, page, onCountChange]);

  useEffect(() => {
    void loadOverdue();
  }, [loadOverdue]);

  const handleReturnSuccess = (res: ReturnResult) => {
    setReturnTarget(null);
    setNotice(
      `Overdue item #${res.loanItemId} returned (${res.returnCondition}). Copy #${res.copyId} is now ${res.copyStatus}.` +
        (res.allocation
          ? ` Auto-allocated to Reservation #${res.allocation.reservationId}.`
          : ''),
    );
    void loadOverdue();
  };

  return (
    <div className="form-stack">
      <section className="card" aria-label="Overdue filter and sort controls">
        <div className="toolbar">
          <div className="field toolbar-filter">
            <label htmlFor="overdue-category">Member Category</label>
            <select
              id="overdue-category"
              value={categoryFilter}
              onChange={(e) => {
                setCategoryFilter(e.target.value);
                setPage(1);
              }}
            >
              <option value="">All Categories</option>
              {categories.map((cat) => (
                <option key={cat.memberCategoryId} value={cat.memberCategoryId}>
                  {cat.categoryName}
                </option>
              ))}
            </select>
          </div>

          <div className="field toolbar-filter">
            <label htmlFor="overdue-sort-by">Sort By</label>
            <select
              id="overdue-sort-by"
              value={sortBy}
              onChange={(e) => {
                setSortBy(e.target.value as OverdueSortBy);
                setPage(1);
              }}
            >
              <option value="overdueDays">Overdue Days</option>
              <option value="dueDate">Due Date</option>
            </select>
          </div>

          <div className="field toolbar-filter">
            <label htmlFor="overdue-sort-dir">Direction</label>
            <select
              id="overdue-sort-dir"
              value={sortDirection}
              onChange={(e) => {
                setSortDirection(e.target.value as SortDirection);
                setPage(1);
              }}
            >
              <option value="desc">Descending</option>
              <option value="asc">Ascending</option>
            </select>
          </div>

          <button
            type="button"
            className="btn btn-secondary btn-sm"
            style={{ minHeight: 40 }}
            onClick={() => void loadOverdue()}
          >
            Refresh
          </button>
        </div>
      </section>

      {notice && (
        <div className="alert alert-success" role="status">
          {notice}
        </div>
      )}

      {error && (
        <div className="alert alert-danger" role="alert">
          {error}{' '}
          <button type="button" className="btn-link" onClick={() => void loadOverdue()}>
            Retry
          </button>
        </div>
      )}

      <section className="table-card" aria-label="Overdue loan items">
        {loading ? (
          <div className="empty-state">
            <div className="spinner" style={{ margin: '0 auto 0.75rem' }} />
            <p>Loading overdue items…</p>
          </div>
        ) : !result || result.items.length === 0 ? (
          <div className="empty-state">
            <h3>No overdue loans</h3>
            <p>
              {categoryFilter
                ? 'No overdue items match the selected member category.'
                : 'Great news — there are currently no overdue loan items.'}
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
                    <th>Category</th>
                    <th>Resource &amp; Copy</th>
                    <th>Due Date</th>
                    <th>Overdue</th>
                    <th>Renewals</th>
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
                      <td>{item.memberCategoryName}</td>
                      <td>
                        <div className="cell-primary">{item.resourceTitle}</div>
                        <div className="cell-secondary cell-mono">
                          Copy #{item.copyId}
                          {item.barcode ? ` · ${item.barcode}` : ''}
                        </div>
                      </td>
                      <td>{formatDateOnly(item.dueDate)}</td>
                      <td>
                        <span className="pill pill-danger">
                          {item.overdueDays} {item.overdueDays === 1 ? 'day' : 'days'}
                        </span>
                      </td>
                      <td>
                        <div>{item.renewalCount}</div>
                        <StatusPill value={item.status} />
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
                          <Link
                            to={`/circulation/loans/${item.loanId}`}
                            className="btn btn-secondary btn-sm"
                          >
                            Loan
                          </Link>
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
    </div>
  );
}
