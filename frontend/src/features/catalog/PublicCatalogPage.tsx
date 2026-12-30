import { useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { ApiError } from '../../types/auth';
import { catalogService } from './catalogService';
import type { PublicCatalogDetail, PublicCatalogItem } from './catalogTypes';
import './feature-pages.css';

function messageFor(error: unknown): string {
  return error instanceof ApiError
    ? error.message
    : 'The public catalog could not be loaded. Please try again.';
}

export function PublicCatalogPage() {
  const [query, setQuery] = useState({ search: '', resourceTypeId: '', subjectCategoryId: '' });
  const [appliedQuery, setAppliedQuery] = useState(query);
  const [items, setItems] = useState<PublicCatalogItem[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(0);
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [detail, setDetail] = useState<PublicCatalogDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [detailLoading, setDetailLoading] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    setLoading(true);
    setError('');
    catalogService.searchPublicCatalog({
      search: appliedQuery.search || undefined,
      resourceTypeId: appliedQuery.resourceTypeId ? Number(appliedQuery.resourceTypeId) : undefined,
      subjectCategoryId: appliedQuery.subjectCategoryId ? Number(appliedQuery.subjectCategoryId) : undefined,
      page,
      pageSize: 10,
    })
      .then((result) => {
        if (!active) return;
        setItems(result.items);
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
  }, [appliedQuery, page]);

  useEffect(() => {
    if (selectedId === null) {
      setDetail(null);
      return;
    }
    let active = true;
    setDetailLoading(true);
    setError('');
    catalogService.getPublicResource(selectedId)
      .then((resource) => {
        if (active) setDetail(resource);
      })
      .catch((requestError: unknown) => {
        if (active) setError(messageFor(requestError));
      })
      .finally(() => {
        if (active) setDetailLoading(false);
      });
    return () => {
      active = false;
    };
  }, [selectedId]);

  const search = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const typeId = query.resourceTypeId.trim();
    const subjectId = query.subjectCategoryId.trim();
    if ((typeId && (!/^\d+$/.test(typeId) || !Number.isSafeInteger(Number(typeId)) || Number(typeId) < 1)) ||
        (subjectId && (!/^\d+$/.test(subjectId) || !Number.isSafeInteger(Number(subjectId)) || Number(subjectId) < 1))) {
      setError('Classification IDs must be positive whole numbers.');
      return;
    }
    setError('');
    setPage(1);
    setAppliedQuery({ ...query, resourceTypeId: typeId, subjectCategoryId: subjectId });
  };

  return (
    <div className="public-catalog">
      <header className="public-catalog-topbar">
        <Link className="public-brand" to="/public-catalog"><span className="sidebar-logo">HU</span><span>Haramaya University Library</span></Link>
        <Link className="btn btn-secondary" to="/login">Staff sign in</Link>
      </header>
      <main className="public-catalog-main">
        <section className="catalog-hero">
          <p className="eyebrow">Haramaya University · Central Library</p>
          <h1>Discover library resources</h1>
          <p>Search the public catalog for books and other library resources.</p>
          <form className="public-search-form" onSubmit={search}>
            <div className="field field-wide">
              <label htmlFor="public-search">Title, author, publisher, ISBN / ISSN</label>
              <input id="public-search" value={query.search} onChange={(event) => setQuery({ ...query, search: event.target.value })} placeholder="What are you looking for?" />
            </div>
            <button type="submit" className="btn btn-primary">Search catalog</button>
          </form>
          <details className="public-filter-details">
            <summary>Filter by classification ID</summary>
            <p className="field-hint">The anonymous API accepts resource-type and subject-category IDs, but does not publish their names or IDs. Ask library staff for an ID to apply these optional filters.</p>
            <div className="public-id-filters">
              <div className="field">
                <label htmlFor="public-type-id">Resource type ID</label>
                <input id="public-type-id" inputMode="numeric" value={query.resourceTypeId} onChange={(event) => setQuery({ ...query, resourceTypeId: event.target.value })} placeholder="Optional ID" />
              </div>
              <div className="field">
                <label htmlFor="public-subject-id">Subject category ID</label>
                <input id="public-subject-id" inputMode="numeric" value={query.subjectCategoryId} onChange={(event) => setQuery({ ...query, subjectCategoryId: event.target.value })} placeholder="Optional ID" />
              </div>
            </div>
          </details>
        </section>

        {error && <div className="alert alert-danger" role="alert">{error}</div>}

        <section className="public-results" aria-label="Public catalog results">
          <div className="section-heading">
            <div><h2>Catalog results</h2><p>Showing public bibliographic details and availability only.</p></div>
            <Link to="/login" className="text-link">Staff workspace</Link>
          </div>
          {loading ? <div className="inline-loading" role="status">Searching catalog…</div> : items.length === 0 ? (
            <div className="empty-state"><h3>No matching resources</h3><p>Try a different title, author, or classification filter.</p></div>
          ) : (
            <div className="public-resource-grid">
              {items.map((item) => (
                <article className="public-resource-card" key={item.resourceId}>
                  <div className="public-cover-placeholder" aria-hidden="true">HU</div>
                  <div className="public-resource-copy">
                    <span className={`pill ${item.availabilityStatus === 'Available' ? 'pill-success' : 'pill-neutral'}`}>{item.availabilityStatus}</span>
                    <h3><button type="button" className="text-button" onClick={() => setSelectedId(item.resourceId)}>{item.title}</button></h3>
                    <p>{item.authors.join(', ') || 'Author not listed'}</p>
                    <div className="public-resource-meta">{item.resourceTypeName} · {item.subjectCategoryName} · {item.publicationYear}</div>
                    <button type="button" className="text-link" onClick={() => setSelectedId(item.resourceId)}>View details</button>
                  </div>
                </article>
              ))}
            </div>
          )}
          {totalPages > 1 && <div className="pagination">
            <button type="button" className="btn btn-secondary btn-small" disabled={page <= 1} onClick={() => setPage((value) => value - 1)}>Previous</button>
            <span>Page {page} of {totalPages}</span>
            <button type="button" className="btn btn-secondary btn-small" disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)}>Next</button>
          </div>}
        </section>

        {(detailLoading || detail) && (
          <div className="dialog-backdrop" role="presentation" onClick={(event) => { if (event.target === event.currentTarget) setSelectedId(null); }}>
            <section className="card public-detail-dialog" role="dialog" aria-modal="true" aria-labelledby="public-detail-title">
              <button type="button" className="icon-button dialog-close" aria-label="Close details" onClick={() => setSelectedId(null)}>Close</button>
              {detailLoading ? <div className="inline-loading" role="status">Loading details…</div> : detail && <>
                <p className="eyebrow">Catalog detail</p>
                <h2 id="public-detail-title">{detail.title}</h2>
                <p>{detail.authors.join(', ') || 'Author not listed'}</p>
                <dl className="detail-grid">
                  <div><dt>Type</dt><dd>{detail.resourceTypeName}</dd></div>
                  <div><dt>Subject</dt><dd>{detail.subjectCategoryName}</dd></div>
                  <div><dt>Publication year</dt><dd>{detail.publicationYear}</dd></div>
                  <div><dt>Publisher</dt><dd>{detail.publisher || 'Not listed'}</dd></div>
                  <div><dt>ISBN / ISSN</dt><dd>{detail.isbnIssn || 'Not listed'}</dd></div>
                  <div><dt>Availability</dt><dd><span className={`pill ${detail.availabilityStatus === 'Available' ? 'pill-success' : 'pill-neutral'}`}>{detail.availabilityStatus}</span></dd></div>
                </dl>
              </>}
            </section>
          </div>
        )}
        <footer className="public-catalog-footer">Availability is informational. Borrowing and reservations are handled by library staff.</footer>
      </main>
    </div>
  );
}
