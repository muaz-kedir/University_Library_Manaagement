import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ApiError } from '../../types/auth';
import { configurationService } from './configurationService';
import './configuration.css';

interface LookupFormPageProps {
  kind: 'resource-type' | 'subject-category';
  mode: 'create' | 'edit';
}

interface LookupConfig {
  pageTitle: string;
  createHeading: string;
  editHeading: string;
  singularLabel: string;
  listLabel: string;
  returnTab: string;
  fieldLabel: string;
  fieldPlaceholder: string;
  serverFieldKey: string;
  maxLength: number;
  createButtonLabel: string;
  infoTitle: string;
  infoIntro: string;
  infoBullets: string[];
  fetchById: (id: number) => Promise<{ id: number; name: string; isActive: boolean }>;
  createItem: (name: string) => Promise<{ id: number; name: string; isActive: boolean }>;
  updateItem: (id: number, name: string) => Promise<{ id: number; name: string; isActive: boolean }>;
}

const CONFIGS: Record<LookupFormPageProps['kind'], LookupConfig> = {
  'resource-type': {
    pageTitle: 'Resource type details',
    createHeading: 'Create Resource Type',
    editHeading: 'Edit Resource Type',
    singularLabel: 'Resource type',
    listLabel: 'Resource Types',
    returnTab: 'resource-types',
    fieldLabel: 'Resource type name',
    fieldPlaceholder: 'e.g., Monograph, Periodical, Map',
    serverFieldKey: 'TypeName',
    maxLength: 50,
    createButtonLabel: 'Create resource type',
    infoTitle: 'Where it appears',
    infoIntro:
      'Active resource types classify bibliographic records across the central library.',
    infoBullets: [
      'Cataloging staff select an active resource type when registering or updating resources.',
      'Public and staff catalog search filters display configured resource types.',
      'Deactivating a type removes it from new selections while preserving existing catalog records.',
    ],
    fetchById: async (id) => {
      const rt = await configurationService.getResourceType(id);
      return { id: rt.resourceTypeId, name: rt.typeName, isActive: rt.isActive };
    },
    createItem: async (name) => {
      const rt = await configurationService.createResourceType({ typeName: name });
      return { id: rt.resourceTypeId, name: rt.typeName, isActive: rt.isActive };
    },
    updateItem: async (id, name) => {
      const rt = await configurationService.updateResourceType(id, { typeName: name });
      return { id: rt.resourceTypeId, name: rt.typeName, isActive: rt.isActive };
    },
  },
  'subject-category': {
    pageTitle: 'Subject category details',
    createHeading: 'Create Subject Category',
    editHeading: 'Edit Subject Category',
    singularLabel: 'Subject category',
    listLabel: 'Subject Categories',
    returnTab: 'subject-categories',
    fieldLabel: 'Subject category name',
    fieldPlaceholder: 'e.g., Software Engineering, Botany',
    serverFieldKey: 'SubjectName',
    maxLength: 80,
    createButtonLabel: 'Create subject category',
    infoTitle: 'Where it appears',
    infoIntro:
      'Active subject categories organize library holdings by academic discipline.',
    infoBullets: [
      'Cataloging staff assign an active subject category when creating or editing resources.',
      'Public and staff catalog search filters let readers browse by subject category.',
      'Deactivating a category keeps existing catalog records intact without deleting history.',
    ],
    fetchById: async (id) => {
      const sc = await configurationService.getSubjectCategory(id);
      return { id: sc.subjectCategoryId, name: sc.subjectName, isActive: sc.isActive };
    },
    createItem: async (name) => {
      const sc = await configurationService.createSubjectCategory({ subjectName: name });
      return { id: sc.subjectCategoryId, name: sc.subjectName, isActive: sc.isActive };
    },
    updateItem: async (id, name) => {
      const sc = await configurationService.updateSubjectCategory(id, { subjectName: name });
      return { id: sc.subjectCategoryId, name: sc.subjectName, isActive: sc.isActive };
    },
  },
};

