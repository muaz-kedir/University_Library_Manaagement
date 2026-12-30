import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../hooks/useAuth';
import { dashboardService } from '../services/dashboardService';
import type { DashboardMetric, DashboardSnapshot } from '../types/dashboard';
import { getAuthorizedNavItems } from '../utils/navigation';

function formatEatTimestamp(isoString: string | null): string | null {
  if (!isoString) return null;
  const parsed = new Date(isoString);
  if (Number.isNaN(parsed.getTime())) return null;
  try {
    return (
      new Intl.DateTimeFormat('en-GB', {
        timeZone: 'Africa/Addis_Ababa',
        day: '2-digit',
        month: 'short',
        year: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
        hour12: false,
      }).format(parsed) + ' EAT'
    );
  } catch {
    return parsed.toISOString();
  }
}

function getMetricToneClass(metric: DashboardMetric): string {
  if (metric.value === null) return 'metric-card-unavailable';
  if (metric.key === 'overdue-items' && (metric.rawValue ?? 0) > 0) return 'metric-card-danger';
  if (
    (metric.key === 'pending-resolutions' || metric.key === 'waiting-reservations') &&
    (metric.rawValue ?? 0) > 0
  ) {
    return 'metric-card-warning';
  }
  return `metric-card-${metric.tone}`;
}

function renderIcon(key: string): ReactNode {
  const props = {
    width: 17,
    height: 17,
    viewBox: '0 0 24 24',
    fill: 'none',
    stroke: 'currentColor',
    strokeWidth: 1.9,
    strokeLinecap: 'round' as const,
    strokeLinejoin: 'round' as const,
    'aria-hidden': true,
  };

  switch (key) {
    case 'active-resources':
    case 'catalog':
      return (
        <svg {...props}>
          <path d="M4 19.5A2.5 2.5 0 0 1 6.5 17H20" />
          <path d="M6.5 2H20v20H6.5A2.5 2.5 0 0 1 4 19.5v-15A2.5 2.5 0 0 1 6.5 2z" />
        </svg>
      );
    case 'active-members':
    case 'members':
      return (
        <svg {...props}>
          <path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2" />
          <circle cx="9" cy="7" r="4" />
          <path d="M22 21v-2a4 4 0 0 0-3-3.87" />
          <path d="M16 3.13a4 4 0 0 1 0 7.75" />
        </svg>
      );
    case 'open-loan-items':
    case 'circulation':
      return (
        <svg {...props}>
          <polyline points="17 1 21 5 17 9" />
          <path d="M3 11V9a4 4 0 0 1 4-4h14" />
          <polyline points="7 23 3 19 7 15" />
          <path d="M21 13v2a4 4 0 0 1-4 4H3" />
        </svg>
      );
    case 'overdue-items':
      return (
        <svg {...props}>
          <circle cx="12" cy="12" r="10" />
          <polyline points="12 6 12 12 16 14" />
        </svg>
      );
    case 'waiting-reservations':
    case 'reservations':
      return (
        <svg {...props}>
          <path d="M19 21l-7-5-7 5V5a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2z" />
        </svg>
      );
    case 'collection-period':
      return (
        <svg {...props}>
          <path d="M5 22h14" />
          <path d="M5 2h14" />
          <path d="M17 22v-4.172a2 2 0 0 0-.586-1.414L12 12l-4.414 4.414A2 2 0 0 0 7 17.828V22" />
          <path d="M7 2v4.172a2 2 0 0 0 .586 1.414L12 12l4.414-4.414A2 2 0 0 0 17 6.172V2" />
        </svg>
      );
    case 'pending-resolutions':
    case 'resolutions':
      return (
        <svg {...props}>
          <path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z" />
          <line x1="12" y1="9" x2="12" y2="13" />
          <line x1="12" y1="17" x2="12.01" y2="17" />
        </svg>
      );
    case 'staff-accounts':
    case 'staff':
      return (
        <svg {...props}>
          <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z" />
        </svg>
      );
    case 'reports':
      return (
        <svg {...props}>
          <line x1="18" y1="20" x2="18" y2="10" />
          <line x1="12" y1="20" x2="12" y2="4" />
          <line x1="6" y1="20" x2="6" y2="14" />
        </svg>
      );
    case 'configuration':
      return (
        <svg {...props}>
          <circle cx="12" cy="12" r="3" />
          <path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 1 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 1 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 1 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9c.26.604.852.997 1.51 1H21a2 2 0 1 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z" />
        </svg>
      );
    default:
      return (
        <svg {...props}>
          <rect x="3" y="3" width="7" height="7" />
          <rect x="14" y="3" width="7" height="7" />
          <rect x="14" y="14" width="7" height="7" />
          <rect x="3" y="14" width="7" height="7" />
        </svg>
      );
  }
}

