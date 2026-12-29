import { useState, type FormEvent } from 'react';
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom';
import { LoadingScreen } from '../components/LoadingScreen';
import { useAuth } from '../hooks/useAuth';
import { ApiError } from '../types/auth';

interface FormErrors {
  username?: string;
  password?: string;
}

/** Client-side validation mirroring Library.Application.Validators.LoginRequestValidator. */
function validateCredentials(username: string, password: string): FormErrors {
  const errors: FormErrors = {};
  const trimmedUsername = username.trim();

  if (!trimmedUsername) {
    errors.username = 'Username is required.';
  } else if (trimmedUsername.length > 50) {
    errors.username = 'Username must not exceed 50 characters.';
  }

  if (!password) {
    errors.password = 'Password is required.';
  } else if (password.length > 128) {
    errors.password = 'Password must not exceed 128 characters.';
  }

  return errors;
}

export function LoginPage() {
  const { isAuthenticated, isLoading, sessionExpired, login, clearSessionExpiredNotice } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const redirectTarget = (location.state as { from?: string } | null)?.from || '/dashboard';

  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [fieldErrors, setFieldErrors] = useState<FormErrors>({});
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  if (isLoading) {
    return <LoadingScreen />;
  }

  if (isAuthenticated) {
    return <Navigate to={redirectTarget} replace />;
  }

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    clearSessionExpiredNotice();
    setSubmitError(null);

    const validationErrors = validateCredentials(username, password);
    setFieldErrors(validationErrors);
    if (Object.keys(validationErrors).length > 0) {
      return;
    }

    setIsSubmitting(true);
    try {
      await login({ username: username.trim(), password });
      setPassword('');
      navigate(redirectTarget, { replace: true });
    } catch (error) {
      if (error instanceof ApiError) {
        const mappedErrors: FormErrors = {};
        if (error.fieldErrors.Username?.[0]) mappedErrors.username = error.fieldErrors.Username[0];
        if (error.fieldErrors.Password?.[0]) mappedErrors.password = error.fieldErrors.Password[0];
        if (Object.keys(mappedErrors).length > 0) {
          setFieldErrors(mappedErrors);
        }
        setSubmitError(error.message);
      } else {
        setSubmitError('An unexpected error occurred while signing in.');
      }
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="auth-shell">
      <section className="auth-brand-panel" aria-label="System overview">
        <div>
          <span className="auth-brand-icon" aria-hidden="true">
            HU
          </span>
          <div className="auth-eyebrow" style={{ marginTop: '2.5rem' }}>
            <span className="auth-eyebrow-rule" aria-hidden="true" />
            <span>Haramaya University Central Library</span>
          </div>
          <h2 className="auth-brand-title">University Library Management System</h2>
          <p className="auth-brand-subtitle">
            Unified circulation, cataloging, member administration, reservations, and oversight reporting for authorized library staff.
          </p>
        </div>

        <div className="auth-brand-footer">
          Staff-only authentication. Registered library members are served at the circulation desk and do not sign in.
        </div>
      </section>

      <main className="auth-form-panel">
        <div className="auth-card">
          <div>
            <h1>Staff Sign In</h1>
            <p className="auth-card-subtitle">Enter your assigned library staff credentials to continue.</p>
          </div>

          {sessionExpired && (
            <div className="alert alert-warning" role="alert">
              Your session has expired or is no longer valid. Please sign in again.
            </div>
          )}

          {submitError && (
            <div className="alert alert-danger" role="alert">
              {submitError}
            </div>
          )}

          <form className="auth-form" onSubmit={handleSubmit} noValidate>
            <div className="field">
              <label htmlFor="username">Username</label>
              <input
                id="username"
                name="username"
                type="text"
                autoComplete="username"
                value={username}
                onChange={(event) => {
                  setUsername(event.target.value);
                  if (fieldErrors.username) setFieldErrors((prev) => ({ ...prev, username: undefined }));
                }}
                aria-invalid={Boolean(fieldErrors.username)}
                aria-describedby={fieldErrors.username ? 'username-error' : undefined}
                disabled={isSubmitting}
                placeholder="e.g., manager.admin"
              />
              {fieldErrors.username && (
                <span id="username-error" className="field-error" role="alert">
                  {fieldErrors.username}
                </span>
              )}
            </div>

            <div className="field">
              <label htmlFor="password">Password</label>
              <div className="password-input-wrapper">
                <input
                  id="password"
                  name="password"
                  type={showPassword ? 'text' : 'password'}
                  autoComplete="current-password"
                  value={password}
                  onChange={(event) => {
                    setPassword(event.target.value);
                    if (fieldErrors.password) setFieldErrors((prev) => ({ ...prev, password: undefined }));
                  }}
                  aria-invalid={Boolean(fieldErrors.password)}
                  aria-describedby={fieldErrors.password ? 'password-error' : undefined}
                  disabled={isSubmitting}
                  className="password-input"
                />
                <button
                  type="button"
                  className="password-toggle-btn"
                  onClick={() => setShowPassword((visible) => !visible)}
                  aria-label={showPassword ? 'Hide password' : 'Show password'}
                  aria-pressed={showPassword}
                  disabled={isSubmitting}
                >
                  {showPassword ? (
                    <svg
                      width="20"
                      height="20"
                      viewBox="0 0 24 24"
                      fill="none"
                      stroke="currentColor"
                      strokeWidth="2"
                      strokeLinecap="round"
                      strokeLinejoin="round"
                      aria-hidden="true"
                    >
                      <path d="M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94" />
                      <path d="M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 8 11 8a18.5 18.5 0 0 1-2.16 3.19" />
                      <path d="M14.12 14.12a3 3 0 1 1-4.24-4.24" />
                      <line x1="1" y1="1" x2="23" y2="23" />
                    </svg>
                  ) : (
                    <svg
                      width="20"
                      height="20"
                      viewBox="0 0 24 24"
                      fill="none"
                      stroke="currentColor"
                      strokeWidth="2"
                      strokeLinecap="round"
                      strokeLinejoin="round"
                      aria-hidden="true"
                    >
                      <path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z" />
                      <circle cx="12" cy="12" r="3" />
                    </svg>
                  )}
                </button>
              </div>
              {fieldErrors.password && (
                <span id="password-error" className="field-error" role="alert">
                  {fieldErrors.password}
                </span>
              )}
            </div>

            <button type="submit" className="btn btn-primary" disabled={isSubmitting}>
              {isSubmitting ? 'Signing in…' : 'Sign in'}
            </button>
          </form>
          <p className="login-public-link">
            Looking for library resources? <Link to="/public-catalog">Browse the public catalog</Link>
          </p>
        </div>
      </main>
    </div>
  );
}
