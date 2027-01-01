import { useEffect, useRef, useState, type ChangeEvent, type FormEvent } from 'react';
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
import './staff-catalog.css';

const PAGE_SIZE = 10;
const MAX_COVER_IMAGE_BYTES = 2 * 1024 * 1024;
const ALLOWED_COVER_EXTENSIONS = /\.(jpe?g|png)$/i;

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
  if (draft.isbnIssn.length > 20) {
    errors.isbnIssn = 'ISBN/ISSN must not exceed 20 characters.';
  } else if (draft.isbnIssn.trim()) {
    const compactIsbnIssn = draft.isbnIssn.replace(/[-\s]/g, '');
    if (!/^(?:\d{9}[\dXx]|\d{13}|\d{7}[\dXx])$/.test(compactIsbnIssn)) {
      errors.isbnIssn = 'ISBN/ISSN must be a valid ISBN-10, ISBN-13, or ISSN format.';
    }
  }
  if (draft.shelfLocation.length > 50) errors.shelfLocation = 'Shelf location must not exceed 50 characters.';
  if (draft.coverImagePath.length > 260) errors.coverImagePath = 'Image path must not exceed 260 characters.';
  if (draft.coverImagePath && !/\.(jpe?g|png)$/i.test(draft.coverImagePath.trim())) {
    errors.coverImagePath = 'Cover image path must end in .jpg, .jpeg, or .png.';
  }
  return errors;
}

