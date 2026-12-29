import { Link } from 'react-router-dom';

interface ModulePlaceholderPageProps {
  title: string;
  description: string;
  managerOnly?: boolean;
}

export function ModulePlaceholderPage({
  title,
  description,
  managerOnly = false,
}: ModulePlaceholderPageProps) {
  return (
    <>
      <div className="page-header">
        <div style={{ display: 'flex', alignItems: 'center', gap: '0.6rem', flexWrap: 'wrap' }}>
          <h1>{title}</h1>
          {managerOnly && <span className="pill pill-info">Library Manager only</span>}
          <span className="pill pill-neutral">Coming in next prompt</span>
        </div>
        <p>{description}</p>
      </div>

      <section className="card">
        <p style={{ margin: '0 0 1rem', color: 'var(--color-ink-secondary)' }}>
          This workspace route is protected by frontend role guards and reserved for the upcoming module implementation. Server-side authorization continues to enforce all access rules on every API call.
        </p>
        <Link to="/dashboard" className="btn btn-secondary">
          Return to Dashboard
        </Link>
      </section>
    </>
  );
}
