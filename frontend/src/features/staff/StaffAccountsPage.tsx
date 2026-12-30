import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react';
import { ApiError } from '../../types/auth';
import type { StaffAccount, StaffRoleName } from './staffTypes';
import { staffService } from './staffService';
import '../catalog/feature-pages.css';

const PAGE_SIZE = 10;

function apiMessage(error: unknown): string {
  return error instanceof ApiError ? error.message : 'The request could not be completed. Try again.';
}

function StaffForm({
  initial,
  isEdit,
  saving,
  onCancel,
  onSubmit,
}: {
  initial?: StaffAccount;
  isEdit: boolean;
  saving: boolean;
  onCancel: () => void;
  onSubmit: (event: FormEvent<HTMLFormElement>, values: {
    fullName: string;
    username: string;
    email: string;
    password: string;
    role: StaffRoleName;
  }) => void;
}) {
  const [fullName, setFullName] = useState(initial?.fullName ?? '');
  const [username, setUsername] = useState(initial?.username ?? '');
  const [email, setEmail] = useState(initial?.email ?? '');
  const [password, setPassword] = useState('');
  const [role, setRole] = useState<StaffRoleName>(initial?.role ?? 'Assistant');
  const [errors, setErrors] = useState<Record<string, string>>({});

  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const next: Record<string, string> = {};
    if (!fullName.trim()) next.FullName = 'Full name is required.';
    if (!isEdit && !username.trim()) next.Username = 'Username is required.';
    if (!email.trim()) next.Email = 'Email is required.';
    if (!isEdit && password.length < 8) next.Password = 'Password must contain at least 8 characters.';
    if (!isEdit && password.length > 128) next.Password = 'Password must not exceed 128 characters.';
    setErrors(next);
    if (Object.keys(next).length === 0) {
      onSubmit(event, { fullName: fullName.trim(), username: username.trim(), email: email.trim(), password, role });
    }
  };

  return (
    <section className="card form-card">
      <div className="section-heading">
        <div><h2>{isEdit ? 'Edit staff account' : 'Register staff account'}</h2><p>{isEdit ? 'Username and role changes are managed separately.' : 'Create an account using one of the two approved roles.'}</p></div>
      </div>
      <form className="form-grid form-grid-narrow" onSubmit={submit} noValidate>
        <div className="field">
          <label htmlFor="staff-full-name">Full name *</label>
          <input id="staff-full-name" maxLength={100} value={fullName} onChange={(event) => setFullName(event.target.value)} aria-invalid={Boolean(errors.FullName)} />
          {errors.FullName && <span className="field-error">{errors.FullName}</span>}
        </div>
        <div className="field">
          <label htmlFor="staff-email">Email *</label>
          <input id="staff-email" type="email" maxLength={150} value={email} onChange={(event) => setEmail(event.target.value)} aria-invalid={Boolean(errors.Email)} />
          {errors.Email && <span className="field-error">{errors.Email}</span>}
        </div>
        {!isEdit && <>
          <div className="field">
            <label htmlFor="staff-username">Username *</label>
            <input id="staff-username" maxLength={50} autoComplete="off" value={username} onChange={(event) => setUsername(event.target.value)} aria-invalid={Boolean(errors.Username)} />
            {errors.Username && <span className="field-error">{errors.Username}</span>}
          </div>
          <div className="field">
            <label htmlFor="staff-password">Initial password *</label>
            <input id="staff-password" type="password" autoComplete="new-password" value={password} onChange={(event) => setPassword(event.target.value)} aria-invalid={Boolean(errors.Password)} />
            {errors.Password && <span className="field-error">{errors.Password}</span>}
            <span className="field-hint">The backend enforces the password policy and stores only a password hash.</span>
          </div>
          <div className="field">
            <label htmlFor="staff-role">Role *</label>
            <select id="staff-role" value={role} onChange={(event) => setRole(event.target.value as StaffRoleName)}>
              <option value="Assistant">Library Assistant</option>
              <option value="Manager">Library Manager</option>
            </select>
          </div>
        </>}
        <div className="feature-actions field-wide">
          <button type="submit" className="btn btn-primary" disabled={saving}>{saving ? 'Saving…' : isEdit ? 'Save profile' : 'Create staff account'}</button>
          <button type="button" className="btn btn-secondary" onClick={onCancel} disabled={saving}>Cancel</button>
        </div>
      </form>
    </section>
  );
}

