import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ApiError } from '../../types/auth';
import { configurationService } from './configurationService';
import type { MemberCategory } from './configurationTypes';

interface MemberCategoriesPanelProps {
  isManager: boolean;
}

export function MemberCategoriesPanel({ isManager }: MemberCategoriesPanelProps) {
  const [items, setItems] = useState<MemberCategory[]>([]);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const data = await configurationService.listMemberCategories();
      setItems(data);
    } catch (error) {
      setLoadError(
        error instanceof ApiError
          ? error.message
          : 'Unable to load member categories. Please try again.',
      );
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  return (
    <section className="card" aria-label="Member Categories">
      <div className="config-toolbar">
        <div className="config-toolbar-left">
          <h2 className="config-toolbar-title">Member Categories</h2>
          {!isLoading && !loadError && (
            <span className="pill pill-neutral">
              {items.length} {items.length === 1 ? 'category' : 'categories'}
            </span>
          )}
        </div>

        {isManager && (
          <Link to="/admin/settings/member-categories/new" className="btn btn-primary config-btn-sm">
            + Add Member Category
          </Link>
        )}
      </div>

      <div className="alert alert-info" style={{ marginBottom: '1rem' }}>
        Borrowing and renewal policy changes apply to subsequent borrowing, renewal, and
        reservation transactions only. Existing loans keep their recorded due dates.
      </div>

      {isLoading ? (
        <div className="config-loading" role="status" aria-live="polite">
          <span className="config-spinner-sm" aria-hidden="true" />
          <span>Loading member categories…</span>
        </div>
      ) : loadError ? (
        <div className="alert alert-danger config-banner" role="alert">
          <span>{loadError}</span>
          <button
            type="button"
            className="btn btn-secondary config-btn-sm"
            onClick={() => void load()}
          >
            Retry
          </button>
        </div>
      ) : items.length === 0 ? (
        <div className="config-empty">
          <h3>No member categories found</h3>
          <p>Create a member category to define identification requirements and borrowing limits.</p>
        </div>
      ) : (
        <div className="config-table-wrap">
          <table className="config-table">
            <thead>
              <tr>
                <th scope="col">Category Name</th>
                <th scope="col">ID Type</th>
                <th scope="col">Max Loans</th>
                <th scope="col">Loan Duration</th>
                <th scope="col">Max Renewals</th>
                <th scope="col">Renewals</th>
                {isManager && (
                  <th scope="col" className="config-th-actions">
                    Actions
                  </th>
                )}
              </tr>
            </thead>
            <tbody>
              {items.map((cat) => (
                <tr key={cat.memberCategoryId}>
                  <td>
                    <strong>{cat.categoryName}</strong>
                  </td>
                  <td>
                    <span className={`pill ${cat.idType === 'University' ? 'pill-info' : 'pill-warning'}`}>
                      {cat.idType}
                    </span>
                  </td>
                  <td className="config-table-num">{cat.maxLoans}</td>
                  <td className="config-table-num">
                    {cat.loanDurationDays} {cat.loanDurationDays === 1 ? 'day' : 'days'}
                  </td>
                  <td className="config-table-num">{cat.maxRenewals}</td>
                  <td>
                    <span className={`pill ${cat.renewalAllowed ? 'pill-success' : 'pill-neutral'}`}>
                      {cat.renewalAllowed ? 'Allowed' : 'Not allowed'}
                    </span>
                  </td>
                  {isManager && (
                    <td>
                      <div className="config-table-actions">
                        <Link
                          to={`/admin/settings/member-categories/${cat.memberCategoryId}/edit`}
                          className="btn btn-secondary config-btn-sm"
                        >
                          Edit
                        </Link>
                      </div>
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
