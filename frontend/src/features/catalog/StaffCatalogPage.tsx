import { useEffect, useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../../hooks/useAuth';
import { ApiError } from '../../types/auth';
import { catalogService } from './catalogService';
import type {
  Author,
  ResourceDetail,
  ResourceSummary,
  ResourceType,
  SubjectCategory,
} from './catalogTypes';
import './feature-pages.css';

const PAGE_SIZE = 10;

interface ResourceDraft {
  title: string;
  resourceTypeId: string;
  subjectCategoryId: string;
  publicationYear: string;
  publisher: string;
  isbnIssn: string;
  shelfLocation: string;
  coverImagePath: string;
}

const emptyDraft: ResourceDraft = {
  title: '',
  resourceTypeId: '',
  subjectCategoryId: '',
  publicationYear: '',
  publisher: '',
  isbnIssn: '',
  shelfLocation: '',
  coverImagePath: '',
};

function draftFromResource(resource: ResourceDetail): ResourceDraft {
  return {
    title: resource.title,
    resourceTypeId: String(resource.resourceTypeId),
    subjectCategoryId: String(resource.subjectCategoryId),
    publicationYear: String(resource.publicationYear),
    publisher: resource.publisher ?? '',
    isbnIssn: resource.isbnIssn ?? '',
    shelfLocation: resource.shelfLocation ?? '',
    coverImagePath: resource.coverImagePath ?? '',
  };
}

function getErrorMessage(error: unknown): string {
  return error instanceof ApiError
    ? error.message
    : 'The request could not be completed. Please try again.';
}

function validateResource(draft: ResourceDraft): Record<string, string> {
  const errors: Record<string, string> = {};
  const year = Number(draft.publicationYear);
  if (!draft.title.trim()) errors.title = 'Title is required.';
  if (draft.title.trim().length > 250) errors.title = 'Title must not exceed 250 characters.';
  if (!draft.resourceTypeId) errors.resourceTypeId = 'Select a resource type.';
  if (!draft.subjectCategoryId) errors.subjectCategoryId = 'Select a subject category.';
  if (!Number.isInteger(year) || year < 1000 || year > 9999) {
    errors.publicationYear = 'Enter a year between 1000 and 9999.';
  }
  if (draft.publisher.length > 150) errors.publisher = 'Publisher must not exceed 150 characters.';
  if (draft.isbnIssn.length > 20) errors.isbnIssn = 'ISBN/ISSN must not exceed 20 characters.';
  if (draft.shelfLocation.length > 50) errors.shelfLocation = 'Shelf location must not exceed 50 characters.';
  if (draft.coverImagePath.length > 260) errors.coverImagePath = 'Image path must not exceed 260 characters.';
  if (
    draft.coverImagePath &&
    !/\.(jpe?g|png)$/i.test(draft.coverImagePath.trim())
  ) {
    errors.coverImagePath = 'Cover image path must end in .jpg, .jpeg, or .png.';
  }
  return errors;
}

function statusTone(status: string): string {
  if (status === 'Active') return 'pill-success';
  return 'pill-neutral';
}

export function StaffCatalogPage() {
  const { user } = useAuth();
  const navigate = useNavigate();
  const isManager = user?.role === 'Manager';
  const [resources, setResources] = useState<ResourceSummary[]>([]);
  const [resourceTypes, setResourceTypes] = useState<ResourceType[]>([]);
  const [subjectCategories, setSubjectCategories] = useState<SubjectCategory[]>([]);
  const [query, setQuery] = useState({ search: '', resourceTypeId: '', subjectCategoryId: '', status: '' });
  const [appliedQuery, setAppliedQuery] = useState(query);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(0);
  const [selectedResourceId, setSelectedResourceId] = useState<number | null>(null);
  const [selectedResource, setSelectedResource] = useState<ResourceDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [detailLoading, setDetailLoading] = useState(false);
  const [lookupError, setLookupError] = useState('');
  const [pageError, setPageError] = useState('');
  const [success, setSuccess] = useState('');
  const [formMode, setFormMode] = useState<'create' | 'edit' | null>(null);
  const [draft, setDraft] = useState<ResourceDraft>(emptyDraft);
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [saving, setSaving] = useState(false);
  const [authorSearch, setAuthorSearch] = useState('');
  const [authorResults, setAuthorResults] = useState<Author[]>([]);
  const [selectedAuthorIds, setSelectedAuthorIds] = useState<number[]>([]);
  const [authorSearchError, setAuthorSearchError] = useState('');
  const [savingAuthors, setSavingAuthors] = useState(false);

  useEffect(() => {
    let active = true;
    Promise.all([catalogService.listResourceTypes(), catalogService.listSubjectCategories()])
      .then(([types, categories]) => {
        if (!active) return;
        setResourceTypes(types);
        setSubjectCategories(categories);
      })
      .catch((error: unknown) => {
        if (active) setLookupError(getErrorMessage(error));
      });
    return () => {
      active = false;
    };
  }, []);

  useEffect(() => {
    let active = true;
    setLoading(true);
    setPageError('');
    catalogService
      .listResources({
        search: appliedQuery.search || undefined,
        resourceTypeId: appliedQuery.resourceTypeId ? Number(appliedQuery.resourceTypeId) : undefined,
        subjectCategoryId: appliedQuery.subjectCategoryId
          ? Number(appliedQuery.subjectCategoryId)
          : undefined,
        status: appliedQuery.status || undefined,
        page,
        pageSize: PAGE_SIZE,
      })
      .then((result) => {
        if (!active) return;
        setResources(result.items);
        setTotalPages(result.totalPages);
      })
      .catch((error: unknown) => {
        if (active) setPageError(getErrorMessage(error));
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [appliedQuery, page]);

  useEffect(() => {
    if (selectedResourceId === null) {
      setSelectedResource(null);
      setSelectedAuthorIds([]);
      return;
    }

    let active = true;
    setDetailLoading(true);
    setPageError('');
    catalogService
      .getResource(selectedResourceId)
      .then((resource) => {
        if (!active) return;
        setSelectedResource(resource);
        setSelectedAuthorIds(resource.authors.map((author) => author.authorId));
      })
      .catch((error: unknown) => {
        if (active) setPageError(getErrorMessage(error));
      })
      .finally(() => {
        if (active) setDetailLoading(false);
      });
    return () => {
      active = false;
    };
  }, [selectedResourceId]);

  useEffect(() => {
    if (!selectedResourceId) return;
    let active = true;
    setAuthorSearchError('');
    catalogService
      .listAuthors({ search: authorSearch.trim() || undefined, page: 1, pageSize: 100 })
      .then((result) => {
        if (active) setAuthorResults(result.items);
      })
      .catch((error: unknown) => {
        if (active) setAuthorSearchError(getErrorMessage(error));
      });
    return () => {
      active = false;
    };
  }, [authorSearch, selectedResourceId]);

  const submitSearch = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setPage(1);
    setAppliedQuery(query);
  };

  const startCreate = () => {
    setSuccess('');
    setFieldErrors({});
    setDraft(emptyDraft);
    setFormMode('create');
    setSelectedResourceId(null);
  };

  const startEdit = () => {
    if (!selectedResource) return;
    setSuccess('');
    setFieldErrors({});
    setDraft(draftFromResource(selectedResource));
    setFormMode('edit');
  };

  const saveResource = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const errors = validateResource(draft);
    setFieldErrors(errors);
    setPageError('');
    setSuccess('');
    if (Object.keys(errors).length > 0) return;

    setSaving(true);
    try {
      if (formMode === 'edit' && selectedResourceId === null) {
        setPageError('Select a resource before editing it.');
        return;
      }
      const request = {
        title: draft.title.trim(),
        resourceTypeId: Number(draft.resourceTypeId),
        subjectCategoryId: Number(draft.subjectCategoryId),
        publicationYear: Number(draft.publicationYear),
        publisher: draft.publisher.trim() || null,
        isbnIssn: draft.isbnIssn.trim() || null,
        shelfLocation: draft.shelfLocation.trim() || null,
        coverImagePath: draft.coverImagePath.trim() || null,
      };
      const saved =
        formMode === 'create'
          ? await catalogService.createResource(request)
          : await catalogService.updateResource(selectedResourceId!, request);
      setFormMode(null);
      setSelectedResourceId(saved.resourceId);
      setSuccess(formMode === 'create' ? 'Resource registered.' : 'Resource details updated.');
      setPage(1);
      setAppliedQuery({ ...appliedQuery });
    } catch (error) {
      setPageError(getErrorMessage(error));
    } finally {
      setSaving(false);
    }
  };

  const archiveSelected = async () => {
    if (!selectedResource || !window.confirm(`Archive "${selectedResource.title}"?`)) return;
    setPageError('');
    setSuccess('');
    try {
      const updated = await catalogService.archiveResource(selectedResource.resourceId);
      setSelectedResource(updated);
      setSuccess('Resource archived.');
      setPage(1);
      setAppliedQuery({ ...appliedQuery });
    } catch (error) {
      setPageError(getErrorMessage(error));
    }
  };

  const deleteSelected = async () => {
    if (!selectedResource || !window.confirm(`Permanently delete "${selectedResource.title}"? This cannot be undone.`)) {
      return;
    }
    setPageError('');
    setSuccess('');
    try {
      await catalogService.deleteResource(selectedResource.resourceId);
      setSelectedResourceId(null);
      setSelectedResource(null);
      setSuccess('Archived resource permanently deleted.');
      setPage(1);
      setAppliedQuery({ ...appliedQuery });
    } catch (error) {
      setPageError(getErrorMessage(error));
    }
  };

  const saveAuthors = async () => {
    if (!selectedResource) return;
    setSavingAuthors(true);
    setPageError('');
    setSuccess('');
    try {
      await catalogService.replaceResourceAuthors(selectedResource.resourceId, selectedAuthorIds);
      const refreshed = await catalogService.getResource(selectedResource.resourceId);
      setSelectedResource(refreshed);
      setSelectedAuthorIds(refreshed.authors.map((author) => author.authorId));
      setSuccess('Resource authors updated.');
    } catch (error) {
      setPageError(getErrorMessage(error));
    } finally {
      setSavingAuthors(false);
    }
  };

  return (
    <div className="feature-page">
      <header className="page-header feature-page-header">
        <div>
          <p className="eyebrow">Task 19 · Staff workspace</p>
          <h1>Resource catalog</h1>
          <p>Register and maintain bibliographic resources, classifications, and authors.</p>
        </div>
        <div className="feature-actions">
          <Link className="btn btn-secondary" to="/catalog/authors">Manage authors</Link>
          <Link className="btn btn-secondary" to="/public-catalog">Public catalog</Link>
          <button type="button" className="btn btn-primary" onClick={startCreate}>Add resource</button>
        </div>
      </header>

      {lookupError && (
        <div className="alert alert-danger" role="alert">
          Classification options could not be loaded: {lookupError}
        </div>
      )}
      {pageError && <div className="alert alert-danger" role="alert">{pageError}</div>}
      {success && <div className="alert alert-success" role="status">{success}</div>}

      {formMode && (
        <ResourceForm
          draft={draft}
          setDraft={setDraft}
          types={resourceTypes}
          categories={subjectCategories}
          currentResource={formMode === 'edit' ? selectedResource ?? undefined : undefined}
          errors={fieldErrors}
          saving={saving}
          editing={formMode === 'edit'}
          onSubmit={saveResource}
          onCancel={() => setFormMode(null)}
        />
      )}

      <section className="card">
        <div className="section-heading">
          <div>
            <h2>Resources</h2>
            <p>Search by bibliographic details and filter by classification or record status.</p>
          </div>
          <span className="pill pill-neutral">{resources.length} on this page</span>
        </div>
        <form className="filter-grid" onSubmit={submitSearch}>
          <div className="field">
            <label htmlFor="resource-search">Search resources</label>
            <input id="resource-search" value={query.search} onChange={(event) => setQuery({ ...query, search: event.target.value })} placeholder="Title, author, publisher…" />
          </div>
          <div className="field">
            <label htmlFor="resource-type-filter">Resource type</label>
            <select id="resource-type-filter" value={query.resourceTypeId} onChange={(event) => setQuery({ ...query, resourceTypeId: event.target.value })}>
              <option value="">All types</option>
              {resourceTypes.map((type) => <option key={type.resourceTypeId} value={type.resourceTypeId}>{type.typeName}</option>)}
            </select>
          </div>
          <div className="field">
            <label htmlFor="subject-filter">Subject category</label>
            <select id="subject-filter" value={query.subjectCategoryId} onChange={(event) => setQuery({ ...query, subjectCategoryId: event.target.value })}>
              <option value="">All subjects</option>
              {subjectCategories.map((category) => <option key={category.subjectCategoryId} value={category.subjectCategoryId}>{category.subjectName}</option>)}
            </select>
          </div>
          <div className="field">
            <label htmlFor="resource-status-filter">Status</label>
            <select id="resource-status-filter" value={query.status} onChange={(event) => setQuery({ ...query, status: event.target.value })}>
              <option value="">All statuses</option>
              <option value="Active">Active</option>
              <option value="Archived">Archived</option>
            </select>
          </div>
          <button className="btn btn-primary filter-submit" type="submit">Apply filters</button>
        </form>

        {loading ? (
          <div className="inline-loading" role="status">Loading resources…</div>
        ) : resources.length === 0 ? (
          <div className="empty-state">
            <h3>No resources found</h3>
            <p>Try changing the search or filters, or register the first resource.</p>
          </div>
        ) : (
          <div className="table-scroll">
            <table className="data-table">
              <thead>
                <tr><th>Resource</th><th>Type / subject</th><th>Year</th><th>Copies</th><th>Status</th><th><span className="sr-only">Actions</span></th></tr>
              </thead>
              <tbody>
                {resources.map((resource) => (
                  <tr key={resource.resourceId}>
                    <td>
                      <button type="button" className="text-button" onClick={() => { setSelectedResourceId(resource.resourceId); setFormMode(null); }}>
                        {resource.title}
                      </button>
                      <span className="table-subtext">{resource.authors.map((author) => author.fullName).join(', ') || 'No authors assigned'}</span>
                    </td>
                    <td>{resource.resourceTypeName}<span className="table-subtext">{resource.subjectCategoryName}</span></td>
                    <td>{resource.publicationYear}</td>
                    <td>{resource.availableCopies} / {resource.totalCopies} available</td>
                    <td><span className={`pill ${statusTone(resource.status)}`}>{resource.status}</span></td>
                    <td><button type="button" className="btn btn-secondary btn-small" onClick={() => { setSelectedResourceId(resource.resourceId); setFormMode(null); }}>View</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        {totalPages > 1 && (
          <div className="pagination">
            <button type="button" className="btn btn-secondary btn-small" disabled={page <= 1} onClick={() => setPage((value) => value - 1)}>Previous</button>
            <span>Page {page} of {totalPages}</span>
            <button type="button" className="btn btn-secondary btn-small" disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)}>Next</button>
          </div>
        )}
      </section>

      {selectedResourceId !== null && (
        <section className="card detail-card" aria-label="Resource details">
          {detailLoading ? <div className="inline-loading" role="status">Loading resource details…</div> : selectedResource ? (
            <>
              <div className="section-heading">
                <div>
                  <p className="eyebrow">Resource #{selectedResource.resourceId}</p>
                  <h2>{selectedResource.title}</h2>
                  <p>{selectedResource.resourceTypeName} · {selectedResource.subjectCategoryName} · {selectedResource.publicationYear}</p>
                </div>
                <button type="button" className="icon-button" aria-label="Close resource details" onClick={() => setSelectedResourceId(null)}>Close</button>
              </div>
              <dl className="detail-grid">
                <div><dt>Authors</dt><dd>{selectedResource.authors.map((author) => author.fullName).join(', ') || 'None assigned'}</dd></div>
                <div><dt>Publisher</dt><dd>{selectedResource.publisher || 'Not recorded'}</dd></div>
                <div><dt>ISBN / ISSN</dt><dd>{selectedResource.isbnIssn || 'Not recorded'}</dd></div>
                <div><dt>Shelf location</dt><dd>{selectedResource.shelfLocation || 'Not recorded'}</dd></div>
                <div><dt>Copy availability</dt><dd>{selectedResource.availableCopies} available of {selectedResource.totalCopies}</dd></div>
                <div><dt>Status</dt><dd><span className={`pill ${statusTone(selectedResource.status)}`}>{selectedResource.status}</span></dd></div>
              </dl>
              <div className="feature-actions detail-actions">
                <button type="button" className="btn btn-secondary" onClick={startEdit}>Edit resource</button>
                <button type="button" className="btn btn-secondary" onClick={() => navigate(`/catalog/copies?resourceId=${selectedResource.resourceId}&new=1`)}>Manage copies</button>
                {selectedResource.status === 'Active' && <button type="button" className="btn btn-secondary" onClick={archiveSelected}>Archive resource</button>}
                {isManager && selectedResource.status === 'Archived' && <button type="button" className="btn btn-danger" onClick={deleteSelected}>Permanently delete</button>}
              </div>
              <ResourceAuthors
                resource={selectedResource}
                selectedIds={selectedAuthorIds}
                results={authorResults}
                search={authorSearch}
                error={authorSearchError}
                saving={savingAuthors}
                onSearch={setAuthorSearch}
                onToggle={(authorId) => setSelectedAuthorIds((ids) => ids.includes(authorId) ? ids.filter((id) => id !== authorId) : [...ids, authorId])}
                onSave={saveAuthors}
              />
            </>
          ) : null}
        </section>
      )}
    </div>
  );
}

function ResourceForm({
  draft,
  setDraft,
  types,
  categories,
  currentResource,
  errors,
  saving,
  editing,
  onSubmit,
  onCancel,
}: {
  draft: ResourceDraft;
  setDraft: (draft: ResourceDraft) => void;
  types: ResourceType[];
  categories: SubjectCategory[];
  currentResource?: ResourceDetail;
  errors: Record<string, string>;
  saving: boolean;
  editing: boolean;
  onSubmit: (event: FormEvent<HTMLFormElement>) => void;
  onCancel: () => void;
}) {
  const input = (key: keyof ResourceDraft, value: string) => setDraft({ ...draft, [key]: value });
  const typeOptions = [...types];
  if (
    currentResource &&
    !typeOptions.some((type) => type.resourceTypeId === currentResource.resourceTypeId)
  ) {
    typeOptions.push({
      resourceTypeId: currentResource.resourceTypeId,
      typeName: currentResource.resourceTypeName,
      isActive: false,
    });
  }
  const categoryOptions = [...categories];
  if (
    currentResource &&
    !categoryOptions.some((category) => category.subjectCategoryId === currentResource.subjectCategoryId)
  ) {
    categoryOptions.push({
      subjectCategoryId: currentResource.subjectCategoryId,
      subjectName: currentResource.subjectCategoryName,
      isActive: false,
    });
  }
  return (
    <section className="card form-card">
      <div className="section-heading">
        <div><h2>{editing ? 'Edit resource' : 'Register resource'}</h2><p>Enter bibliographic details using the approved resource fields.</p></div>
      </div>
      <form className="form-grid" onSubmit={onSubmit} noValidate>
        <div className="field field-wide">
          <label htmlFor="resource-title">Title <span aria-hidden="true">*</span></label>
          <input id="resource-title" maxLength={250} value={draft.title} onChange={(event) => input('title', event.target.value)} aria-invalid={Boolean(errors.title)} />
          {errors.title && <span className="field-error">{errors.title}</span>}
        </div>
        <div className="field">
          <label htmlFor="resource-type">Resource type <span aria-hidden="true">*</span></label>
          <select id="resource-type" value={draft.resourceTypeId} onChange={(event) => input('resourceTypeId', event.target.value)} aria-invalid={Boolean(errors.resourceTypeId)}>
            <option value="">Select type</option>
            {typeOptions.map((type) => <option key={type.resourceTypeId} value={type.resourceTypeId} disabled={!type.isActive && String(type.resourceTypeId) !== draft.resourceTypeId}>{type.typeName}{!type.isActive ? ' (inactive, currently assigned)' : ''}</option>)}
          </select>
          {errors.resourceTypeId && <span className="field-error">{errors.resourceTypeId}</span>}
        </div>
        <div className="field">
          <label htmlFor="resource-subject">Subject category <span aria-hidden="true">*</span></label>
          <select id="resource-subject" value={draft.subjectCategoryId} onChange={(event) => input('subjectCategoryId', event.target.value)} aria-invalid={Boolean(errors.subjectCategoryId)}>
            <option value="">Select subject</option>
            {categoryOptions.map((category) => <option key={category.subjectCategoryId} value={category.subjectCategoryId} disabled={!category.isActive && String(category.subjectCategoryId) !== draft.subjectCategoryId}>{category.subjectName}{!category.isActive ? ' (inactive, currently assigned)' : ''}</option>)}
          </select>
          {errors.subjectCategoryId && <span className="field-error">{errors.subjectCategoryId}</span>}
        </div>
        <div className="field">
          <label htmlFor="resource-year">Publication year <span aria-hidden="true">*</span></label>
          <input id="resource-year" type="number" min={1000} max={9999} value={draft.publicationYear} onChange={(event) => input('publicationYear', event.target.value)} aria-invalid={Boolean(errors.publicationYear)} />
          {errors.publicationYear && <span className="field-error">{errors.publicationYear}</span>}
        </div>
        <div className="field">
          <label htmlFor="resource-publisher">Publisher</label>
          <input id="resource-publisher" maxLength={150} value={draft.publisher} onChange={(event) => input('publisher', event.target.value)} aria-invalid={Boolean(errors.publisher)} />
          {errors.publisher && <span className="field-error">{errors.publisher}</span>}
        </div>
        <div className="field">
          <label htmlFor="resource-isbn">ISBN / ISSN</label>
          <input id="resource-isbn" maxLength={20} value={draft.isbnIssn} onChange={(event) => input('isbnIssn', event.target.value)} aria-invalid={Boolean(errors.isbnIssn)} />
          {errors.isbnIssn && <span className="field-error">{errors.isbnIssn}</span>}
        </div>
        <div className="field">
          <label htmlFor="resource-shelf">Shelf location <span className="field-hint">(staff only)</span></label>
          <input id="resource-shelf" maxLength={50} value={draft.shelfLocation} onChange={(event) => input('shelfLocation', event.target.value)} aria-invalid={Boolean(errors.shelfLocation)} />
          {errors.shelfLocation && <span className="field-error">{errors.shelfLocation}</span>}
        </div>
        <div className="field field-wide">
          <label htmlFor="resource-cover">Cover image path</label>
          <input id="resource-cover" maxLength={260} value={draft.coverImagePath} onChange={(event) => input('coverImagePath', event.target.value)} placeholder="Optional .jpg, .jpeg, or .png path" aria-invalid={Boolean(errors.coverImagePath)} />
          <span className={errors.coverImagePath ? 'field-error' : 'field-hint'}>{errors.coverImagePath || 'Binary image upload is not provided by the current API.'}</span>
        </div>
        <div className="feature-actions field-wide">
          <button type="submit" className="btn btn-primary" disabled={saving || types.length === 0 || categories.length === 0}>
            {saving ? 'Saving…' : editing ? 'Save changes' : 'Register resource'}
          </button>
          <button type="button" className="btn btn-secondary" onClick={onCancel} disabled={saving}>Cancel</button>
        </div>
      </form>
    </section>
  );
}

function ResourceAuthors({
  resource,
  selectedIds,
  results,
  search,
  error,
  saving,
  onSearch,
  onToggle,
  onSave,
}: {
  resource: ResourceDetail;
  selectedIds: number[];
  results: Author[];
  search: string;
  error: string;
  saving: boolean;
  onSearch: (value: string) => void;
  onToggle: (authorId: number) => void;
  onSave: () => void;
}) {
  const selectedAuthors = new Map<number, string>();
  resource.authors.forEach((author) => selectedAuthors.set(author.authorId, author.fullName));
  results.forEach((author) => selectedAuthors.set(author.authorId, author.fullName));

  return (
    <div className="association-panel">
      <div className="section-heading">
        <div><h3>Authors</h3><p>Choose the authors linked to this resource; display order follows your selection.</p></div>
        <Link to="/catalog/authors" className="text-link">Create or update authors</Link>
      </div>
      <div className="field">
        <label htmlFor="author-lookup">Find authors</label>
        <input id="author-lookup" value={search} onChange={(event) => onSearch(event.target.value)} placeholder="Search by author name" />
      </div>
      {error && <div className="field-error" role="alert">{error}</div>}
      <div className="author-choice-list">
        {results.map((author) => (
          <label key={author.authorId} className="author-choice">
            <input type="checkbox" checked={selectedIds.includes(author.authorId)} onChange={() => onToggle(author.authorId)} />
            <span>{author.fullName}</span>
          </label>
        ))}
        {results.length === 0 && !error && <p className="field-hint">No matching authors. Create an author first if needed.</p>}
      </div>
      <div className="selected-authors" aria-label="Selected authors">
        {selectedIds.map((id) => (
          <span key={id} className="author-chip">
            {selectedAuthors.get(id) ?? `Author #${id}`}
            <button type="button" aria-label={`Remove ${selectedAuthors.get(id) ?? `author ${id}`}`} onClick={() => onToggle(id)}>×</button>
          </span>
        ))}
      </div>
      <button type="button" className="btn btn-primary" onClick={onSave} disabled={saving}>
        {saving ? 'Saving authors…' : 'Save author associations'}
      </button>
    </div>
  );
}
