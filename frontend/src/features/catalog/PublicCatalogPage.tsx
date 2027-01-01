import { useEffect, useRef, useState, type CSSProperties, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { ApiError } from '../../types/auth';
import { catalogService } from './catalogService';
import type {
  PublicCatalogDetail,
  PublicCatalogItem,
  PublicFilterOption,
} from './catalogTypes';
import './public-catalog.css';

interface CoverPalette {
  stage: string;
  cover: string;
}

const COVER_PALETTES: CoverPalette[] = [
  { stage: '#e5efe9', cover: '#174a38' },
  { stage: '#e9f2fa', cover: '#21548a' },
  { stage: '#f8efe0', cover: '#7d531a' },
  { stage: '#f9eaed', cover: '#9c263a' },
];

const HOME_SELECTION_COUNT = 4;
const BROWSE_PAGE_SIZE = 10;

type CatalogViewMode = 'home' | 'browse';

function messageFor(error: unknown): string {
  return error instanceof ApiError
    ? error.message
    : 'The public catalog could not be loaded. Please try again.';
}

function paletteForIndex(index: number): CoverPalette {
  return COVER_PALETTES[index % COVER_PALETTES.length];
}

function BookOpenIcon({ size = 20 }: { size?: number }) {
  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.9"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <path d="M2 5.5A2.5 2.5 0 0 1 4.5 3H10a2 2 0 0 1 2 2v14.5a1.5 1.5 0 0 0-1.5-1.5H4.5A2.5 2.5 0 0 1 2 15.5z" />
      <path d="M22 5.5A2.5 2.5 0 0 0 19.5 3H14a2 2 0 0 0-2 2v14.5a1.5 1.5 0 0 1 1.5-1.5h6a2.5 2.5 0 0 0 2.5-2.5z" />
    </svg>
  );
}

