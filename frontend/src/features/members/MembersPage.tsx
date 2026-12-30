import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { ApiError } from '../../types/auth';
import { useAuth } from '../../hooks/useAuth';
import type {
  IdentityType,
  MemberCategoryOption,
  MemberDetail,
  MemberStatus,
  MemberStatusHistory,
  MemberSummary,
} from './memberTypes';
import { memberService } from './memberService';
import '../catalog/feature-pages.css';

const PAGE_SIZE = 10;
const STATUSES: MemberStatus[] = ['Active', 'Suspended', 'Inactive'];

function messageFor(error: unknown): string {
  return error instanceof ApiError ? error.message : 'The request could not be completed. Try again.';
}

function MemberForm({
  initial,
  categories,
  saving,
  onCancel,
  onSubmit,
}: {
  initial?: MemberDetail;
  categories: MemberCategoryOption[];
  saving: boolean;
  onCancel: () => void;
  onSubmit: (payload: {
    idType?: IdentityType;
    idNumber?: string;
    fullName: string;
    memberCategoryId: number;
    email: string;
    phone: string;
  }) => Promise<void>;
}) {
  const [idType, setIdType] = useState<IdentityType>(initial?.idType ?? 'University');
  const [idNumber, setIdNumber] = useState(initial?.idNumber ?? '');
  const [fullName, setFullName] = useState(initial?.fullName ?? '');
  const [memberCategoryId, setMemberCategoryId] = useState(String(initial?.memberCategoryId ?? ''));
  const [email, setEmail] = useState(initial?.email ?? '');
  const [phone, setPhone] = useState(initial?.phone ?? '');
  const [fieldError, setFieldError] = useState('');
  const eligibleCategories = initial ? categories.filter((item) => item.idType === initial.idType) : categories;
  const selectedCategory = categories.find((item) => item.memberCategoryId === Number(memberCategoryId));

  const submit = (event: FormEvent) => {
    event.preventDefault();
    if (!initial && !idNumber.trim()) return setFieldError('Identity number is required.');
    if (!fullName.trim()) return setFieldError('Full name is required.');
    if (fullName.trim().length > 100) return setFieldError('Full name must not exceed 100 characters.');
    if (!memberCategoryId) return setFieldError('Select a member category.');
    if (!email.trim()) return setFieldError('Email is required.');
    if (email.length > 150 || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) return setFieldError('Enter a valid email address of at most 150 characters.');
    if (!phone.trim() || phone.length > 20) return setFieldError('Phone is required and must not exceed 20 characters.');
    if (!initial && selectedCategory && selectedCategory.idType !== idType) return setFieldError('Identity type must match the selected category.');
    setFieldError('');
    void onSubmit({
      ...(initial ? {} : { idType, idNumber: idNumber.trim() }),
      fullName: fullName.trim(),
      memberCategoryId: Number(memberCategoryId),
      email: email.trim(),
      phone: phone.trim(),
    });
  };

  return <section className="card form-card"><div className="section-heading"><div><h2>{initial ? 'Edit member' : 'Register member'}</h2><p>{initial ? 'Identity type and ID number are immutable after registration.' : 'Members are staff-managed records and do not sign in.'}</p></div></div>
    <form className="form-grid" onSubmit={submit} noValidate>
      {!initial && <><div className="field"><label htmlFor="member-id-type">Identity type *</label><select id="member-id-type" value={idType} onChange={(event) => { const nextType = event.target.value as IdentityType; setIdType(nextType); const first = categories.find((category) => category.idType === nextType); setMemberCategoryId(first ? String(first.memberCategoryId) : ''); }}><option value="University">University</option><option value="National">National</option></select></div>
        <div className="field"><label htmlFor="member-id-number">Identity number *</label><input id="member-id-number" maxLength={30} value={idNumber} onChange={(event) => setIdNumber(event.target.value)} /></div></>}
      {initial && <div className="field"><label>Identity</label><input value={`${initial.idType} · ${initial.idNumber}`} readOnly /></div>}
      <div className="field"><label htmlFor="member-full-name">Full name *</label><input id="member-full-name" maxLength={100} value={fullName} onChange={(event) => setFullName(event.target.value)} /></div>
      <div className="field"><label htmlFor="member-category">Member category *</label><select id="member-category" value={memberCategoryId} onChange={(event) => setMemberCategoryId(event.target.value)}><option value="">Select category</option>{eligibleCategories.map((category) => <option key={category.memberCategoryId} value={category.memberCategoryId}>{category.categoryName} ({category.idType})</option>)}</select>{eligibleCategories.length === 0 && <span className="field-error">No category is available for this identity type.</span>}</div>
      <div className="field"><label htmlFor="member-email">Email *</label><input id="member-email" type="email" maxLength={150} value={email} onChange={(event) => setEmail(event.target.value)} /></div>
      <div className="field"><label htmlFor="member-phone">Phone *</label><input id="member-phone" maxLength={20} value={phone} onChange={(event) => setPhone(event.target.value)} /></div>
      {fieldError && <div className="field-wide field-error" role="alert">{fieldError}</div>}
      <div className="feature-actions field-wide"><button className="btn btn-primary" type="submit" disabled={saving || categories.length === 0}>{saving ? 'Saving…' : initial ? 'Save member details' : 'Register member'}</button><button className="btn btn-secondary" type="button" onClick={onCancel} disabled={saving}>Cancel</button></div>
    </form>
  </section>;
}

