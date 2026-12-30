import { useEffect, useMemo, useState, type FormEvent } from 'react';
import { ApiError } from '../../types/auth';
import { settingsService } from './settingsService';
import type {
  LibrarySettings,
  MemberCategoryRecord,
  MemberCategoryRequest,
  ResourceTypeRecord,
  SubjectCategoryRecord,
} from './settingsTypes';
import '../catalog/feature-pages.css';

type Section = 'library' | 'resource-types' | 'subjects' | 'member-categories';
type LookupRecord = ResourceTypeRecord | SubjectCategoryRecord | MemberCategoryRecord;

function messageFor(error: unknown): string {
  return error instanceof ApiError ? error.message : 'The request could not be completed. Try again.';
}

function LookupNameForm({
  kind,
  initialName,
  saving,
  onCancel,
  onSubmit,
}: {
  kind: 'resource-type' | 'subject';
  initialName: string;
  saving: boolean;
  onCancel: () => void;
  onSubmit: (name: string) => Promise<void>;
}) {
  const [name, setName] = useState(initialName);
  const [error, setError] = useState('');
  const label = kind === 'resource-type' ? 'Type name' : 'Subject name';
  const max = kind === 'resource-type' ? 50 : 80;
  return <form className="inline-edit-form" onSubmit={(event: FormEvent) => {
    event.preventDefault();
    if (!name.trim()) return setError(`${label} is required.`);
    if (name.trim().length > max) return setError(`${label} must not exceed ${max} characters.`);
    setError('');
    void onSubmit(name.trim());
  }}>
    <label className="sr-only" htmlFor="lookup-name">{label}</label>
    <input id="lookup-name" maxLength={max} value={name} onChange={(event) => setName(event.target.value)} aria-invalid={Boolean(error)} />
    {error && <span className="field-error">{error}</span>}
    <div className="feature-actions"><button type="submit" className="btn btn-primary btn-small" disabled={saving}>{saving ? 'Saving…' : 'Save'}</button><button type="button" className="btn btn-secondary btn-small" onClick={onCancel} disabled={saving}>Cancel</button></div>
  </form>;
}

function MemberCategoryForm({
  initial,
  saving,
  onCancel,
  onSubmit,
}: {
  initial?: MemberCategoryRecord;
  saving: boolean;
  onCancel: () => void;
  onSubmit: (request: MemberCategoryRequest) => Promise<void>;
}) {
  const [categoryName, setCategoryName] = useState(initial?.categoryName ?? '');
  const [idType, setIdType] = useState<'University' | 'National'>(initial?.idType ?? 'University');
  const [maxLoans, setMaxLoans] = useState(String(initial?.maxLoans ?? 1));
  const [loanDurationDays, setLoanDurationDays] = useState(String(initial?.loanDurationDays ?? 1));
  const [maxRenewals, setMaxRenewals] = useState(String(initial?.maxRenewals ?? 0));
  const [renewalAllowed, setRenewalAllowed] = useState(initial?.renewalAllowed ?? true);
  const [error, setError] = useState('');

  const submit = (event: FormEvent) => {
    event.preventDefault();
    const max = Number(maxLoans);
    const days = Number(loanDurationDays);
    const renewals = Number(maxRenewals);
    if (!categoryName.trim() || categoryName.trim().length > 50) return setError('Category name is required and must not exceed 50 characters.');
    if (!Number.isInteger(max) || max < 1) return setError('Maximum loans must be a whole number of at least 1.');
    if (!Number.isInteger(days) || days < 1) return setError('Loan duration must be a whole number of at least 1 day.');
    if (!Number.isInteger(renewals) || renewals < 0) return setError('Maximum renewals must be a non-negative whole number.');
    setError('');
    void onSubmit({ categoryName: categoryName.trim(), idType, maxLoans: max, loanDurationDays: days, maxRenewals: renewals, renewalAllowed });
  };

  return <form className="form-grid" onSubmit={submit}>
    <div className="field"><label htmlFor="member-category-name">Category name *</label><input id="member-category-name" maxLength={50} value={categoryName} onChange={(event) => setCategoryName(event.target.value)} /></div>
    <div className="field"><label htmlFor="member-category-id-type">Identity type *</label><select id="member-category-id-type" value={idType} onChange={(event) => setIdType(event.target.value as 'University' | 'National')}><option value="University">University</option><option value="National">National</option></select></div>
    <div className="field"><label htmlFor="member-category-loans">Maximum active loans *</label><input id="member-category-loans" type="number" min={1} step={1} value={maxLoans} onChange={(event) => setMaxLoans(event.target.value)} /></div>
    <div className="field"><label htmlFor="member-category-days">Loan duration (days) *</label><input id="member-category-days" type="number" min={1} step={1} value={loanDurationDays} onChange={(event) => setLoanDurationDays(event.target.value)} /></div>
    <div className="field"><label htmlFor="member-category-renewals">Maximum renewals *</label><input id="member-category-renewals" type="number" min={0} step={1} value={maxRenewals} onChange={(event) => setMaxRenewals(event.target.value)} /></div>
    <div className="field"><label htmlFor="member-category-renewal">Renewals allowed</label><select id="member-category-renewal" value={String(renewalAllowed)} onChange={(event) => setRenewalAllowed(event.target.value === 'true')}><option value="true">Yes</option><option value="false">No</option></select></div>
    {error && <div className="field-wide field-error" role="alert">{error}</div>}
    <div className="feature-actions field-wide"><button className="btn btn-primary" type="submit" disabled={saving}>{saving ? 'Saving…' : initial ? 'Save category' : 'Create category'}</button><button type="button" className="btn btn-secondary" onClick={onCancel} disabled={saving}>Cancel</button></div>
  </form>;
}