function SearchIcon() {
  return (
    <svg
      width="17"
      height="17"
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

export function PublicCatalogPage() {
  const resultsRef = useRef<HTMLElement | null>(null);

  const [viewMode, setViewMode] = useState<CatalogViewMode>('home');
  const [query, setQuery] = useState({ search: '', resourceTypeId: '', subjectCategoryId: '' });
  const [appliedQuery, setAppliedQuery] = useState(query);
  const [resourceTypes, setResourceTypes] = useState<PublicFilterOption[]>([]);
  const [subjectCategories, setSubjectCategories] = useState<PublicFilterOption[]>([]);

  const [items, setItems] = useState<PublicCatalogItem[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(0);
  const [failedImages, setFailedImages] = useState<Record<number, boolean>>({});

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [selectedPaletteIndex, setSelectedPaletteIndex] = useState(0);
  const [detail, setDetail] = useState<PublicCatalogDetail | null>(null);
  const [detailImageFailed, setDetailImageFailed] = useState(false);

  const [loading, setLoading] = useState(true);
  const [detailLoading, setDetailLoading] = useState(false);
  const [error, setError] = useState('');

  const hasActiveFilter = Boolean(
    appliedQuery.search.trim() ||
    appliedQuery.resourceTypeId ||
    appliedQuery.subjectCategoryId,
  );

  // Load safe anonymous dropdown options once
  useEffect(() => {
    let active = true;
    Promise.all([
      catalogService.listPublicResourceTypes().catch(() => [] as PublicFilterOption[]),
      catalogService.listPublicSubjectCategories().catch(() => [] as PublicFilterOption[]),
    ]).then(([types, subjects]) => {
      if (!active) return;
      setResourceTypes(types);
      setSubjectCategories(subjects);
    });
    return () => {
      active = false;
    };
  }, []);

  // Fetch public catalog resources
  useEffect(() => {
    let active = true;
    setLoading(true);
    setError('');
    const pageSize = viewMode === 'home' && !hasActiveFilter
      ? HOME_SELECTION_COUNT
      : BROWSE_PAGE_SIZE;

    catalogService
      .searchPublicCatalog({
        search: appliedQuery.search.trim() || undefined,
        resourceTypeId: appliedQuery.resourceTypeId ? Number(appliedQuery.resourceTypeId) : undefined,
        subjectCategoryId: appliedQuery.subjectCategoryId ? Number(appliedQuery.subjectCategoryId) : undefined,
        page,
        pageSize,
      })
      .then((result) => {
        if (!active) return;
        setItems(result.items);
        setTotalCount(result.totalCount);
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
  }, [appliedQuery, page, viewMode, hasActiveFilter]);

  // Fetch safe public detail modal
  useEffect(() => {
    if (selectedId === null) {
      setDetail(null);
      setDetailImageFailed(false);
      return;
    }
    let active = true;
    setDetailLoading(true);
    setDetailImageFailed(false);
    setError('');

    catalogService
      .getPublicResource(selectedId)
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

  const scrollToResults = () => {
    resultsRef.current?.scrollIntoView?.({ behavior: 'smooth', block: 'start' });
  };

  const handleSearch = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const cleaned = {
      search: query.search.trim(),
      resourceTypeId: query.resourceTypeId,
      subjectCategoryId: query.subjectCategoryId,
    };
    setError('');
    setPage(1);
    setAppliedQuery(cleaned);
    setViewMode('browse');
  };

  const handleGoHome = () => {
    const empty = { search: '', resourceTypeId: '', subjectCategoryId: '' };
    setQuery(empty);
    setAppliedQuery(empty);
    setPage(1);
    setViewMode('home');
    setError('');
  };

  const handleBrowseAll = () => {
    setPage(1);
    setViewMode('browse');
    scrollToResults();
  };

  const handleClearFilters = () => {
    const empty = { search: '', resourceTypeId: '', subjectCategoryId: '' };
    setQuery(empty);
    setAppliedQuery(empty);
    setPage(1);
    setViewMode('browse');
  };

  const markImageFailed = (resourceId: number) => {
    setFailedImages((prev) => (prev[resourceId] ? prev : { ...prev, [resourceId]: true }));
  };

  const openDetail = (resourceId: number, index: number) => {
    setSelectedPaletteIndex(index);
    setSelectedId(resourceId);
  };

  const selectedPalette = paletteForIndex(selectedPaletteIndex);
  const showingHomeSelection = viewMode === 'home' && !hasActiveFilter;

  return (
    <div className="pub-shell">
      <header className="pub-topbar">
        <div className="pub-topbar-inner">
          <Link className="pub-brand" to="/" onClick={handleGoHome}>
            <span className="pub-brand-mark">
              <BookOpenIcon size={20} />
            </span>
            <span className="pub-brand-text">
              <span className="pub-brand-title">Haramaya University</span>
              <span className="pub-brand-sub">University Library</span>
            </span>
          </Link>

          <nav className="pub-nav" aria-label="Public catalog navigation">
            <button type="button" className="pub-nav-btn" onClick={handleGoHome}>
              Library home
            </button>
            <button type="button" className="pub-nav-btn is-active" onClick={handleBrowseAll}>
              <BookOpenIcon size={16} />
              <span>Browse catalog</span>
            </button>
          </nav>
        </div>
      </header>

      <section className="pub-hero" aria-label="Haramaya University Library">
        <div className="pub-hero-content">
          <p className="pub-hero-eyebrow">
            <span className="pub-hero-dash" aria-hidden="true" />
            <span>Haramaya University Library</span>
          </p>
          <h1>Explore the library collection.</h1>
          <p className="pub-hero-subtitle">
            Discover books, journals, and research in the university library&apos;s public catalog.
          </p>
        </div>
        <div className="pub-hero-media">
          <img
            src="/images/hero-library.jpg"
            alt="Sunlit Haramaya University Library reading room overlooking the Ethiopian highlands"
            className="pub-hero-img"
          />
        </div>
      </section>

      <main className="pub-main">
        <section className="pub-search-card" aria-label="Search public catalog">
          <form className="pub-search-form" onSubmit={handleSearch}>
            <div className="pub-field pub-search-field-wide">
              <label htmlFor="public-search">Search by title or author</label>
              <div className="pub-input-wrap">
                <span className="pub-input-icon">
                  <SearchIcon />
                </span>
                <input
                  id="public-search"
                  className="pub-input"
                  value={query.search}
                  onChange={(event) => setQuery({ ...query, search: event.target.value })}
                  placeholder="Enter a title or author"
                />
              </div>
            </div>

            <div className="pub-field">
              <label htmlFor="public-resource-type">Resource type</label>
              <select
                id="public-resource-type"
                className="pub-select"
                value={query.resourceTypeId}
                onChange={(event) => setQuery({ ...query, resourceTypeId: event.target.value })}
              >
                <option value="">All resource types</option>
                {resourceTypes.map((type) => (
                  <option key={type.id} value={String(type.id)}>
                    {type.name}
                  </option>
                ))}
              </select>
            </div>

            <div className="pub-field">
              <label htmlFor="public-subject-category">Subject category</label>
              <select
                id="public-subject-category"
                className="pub-select"
                value={query.subjectCategoryId}
                onChange={(event) => setQuery({ ...query, subjectCategoryId: event.target.value })}
              >
                <option value="">All subjects</option>
                {subjectCategories.map((subject) => (
                  <option key={subject.id} value={String(subject.id)}>
                    {subject.name}
                  </option>
                ))}
              </select>
            </div>

            <button type="submit" className="pub-search-btn">
              Search
            </button>
          </form>
        </section>

        {error && (
          <div className="alert alert-danger" role="alert">
            {error}
          </div>
        )}

        <section className="pub-results" aria-label="Public catalog results" ref={resultsRef}>
          <div className="pub-section-header">
            <div>
              <h2>
                {showingHomeSelection
                  ? 'Discover selected resources'
                  : hasActiveFilter
                    ? 'Search results'
                    : 'All library resources'}
              </h2>
              <p>
                {showingHomeSelection
                  ? 'A selection of books from the library collection.'
                  : totalCount === 0
                    ? 'No resources match your current filters.'
                    : `Showing ${items.length} of ${totalCount} ${totalCount === 1 ? 'resource' : 'resources'}.`}
              </p>
            </div>

            {showingHomeSelection ? (
              <button type="button" className="pub-outline-btn" onClick={handleBrowseAll}>
                Browse all resources
              </button>
            ) : hasActiveFilter ? (
              <button type="button" className="pub-outline-btn" onClick={handleClearFilters}>
                Clear filters
              </button>
            ) : (
              <button type="button" className="pub-outline-btn" onClick={handleGoHome}>
                Selected resources
              </button>
            )}
          </div>

          {loading ? (
            <div className="pub-loading-grid" role="status" aria-label="Searching catalog">
              {Array.from({ length: HOME_SELECTION_COUNT }).map((_, index) => (
                <div className="pub-skeleton-card" key={index} />
              ))}
            </div>
          ) : items.length === 0 ? (
            <div className="pub-empty">
              <h3>No matching resources</h3>
              <p>Try a different title, author, resource type, or subject category.</p>
            </div>
          ) : (
            <div className="pub-grid">
              {items.map((item, index) => {
                const palette = paletteForIndex(index);
                const isAvailable = item.availabilityStatus === 'Available';
                const authorsText = item.authors.join(', ') || 'Author not listed';
                const showImage = Boolean(item.coverImagePath) && !failedImages[item.resourceId];

                return (
                  <article
                    className="pub-card"
                    key={item.resourceId}
                    style={
                      {
                        '--pub-stage': palette.stage,
                        '--pub-cover': palette.cover,
                      } as CSSProperties
                    }
                  >
                    <button
                      type="button"
                      className="pub-card-btn"
                      onClick={() => openDetail(item.resourceId, index)}
                      aria-label={`View details for ${item.title}`}
                    >
                      <div className="pub-card-stage">
                        <div className="pub-book-frame">
                          {showImage ? (
                            <img
                              src={item.coverImagePath!}
                              alt={`Cover of ${item.title}`}
                              className="pub-book-img"
                              onError={() => markImageFailed(item.resourceId)}
                            />
                          ) : (
                            <div className="pub-book-mockup" aria-hidden="true">
                              <span className="pub-book-mockup-title">{item.title}</span>
                              <span className="pub-book-mockup-author">{authorsText}</span>
                            </div>
                          )}
                        </div>
                      </div>

                      <div className="pub-card-body">
                        <h3 className="pub-card-title">{item.title}</h3>
                        <p className="pub-card-meta">
                          {authorsText} · {item.publicationYear}
                        </p>
                        <div className="pub-card-status-row">
                          <span className={`pub-status ${isAvailable ? 'is-available' : 'is-unavailable'}`}>
                            <span className="pub-status-dot" aria-hidden="true" />
                            <span>{item.availabilityStatus}</span>
                          </span>
                        </div>
                      </div>
                    </button>
                  </article>
                );
              })}
            </div>
          )}

          {!showingHomeSelection && totalPages > 1 && (
            <div className="pub-pagination">
              <button
                type="button"
                className="pub-outline-btn"
                disabled={page <= 1}
                onClick={() => setPage((value) => value - 1)}
              >
                Previous
              </button>
              <span>
                Page {page} of {totalPages}
              </span>
              <button
                type="button"
                className="pub-outline-btn"
                disabled={page >= totalPages}
                onClick={() => setPage((value) => value + 1)}
              >
                Next
              </button>
            </div>
          )}
        </section>

        {(detailLoading || detail) && (
          <div
            className="pub-detail-backdrop"
            role="presentation"
            onClick={(event) => {
              if (event.target === event.currentTarget) setSelectedId(null);
            }}
          >
            <section
              className="pub-detail-dialog"
              role="dialog"
              aria-modal="true"
              aria-labelledby="public-detail-title"
              style={
                {
                  '--pub-stage': selectedPalette.stage,
                  '--pub-cover': selectedPalette.cover,
                } as CSSProperties
              }
            >
              <button
                type="button"
                className="pub-detail-close"
                aria-label="Close details"
                onClick={() => setSelectedId(null)}
              >
                Close
              </button>

              {detailLoading ? (
                <div className="inline-loading" role="status">
                  Loading details…
                </div>
              ) : (
                detail && (
                  <div className="pub-detail-layout">
                    <div className="pub-detail-stage">
                      <div className="pub-book-frame pub-book-frame-lg">
                        {detail.coverImagePath && !detailImageFailed ? (
                          <img
                            src={detail.coverImagePath}
                            alt={`Cover of ${detail.title}`}
                            className="pub-book-img"
                            onError={() => setDetailImageFailed(true)}
                          />
                        ) : (
                          <div className="pub-book-mockup pub-book-mockup-lg" aria-hidden="true">
                            <span className="pub-book-mockup-title">{detail.title}</span>
                            <span className="pub-book-mockup-author">
                              {detail.authors.join(', ') || 'Author not listed'}
                            </span>
                          </div>
                        )}
                      </div>
                    </div>

                    <div className="pub-detail-body">
                      <p className="pub-detail-eyebrow">Catalog detail</p>
                      <h2 id="public-detail-title">{detail.title}</h2>
                      <p className="pub-detail-authors">
                        {detail.authors.join(', ') || 'Author not listed'}
                      </p>

                      <dl className="pub-detail-grid">
                        <div>
                          <dt>Type</dt>
                          <dd>{detail.resourceTypeName}</dd>
                        </div>
                        <div>
                          <dt>Subject</dt>
                          <dd>{detail.subjectCategoryName}</dd>
                        </div>
                        <div>
                          <dt>Publication year</dt>
                          <dd>{detail.publicationYear}</dd>
                        </div>
                        <div>
                          <dt>Publisher</dt>
                          <dd>{detail.publisher || 'Not listed'}</dd>
                        </div>
                        <div>
                          <dt>ISBN / ISSN</dt>
                          <dd>{detail.isbnIssn || 'Not listed'}</dd>
                        </div>
                        <div>
                          <dt>Availability</dt>
                          <dd>
                            <span
                              className={`pub-status ${
                                detail.availabilityStatus === 'Available'
                                  ? 'is-available'
                                  : 'is-unavailable'
                              }`}
                            >
                              <span className="pub-status-dot" aria-hidden="true" />
                              <span>{detail.availabilityStatus}</span>
                            </span>
                          </dd>
                        </div>
                      </dl>

                      <p className="pub-detail-note">
                        Availability is informational. Borrowing and reservations are handled by library staff.
                      </p>
                    </div>
                  </div>
                )
              )}
            </section>
          </div>
        )}
      </main>

      <footer className="pub-footer">
        <div className="pub-footer-inner">
          <span>Haramaya University Library</span>
          <span className="pub-footer-meta">Public Catalog &nbsp;/&nbsp; Haramaya, Ethiopia</span>
        </div>
      </footer>
    </div>
  );
}
