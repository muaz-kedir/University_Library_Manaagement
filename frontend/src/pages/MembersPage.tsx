import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { EditMemberModal } from '../components/members/EditMemberModal';
import {
  MemberStatusModal,
  type MemberStatusAction,
} from '../components/members/MemberStatusModal';
import { RegisterMemberModal } from '../components/members/RegisterMemberModal';
import { useAuth } from '../hooks/useAuth';
import { memberService } from '../services/memberService';
import { ApiError } from '../types/auth';
import type {
  MemberCategory,
  MemberDetail,
  MemberSummary,
  PagedResult,
} from '../types/library';
import './members-page.css';

const PAGE_SIZE = 10;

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

function formatIdTypeLabel(idType: MemberSummary['idType']): string {
  return idType === 'University' ? 'University ID' : 'National ID';
}

function statusClassName(status: MemberSummary['status']): string {
  if (status === 'Active') return 'is-active';
  if (status === 'Suspended') return 'is-suspended';
  return 'is-inactive';
}

function buildPageNumbers(current: number, total: number): Array<number | 'ellipsis'> {
  if (total <= 5) {
    return Array.from({ length: total }, (_, idx) => idx + 1);
  }
  const pages: Array<number | 'ellipsis'> = [1];
  const start = Math.max(2, current - 1);
  const end = Math.min(total - 1, current + 1);
  if (start > 2) pages.push('ellipsis');
  for (let i = start; i <= end; i += 1) pages.push(i);
  if (end < total - 1) pages.push('ellipsis');
  pages.push(total);
  return pages;
}

