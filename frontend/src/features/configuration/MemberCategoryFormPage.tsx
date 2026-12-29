import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ApiError } from '../../types/auth';
import { configurationService } from './configurationService';
import type { MemberIdType } from './configurationTypes';
import './configuration.css';

interface MemberCategoryFormPageProps {
  mode: 'create' | 'edit';
}

interface FieldErrors {
  categoryName?: string;
  idType?: string;
  maxLoans?: string;
  loanDurationDays?: string;
  maxRenewals?: string;
  renewalAllowed?: string;
}

const RETURN_URL = '/admin/settings?tab=member-categories';

function parseWholeNumber(raw: string, min: number, label: string): { value: number | null; error?: string } {
  const trimmed = raw.trim();
  if (!trimmed) {
    return { value: null, error: `${label} is required.` };
  }
  if (!/^-?\d+$/.test(trimmed)) {
    return { value: null, error: `${label} must be a whole number.` };
  }
  const num = Number.parseInt(trimmed, 10);
  if (!Number.isSafeInteger(num) || num < min) {
    return { value: null, error: `${label} must be at least ${min}.` };
  }
  return { value: num };
}

export function MemberCategoryFormPage({ mode }: MemberCategoryFormPageProps) {
  const navigate = useNavigate();
  const params = useParams<{ id: string }>();
  const parsedId = mode === 'edit' ? Number.parseInt(params.id ?? '', 10) : null;
  const invalidId = mode === 'edit' && (!parsedId || !Number.isFinite(parsedId) || parsedId <= 0);

  // Create forms start empty with explicit placeholder selections.
  const [categoryName, setCategoryName] = useState('');
  const [originalName, setOriginalName] = useState('');
  const [idType, setIdType] = useState<'' | MemberIdType>('');
  const [maxLoans, setMaxLoans] = useState('');
  const [loanDurationDays, setLoanDurationDays] = useState('');
  const [maxRenewals, setMaxRenewals] = useState('');
  const [renewalAllowed, setRenewalAllowed] = useState<'' | 'true' | 'false'>('');

  const [isLoading, setIsLoading] = useState(mode === 'edit' && !invalidId);
  const [loadError, setLoadError] = useState<string | null>(
    invalidId ? 'Invalid member category identifier.' : null,
  );
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  const loadRecord = useCallback(async () => {
    if (mode !== 'edit' || invalidId || !parsedId) return;
    setIsLoading(true);
    setLoadError(null);
    try {
      const cat = await configurationService.getMemberCategory(parsedId);
      setCategoryName(cat.categoryName);
      setOriginalName(cat.categoryName);
      setIdType(cat.idType);
      setMaxLoans(String(cat.maxLoans));
      setLoanDurationDays(String(cat.loanDurationDays));
      setMaxRenewals(String(cat.maxRenewals));
      setRenewalAllowed(cat.renewalAllowed ? 'true' : 'false');
    } catch (error) {
      setLoadError(
        error instanceof ApiError
          ? error.message
          : 'Unable to load member category record.',
      );
    } finally {
      setIsLoading(false);
    }
  }, [invalidId, mode, parsedId]);

  useEffect(() => {
    void loadRecord();
  }, [loadRecord]);

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (isSaving || invalidId) return;

    setSubmitError(null);
    const errors: FieldErrors = {};

    const trimmedName = categoryName.trim();
    if (!trimmedName) {
      errors.categoryName = 'Category name is required.';
    } else if (trimmedName.length > 50) {
      errors.categoryName = 'Category name must not exceed 50 characters.';
    }

    if (idType !== 'University' && idType !== 'National') {
      errors.idType = 'ID type is required.';
    }

    // Validate borrowing limits and renewal eligibility independently (no cross-field block).
    const parsedMaxLoans = parseWholeNumber(maxLoans, 1, 'Maximum simultaneous loans');
    if (parsedMaxLoans.error) errors.maxLoans = parsedMaxLoans.error;

    const parsedDuration = parseWholeNumber(loanDurationDays, 1, 'Loan duration');
    if (parsedDuration.error) errors.loanDurationDays = parsedDuration.error;

    const parsedRenewals = parseWholeNumber(maxRenewals, 0, 'Maximum renewals');
    if (parsedRenewals.error) errors.maxRenewals = parsedRenewals.error;

    if (renewalAllowed !== 'true' && renewalAllowed !== 'false') {
      errors.renewalAllowed = 'Renewal eligibility is required.';
    }

    setFieldErrors(errors);
    if (
      Object.keys(errors).length > 0 ||
      (idType !== 'University' && idType !== 'National') ||
      (renewalAllowed !== 'true' && renewalAllowed !== 'false') ||
      parsedMaxLoans.value === null ||
      parsedDuration.value === null ||
      parsedRenewals.value === null
    ) {
      return;
    }

    const payload = {
      categoryName: trimmedName,
      idType,
      maxLoans: parsedMaxLoans.value,
      loanDurationDays: parsedDuration.value,
      maxRenewals: parsedRenewals.value,
      renewalAllowed: renewalAllowed === 'true',
    };

    setIsSaving(true);
    try {
      if (mode === 'create') {
        const created = await configurationService.createMemberCategory(payload);
        navigate(RETURN_URL, {
          replace: true,
          state: { notice: `Member category "${created.categoryName}" created.` },
        });
      } else if (parsedId) {
        const updated = await configurationService.updateMemberCategory(parsedId, payload);
        navigate(RETURN_URL, {
          replace: true,
          state: { notice: `Member category "${updated.categoryName}" updated.` },
        });
      }
    } catch (error) {
      if (error instanceof ApiError) {
        const mapped: FieldErrors = {};
        if (error.fieldErrors.CategoryName?.[0]) mapped.categoryName = error.fieldErrors.CategoryName[0];
        if (error.fieldErrors.IdType?.[0]) mapped.idType = error.fieldErrors.IdType[0];
        if (error.fieldErrors.MaxLoans?.[0]) mapped.maxLoans = error.fieldErrors.MaxLoans[0];
        if (error.fieldErrors.LoanDurationDays?.[0]) mapped.loanDurationDays = error.fieldErrors.LoanDurationDays[0];
        if (error.fieldErrors.MaxRenewals?.[0]) mapped.maxRenewals = error.fieldErrors.MaxRenewals[0];
        if (Object.keys(mapped).length > 0) {
          setFieldErrors(mapped);
        }
        setSubmitError(error.message);
      } else {
        setSubmitError('Unable to save member category. Please try again.');
      }
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <div className="config-page">
      <div className="config-header">
        <div>
          <nav className="config-breadcrumb" aria-label="Breadcrumb">
            <Link to="/admin/settings">Settings &amp; Lookups</Link>
            <span aria-hidden="true">&rsaquo;</span>
            <Link to={RETURN_URL}>Member Categories</Link>
            <span aria-hidden="true">&rsaquo;</span>
            <span className="config-breadcrumb-current">
              {mode === 'create' ? 'Create' : 'Edit'}
            </span>
          </nav>
          <h1>Member category details</h1>
        </div>
      </div>

      <div className="config-two-col">
        <section className="card">
          <h2 className="config-card-title">
            {mode === 'create' ? 'Create Member Category' : 'Edit Member Category'}
          </h2>
          <p className="config-card-subtitle">
            Define identification requirements and borrowing limits for this category. Policy
            changes apply to subsequent transactions only.
          </p>

          {isLoading ? (
            <div className="config-loading" role="status" aria-live="polite" style={{ marginTop: '1rem' }}>
              <span className="config-spinner-sm" aria-hidden="true" />
              <span>Loading member category…</span>
            </div>
          ) : loadError ? (
            <div style={{ marginTop: '1rem' }}>
              <div className="alert alert-danger config-banner" role="alert">
                <span>{loadError}</span>
                {!invalidId && (
                  <button
                    type="button"
                    className="btn btn-secondary config-btn-sm"
                    onClick={() => void loadRecord()}
                  >
                    Retry
                  </button>
                )}
              </div>
              <Link to={RETURN_URL} className="btn btn-secondary">
                Back to Member Categories
              </Link>
            </div>
          ) : (
            <form className="config-form" onSubmit={handleSubmit} noValidate>
              {submitError && (
                <div className="alert alert-danger" role="alert">
                  {submitError}
                </div>
              )}

              {mode === 'edit' && (
                <div className="field">
                  <span className="config-meta-label">Current Category</span>
                  <div className="config-readonly-value">{originalName}</div>
                </div>
              )}

              {/* Approved Figma 3-row × 2-column arrangement */}
              <div className="config-form-grid-2">
                {/* Row 1: Category name | ID type */}
                <div className="field">
                  <label htmlFor="category-name">
                    Category name
                    <span className="config-required" aria-hidden="true">*</span>
                  </label>
                  <input
                    id="category-name"
                    name="categoryName"
                    type="text"
                    maxLength={50}
                    value={categoryName}
                    placeholder="e.g., Postgraduates"
                    onChange={(event) => {
                      setCategoryName(event.target.value);
                      setFieldErrors((prev) => ({ ...prev, categoryName: undefined }));
                      setSubmitError(null);
                    }}
                    aria-invalid={Boolean(fieldErrors.categoryName)}
                    aria-describedby={fieldErrors.categoryName ? 'category-name-error' : 'category-name-hint'}
                    disabled={isSaving}
                  />
                  <div className="config-field-meta">
                    {fieldErrors.categoryName ? (
                      <span id="category-name-error" className="field-error" role="alert">
                        {fieldErrors.categoryName}
                      </span>
                    ) : (
                      <span id="category-name-hint">Must be unique.</span>
                    )}
                    <span>{categoryName.trim().length} / 50</span>
                  </div>
                </div>

                <div className="field">
                  <label htmlFor="id-type">
                    ID type
                    <span className="config-required" aria-hidden="true">*</span>
                  </label>
                  <select
                    id="id-type"
                    name="idType"
                    className="config-field-select"
                    value={idType}
                    onChange={(event) => {
                      setIdType(event.target.value as '' | MemberIdType);
                      setFieldErrors((prev) => ({ ...prev, idType: undefined }));
                      setSubmitError(null);
                    }}
                    aria-invalid={Boolean(fieldErrors.idType)}
                    aria-describedby={fieldErrors.idType ? 'id-type-error' : 'id-type-hint'}
                    disabled={isSaving}
                  >
                    <option value="">Select ID type</option>
                    <option value="University">University</option>
                    <option value="National">National</option>
                  </select>
                  {fieldErrors.idType ? (
                    <span id="id-type-error" className="field-error" role="alert">
                      {fieldErrors.idType}
                    </span>
                  ) : (
                    <span id="id-type-hint" className="config-field-hint">
                      Used to validate member IDs on registration.
                    </span>
                  )}
                </div>

                {/* Row 2: Maximum simultaneous loans | Loan duration */}
                <div className="field">
                  <label htmlFor="max-loans">
                    Maximum simultaneous loans
                    <span className="config-required" aria-hidden="true">*</span>
                  </label>
                  <input
                    id="max-loans"
                    name="maxLoans"
                    type="text"
                    inputMode="numeric"
                    placeholder="e.g., 4"
                    value={maxLoans}
                    onChange={(event) => {
                      setMaxLoans(event.target.value);
                      setFieldErrors((prev) => ({ ...prev, maxLoans: undefined }));
                    }}
                    aria-invalid={Boolean(fieldErrors.maxLoans)}
                    aria-describedby={fieldErrors.maxLoans ? 'max-loans-error' : 'max-loans-hint'}
                    disabled={isSaving}
                  />
                  {fieldErrors.maxLoans ? (
                    <span id="max-loans-error" className="field-error" role="alert">
                      {fieldErrors.maxLoans}
                    </span>
                  ) : (
                    <span id="max-loans-hint" className="config-field-hint">
                      Whole number, minimum 1.
                    </span>
                  )}
                </div>

                <div className="field">
                  <label htmlFor="loan-duration-days">
                    Loan duration (calendar days)
                    <span className="config-required" aria-hidden="true">*</span>
                  </label>
                  <input
                    id="loan-duration-days"
                    name="loanDurationDays"
                    type="text"
                    inputMode="numeric"
                    placeholder="e.g., 14"
                    value={loanDurationDays}
                    onChange={(event) => {
                      setLoanDurationDays(event.target.value);
                      setFieldErrors((prev) => ({ ...prev, loanDurationDays: undefined }));
                    }}
                    aria-invalid={Boolean(fieldErrors.loanDurationDays)}
                    aria-describedby={fieldErrors.loanDurationDays ? 'loan-duration-error' : 'loan-duration-hint'}
                    disabled={isSaving}
                  />
                  {fieldErrors.loanDurationDays ? (
                    <span id="loan-duration-error" className="field-error" role="alert">
                      {fieldErrors.loanDurationDays}
                    </span>
                  ) : (
                    <span id="loan-duration-hint" className="config-field-hint">
                      Whole number of days, minimum 1.
                    </span>
                  )}
                </div>

                {/* Row 3: Maximum renewals | Renewal eligibility */}
                <div className="field">
                  <label htmlFor="max-renewals">
                    Maximum renewals
                    <span className="config-required" aria-hidden="true">*</span>
                  </label>
                  <input
                    id="max-renewals"
                    name="maxRenewals"
                    type="text"
                    inputMode="numeric"
                    placeholder="e.g., 1"
                    value={maxRenewals}
                    onChange={(event) => {
                      setMaxRenewals(event.target.value);
                      setFieldErrors((prev) => ({ ...prev, maxRenewals: undefined }));
                    }}
                    aria-invalid={Boolean(fieldErrors.maxRenewals)}
                    aria-describedby={fieldErrors.maxRenewals ? 'max-renewals-error' : 'max-renewals-hint'}
                    disabled={isSaving}
                  />
                  {fieldErrors.maxRenewals ? (
                    <span id="max-renewals-error" className="field-error" role="alert">
                      {fieldErrors.maxRenewals}
                    </span>
                  ) : (
                    <span id="max-renewals-hint" className="config-field-hint">
                      Whole number, minimum 0.
                    </span>
                  )}
                </div>

                <div className="field">
                  <label htmlFor="renewal-allowed">
                    Renewal eligibility
                    <span className="config-required" aria-hidden="true">*</span>
                  </label>
                  <select
                    id="renewal-allowed"
                    name="renewalAllowed"
                    className="config-field-select"
                    value={renewalAllowed}
                    onChange={(event) => {
                      setRenewalAllowed(event.target.value as '' | 'true' | 'false');
                      setFieldErrors((prev) => ({ ...prev, renewalAllowed: undefined }));
                    }}
                    aria-invalid={Boolean(fieldErrors.renewalAllowed)}
                    aria-describedby={fieldErrors.renewalAllowed ? 'renewal-allowed-error' : 'renewal-allowed-hint'}
                    disabled={isSaving}
                  >
                    <option value="">Select renewal eligibility</option>
                    <option value="true">Allowed</option>
                    <option value="false">Not allowed</option>
                  </select>
                  {fieldErrors.renewalAllowed ? (
                    <span id="renewal-allowed-error" className="field-error" role="alert">
                      {fieldErrors.renewalAllowed}
                    </span>
                  ) : (
                    <span id="renewal-allowed-hint" className="config-field-hint">
                      Evaluated independently alongside maximum renewals.
                    </span>
                  )}
                </div>
              </div>

              <div className="config-form-actions">
                <Link to={RETURN_URL} className="btn btn-secondary">
                  Cancel
                </Link>
                <button type="submit" className="btn btn-primary" disabled={isSaving}>
                  {isSaving
                    ? 'Saving…'
                    : mode === 'create'
                      ? 'Create category'
                      : 'Save changes'}
                </button>
              </div>
            </form>
          )}
        </section>

        <aside className="config-info-card" aria-label="Required identification">
          <h3>Required identification</h3>
          <p>
            Every member must present a unique ID matching their category&apos;s ID type.
          </p>
          <ul className="config-info-list">
            <li>
              <strong>University ID:</strong> Students, academic staff, and administrative staff.
            </li>
            <li>
              <strong>National ID:</strong> Researchers, visiting scholars, and external members.
            </li>
            <li>
              Borrowing and renewal policy changes apply to <strong>subsequent</strong>{' '}
              transactions only.
            </li>
          </ul>
        </aside>
      </div>
    </div>
  );
}
