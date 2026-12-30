import { useCallback, useEffect, useState } from 'react';
import { ApiError } from '../../types/auth';
import type { DashboardMetric, DashboardSnapshot } from '../../types/dashboard';
import { dashboardService } from '../../services/dashboardService';
import { useAuth } from '../../hooks/useAuth';
import '../catalog/feature-pages.css';

function messageFor(error: unknown): string {
  return error instanceof ApiError ? error.message : 'The request could not be completed. Try again.';
}

function formatUpdated(value: string): string {
  return new Intl.DateTimeFormat('en-GB', {
    dateStyle: 'medium',
    timeStyle: 'short',
    timeZone: 'Africa/Addis_Ababa',
  }).format(new Date(value)) + ' EAT';
}

function MetricTile({ metric }: { metric: DashboardMetric }) {
  return <article className="card report-metric">
    <p>{metric.label}</p>
    <strong>{metric.value ?? 'Unavailable'}</strong>
    <span>{metric.description}</span>
    {metric.error && <small className="field-error">{metric.error}</small>}
  </article>;
}

export function ReportsPage() {
  const { user } = useAuth();
  const [snapshot, setSnapshot] = useState<DashboardSnapshot | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    if (!user) return;
    setLoading(true);
    setError('');
    try {
      setSnapshot(await dashboardService.loadSnapshot(user.role));
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setLoading(false);
    }
  }, [user]);

  useEffect(() => { void load(); }, [load]);

  return <div className="feature-page">
    <header className="page-header feature-page-header"><div><p className="eyebrow">Task 24 · Manager administration</p><h1>Reports &amp; Statistics</h1><p>Verified current operational totals from the existing authorized APIs.</p></div><button type="button" className="btn btn-secondary" onClick={() => void load()} disabled={loading}>{loading ? 'Refreshing…' : 'Refresh metrics'}</button></header>
    {error && <div className="alert alert-danger" role="alert">{error}</div>}
    <div className="alert alert-warning" role="status"><strong>Detailed reports are not yet available.</strong> The current backend does not expose the six Manager report endpoints, date-range report queries, or export APIs. Metrics below are live API counts only; no report values are generated or inferred in the frontend.</div>
    {loading && !snapshot ? <div className="inline-loading" role="status">Loading current library metrics…</div> : snapshot && <><div className="report-metrics-grid">{snapshot.metrics.map((metric) => <MetricTile key={metric.key} metric={metric} />)}</div><p className="field-hint">Last refreshed {formatUpdated(snapshot.loadedAtIso)}. Counts are read from existing endpoints and are not historical trends.</p></>}
    {!loading && !snapshot && <div className="empty-state"><h2>Metrics unavailable</h2><p>Could not retrieve live values. Check the API connection and retry.</p><button className="btn btn-primary" type="button" onClick={() => void load()}>Retry</button></div>}
  </div>;
}
