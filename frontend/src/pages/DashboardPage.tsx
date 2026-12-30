import { Link } from 'react-router-dom';
import { useAuth } from '../hooks/useAuth';
import { getAuthorizedNavItems } from '../utils/navigation';

export function DashboardPage() {
  const { user } = useAuth();
  if (!user) return null;

  const isManager = user.role === 'Manager';
  const modules = getAuthorizedNavItems(user.role).filter((item) => item.key !== 'dashboard');

  return (
    <>
      <div className="page-header">
        <h1>Welcome, {user.fullName}</h1>
        <p>
          Signed in as{' '}
          <strong>{isManager ? 'Library Manager' : 'Library Assistant'}</strong> ({user.email}).
        </p>
      </div>

      <section className="card" aria-label="Workspace status">
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.75rem' }}>
          <div>
            <h2 style={{ margin: 0, fontSize: '1.1rem' }}>Staff Workspace Foundation</h2>
            <p style={{ margin: '0.25rem 0 0', color: 'var(--color-ink-secondary)', fontSize: '0.9rem' }}>
              Authentication, session handling, and role-aware navigation are active. Domain modules will be enabled in subsequent prompts.
            </p>
          </div>
          <span className={`pill ${isManager ? 'pill-info' : 'pill-success'}`}>
            {user.accountStatus}
          </span>
        </div>
      </section>

      <section aria-label="Authorized modules">
        <h2 style={{ margin: '0 0 0.75rem', fontSize: '1.05rem', color: 'var(--color-ink-primary)' }}>
          {isManager ? 'Authorized Operations & Administration Modules' : 'Authorized Operations Modules'}
        </h2>
        <div className="grid-cards">
          {modules.map((item) => (
            <article key={item.key} className="module-card">
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: '0.5rem' }}>
                <h3>{item.implemented ? <Link to={item.path}>{item.label}</Link> : item.label}</h3>
                <span className={`pill ${item.implemented ? 'pill-success' : 'pill-neutral'}`}>
                  {item.implemented ? 'Active' : 'Planned'}
                </span>
              </div>
              <p>{item.description}</p>
            </article>
          ))}
        </div>
      </section>
    </>
  );
}