export function MembersPage() {
  const { user } = useAuth();
  const isManager = user?.role === 'Manager';
  const [members, setMembers] = useState<MemberSummary[]>([]);
  const [categories, setCategories] = useState<MemberCategoryOption[]>([]);
  const [query, setQuery] = useState({ search: '', memberCategoryId: '', status: '' });
  const [appliedQuery, setAppliedQuery] = useState(query);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(0);
  const [selected, setSelected] = useState<MemberDetail | null>(null);
  const [history, setHistory] = useState<MemberStatusHistory[]>([]);
  const [formMode, setFormMode] = useState<'create' | 'edit' | null>(null);
  const [statusReason, setStatusReason] = useState('');
  const [statusAction, setStatusAction] = useState<'suspend' | 'lift-suspension' | 'deactivate' | 'reactivate' | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  useEffect(() => {
    let active = true;
    memberService.categories().then((result) => { if (active) setCategories(result); }).catch((requestError) => { if (active) setError(messageFor(requestError)); });
    return () => { active = false; };
  }, []);

  const load = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const result = await memberService.list({
        search: appliedQuery.search || undefined,
        memberCategoryId: appliedQuery.memberCategoryId ? Number(appliedQuery.memberCategoryId) : undefined,
        status: appliedQuery.status || undefined,
        page,
        pageSize: PAGE_SIZE,
      });
      setMembers(result.items);
      setTotalPages(result.totalPages);
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setLoading(false);
    }
  }, [appliedQuery, page]);

  useEffect(() => { void load(); }, [load]);

  const openDetails = async (id: number) => {
    setError('');
    setSuccess('');
    try {
      const [detail, audit] = await Promise.all([memberService.get(id), memberService.history(id)]);
      setSelected(detail);
      setHistory(audit);
      setFormMode(null);
    } catch (requestError) {
      setError(messageFor(requestError));
    }
  };

  const saveMember = async (payload: {
    idType?: IdentityType;
    idNumber?: string;
    fullName: string;
    memberCategoryId: number;
    email: string;
    phone: string;
  }) => {
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      if (formMode === 'edit' && selected) {
        setSelected(await memberService.update(selected.memberId, {
          fullName: payload.fullName,
          memberCategoryId: payload.memberCategoryId,
          email: payload.email,
          phone: payload.phone,
        }));
        setSuccess('Member details updated.');
      } else if (payload.idType && payload.idNumber) {
        const created = await memberService.register({
          idType: payload.idType,
          idNumber: payload.idNumber,
          fullName: payload.fullName,
          memberCategoryId: payload.memberCategoryId,
          email: payload.email,
          phone: payload.phone,
        });
        setSelected(created);
        setSuccess('Member registered as Active.');
      }
      setFormMode(null);
      await load();
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  };

  const submitStatusChange = async (event: FormEvent) => {
    event.preventDefault();
    if (!selected || !statusAction) return;
    if (!statusReason.trim()) {
      setError('A reason is required for every member status change.');
      return;
    }
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      const updated = await memberService.setStatus(selected.memberId, statusAction, statusReason.trim());
      setSelected(updated);
      setHistory(await memberService.history(selected.memberId));
      setSuccess(`Member status changed to ${updated.status}.`);
      setStatusAction(null);
      setStatusReason('');
      await load();
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  };

  const statusActionLabel: Record<NonNullable<typeof statusAction>, string> = {
    suspend: 'Suspend',
    'lift-suspension': 'Lift suspension',
    deactivate: 'Deactivate',
    reactivate: 'Reactivate',
  };

  return <div className="feature-page">
    <header className="page-header feature-page-header"><div><p className="eyebrow">Task 21 · Staff operations</p><h1>Members</h1><p>Register and maintain member records, status, and audit history.</p></div><button type="button" className="btn btn-primary" onClick={() => { setFormMode('create'); setSelected(null); setError(''); }}>Register member</button></header>
    {error && <div className="alert alert-danger" role="alert">{error}</div>}
    {success && <div className="alert alert-success" role="status">{success}</div>}
    {formMode && <MemberForm key={`${formMode}-${selected?.memberId ?? 'new'}`} initial={formMode === 'edit' ? selected ?? undefined : undefined} categories={categories} saving={saving} onCancel={() => setFormMode(null)} onSubmit={saveMember} />}
    <section className="card"><div className="section-heading"><div><h2>Member directory</h2><p>Filter results using server-side search, category and status.</p></div><span className="pill pill-neutral">{members.length} on this page</span></div>
      <form className="filter-grid member-filter-grid" onSubmit={(event) => { event.preventDefault(); setPage(1); setAppliedQuery(query); }}>
        <div className="field"><label htmlFor="member-search">Search members</label><input id="member-search" value={query.search} onChange={(event) => setQuery({ ...query, search: event.target.value })} placeholder="Name, ID, email, phone" /></div>
        <div className="field"><label htmlFor="member-category-filter">Category</label><select id="member-category-filter" value={query.memberCategoryId} onChange={(event) => setQuery({ ...query, memberCategoryId: event.target.value })}><option value="">All categories</option>{categories.map((category) => <option key={category.memberCategoryId} value={category.memberCategoryId}>{category.categoryName}</option>)}</select></div>
        <div className="field"><label htmlFor="member-status-filter">Status</label><select id="member-status-filter" value={query.status} onChange={(event) => setQuery({ ...query, status: event.target.value })}><option value="">All statuses</option>{STATUSES.map((status) => <option key={status} value={status}>{status}</option>)}</select></div>
        <button type="submit" className="btn btn-primary filter-submit">Apply filters</button>
      </form>
      {loading ? <div className="inline-loading" role="status">Loading members…</div> : members.length === 0 ? <div className="empty-state"><h3>No members found</h3><p>Try another search or register a member.</p></div> : <div className="table-scroll"><table className="data-table"><thead><tr><th>Member</th><th>Identity</th><th>Category</th><th>Status</th><th>Registered</th><th></th></tr></thead><tbody>{members.map((member) => <tr key={member.memberId}><td>{member.fullName}<span className="table-subtext">{member.email} · {member.phone}</span></td><td>{member.idType}<span className="table-subtext">{member.idNumber}</span></td><td>{member.memberCategoryName}</td><td><span className={`pill ${member.status === 'Active' ? 'pill-success' : member.status === 'Suspended' ? 'pill-warning' : 'pill-neutral'}`}>{member.status}</span></td><td>{new Date(member.registeredAt).toLocaleDateString()}</td><td><button type="button" className="btn btn-secondary btn-small" onClick={() => void openDetails(member.memberId)}>Details</button></td></tr>)}</tbody></table></div>}
      {totalPages > 1 && <div className="pagination"><button className="btn btn-secondary btn-small" type="button" disabled={page <= 1} onClick={() => setPage((value) => value - 1)}>Previous</button><span>Page {page} of {totalPages}</span><button className="btn btn-secondary btn-small" type="button" disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)}>Next</button></div>}
    </section>
    {selected && !formMode && <section className="card detail-card" aria-label="Member details"><div className="section-heading"><div><p className="eyebrow">Member #{selected.memberId}</p><h2>{selected.fullName}</h2><p>{selected.idType} · {selected.idNumber}</p></div><button type="button" className="icon-button" aria-label="Close member details" onClick={() => setSelected(null)}>Close</button></div>
      <dl className="detail-grid"><div><dt>Category</dt><dd>{selected.memberCategoryName} ({selected.categoryIdType})</dd></div><div><dt>Email</dt><dd>{selected.email}</dd></div><div><dt>Phone</dt><dd>{selected.phone}</dd></div><div><dt>Status</dt><dd><span className={`pill ${selected.status === 'Active' ? 'pill-success' : selected.status === 'Suspended' ? 'pill-warning' : 'pill-neutral'}`}>{selected.status}</span></dd></div><div><dt>Open loans</dt><dd>{selected.openLoansCount}</dd></div><div><dt>Registered</dt><dd>{new Date(selected.registeredAt).toLocaleString()}</dd></div></dl>
      <div className="feature-actions detail-actions"><button type="button" className="btn btn-secondary" onClick={() => setFormMode('edit')}>Edit details</button>{selected.status === 'Active' && <button type="button" className="btn btn-secondary" onClick={() => setStatusAction('suspend')}>Suspend</button>}{selected.status === 'Suspended' && <button type="button" className="btn btn-secondary" onClick={() => setStatusAction('lift-suspension')}>Lift suspension</button>}{isManager && selected.status !== 'Inactive' && <button type="button" className="btn btn-danger" onClick={() => setStatusAction('deactivate')}>Deactivate</button>}{isManager && selected.status === 'Inactive' && <button type="button" className="btn btn-primary" onClick={() => setStatusAction('reactivate')}>Reactivate</button>}</div>
      {statusAction && <form className="status-reason-form" onSubmit={submitStatusChange}><div className="field"><label htmlFor="member-status-reason">{statusActionLabel[statusAction]} reason *</label><textarea id="member-status-reason" maxLength={300} rows={3} value={statusReason} onChange={(event) => setStatusReason(event.target.value)} /></div><div className="feature-actions"><button className="btn btn-primary" type="submit" disabled={saving}>{saving ? 'Updating…' : `Confirm ${statusActionLabel[statusAction].toLowerCase()}`}</button><button className="btn btn-secondary" type="button" onClick={() => setStatusAction(null)}>Cancel</button></div><p className="field-hint">The backend blocks suspending or deactivating members with unreturned loans and records each successful transition in history.</p></form>}
      <div className="member-history"><h3>Status history</h3>{history.length === 0 ? <p className="field-hint">No status changes recorded.</p> : <div className="table-scroll"><table className="data-table"><thead><tr><th>Change</th><th>Reason</th><th>Changed by</th><th>Date</th></tr></thead><tbody>{history.map((entry) => <tr key={entry.historyId}><td>{entry.oldStatus} → {entry.newStatus}</td><td>{entry.reason}</td><td>{entry.changedByName}</td><td>{new Date(entry.changedAt).toLocaleString()}</td></tr>)}</tbody></table></div>}</div>
    </section>}
  </div>;
}