export function StaffAccountsPage() {
  const [items, setItems] = useState<StaffAccount[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(0);
  const [search, setSearch] = useState('');
  const [roleFilter, setRoleFilter] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [selected, setSelected] = useState<StaffAccount | null>(null);
  const [formMode, setFormMode] = useState<'create' | 'edit' | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const load = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const result = await staffService.list(page, PAGE_SIZE);
      setItems(result.items);
      setTotalPages(result.totalPages);
      setSelected((current) => current ? result.items.find((staff) => staff.staffId === current.staffId) ?? current : null);
    } catch (requestError) {
      setError(apiMessage(requestError));
    } finally {
      setLoading(false);
    }
  }, [page]);

  useEffect(() => { void load(); }, [load]);

  const visible = useMemo(() => items.filter((staff) => {
    const text = `${staff.fullName} ${staff.username} ${staff.email}`.toLowerCase();
    return (!search || text.includes(search.toLowerCase())) &&
      (!roleFilter || staff.role === roleFilter) &&
      (!statusFilter || staff.accountStatus === statusFilter);
  }), [items, search, roleFilter, statusFilter]);

  const openDetails = async (id: number) => {
    setError('');
    try {
      setSelected(await staffService.get(id));
      setFormMode(null);
    } catch (requestError) {
      setError(apiMessage(requestError));
    }
  };

  const save = async (event: FormEvent<HTMLFormElement>, values: {
    fullName: string;
    username: string;
    email: string;
    password: string;
    role: StaffRoleName;
  }) => {
    event.preventDefault();
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      if (formMode === 'edit' && selected) {
        setSelected(await staffService.update(selected.staffId, { fullName: values.fullName, email: values.email }));
        setSuccess('Staff profile updated.');
      } else {
        const created = await staffService.create(values);
        setSelected(created);
        setPage(1);
        setSuccess('Staff account created.');
      }
      setFormMode(null);
      await load();
    } catch (requestError) {
      setError(apiMessage(requestError));
    } finally {
      setSaving(false);
    }
  };

  const changeRole = async (role: StaffRoleName) => {
    if (!selected || role === selected.role) return;
    if (!window.confirm(`Change ${selected.fullName}'s role to ${role}?`)) return;
    setError('');
    setSuccess('');
    try {
      setSelected(await staffService.changeRole(selected.staffId, { role }));
      setSuccess('Staff role updated.');
      await load();
    } catch (requestError) {
      setError(apiMessage(requestError));
    }
  };

  const setAccountStatus = async (active: boolean) => {
    if (!selected) return;
    const verb = active ? 'activate' : 'deactivate';
    if (!window.confirm(`${verb[0].toUpperCase()}${verb.slice(1)} ${selected.fullName}'s account?`)) return;
    setError('');
    setSuccess('');
    try {
      setSelected(active ? await staffService.activate(selected.staffId) : await staffService.deactivate(selected.staffId));
      setSuccess(`Staff account ${active ? 'activated' : 'deactivated'}.`);
      await load();
    } catch (requestError) {
      setError(apiMessage(requestError));
    }
  };

  return (
    <div className="feature-page">
      <header className="page-header feature-page-header">
        <div><p className="eyebrow">Task 17 · Manager administration</p><h1>Staff accounts</h1><p>Manage staff profiles, roles, and account activation.</p></div>
        <button type="button" className="btn btn-primary" onClick={() => { setSelected(null); setFormMode('create'); setError(''); }}>Create staff account</button>
      </header>
      {error && <div className="alert alert-danger" role="alert">{error}</div>}
      {success && <div className="alert alert-success" role="status">{success}</div>}
      {formMode && <StaffForm key={`${formMode}-${selected?.staffId ?? 'new'}`} initial={selected ?? undefined} isEdit={formMode === 'edit'} saving={saving} onCancel={() => setFormMode(null)} onSubmit={save} />}
      <section className="card">
        <div className="section-heading"><div><h2>Staff directory</h2><p>Filters apply to the currently loaded server page; the API supports pagination only.</p></div><span className="pill pill-neutral">{visible.length} shown</span></div>
        <div className="filter-grid staff-filter-grid">
          <div className="field"><label htmlFor="staff-search">Search this page</label><input id="staff-search" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Name, username, email" /></div>
          <div className="field"><label htmlFor="staff-role-filter">Role</label><select id="staff-role-filter" value={roleFilter} onChange={(event) => setRoleFilter(event.target.value)}><option value="">All roles</option><option value="Manager">Manager</option><option value="Assistant">Assistant</option></select></div>
          <div className="field"><label htmlFor="staff-status-filter">Account status</label><select id="staff-status-filter" value={statusFilter} onChange={(event) => setStatusFilter(event.target.value)}><option value="">All statuses</option><option value="Active">Active</option><option value="Inactive">Inactive</option></select></div>
          <button type="button" className="btn btn-secondary filter-submit" onClick={() => void load()} disabled={loading}>Refresh</button>
        </div>
        {loading ? <div className="inline-loading" role="status">Loading staff accounts…</div> : visible.length === 0 ? (
          <div className="empty-state"><h3>No accounts on this page match</h3><p>Clear filters or move to another page.</p></div>
        ) : <div className="table-scroll"><table className="data-table">
          <thead><tr><th>Staff member</th><th>Username</th><th>Role</th><th>Status</th><th>Created</th><th><span className="sr-only">Actions</span></th></tr></thead>
          <tbody>{visible.map((staff) => <tr key={staff.staffId}>
            <td>{staff.fullName}<span className="table-subtext">{staff.email}</span></td><td>{staff.username}</td>
            <td><span className={`pill ${staff.role === 'Manager' ? 'pill-info' : 'pill-success'}`}>{staff.role}</span></td>
            <td><span className={`pill ${staff.accountStatus === 'Active' ? 'pill-success' : 'pill-neutral'}`}>{staff.accountStatus}</span></td>
            <td>{new Date(staff.createdAt).toLocaleDateString()}</td><td><button type="button" className="btn btn-secondary btn-small" onClick={() => void openDetails(staff.staffId)}>View</button></td>
          </tr>)}</tbody>
        </table></div>}
        {totalPages > 1 && <div className="pagination"><button type="button" className="btn btn-secondary btn-small" disabled={page <= 1} onClick={() => setPage((value) => value - 1)}>Previous</button><span>Page {page} of {totalPages}</span><button type="button" className="btn btn-secondary btn-small" disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)}>Next</button></div>}
      </section>
      {selected && !formMode && <section className="card detail-card" aria-label="Staff account details">
        <div className="section-heading"><div><p className="eyebrow">Staff #{selected.staffId}</p><h2>{selected.fullName}</h2><p>{selected.username} · {selected.email}</p></div><button type="button" className="icon-button" aria-label="Close staff details" onClick={() => setSelected(null)}>Close</button></div>
        <dl className="detail-grid"><div><dt>Role</dt><dd>{selected.role === 'Manager' ? 'Library Manager' : 'Library Assistant'}</dd></div><div><dt>Account status</dt><dd><span className={`pill ${selected.accountStatus === 'Active' ? 'pill-success' : 'pill-neutral'}`}>{selected.accountStatus}</span></dd></div><div><dt>Created</dt><dd>{new Date(selected.createdAt).toLocaleString()}</dd></div></dl>
        <div className="alert alert-info">Password hashes and credentials are never returned by the staff API. Deactivation and last-active-Manager protections are enforced by the server.</div>
        <div className="feature-actions detail-actions"><button type="button" className="btn btn-secondary" onClick={() => setFormMode('edit')}>Edit profile</button>
          <label className="staff-role-change">Change role <select aria-label="Change staff role" value={selected.role} onChange={(event) => void changeRole(event.target.value as StaffRoleName)}><option value="Manager">Manager</option><option value="Assistant">Assistant</option></select></label>
          {selected.accountStatus === 'Active' ? <button type="button" className="btn btn-danger" onClick={() => void setAccountStatus(false)}>Deactivate</button> : <button type="button" className="btn btn-primary" onClick={() => void setAccountStatus(true)}>Activate</button>}
        </div>
      </section>}
    </div>
  );
}