export function LookupFormPage({ kind, mode }: LookupFormPageProps) {
  const config = CONFIGS[kind];
  const navigate = useNavigate();
  const params = useParams<{ id: string }>();
  const parsedId = mode === 'edit' ? Number.parseInt(params.id ?? '', 10) : null;
  const invalidId = mode === 'edit' && (!parsedId || !Number.isFinite(parsedId) || parsedId <= 0);
  const returnUrl = `/admin/settings?tab=${config.returnTab}`;

  const [name, setName] = useState<string>('');
  const [originalName, setOriginalName] = useState<string>('');
  const [isActive, setIsActive] = useState<boolean>(true);
  const [isLoading, setIsLoading] = useState<boolean>(mode === 'edit' && !invalidId);
  const [loadError, setLoadError] = useState<string | null>(
    invalidId ? `Invalid ${config.fieldLabel.toLowerCase()} identifier.` : null,
  );
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState<boolean>(false);

  const loadRecord = useCallback(async () => {
    if (mode !== 'edit' || invalidId || !parsedId) return;
    setIsLoading(true);
    setLoadError(null);
    try {
      const record = await config.fetchById(parsedId);
      setName(record.name);
      setOriginalName(record.name);
      setIsActive(record.isActive);
    } catch (error) {
      setLoadError(
        error instanceof ApiError
          ? error.message
          : `Unable to load ${config.listLabel.toLowerCase()} record.`,
      );
    } finally {
      setIsLoading(false);
    }
  }, [config, invalidId, mode, parsedId]);

  useEffect(() => {
    void loadRecord();
  }, [loadRecord]);

  const validateName = (value: string): string | null => {
    const trimmed = value.trim();
    if (!trimmed) {
      return `${config.fieldLabel} is required.`;
    }
    if (trimmed.length > config.maxLength) {
      return `${config.fieldLabel} must not exceed ${config.maxLength} characters.`;
    }
    return null;
  };

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (isSaving || invalidId) return;

    setSubmitError(null);
    const validationError = validateName(name);
    if (validationError) {
      setFieldError(validationError);
      return;
    }

    setFieldError(null);
    setIsSaving(true);
    try {
      if (mode === 'create') {
        const created = await config.createItem(name.trim());
        navigate(returnUrl, {
          replace: true,
          state: { notice: `${config.singularLabel} "${created.name}" created.` },
        });
      } else if (parsedId) {
        const updated = await config.updateItem(parsedId, name.trim());
        navigate(returnUrl, {
          replace: true,
          state: { notice: `${config.singularLabel} updated to "${updated.name}".` },
        });
      }
    } catch (error) {
      if (error instanceof ApiError) {
        const serverErr = error.fieldErrors[config.serverFieldKey]?.[0];
        if (serverErr) {
          setFieldError(serverErr);
        }
        setSubmitError(error.message);
      } else {
        setSubmitError('Unable to save changes. Please try again.');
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
            <Link to={returnUrl}>{config.listLabel}</Link>
            <span aria-hidden="true">&rsaquo;</span>
            <span className="config-breadcrumb-current">
              {mode === 'create' ? 'Create' : 'Edit'}
            </span>
          </nav>
          <h1>{config.pageTitle}</h1>
        </div>
      </div>

      <div className="config-two-col">
        <section className="card">
          <h2 className="config-card-title">
            {mode === 'create' ? config.createHeading : config.editHeading}
          </h2>
          <p className="config-card-subtitle">
            {mode === 'create'
              ? `Add a new active ${config.fieldLabel.toLowerCase().replace(' name', '')}.`
              : 'Update the display name. Changes appear immediately across catalog records.'}
          </p>

          {isLoading ? (
            <div className="config-loading" role="status" aria-live="polite" style={{ marginTop: '1rem' }}>
              <span className="config-spinner-sm" aria-hidden="true" />
              <span>Loading record…</span>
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
              <Link to={returnUrl} className="btn btn-secondary">
                Back to {config.listLabel}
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
                  <span className="config-meta-label">Current Name</span>
                  <div className="config-readonly-value" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.5rem' }}>
                    <span>{originalName}</span>
                    <span className={`pill ${isActive ? 'pill-success' : 'pill-neutral'}`}>
                      {isActive ? 'Active' : 'Inactive'}
                    </span>
                  </div>
                </div>
              )}

              <div className="field">
                <label htmlFor="lookup-name">
                  {config.fieldLabel}
                  <span className="config-required" aria-hidden="true">*</span>
                </label>
                <input
                  id="lookup-name"
                  name="name"
                  type="text"
                  maxLength={config.maxLength}
                  value={name}
                  placeholder={config.fieldPlaceholder}
                  onChange={(event) => {
                    setName(event.target.value);
                    if (fieldError) setFieldError(null);
                    if (submitError) setSubmitError(null);
                  }}
                  aria-invalid={Boolean(fieldError)}
                  aria-describedby={fieldError ? 'lookup-name-error' : 'lookup-name-hint'}
                  disabled={isSaving}
                />
                <div className="config-field-meta">
                  {fieldError ? (
                    <span id="lookup-name-error" className="field-error" role="alert">
                      {fieldError}
                    </span>
                  ) : (
                    <span id="lookup-name-hint">
                      Must be unique (case-insensitive).
                    </span>
                  )}
                  <span>
                    {name.trim().length} / {config.maxLength}
                  </span>
                </div>
              </div>

              <div className="config-form-actions">
                <Link to={returnUrl} className="btn btn-secondary">
                  Cancel
                </Link>
                <button type="submit" className="btn btn-primary" disabled={isSaving}>
                  {isSaving
                    ? 'Saving…'
                    : mode === 'create'
                      ? config.createButtonLabel
                      : 'Save changes'}
                </button>
              </div>
            </form>
          )}
        </section>

        <aside className="config-info-card" aria-label={config.infoTitle}>
          <h3>{config.infoTitle}</h3>
          <p>{config.infoIntro}</p>
          <ul className="config-info-list">
            {config.infoBullets.map((bullet) => (
              <li key={bullet}>{bullet}</li>
            ))}
          </ul>
        </aside>
      </div>
    </div>
  );
}
