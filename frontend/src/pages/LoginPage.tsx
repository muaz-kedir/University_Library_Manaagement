import { useState, type FormEvent } from 'react';
import { Navigate, useLocation, useNavigate } from 'react-router-dom';
import { LoadingScreen } from '../components/LoadingScreen';
import { useAuth } from '../hooks/useAuth';
import { ApiError } from '../types/auth';
import './login-page.css';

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

function BookOpenIcon({ size = 19 }: { size?: number }) {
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

function LockIcon() {
  return (
    <svg
      width="20"
      height="20"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.9"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <rect x="5" y="11" width="14" height="10" rx="2" />
      <path d="M8 11V7a4 4 0 0 1 8 0v4" />
    </svg>
  );
}

function OpenBookLineArt() {
  return (
    <svg
      className="auth-book-art"
      viewBox="0 0 460 260"
      fill="none"
      xmlns="http://www.w3.org/2000/svg"
      aria-hidden="true"
    >
      <g stroke="rgba(255,255,255,0.78)" strokeWidth="1.5" strokeLinejoin="round">
        {/* Spine vertical guide */}
        <path d="M238 66 V242" strokeOpacity="0.65" />
        {/* Outer left cover corner */}
        <path d="M28 46 V196 L238 244 L448 196 V46" strokeOpacity="0.7" />
        {/* Stacked curving open pages */}
        <path d="M46 28 Q144 26 238 72 Q332 26 430 28 V176 Q332 184 238 232 Q144 184 46 176 Z" />
        <path d="M46 48 Q144 48 238 92 Q332 48 430 48" />
        <path d="M46 68 Q144 70 238 112 Q332 70 430 68" />
        <path d="M46 88 Q144 92 238 132 Q332 92 430 88" />
        <path d="M46 108 Q144 114 238 152 Q332 114 430 108" />
        <path d="M46 128 Q144 136 238 172 Q332 136 430 128" />
        <path d="M46 148 Q144 158 238 192 Q332 158 430 148" />
        <path d="M46 168 Q144 178 238 212 Q332 178 430 168" />
      </g>
    </svg>
  );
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
    <div className="auth-page">
      <section className="auth-panel-brand" aria-label="System overview">
        <div className="auth-brand-row">
          <span className="auth-brand-badge">
            <BookOpenIcon size={19} />
          </span>
          <div>
            <div className="auth-brand-name">Haramaya University</div>
            <div className="auth-brand-unit">University Library</div>
          </div>
        </div>

        <div className="auth-brand-copy">
          <p className="auth-brand-eyebrow">
            <span className="auth-brand-dash" aria-hidden="true" />
            <span>Library Staff Platform</span>
          </p>
          <h2 className="auth-brand-heading">
            University Library
            <br />
            Management System
          </h2>
          <p className="auth-brand-desc">
            Manage the collection, circulation, and member records.
          </p>
        </div>

        <p className="auth-brand-location">Haramaya, Ethiopia</p>

        <OpenBookLineArt />
      </section>

      <main className="auth-panel-form">
        <div className="auth-signin-card">
          <span className="auth-lock-badge">
            <LockIcon />
          </span>

          <div className="auth-signin-heading">
            <h1>Staff Sign In</h1>
            <p>Access is restricted to authorized library staff.</p>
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

          <form className="auth-signin-form" onSubmit={handleSubmit} noValidate>
            <div className="auth-field">
              <label htmlFor="username">Username</label>
              <input
                id="username"
                name="username"
                type="text"
                className="auth-input"
                autoComplete="username"
                value={username}
                onChange={(event) => {
                  setUsername(event.target.value);
                  if (fieldErrors.username) setFieldErrors((prev) => ({ ...prev, username: undefined }));
                }}
                aria-invalid={Boolean(fieldErrors.username)}
                aria-describedby={fieldErrors.username ? 'username-error' : undefined}
                disabled={isSubmitting}
                placeholder="Enter your username"
              />
              {fieldErrors.username && (
                <span id="username-error" className="field-error" role="alert">
                  {fieldErrors.username}
                </span>
              )}
            </div>

            <div className="auth-field">
              <label htmlFor="password">Password</label>
              <div className="auth-password-wrap">
                <input
                  id="password"
                  name="password"
                  type={showPassword ? 'text' : 'password'}
                  className="auth-input auth-password-input"
                  autoComplete="current-password"
                  value={password}
                  onChange={(event) => {
                    setPassword(event.target.value);
                    if (fieldErrors.password) setFieldErrors((prev) => ({ ...prev, password: undefined }));
                  }}
                  aria-invalid={Boolean(fieldErrors.password)}
                  aria-describedby={fieldErrors.password ? 'password-error' : undefined}
                  disabled={isSubmitting}
                  placeholder="Enter your password"
                />
                <button
                  type="button"
                  className="auth-password-toggle"
                  onClick={() => setShowPassword((visible) => !visible)}
                  aria-label={showPassword ? 'Hide password' : 'Show password'}
                  aria-pressed={showPassword}
                  disabled={isSubmitting}
                >
                  {showPassword ? (
                    <svg
                      width="18"
                      height="18"
                      viewBox="0 0 24 24"
                      fill="none"
                      stroke="currentColor"
                      strokeWidth="1.9"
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
                      width="18"
                      height="18"
                      viewBox="0 0 24 24"
                      fill="none"
                      stroke="currentColor"
                      strokeWidth="1.9"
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

            <button type="submit" className="auth-submit-btn" disabled={isSubmitting}>
              {isSubmitting ? 'Signing in…' : 'Sign In'}
            </button>
          </form>
        </div>
      </main>
    </div>
  );
}
