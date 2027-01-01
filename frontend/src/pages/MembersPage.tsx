import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { RegisterMemberModal } from '../components/members/RegisterMemberModal';
import { Pagination } from '../components/Pagination';
import { StatusPill } from '../components/StatusPill';
import { memberService } from '../services/memberService';
import { ApiError } from '../types/auth';
import type {
  MemberCategory,
  MemberDetail,
  MemberStatus,
  MemberSummary,
  PagedResult,
} from '../types/library';
import { formatDate } from '../utils/format';

const PAGE_SIZE = 10;

export function MembersPage() {
  const navigate = useNavigate();

  const [categories, setCategories] = useState<MemberCategory[]>([]);
  const [searchInput, setSearchInput] = useState('');
  const [appliedSearch, setAppliedSearch] = useState('');
  const [categoryFilter, setCategoryFilter] = useState<string>('');
  const [statusFilter, setStatusFilter] = useState<string>('');
  const [page, setPage] = useState(1);

  const [result, setResult] = useState<PagedResult<MemberSummary> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [registerOpen, setRegisterOpen] = useState(false);

  useEffect(() => {
    let active = true;
    memberService
      .listCategories()
      .then((items) => {
        if (active) setCategories(items);
      })
      .catch(() => {
        // Member listing still works even if categories request fails temporarily.
      });
    return () => {
      active = false;
    };
  }, []);

  const loadMembers = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await memberService.list({
        search: appliedSearch || undefined,
        memberCategoryId: categoryFilter ? Number(categoryFilter) : undefined,
        status: (statusFilter || undefined) as MemberStatus | undefined,
        page,
        pageSize: PAGE_SIZE,
      });
      setResult(data);
    } catch (err) {
      setError(
        err instanceof ApiError ? err.message : 'Unable to load members. Please try again.',
      );
    } finally {
      setLoading(false);
    }
  }, [appliedSearch, categoryFilter, statusFilter, page]);

  useEffect(() => {
    void loadMembers();
  }, [loadMembers]);

  const handleSearchSubmit = (event: FormEvent) => {
    event.preventDefault();
    setPage(1);
    setAppliedSearch(searchInput.trim());
  };

  const handleClearFilters = () => {
    setSearchInput('');
    setAppliedSearch('');
    setCategoryFilter('');
    setStatusFilter('');
    setPage(1);
  };

  const handleRegistered = (created: MemberDetail) => {
    setRegisterOpen(false);
    navigate(`/members/${created.memberId}`, {
      state: { flash: `Registered ${created.fullName} (${created.idNumber}).` },
    });
  };

  const hasActiveFilters = Boolean(appliedSearch || categoryFilter || statusFilter);

  return (
    <>
      <div className="page-header-row">
        <div className="page-header">
          <h1>Members</h1>
          <p>
            Register university library members, search records, assign categories, and manage
            status history.
          </p>
        </div>
        <div className="page-actions">
          <button
            type="button"
            className="btn btn-primary"
            onClick={() => setRegisterOpen(true)}
          >
            Register Member
          </button>
        </div>
      </div>

      <section className="card" aria-label="Member search and filters">
        <form className="toolbar" onSubmit={handleSearchSubmit}>
          <div className="field toolbar-grow">
            <label htmlFor="member-search">Search Members</label>
            <input
              id="member-search"
              type="search"
              placeholder="Name, ID number, email, or phone…"
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
            />
          </div>

          <div className="field toolbar-filter">
            <label htmlFor="member-category-filter">Category</label>
            <select
              id="member-category-filter"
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
            <label htmlFor="member-status-filter">Status</label>
            <select
              id="member-status-filter"
              value={statusFilter}
              onChange={(e) => {
                setStatusFilter(e.target.value);
                setPage(1);
              }}
            >
              <option value="">All Statuses</option>
              <option value="Active">Active</option>
              <option value="Suspended">Suspended</option>
              <option value="Inactive">Inactive</option>
            </select>
          </div>

          <div className="page-actions">
            <button type="submit" className="btn btn-primary btn-sm" style={{ minHeight: 40 }}>
              Search
            </button>
            {hasActiveFilters && (
              <button
                type="button"
                className="btn btn-secondary btn-sm"
                style={{ minHeight: 40 }}
                onClick={handleClearFilters}
              >
                Clear
              </button>
            )}
          </div>
        </form>
      </section>

      {error && (
        <div className="alert alert-danger" role="alert">
          {error}{' '}
          <button type="button" className="btn-link" onClick={() => void loadMembers()}>
            Retry
          </button>
        </div>
      )}

      <section className="table-card" aria-label="Registered members list">
        {loading ? (
          <div className="empty-state">
            <div className="spinner" style={{ margin: '0 auto 0.75rem' }} />
            <p>Loading members…</p>
          </div>
        ) : !result || result.items.length === 0 ? (
          <div className="empty-state">
            <h3>No members found</h3>
            <p>
              {hasActiveFilters
                ? 'Try adjusting your search or filter criteria.'
                : 'Register your first library member to get started.'}
            </p>
          </div>
        ) : (
          <>
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th>ID Number</th>
                    <th>Full Name</th>
                    <th>Category</th>
                    <th>Contact</th>
                    <th>Status</th>
                    <th>Registered</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {result.items.map((member) => (
                    <tr key={member.memberId}>
                      <td>
                        <div className="cell-mono cell-primary">{member.idNumber}</div>
                        <div className="cell-secondary">{member.idType}</div>
                      </td>
                      <td>
                        <Link to={`/members/${member.memberId}`} className="cell-primary">
                          {member.fullName}
                        </Link>
                      </td>
                      <td>{member.memberCategoryName}</td>
                      <td>
                        <div>{member.email}</div>
                        <div className="cell-secondary">{member.phone}</div>
                      </td>
                      <td>
                        <StatusPill value={member.status} />
                      </td>
                      <td>{formatDate(member.registeredAt)}</td>
                      <td>
                        <div className="cell-actions">
                          <Link
                            to={`/members/${member.memberId}`}
                            className="btn btn-secondary btn-sm"
                          >
                            View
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

      <RegisterMemberModal
        open={registerOpen}
        categories={categories}
        onClose={() => setRegisterOpen(false)}
        onSuccess={handleRegistered}
      />
    </>
  );
}