const MODULE_SHORT_LABELS: Record<string, string> = {
  catalog: 'Resources, authors & copies',
  members: 'Registrations & status',
  circulation: 'Borrow, renew & return',
  reservations: 'Queues & hold pickups',
  resolutions: 'Damaged & lost copies',
  reports: 'Operational summaries',
  configuration: 'Categories & hold window',
  staff: 'Accounts & roles',
};

export function DashboardPage() {
  const { user, expiresAtUtc } = useAuth();
  const [snapshot, setSnapshot] = useState<DashboardSnapshot | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const role = user?.role ?? null;

  const fetchSnapshot = useCallback(async () => {
    if (!role) return;
    setIsLoading(true);
    setLoadError(null);
    try {
      const next = await dashboardService.loadSnapshot(role);
      setSnapshot(next);
    } catch {
      setLoadError('Unable to load library counts. Please try again.');
    } finally {
      setIsLoading(false);
    }
  }, [role]);

  useEffect(() => {
    void fetchSnapshot();
  }, [fetchSnapshot]);

  const authorizedModules = useMemo(() => {
    if (!user) return [];
    return getAuthorizedNavItems(user.role).filter((item) => item.key !== 'dashboard');
  }, [user]);

  const moduleByKey = useMemo(() => {
    return new Map(authorizedModules.map((item) => [item.key, item]));
  }, [authorizedModules]);

  if (!user) return null;

  const isManager = user.role === 'Manager';
  const expectedMetricCount = isManager ? 8 : 6;
  const metricsGridClass = isManager
    ? 'dashboard-metrics-grid dashboard-metrics-grid-4'
    : 'dashboard-metrics-grid dashboard-metrics-grid-3';
  const sessionExpiryText = formatEatTimestamp(expiresAtUtc);
  const lastUpdatedText = formatEatTimestamp(snapshot?.loadedAtIso ?? null);
  const allMetricsFailed = Boolean(
    snapshot && snapshot.metrics.length > 0 && snapshot.failedCount === snapshot.metrics.length,
  );
  const partialMetricsFailed = Boolean(
    snapshot && snapshot.failedCount > 0 && snapshot.failedCount < snapshot.metrics.length,
  );
  const operationsModules = authorizedModules.filter((item) => item.section === 'Operations');
  const administrationModules = authorizedModules.filter((item) => item.section === 'Administration');

  return (
    <div className="dashboard-page">
      <header className="dashboard-welcome">
        <div className="dashboard-welcome-main">
          <div className="dashboard-eyebrow">
            <span className="dashboard-eyebrow-rule" aria-hidden="true" />
            <span>Haramaya University Central Library</span>
          </div>
          <h1>Welcome, {user.fullName}</h1>
          <div className="dashboard-welcome-meta">
            <span>{user.email}</span>
            <span className="dashboard-meta-dot" aria-hidden="true">&bull;</span>
            <span className={`pill ${user.accountStatus === 'Active' ? 'pill-success' : 'pill-neutral'}`}>
              {user.accountStatus}
            </span>
            {sessionExpiryText && (
              <>
                <span className="dashboard-meta-dot" aria-hidden="true">&bull;</span>
                <span>Session until {sessionExpiryText}</span>
              </>
            )}
          </div>
        </div>

        <button
          type="button"
          className="btn btn-secondary btn-compact"
          onClick={() => void fetchSnapshot()}
          disabled={isLoading}
        >
          <svg
            width="14"
            height="14"
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            strokeWidth="2.1"
            strokeLinecap="round"
            strokeLinejoin="round"
            aria-hidden="true"
            className={isLoading ? 'spin-icon' : undefined}
          >
            <polyline points="23 4 23 10 17 10" />
            <polyline points="1 20 1 14 7 14" />
            <path d="M3.51 9a9 9 0 0 1 14.85-3.36L23 10M1 14l4.64 4.36A9 9 0 0 0 20.49 15" />
          </svg>
          {isLoading ? 'Refreshing…' : 'Refresh'}
        </button>
      </header>

      <section aria-label="Library overview" aria-busy={isLoading}>
        <div className="dashboard-section-header">
          <h2>Library Overview</h2>
          <span className="dashboard-updated-text">
            {lastUpdatedText ? `Updated ${lastUpdatedText}` : 'Loaded on demand'}
          </span>
        </div>

        {(loadError || allMetricsFailed) && (
          <div className="alert alert-danger dashboard-inline-alert" role="alert">
            <span>{loadError ?? 'Unable to load library counts. Please try again.'}</span>
            <button
              type="button"
              className="btn btn-secondary btn-compact"
              onClick={() => void fetchSnapshot()}
              disabled={isLoading}
            >
              Retry
            </button>
          </div>
        )}

        {partialMetricsFailed && (
          <div className="alert alert-warning dashboard-inline-alert" role="alert">
            <span>
              {snapshot?.failedCount} count{snapshot?.failedCount === 1 ? '' : 's'} could not be loaded.
            </span>
            <button
              type="button"
              className="btn btn-secondary btn-compact"
              onClick={() => void fetchSnapshot()}
              disabled={isLoading}
            >
              Retry
            </button>
          </div>
        )}

        {isLoading && !snapshot ? (
          <div className={metricsGridClass} role="status" aria-live="polite">
            <span className="sr-only">Loading library overview…</span>
            {Array.from({ length: expectedMetricCount }).map((_, idx) => (
              <div key={idx} className="metric-card metric-skeleton" aria-hidden="true">
                <div className="skeleton-line skeleton-line-short" />
                <div className="skeleton-line skeleton-line-value" />
                <div className="skeleton-line skeleton-line-long" />
              </div>
            ))}
          </div>
        ) : snapshot ? (
          <div className={metricsGridClass}>
            {snapshot.metrics.map((metric) => {
              const targetModule = moduleByKey.get(metric.navKey);
              const isLinkable = Boolean(targetModule && targetModule.implemented);
              const toneClass = getMetricToneClass(metric);
              const cardBody = (
                <>
                  <div className="metric-card-top">
                    <span className="metric-label">{metric.label}</span>
                    <span className="metric-icon" aria-hidden="true">
                      {renderIcon(metric.key)}
                    </span>
                  </div>
                  <div className="metric-value">
                    {metric.value !== null ? metric.value : 'Unavailable'}
                  </div>
                  {metric.value === null && (
                    <span className="metric-error-text">{metric.error ?? 'Could not load'}</span>
                  )}
                </>
              );

              return isLinkable && targetModule ? (
                <Link
                  key={metric.key}
                  to={targetModule.path}
                  className={`metric-card metric-card-link ${toneClass}`}
                >
                  {cardBody}
                </Link>
              ) : (
                <article key={metric.key} className={`metric-card ${toneClass}`}>
                  {cardBody}
                </article>
              );
            })}
          </div>
        ) : null}
      </section>

      <section aria-label="Workspace modules">
        <div className="dashboard-section-header">
          <h2>Workspace Modules</h2>
        </div>

        <div className="dashboard-module-group">
          {administrationModules.length > 0 && <h3 className="dashboard-group-title">Operations</h3>}
          <div className="dashboard-modules-grid">
            {operationsModules.map((item) => (
              <ModuleCard key={item.key} item={item} />
            ))}
          </div>
        </div>

        {administrationModules.length > 0 && (
          <div className="dashboard-module-group">
            <h3 className="dashboard-group-title">Administration</h3>
            <div className="dashboard-modules-grid">
              {administrationModules.map((item) => (
                <ModuleCard key={item.key} item={item} />
              ))}
            </div>
          </div>
        )}
      </section>
    </div>
  );
}

interface ModuleCardProps {
  item: ReturnType<typeof getAuthorizedNavItems>[number];
}

function ModuleCard({ item }: ModuleCardProps) {
  const shortText = MODULE_SHORT_LABELS[item.key] ?? item.description;

  if (item.implemented) {
    return (
      <Link to={item.path} className="module-card module-card-link">
        <div className="module-card-row">
          <span className="module-icon" aria-hidden="true">
            {renderIcon(item.key)}
          </span>
          <div className="module-card-body">
            <div className="module-card-header">
              <h4>{item.label}</h4>
              <span className="module-open-arrow" aria-hidden="true">&rarr;</span>
            </div>
            <p>{shortText}</p>
          </div>
        </div>
      </Link>
    );
  }

  return (
    <article className="module-card module-card-planned" aria-disabled="true">
      <div className="module-card-row">
        <span className="module-icon module-icon-muted" aria-hidden="true">
          {renderIcon(item.key)}
        </span>
        <div className="module-card-body">
          <div className="module-card-header">
            <h4>{item.label}</h4>
            <span className="pill pill-neutral">Coming soon</span>
          </div>
          <p>{shortText}</p>
        </div>
      </div>
    </article>
  );
}