export function MembersPage() {
  const { user } = useAuth();
  const navigate = useNavigate();
  const isManager = user?.role === 'Manager';

  const [categories, setCategories] = useState<MemberCategory[]>([]);
  const [searchInput, setSearchInput] = useState('');
  const [appliedSearch, setAppliedSearch] = useState('');
  const [page, setPage] = useState(1);

  const [result, setResult] = useState<PagedResult<MemberSummary> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const [registerOpen, setRegisterOpen] = useState(false);
  const [busyMemberId, setBusyMemberId] = useState<number | null>(null);
  const [editMember, setEditMember] = useState<MemberDetail | null>(null);
  const [statusTarget, setStatusTarget] = useState<{
    member: MemberDetail;
    action: MemberStatusAction;
  } | null>(null);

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
  }, [appliedSearch, page]);

  useEffect(() => {
    void loadMembers();
  }, [loadMembers]);

  const handleSearchSubmit = (event: FormEvent) => {
    event.preventDefault();
    setPage(1);
    setAppliedSearch(searchInput.trim());
  };

  const handleClearSearch = () => {
    setSearchInput('');
    setAppliedSearch('');
    setPage(1);
  };

  const handleRegistered = (created: MemberDetail) => {
    setRegisterOpen(false);
    navigate(`/members/${created.memberId}`, {
      state: { flash: `Registered ${created.fullName} (${created.idNumber}).` },
    });
  };

  const openEditModal = async (memberId: number) => {
    setBusyMemberId(memberId);
    setError(null);
    setNotice(null);
    try {
      const detail = await memberService.getById(memberId);
      setEditMember(detail);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not load member details.');
    } finally {
      setBusyMemberId(null);
    }
  };

  const openStatusModal = async (memberId: number, action: MemberStatusAction) => {
    setBusyMemberId(memberId);
    setError(null);
    setNotice(null);
    try {
      const detail = await memberService.getById(memberId);
      setStatusTarget({ member: detail, action });
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not load member details.');
    } finally {
      setBusyMemberId(null);
    }
  };

  const handleEdited = (updated: MemberDetail) => {
    setEditMember(null);
    setNotice(`Updated member details for ${updated.fullName}.`);
    void loadMembers();
  };

  const handleStatusUpdated = (updated: MemberDetail, action: MemberStatusAction) => {
    setStatusTarget(null);
    const label =
      action === 'suspend'
        ? `Suspended ${updated.fullName}.`
        : action === 'lift-suspension'
          ? `Restored ${updated.fullName} to Active status.`
          : action === 'reactivate'
            ? `Reactivated ${updated.fullName}.`
            : `Deactivated ${updated.fullName}.`;
    setNotice(label);
    void loadMembers();
  };

  const items = result?.items ?? [];
  const totalCount = result?.totalCount ?? 0;
  const totalPages = result?.totalPages ?? 0;
  const rangeStart = totalCount === 0 || items.length === 0 ? 0 : (page - 1) * PAGE_SIZE + 1;
  const rangeEnd = totalCount === 0 || items.length === 0 ? 0 : rangeStart + items.length - 1;
  const pageNumbers = buildPageNumbers(page, Math.max(1, totalPages));

  return (
    <div className="mb-page">
      <header className="mb-header">
        <div className="mb-header-copy">
          <nav className="mb-breadcrumb" aria-label="Breadcrumb">
            <Link to="/dashboard" className="mb-breadcrumb-link">
              Workspace
            </Link>
            <span className="mb-breadcrumb-sep" aria-hidden="true">&rsaquo;</span>
            <span className="mb-breadcrumb-current">Member list</span>
          </nav>
          <h1>Members</h1>
          <p>Search member records and manage membership information.</p>
        </div>

        <button
          type="button"
          className="mb-btn-primary"
          onClick={() => setRegisterOpen(true)}
        >
          Register member
        </button>
      </header>

      {error && (
        <div className="alert alert-danger" role="alert">
          {error}{' '}
          <button type="button" className="btn-link" onClick={() => void loadMembers()}>
            Retry
          </button>
        </div>
      )}

      {notice && (
        <div className="alert alert-success" role="status">
          {notice}
        </div>
      )}

      <section className="mb-card" aria-label="Registered members list">
        <form className="mb-search-bar" onSubmit={handleSearchSubmit}>
          <label htmlFor="member-search" className="mb-search-label">
            Search members
          </label>
          <div className="mb-search-row">
            <div className="mb-search-wrap">
              <span className="mb-search-icon">
                <SearchIcon />
              </span>
              <input
                id="member-search"
                type="search"
                className="mb-search-input"
                placeholder="Search by name or University/National ID"
                value={searchInput}
                onChange={(e) => setSearchInput(e.target.value)}
              />
            </div>

            <button type="submit" className="mb-btn-sage">
              Search
            </button>

            {appliedSearch && (
              <button
                type="button"
                className="mb-clear-btn"
                onClick={handleClearSearch}
              >
                Clear
              </button>
            )}
          </div>
        </form>

        {loading ? (
          <div className="mb-empty-state">
            <div className="spinner" style={{ margin: '0 auto 0.75rem' }} />
            <p>Loading members…</p>
          </div>
        ) : items.length === 0 ? (
          <div className="mb-empty-state">
            <h3>No members found</h3>
            <p>
              {appliedSearch
                ? 'Try adjusting your search query.'
                : 'Register your first library member to get started.'}
            </p>
          </div>
        ) : (
          <div className="mb-table-scroll">
            <table className="mb-table">
              <thead>
                <tr>
                  <th>Member name</th>
                  <th>University / National ID</th>
                  <th>Category</th>
                  <th>Contact</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {items.map((member) => {
                  const isBusy = busyMemberId === member.memberId;

                  return (
                    <tr key={member.memberId}>
                      <td>
                        <Link to={`/members/${member.memberId}`} className="mb-name-link">
                          {member.fullName}
                        </Link>
                      </td>
                      <td>
                        <div className="mb-id-primary">{member.idNumber}</div>
                        <div className="mb-cell-sub">{formatIdTypeLabel(member.idType)}</div>
                      </td>
                      <td>{member.memberCategoryName}</td>
                      <td>
                        <div className="mb-contact-email">{member.email}</div>
                        <div className="mb-cell-sub">{member.phone}</div>
                      </td>
                      <td>
                        <span className={`mb-status ${statusClassName(member.status)}`}>
                          <span className="mb-status-dot" aria-hidden="true" />
                          <span>{member.status}</span>
                        </span>
                      </td>
                      <td className="mb-actions-cell">
                        <div className="mb-actions-group">
                          <Link
                            to={`/members/${member.memberId}`}
                            className="mb-action-link"
                          >
                            View
                          </Link>
                          <button
                            type="button"
                            className="mb-action-link"
                            disabled={isBusy}
                            onClick={() => { void openEditModal(member.memberId); }}
                          >
                            Edit
                          </button>
                          <span className="mb-action-status">
                            {member.status === 'Active' ? (
                              <button
                                type="button"
                                className="mb-action-link"
                                disabled={isBusy}
                                onClick={() => { void openStatusModal(member.memberId, 'suspend'); }}
                              >
                                Suspend
                              </button>
                            ) : member.status === 'Suspended' ? (
                              <button
                                type="button"
                                className="mb-action-link"
                                disabled={isBusy}
                                onClick={() => {
                                  void openStatusModal(member.memberId, 'lift-suspension');
                                }}
                              >
                                Restore
                              </button>
                            ) : isManager ? (
                              <button
                                type="button"
                                className="mb-action-link"
                                disabled={isBusy}
                                onClick={() => { void openStatusModal(member.memberId, 'reactivate'); }}
                              >
                                Reactivate
                              </button>
                            ) : null}
                          </span>
                        </div>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}

        <footer className="mb-table-footer">
          <span className="mb-showing-text">
            {totalCount === 0
              ? 'Showing 0 members'
              : `Showing ${rangeStart}–${rangeEnd} of ${totalCount} ${totalCount === 1 ? 'member' : 'members'}`}
          </span>

          {totalCount > 0 && (
            <div className="mb-pager" aria-label="Pagination">
              <button
                type="button"
                className="mb-page-btn"
                aria-label="Previous page"
                disabled={page <= 1 || loading}
                onClick={() => setPage((value) => Math.max(1, value - 1))}
              >
                &lsaquo;
              </button>
              {pageNumbers.map((entry, idx) =>
                entry === 'ellipsis' ? (
                  <span key={`e-${idx}`} className="mb-page-ellipsis" aria-hidden="true">
                    &hellip;
                  </span>
                ) : (
                  <button
                    key={entry}
                    type="button"
                    className={`mb-page-btn${entry === page ? ' is-active' : ''}`}
                    aria-current={entry === page ? 'page' : undefined}
                    disabled={loading}
                    onClick={() => setPage(entry)}
                  >
                    {entry}
                  </button>
                ),
              )}
              <button
                type="button"
                className="mb-page-btn"
                aria-label="Next page"
                disabled={page >= Math.max(1, totalPages) || loading}
                onClick={() => setPage((value) => value + 1)}
              >
                &rsaquo;
              </button>
            </div>
          )}
        </footer>
      </section>

      <RegisterMemberModal
        open={registerOpen}
        categories={categories}
        onClose={() => setRegisterOpen(false)}
        onSuccess={handleRegistered}
      />

      {editMember && (
        <EditMemberModal
          open={Boolean(editMember)}
          member={editMember}
          categories={categories}
          onClose={() => setEditMember(null)}
          onSuccess={handleEdited}
        />
      )}

      {statusTarget && (
        <MemberStatusModal
          open={Boolean(statusTarget)}
          action={statusTarget.action}
          member={statusTarget.member}
          onClose={() => setStatusTarget(null)}
          onSuccess={handleStatusUpdated}
        />
      )}
    </div>
  );
}