export function SettingsPage() {
  const [section, setSection] = useState<Section>('library');
  const [settings, setSettings] = useState<LibrarySettings | null>(null);
  const [hours, setHours] = useState('');
  const [resourceTypes, setResourceTypes] = useState<ResourceTypeRecord[]>([]);
  const [subjects, setSubjects] = useState<SubjectCategoryRecord[]>([]);
  const [memberCategories, setMemberCategories] = useState<MemberCategoryRecord[]>([]);
  const [search, setSearch] = useState('');
  const [includeInactive, setIncludeInactive] = useState(true);
  const [editing, setEditing] = useState<LookupRecord | null>(null);
  const [creating, setCreating] = useState(false);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const refresh = async () => {
    setLoading(true);
    setError('');
    try {
      const [current, types, categories, memberTypes] = await Promise.all([
        settingsService.getSettings(),
        settingsService.listResourceTypes(),
        settingsService.listSubjectCategories(),
        settingsService.listMemberCategories(),
      ]);
      setSettings(current);
      setHours(String(current.collectionPeriodHours));
      setResourceTypes(types);
      setSubjects(categories);
      setMemberCategories(memberTypes);
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { void refresh(); }, []);

  const filteredResourceTypes = useMemo(() => resourceTypes.filter((item) =>
    (includeInactive || item.isActive) && item.typeName.toLowerCase().includes(search.toLowerCase())), [resourceTypes, includeInactive, search]);
  const filteredSubjects = useMemo(() => subjects.filter((item) =>
    (includeInactive || item.isActive) && item.subjectName.toLowerCase().includes(search.toLowerCase())), [subjects, includeInactive, search]);
  const filteredMemberCategories = useMemo(() => memberCategories.filter((item) =>
    item.categoryName.toLowerCase().includes(search.toLowerCase())), [memberCategories, search]);

  const updateNameRecord = async (kind: 'resource-type' | 'subject', id: number | null, name: string) => {
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      if (kind === 'resource-type') {
        const saved = id === null ? await settingsService.createResourceType(name) : await settingsService.updateResourceType(id, name);
        setResourceTypes((current) => id === null ? [...current, saved] : current.map((item) => item.resourceTypeId === id ? saved : item));
      } else {
        const saved = id === null ? await settingsService.createSubjectCategory(name) : await settingsService.updateSubjectCategory(id, name);
        setSubjects((current) => id === null ? [...current, saved] : current.map((item) => item.subjectCategoryId === id ? saved : item));
      }
      setCreating(false);
      setEditing(null);
      setSuccess(`${kind === 'resource-type' ? 'Resource type' : 'Subject category'} saved.`);
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  };

  const toggleActive = async (record: ResourceTypeRecord | SubjectCategoryRecord, kind: 'resource-type' | 'subject') => {
    const currentlyActive = record.isActive;
    const action = currentlyActive ? 'deactivate' : 'activate';
    const name = 'typeName' in record ? record.typeName : record.subjectName;
    const recordId = kind === 'resource-type'
      ? ('resourceTypeId' in record ? record.resourceTypeId : null)
      : ('subjectCategoryId' in record ? record.subjectCategoryId : null);
    if (recordId === null) {
      setError('The selected lookup record does not match its type.');
      return;
    }
    if (!window.confirm(`${action[0].toUpperCase()}${action.slice(1)} "${name}"?`)) return;
    setError('');
    setSuccess('');
    try {
      if (kind === 'resource-type') {
        const saved = await settingsService.setResourceTypeActive(recordId, !currentlyActive);
        setResourceTypes((current) => current.map((item) => item.resourceTypeId === saved.resourceTypeId ? saved : item));
      } else {
        const saved = await settingsService.setSubjectCategoryActive(recordId, !currentlyActive);
        setSubjects((current) => current.map((item) => item.subjectCategoryId === saved.subjectCategoryId ? saved : item));
      }
      setSuccess(`${name} ${currentlyActive ? 'deactivated' : 'activated'}.`);
    } catch (requestError) {
      setError(messageFor(requestError));
    }
  };

  const saveSettings = async (event: FormEvent) => {
    event.preventDefault();
    const value = Number(hours);
    if (!Number.isInteger(value) || value < 1) {
      setError('Collection period must be a whole number of at least 1 hour.');
      return;
    }
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      const updated = await settingsService.updateSettings(value);
      setSettings(updated);
      setHours(String(updated.collectionPeriodHours));
      setSuccess('Library settings updated.');
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  };

  const saveMemberCategory = async (request: MemberCategoryRequest) => {
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      const id = editing && 'memberCategoryId' in editing ? editing.memberCategoryId : null;
      const saved = id === null ? await settingsService.createMemberCategory(request) : await settingsService.updateMemberCategory(id, request);
      setMemberCategories((current) => id === null ? [...current, saved] : current.map((item) => item.memberCategoryId === id ? saved : item));
      setCreating(false);
      setEditing(null);
      setSuccess('Member category saved. Its policy applies to subsequent transactions.');
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  };

  const titleFor = (record: LookupRecord) => 'typeName' in record ? record.typeName : 'subjectName' in record ? record.subjectName : record.categoryName;
  const currentMemberCategory = editing && 'memberCategoryId' in editing ? editing : undefined;

  return <div className="feature-page">
    <header className="page-header feature-page-header"><div><p className="eyebrow">Task 18 · Manager administration</p><h1>Settings &amp; lookups</h1><p>Manage singleton library settings and approved classification/category records.</p></div><button type="button" className="btn btn-secondary" onClick={() => void refresh()} disabled={loading}>Refresh data</button></header>
    {error && <div className="alert alert-danger" role="alert">{error}</div>}
    {success && <div className="alert alert-success" role="status">{success}</div>}
    <div className="settings-tabs" role="tablist" aria-label="Settings sections">
      {([
        ['library', 'Library settings'],
        ['resource-types', 'Resource types'],
        ['subjects', 'Subject categories'],
        ['member-categories', 'Member categories'],
      ] as const).map(([key, label]) => <button key={key} type="button" role="tab" aria-selected={section === key} className={`settings-tab${section === key ? ' active' : ''}`} onClick={() => { setSection(key); setSearch(''); setCreating(false); setEditing(null); }}>{label}</button>)}
    </div>

    {loading ? <section className="card inline-loading" role="status">Loading configuration…</section> : <>
      {section === 'library' && <section className="card">
        <div className="section-heading"><div><h2>Library settings</h2><p>Singleton settings record #{settings?.settingId ?? 1}. Changes affect new hold allocations only.</p></div></div>
        {settings && <><div className="settings-summary"><div><span>Current collection period</span><strong>{settings.collectionPeriodHours} hours</strong></div><div><span>Last updated</span><strong>{new Date(settings.updatedAt).toLocaleString()}</strong></div><div><span>Updated by</span><strong>{settings.updatedByName ?? (settings.updatedBy ? `Staff #${settings.updatedBy}` : 'System')}</strong></div></div>
          <form className="settings-inline-form" onSubmit={saveSettings}><div className="field"><label htmlFor="collection-period">Collection period (hours)</label><input id="collection-period" type="number" min={1} step={1} value={hours} onChange={(event) => setHours(event.target.value)} /></div><button type="submit" className="btn btn-primary" disabled={saving}>{saving ? 'Saving…' : 'Save collection period'}</button></form>
        </>}
      </section>}

      {(section === 'resource-types' || section === 'subjects') && <>
        <section className="card"><div className="section-heading"><div><h2>{section === 'resource-types' ? 'Resource types' : 'Subject categories'}</h2><p>Lookup records are deactivated rather than deleted to preserve resource relationships.</p></div><button type="button" className="btn btn-primary" onClick={() => { setCreating(true); setEditing(null); }}>Add {section === 'resource-types' ? 'resource type' : 'subject category'}</button></div>
          <div className="filter-grid lookup-filter-grid"><div className="field"><label htmlFor="lookup-search">Search this list</label><input id="lookup-search" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Name" /></div><label className="checkbox-filter"><input type="checkbox" checked={includeInactive} onChange={(event) => setIncludeInactive(event.target.checked)} /> Include inactive</label></div>
          {(creating || editing) && !(editing && 'memberCategoryId' in editing) && <LookupNameForm key={`${section}-${editing ? ('resourceTypeId' in editing ? editing.resourceTypeId : editing.subjectCategoryId) : 'new'}`} kind={section === 'resource-types' ? 'resource-type' : 'subject'} initialName={editing ? titleFor(editing) : ''} saving={saving} onCancel={() => { setCreating(false); setEditing(null); }} onSubmit={(name) => updateNameRecord(section === 'resource-types' ? 'resource-type' : 'subject', editing ? ('resourceTypeId' in editing ? editing.resourceTypeId : editing.subjectCategoryId) : null, name)} />}
          {section === 'resource-types' ? filteredResourceTypes.length === 0 ? <div className="empty-state"><h3>No resource types</h3></div> : <div className="table-scroll"><table className="data-table"><thead><tr><th>Resource type</th><th>Status</th><th>Actions</th></tr></thead><tbody>{filteredResourceTypes.map((record) => <tr key={record.resourceTypeId}><td>{record.typeName}</td><td><span className={`pill ${record.isActive ? 'pill-success' : 'pill-neutral'}`}>{record.isActive ? 'Active' : 'Inactive'}</span></td><td className="table-actions"><button type="button" className="btn btn-secondary btn-small" onClick={() => { setEditing(record); setCreating(false); }}>Rename</button><button type="button" className="btn btn-secondary btn-small" onClick={() => void toggleActive(record, 'resource-type')}>{record.isActive ? 'Deactivate' : 'Activate'}</button></td></tr>)}</tbody></table></div>
            : filteredSubjects.length === 0 ? <div className="empty-state"><h3>No subject categories</h3></div> : <div className="table-scroll"><table className="data-table"><thead><tr><th>Subject category</th><th>Status</th><th>Actions</th></tr></thead><tbody>{filteredSubjects.map((record) => <tr key={record.subjectCategoryId}><td>{record.subjectName}</td><td><span className={`pill ${record.isActive ? 'pill-success' : 'pill-neutral'}`}>{record.isActive ? 'Active' : 'Inactive'}</span></td><td className="table-actions"><button type="button" className="btn btn-secondary btn-small" onClick={() => { setEditing(record); setCreating(false); }}>Rename</button><button type="button" className="btn btn-secondary btn-small" onClick={() => void toggleActive(record, 'subject')}>{record.isActive ? 'Deactivate' : 'Activate'}</button></td></tr>)}</tbody></table></div>}
        </section>
      </>}

      {section === 'member-categories' && <section className="card"><div className="section-heading"><div><h2>Member categories</h2><p>Manage approved identity and borrowing policies. Categories cannot be deleted or deactivated.</p></div><button type="button" className="btn btn-primary" onClick={() => { setCreating(true); setEditing(null); }}>Add member category</button></div>
        <div className="filter-grid lookup-filter-grid"><div className="field"><label htmlFor="member-category-search">Search categories</label><input id="member-category-search" value={search} onChange={(event) => setSearch(event.target.value)} /></div></div>
        {(creating || currentMemberCategory) && <div className="category-editor"><h3>{currentMemberCategory ? `Edit ${currentMemberCategory.categoryName}` : 'Create member category'}</h3><MemberCategoryForm key={currentMemberCategory?.memberCategoryId ?? 'new'} initial={currentMemberCategory} saving={saving} onCancel={() => { setCreating(false); setEditing(null); }} onSubmit={saveMemberCategory} /><p className="field-hint">Renewal permission and maximum renewals are validated independently, matching the approved policy.</p></div>}
        {filteredMemberCategories.length === 0 ? <div className="empty-state"><h3>No member categories</h3></div> : <div className="table-scroll"><table className="data-table"><thead><tr><th>Category</th><th>Identity type</th><th>Max loans</th><th>Duration</th><th>Renewals</th><th>Allowed</th><th></th></tr></thead><tbody>{filteredMemberCategories.map((category) => <tr key={category.memberCategoryId}><td>{category.categoryName}</td><td>{category.idType}</td><td>{category.maxLoans}</td><td>{category.loanDurationDays} days</td><td>{category.maxRenewals}</td><td>{category.renewalAllowed ? 'Yes' : 'No'}</td><td><button type="button" className="btn btn-secondary btn-small" onClick={() => { setEditing(category); setCreating(false); }}>Edit</button></td></tr>)}</tbody></table></div>}
      </section>}
    </>}
  </div>;
}
