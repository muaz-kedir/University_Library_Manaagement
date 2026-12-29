import { Link } from 'react-router-dom';
import { useAuth } from '../hooks/useAuth';

export function ForbiddenPage() {
  const { isAuthenticated, user } = useAuth();

  return (
    <main className="status-page">
      <section className="status-card" aria-labelledby="forbidden-title">
        <div className="status-code" aria-hidden="true">
          403
        </div>
        <h1 id="forbidden-title">Access Forbidden</h1>
        <p>
          {user
            ? `Your current role (${user.role === 'Manager' ? 'Library Manager' : 'Library Assistant'}) does not have permission to view this page.`
            : 'You do not have permission to access this resource.'}
        </p>
        <div className="status-actions">
          <Link to={isAuthenticated ? '/dashboard' : '/login'} className="btn btn-primary">
            {isAuthenticated ? 'Go to Dashboard' : 'Sign in'}
          </Link>
        </div>
      </section>
    </main>
  );
}
