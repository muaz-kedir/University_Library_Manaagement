import { Link } from 'react-router-dom';
import { useAuth } from '../hooks/useAuth';

export function NotFoundPage() {
  const { isAuthenticated } = useAuth();

  return (
    <main className="status-page">
      <section className="status-card" aria-labelledby="notfound-title">
        <div className="status-code" aria-hidden="true">
          404
        </div>
        <h1 id="notfound-title">Page Not Found</h1>
        <p>The page you requested does not exist or may have been moved.</p>
        <div className="status-actions">
          <Link to={isAuthenticated ? '/dashboard' : '/login'} className="btn btn-primary">
            {isAuthenticated ? 'Go to Dashboard' : 'Go to Sign in'}
          </Link>
        </div>
      </section>
    </main>
  );
}