function statusTone(status: string): string {
  if (status === 'Active') return 'pill-success';
  return 'pill-neutral';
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

export function StaffCatalogPage() {
  const { user } = useAuth();
  const navigate = useNavigate();
  const isManager = user?.role === 'Manager';
  const detailSectionRef = useRef<HTMLElement | null>(null);
  const pendingEditResourceIdRef = useRef<number | null>(null);

  const [resources, setResources] = useState<ResourceSummary[]>([]);
  const [resourceTypes, setResourceTypes] = useState<ResourceType[]>([]);
  const [subjectCategories, setSubjectCategories] = useState<SubjectCategory[]>([]);
  const [query, setQuery] = useState({ search: '', resourceTypeId: '', subjectCategoryId: '' });
  const [appliedQuery, setAppliedQuery] = useState(query);
  const [page, setPage] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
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
        page,
        pageSize: PAGE_SIZE,
      })
      .then((result) => {
        if (!active) return;
        setResources(result.items);
        setTotalCount(result.totalCount);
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
        if (pendingEditResourceIdRef.current === resource.resourceId) {
          pendingEditResourceIdRef.current = null;
          setDraft(draftFromResource(resource));
          setFieldErrors({});
          setFormMode('edit');
        }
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

  const resetToAllResources = () => {
    const empty = { search: '', resourceTypeId: '', subjectCategoryId: '' };
    setQuery(empty);
    setAppliedQuery(empty);
    setPage(1);
    setFormMode(null);
    setSelectedResourceId(null);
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

  const handleRowView = (resourceId: number) => {
    pendingEditResourceIdRef.current = null;
    setFormMode(null);
    setSelectedResourceId(resourceId);
    setTimeout(() => {
      detailSectionRef.current?.scrollIntoView?.({ behavior: 'smooth', block: 'start' });
    }, 60);
  };

  const handleRowEdit = (resourceId: number) => {
    setSuccess('');
    setFieldErrors({});
    if (selectedResource && selectedResource.resourceId === resourceId) {
      setDraft(draftFromResource(selectedResource));
      setFormMode('edit');
      return;
    }
    pendingEditResourceIdRef.current = resourceId;
    setSelectedResourceId(resourceId);
  };

  const handleRowArchive = async (resource: ResourceSummary) => {
    if (!window.confirm(`Archive "${resource.title}"?`)) return;
    setPageError('');
    setSuccess('');
    try {
      const updated = await catalogService.archiveResource(resource.resourceId);
      if (selectedResourceId === resource.resourceId) {
        setSelectedResource(updated);
      }
      setSuccess('Resource archived.');
      setAppliedQuery({ ...appliedQuery });
    } catch (error) {
      setPageError(getErrorMessage(error));
    }
  };

  const handleRowDelete = async (resource: ResourceSummary) => {
    if (!window.confirm(`Permanently delete "${resource.title}"? This cannot be undone.`)) {
      return;
    }
    setPageError('');
    setSuccess('');
    try {
      await catalogService.deleteResource(resource.resourceId);
      if (selectedResourceId === resource.resourceId) {
        setSelectedResourceId(null);
        setSelectedResource(null);
      }
      setSuccess('Archived resource permanently deleted.');
      setPage(1);
      setAppliedQuery({ ...appliedQuery });
    } catch (error) {
      setPageError(getErrorMessage(error));
    }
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
      if (error instanceof ApiError && Object.keys(error.fieldErrors).length > 0) {
        const mappedErrors: Record<string, string> = {};
        for (const [key, messages] of Object.entries(error.fieldErrors)) {
          const draftKey = key.charAt(0).toLowerCase() + key.slice(1);
          if (messages.length > 0) {
            mappedErrors[draftKey] = messages[0];
          }
        }
        setFieldErrors(mappedErrors);
      }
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

  const rangeStart = totalCount === 0 || resources.length === 0 ? 0 : (page - 1) * PAGE_SIZE + 1;
  const rangeEnd = totalCount === 0 || resources.length === 0 ? 0 : rangeStart + resources.length - 1;
  const pageNumbers = buildPageNumbers(page, Math.max(1, totalPages));

  return (
    <div className="sc-page">
      <header className="sc-header">
        <div className="sc-header-copy">
          <nav className="sc-breadcrumb" aria-label="Breadcrumb">
            <button type="button" className="sc-breadcrumb-link" onClick={resetToAllResources}>
              Catalog
            </button>
            <span className="sc-breadcrumb-sep" aria-hidden="true">&rsaquo;</span>
            <span className="sc-breadcrumb-current">Resources</span>
          </nav>
          <h1>Resource management</h1>
          <p>Search and manage bibliographic resource records.</p>
        </div>

        <div className="sc-header-actions">
          <button type="button" className="sc-btn-primary" onClick={startCreate}>
            Add resource
          </button>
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

      <section className="sc-card" aria-label="Resource records">
        <form className="sc-filter-bar" onSubmit={submitSearch}>
          <div className="sc-filter-grid">
            <div className="sc-field sc-field-wide">
              <label htmlFor="resource-search">Search resources</label>
              <div className="sc-search-wrap">
                <span className="sc-search-icon">
                  <SearchIcon />
                </span>
                <input
                  id="resource-search"
                  className="sc-input"
                  value={query.search}
                  onChange={(event) => setQuery({ ...query, search: event.target.value })}
                  placeholder="Search title, author, or ISBN/ISSN"
                />
              </div>
            </div>

            <div className="sc-field">
              <label htmlFor="resource-type-filter">Resource type</label>
              <select
                id="resource-type-filter"
                className="sc-select"
                value={query.resourceTypeId}
                onChange={(event) => setQuery({ ...query, resourceTypeId: event.target.value })}
              >
                <option value="">All types</option>
                {resourceTypes.map((type) => (
                  <option key={type.resourceTypeId} value={type.resourceTypeId}>
                    {type.typeName}
                  </option>
                ))}
              </select>
            </div>

            <div className="sc-field">
              <label htmlFor="subject-filter">Subject category</label>
              <select
                id="subject-filter"
                className="sc-select"
                value={query.subjectCategoryId}
                onChange={(event) => setQuery({ ...query, subjectCategoryId: event.target.value })}
              >
                <option value="">All subjects</option>
                {subjectCategories.map((category) => (
                  <option key={category.subjectCategoryId} value={category.subjectCategoryId}>
                    {category.subjectName}
                  </option>
                ))}
              </select>
            </div>

            <button className="sc-btn-sage" type="submit">
              Apply filters
            </button>
          </div>
        </form>

        {loading ? (
          <div className="inline-loading" role="status">Loading resources…</div>
        ) : resources.length === 0 ? (
          <div className="sc-empty-state">
            <h3>No resources found</h3>
            <p>Try changing the search or filters, or register the first resource.</p>
          </div>
        ) : (
          <div className="sc-table-scroll">
            <table className="sc-table">
              <thead>
                <tr>
                  <th>Title</th>
                  <th>Author(s)</th>
                  <th>Type</th>
                  <th>Subject</th>
                  <th>Year</th>
                  <th>Publisher</th>
                  <th>ISBN/ISSN</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {resources.map((resource) => (
                  <tr key={resource.resourceId}>
                    <td className="sc-col-title">
                      <button
                        type="button"
                        className="sc-title-btn"
                        onClick={() => handleRowView(resource.resourceId)}
                      >
                        {resource.title}
                      </button>
                      {resource.status === 'Archived' && (
                        <span className="sc-archived-tag">Archived</span>
                      )}
                    </td>
                    <td className="sc-col-authors">
                      {resource.authors.map((author) => author.fullName).join(', ') || '—'}
                    </td>
                    <td>{resource.resourceTypeName}</td>
                    <td>{resource.subjectCategoryName}</td>
                    <td className="sc-col-year">{resource.publicationYear}</td>
                    <td className="sc-col-publisher">{resource.publisher || '—'}</td>
                    <td className="sc-col-isbn">{resource.isbnIssn || '—'}</td>
                    <td className="sc-col-actions">
                      <div className="sc-actions-group">
                        <button
                          type="button"
                          className="sc-action-link"
                          onClick={() => handleRowView(resource.resourceId)}
                        >
                          View
                        </button>
                        <button
                          type="button"
                          className="sc-action-link"
                          onClick={() => handleRowEdit(resource.resourceId)}
                        >
                          Edit
                        </button>
                        {resource.status === 'Active' ? (
                          <button
                            type="button"
                            className="sc-action-link"
                            onClick={() => { void handleRowArchive(resource); }}
                          >
                            Archive
                          </button>
                        ) : isManager ? (
                          <button
                            type="button"
                            className="sc-action-link is-danger"
                            onClick={() => { void handleRowDelete(resource); }}
                          >
                            Delete
                          </button>
                        ) : null}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        <footer className="sc-table-footer">
          <span className="sc-showing-text">
            {totalCount === 0
              ? 'Showing 0 resources'
              : `Showing ${rangeStart}–${rangeEnd} of ${totalCount} ${totalCount === 1 ? 'resource' : 'resources'}`}
          </span>

          {totalCount > 0 && (
            <div className="sc-pager" aria-label="Pagination">
              <button
                type="button"
                className="sc-page-btn"
                aria-label="Previous page"
                disabled={page <= 1}
                onClick={() => setPage((value) => Math.max(1, value - 1))}
              >
                &lsaquo;
              </button>
              {pageNumbers.map((entry, idx) =>
                entry === 'ellipsis' ? (
                  <span key={`e-${idx}`} className="sc-page-ellipsis" aria-hidden="true">
                    &hellip;
                  </span>
                ) : (
                  <button
                    key={entry}
                    type="button"
                    className={`sc-page-btn${entry === page ? ' is-active' : ''}`}
                    aria-current={entry === page ? 'page' : undefined}
                    onClick={() => setPage(entry)}
                  >
                    {entry}
                  </button>
                ),
              )}
              <button
                type="button"
                className="sc-page-btn"
                aria-label="Next page"
                disabled={page >= Math.max(1, totalPages)}
                onClick={() => setPage((value) => value + 1)}
              >
                &rsaquo;
              </button>
            </div>
          )}
        </footer>
      </section>

      {selectedResourceId !== null && (
        <section
          className="card detail-card"
          aria-label="Resource details"
          ref={detailSectionRef}
        >
          {detailLoading ? (
            <div className="inline-loading" role="status">Loading resource details…</div>
          ) : selectedResource ? (
            <>
              <div className="section-heading">
                <div>
                  <p className="eyebrow">Resource #{selectedResource.resourceId}</p>
                  <h2>{selectedResource.title}</h2>
                  <p>
                    {selectedResource.resourceTypeName} · {selectedResource.subjectCategoryName} ·{' '}
                    {selectedResource.publicationYear}
                  </p>
                </div>
                <button
                  type="button"
                  className="icon-button"
                  aria-label="Close resource details"
                  onClick={() => setSelectedResourceId(null)}
                >
                  Close
                </button>
              </div>
              <dl className="detail-grid">
                <div>
                  <dt>Authors</dt>
                  <dd>{selectedResource.authors.map((author) => author.fullName).join(', ') || 'None assigned'}</dd>
                </div>
                <div>
                  <dt>Publisher</dt>
                  <dd>{selectedResource.publisher || 'Not recorded'}</dd>
                </div>
                <div>
                  <dt>ISBN / ISSN</dt>
                  <dd>{selectedResource.isbnIssn || 'Not recorded'}</dd>
                </div>
                <div>
                  <dt>Shelf location</dt>
                  <dd>{selectedResource.shelfLocation || 'Not recorded'}</dd>
                </div>
                <div>
                  <dt>Copy availability</dt>
                  <dd>{selectedResource.availableCopies} available of {selectedResource.totalCopies}</dd>
                </div>
                <div>
                  <dt>Status</dt>
                  <dd>
                    <span className={`pill ${statusTone(selectedResource.status)}`}>
                      {selectedResource.status}
                    </span>
                  </dd>
                </div>
                {selectedResource.coverImagePath && (
                  <div className="detail-cover-item">
                    <dt>Cover photo</dt>
                    <dd>
                      <img
                        src={selectedResource.coverImagePath}
                        alt={`Cover of ${selectedResource.title}`}
                        className="cover-preview-img"
                      />
                    </dd>
                  </div>
                )}
              </dl>
              <div className="feature-actions detail-actions">
                <button type="button" className="btn btn-secondary" onClick={startEdit}>
                  Edit resource
                </button>
                <button
                  type="button"
                  className="btn btn-secondary"
                  onClick={() => navigate(`/catalog/copies?resourceId=${selectedResource.resourceId}&new=1`)}
                >
                  Manage copies
                </button>
                <Link className="btn btn-secondary" to="/catalog/authors">
                  Manage authors
                </Link>
                {selectedResource.status === 'Active' && (
                  <button type="button" className="btn btn-secondary" onClick={archiveSelected}>
                    Archive resource
                  </button>
                )}
                {isManager && selectedResource.status === 'Archived' && (
                  <button type="button" className="btn btn-danger" onClick={deleteSelected}>
                    Permanently delete
                  </button>
                )}
              </div>
              <ResourceAuthors
                resource={selectedResource}
                selectedIds={selectedAuthorIds}
                results={authorResults}
                search={authorSearch}
                error={authorSearchError}
                saving={savingAuthors}
                onSearch={setAuthorSearch}
                onToggle={(authorId) =>
                  setSelectedAuthorIds((ids) =>
                    ids.includes(authorId) ? ids.filter((id) => id !== authorId) : [...ids, authorId],
                  )
                }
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
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const [uploadingCover, setUploadingCover] = useState(false);
  const [coverUploadError, setCoverUploadError] = useState('');
  const [selectedFileName, setSelectedFileName] = useState('');
  const [previewFailed, setPreviewFailed] = useState(false);

  useEffect(() => {
    setPreviewFailed(false);
  }, [draft.coverImagePath]);

  const handleCoverFileChange = async (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0];
    if (!file) return;

    setCoverUploadError('');
    if (!ALLOWED_COVER_EXTENSIONS.test(file.name)) {
      setCoverUploadError('Only .jpg, .jpeg, and .png image files are allowed.');
      event.target.value = '';
      return;
    }
    if (file.size > MAX_COVER_IMAGE_BYTES) {
      setCoverUploadError('Cover image must be 2 MB or smaller.');
      event.target.value = '';
      return;
    }

    setUploadingCover(true);
    try {
      const uploaded = await catalogService.uploadCoverImage(file);
      setSelectedFileName(file.name);
      input('coverImagePath', uploaded.coverImagePath);
    } catch (uploadError) {
      setCoverUploadError(getErrorMessage(uploadError));
      event.target.value = '';
    } finally {
      setUploadingCover(false);
    }
  };

  const clearCoverImage = () => {
    setSelectedFileName('');
    setCoverUploadError('');
    if (fileInputRef.current) {
      fileInputRef.current.value = '';
    }
    input('coverImagePath', '');
  };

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
        <div>
          <h2>{editing ? 'Edit resource' : 'Register resource'}</h2>
          <p>Enter bibliographic details using the approved resource fields.</p>
        </div>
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
            {typeOptions.map((type) => (
              <option key={type.resourceTypeId} value={type.resourceTypeId} disabled={!type.isActive && String(type.resourceTypeId) !== draft.resourceTypeId}>
                {type.typeName}{!type.isActive ? ' (inactive, currently assigned)' : ''}
              </option>
            ))}
          </select>
          {errors.resourceTypeId && <span className="field-error">{errors.resourceTypeId}</span>}
        </div>
        <div className="field">
          <label htmlFor="resource-subject">Subject category <span aria-hidden="true">*</span></label>
          <select id="resource-subject" value={draft.subjectCategoryId} onChange={(event) => input('subjectCategoryId', event.target.value)} aria-invalid={Boolean(errors.subjectCategoryId)}>
            <option value="">Select subject</option>
            {categoryOptions.map((category) => (
              <option key={category.subjectCategoryId} value={category.subjectCategoryId} disabled={!category.isActive && String(category.subjectCategoryId) !== draft.subjectCategoryId}>
                {category.subjectName}{!category.isActive ? ' (inactive, currently assigned)' : ''}
              </option>
            ))}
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
          <label htmlFor="resource-cover">Cover image</label>
          <div className="cover-upload-row">
            <input
              ref={fileInputRef}
              id="resource-cover"
              type="file"
              accept=".jpg,.jpeg,.png,image/jpeg,image/png"
              className="cover-file-input"
              onChange={(event) => { void handleCoverFileChange(event); }}
              disabled={uploadingCover || saving}
              aria-invalid={Boolean(errors.coverImagePath || coverUploadError)}
            />
            {draft.coverImagePath && (
              <button
                type="button"
                className="btn btn-secondary btn-small"
                onClick={clearCoverImage}
                disabled={uploadingCover || saving}
              >
                Remove photo
              </button>
            )}
          </div>
          {uploadingCover && <span className="field-hint" role="status">Uploading cover image…</span>}
          {!uploadingCover && (errors.coverImagePath || coverUploadError) && (
            <span className="field-error" role="alert">{coverUploadError || errors.coverImagePath}</span>
          )}
          {!uploadingCover && !errors.coverImagePath && !coverUploadError && (
            <span className="field-hint">
              {selectedFileName
                ? `Uploaded: ${selectedFileName}`
                : draft.coverImagePath
                  ? `Current photo: ${draft.coverImagePath}`
                  : 'Choose a JPG or PNG image from your computer (max 2 MB).'}
            </span>
          )}
          {draft.coverImagePath && !previewFailed && (
            <div className="cover-preview">
              <img
                src={draft.coverImagePath}
                alt="Selected resource cover preview"
                className="cover-preview-img"
                onError={() => setPreviewFailed(true)}
              />
            </div>
          )}
        </div>
        <div className="feature-actions field-wide">
          <button type="submit" className="btn btn-primary" disabled={saving || uploadingCover || types.length === 0 || categories.length === 0}>
            {saving ? 'Saving…' : uploadingCover ? 'Uploading image…' : editing ? 'Save changes' : 'Register resource'}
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
        <div>
          <h3>Authors</h3>
          <p>Choose the authors linked to this resource; display order follows your selection.</p>
        </div>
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
