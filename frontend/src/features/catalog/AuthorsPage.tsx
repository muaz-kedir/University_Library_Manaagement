import { useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { ApiError } from '../../types/auth';
import { catalogService } from './catalogService';
import type { Author, AuthorDetail } from './catalogTypes';
import './feature-pages.css';

function messageFor(error: unknown): string {
  return error instanceof ApiError
    ? error.message
    : 'The request could not be completed. Please try again.';
}

export function AuthorsPage() {
  const [authors, setAuthors] = useState<Author[]>([]);
  const [search, setSearch] = useState('');
  const [appliedSearch, setAppliedSearch] = useState('');
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(0);
  const [selectedAuthor, setSelectedAuthor] = useState<AuthorDetail | null>(null);
  const [draftName, setDraftName] = useState('');
  const [editingId, setEditingId] = useState<number | null>(null);
  const [showForm, setShowForm] = useState(false);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  useEffect(() => {
    let active = true;
    setLoading(true);
    setError('');
    catalogService.listAuthors({ search: appliedSearch || undefined, page, pageSize: 10 })
      .then((result) => {
        if (!active) return;
        setAuthors(result.items);
        setTotalPages(result.totalPages);
      })
      .catch((requestError: unknown) => {
        if (active) setError(messageFor(requestError));
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [appliedSearch, page]);

  const openAuthor = async (authorId: number) => {
    setError('');
    setSuccess('');
    setSelectedAuthor(null);
    try {
      const author = await catalogService.getAuthor(authorId);
      setSelectedAuthor(author);
    } catch (requestError) {
      setError(messageFor(requestError));
    }
  };

  const submitSearch = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setPage(1);
    setAppliedSearch(search.trim());
  };

  const startCreate = () => {
    setEditingId(null);
    setDraftName('');
    setShowForm(true);
    setError('');
    setSuccess('');
  };

  const startEdit = (author: AuthorDetail) => {
    setEditingId(author.authorId);
    setDraftName(author.fullName);
    setShowForm(true);
    setError('');
    setSuccess('');
  };

  const saveAuthor = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const name = draftName.trim();
    if (!name) {
      setError('Author name is required.');
      return;
    }
    if (name.length > 150) {
      setError('Author name must not exceed 150 characters.');
      return;
    }

    setSaving(true);
    setError('');
    setSuccess('');
    try {
      const saved = editingId === null
        ? await catalogService.createAuthor(name)
        : await catalogService.updateAuthor(editingId, name);
      setShowForm(false);
      setSuccess(editingId === null ? 'Author registered.' : 'Author details updated.');
      setPage(1);
      setAppliedSearch(appliedSearch);
      if (selectedAuthor?.authorId === saved.authorId) await openAuthor(saved.authorId);
      const result = await catalogService.listAuthors({ search: appliedSearch || undefined, page: 1, pageSize: 10 });
      setAuthors(result.items);
      setTotalPages(result.totalPages);
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="feature-page">
      <header className="page-header feature-page-header">
        <div>
          <p className="eyebrow">Task 19 · Staff workspace</p>
          <h1>Author management</h1>
          <p>Maintain author records and inspect their linked resources.</p>
        </div>
        <div className="feature-actions">
          <Link className="btn btn-secondary" to="/catalog">Back to resources</Link>
          <button type="button" className="btn btn-primary" onClick={startCreate}>Add author</button>
        </div>
      </header>

      {error && <div className="alert alert-danger" role="alert">{error}</div>}
      {success && <div className="alert alert-success" role="status">{success}</div>}

      {showForm && (
        <section className="card form-card">
          <h2>{editingId === null ? 'Register author' : 'Edit author'}</h2>
          <p>Author names are not required to be unique.</p>
          <form className="form-grid form-grid-narrow" onSubmit={saveAuthor} noValidate>
            <div className="field field-wide">
              <label htmlFor="author-name">Full name <span aria-hidden="true">*</span></label>
              <input id="author-name" maxLength={150} value={draftName} onChange={(event) => setDraftName(event.target.value)} aria-invalid={!draftName.trim()} />
            </div>
            <div className="feature-actions field-wide">
              <button type="submit" className="btn btn-primary" disabled={saving}>{saving ? 'Saving…' : 'Save author'}</button>
              <button type="button" className="btn btn-secondary" onClick={() => setShowForm(false)} disabled={saving}>Cancel</button>
            </div>
          </form>
        </section>
      )}

      <section className="card">
        <div className="section-heading">
          <div><h2>Authors</h2><p>Search existing authors by name.</p></div>
          <span className="pill pill-neutral">{authors.length} on this page</span>
        </div>
        <form className="filter-grid author-search" onSubmit={submitSearch}>
          <div className="field">
            <label htmlFor="author-search">Author name</label>
            <input id="author-search" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Search authors…" />
          </div>
          <button className="btn btn-primary filter-submit" type="submit">Search</button>
        </form>
        {loading ? <div className="inline-loading" role="status">Loading authors…</div> : authors.length === 0 ? (
          <div className="empty-state"><h3>No authors found</h3><p>Try a different search or register an author.</p></div>
        ) : (
          <div className="table-scroll">
            <table className="data-table">
              <thead><tr><th>Author</th><th>Author ID</th><th><span className="sr-only">Actions</span></th></tr></thead>
              <tbody>
                {authors.map((author) => (
                  <tr key={author.authorId}>
                    <td><button type="button" className="text-button" onClick={() => void openAuthor(author.authorId)}>{author.fullName}</button></td>
                    <td>{author.authorId}</td>
                    <td><button type="button" className="btn btn-secondary btn-small" onClick={() => void openAuthor(author.authorId)}>View details</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        {totalPages > 1 && <div className="pagination">
          <button type="button" className="btn btn-secondary btn-small" disabled={page <= 1} onClick={() => setPage((value) => value - 1)}>Previous</button>
          <span>Page {page} of {totalPages}</span>
          <button type="button" className="btn btn-secondary btn-small" disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)}>Next</button>
        </div>}
      </section>

      {selectedAuthor && (
        <section className="card detail-card" aria-label="Author details">
          <div className="section-heading">
            <div><p className="eyebrow">Author #{selectedAuthor.authorId}</p><h2>{selectedAuthor.fullName}</h2></div>
            <button type="button" className="icon-button" aria-label="Close author details" onClick={() => setSelectedAuthor(null)}>Close</button>
          </div>
          <div className="feature-actions detail-actions">
            <button type="button" className="btn btn-secondary" onClick={() => startEdit(selectedAuthor)}>Edit author</button>
          </div>
          <h3>Associated resources</h3>
          {selectedAuthor.resources.length === 0 ? <p className="field-hint">No resources are associated with this author.</p> : (
            <div className="resource-link-list">
              {selectedAuthor.resources.map((resource) => (
                <Link key={resource.resourceId} to="/catalog" className="resource-link-row">
                  <span>{resource.title}<small>{resource.publicationYear} · author order {resource.authorOrder}</small></span>
                  <span className={`pill ${resource.status === 'Active' ? 'pill-success' : 'pill-neutral'}`}>{resource.status}</span>
                </Link>
              ))}
            </div>
          )}
        </section>
      )}
    </div>
  );
}
