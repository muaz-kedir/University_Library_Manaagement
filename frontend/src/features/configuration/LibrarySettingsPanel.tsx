import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { ApiError } from '../../types/auth';
import { configurationService } from './configurationService';
import type { LibrarySettings } from './configurationTypes';

interface LibrarySettingsPanelProps {
  isManager: boolean;
}

const DEFAULT_COLLECTION_HOURS = 24;
const MIN_COLLECTION_HOURS = 1;

function formatEatDateTime(iso: string | null | undefined): string {
  if (!iso) return 'Not yet updated';
  const parsed = new Date(iso);
  if (Number.isNaN(parsed.getTime())) return 'Unknown';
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

function validateHours(raw: string): { value: number | null; error: string | null } {
  const trimmed = raw.trim();
  if (!trimmed) {
    return { value: null, error: 'Collection period is required.' };
  }
  if (!/^-?\d+$/.test(trimmed)) {
    return { value: null, error: 'Collection period must be a whole number of hours.' };
  }
  const parsed = Number.parseInt(trimmed, 10);
  if (!Number.isSafeInteger(parsed) || parsed < MIN_COLLECTION_HOURS) {
    return { value: null, error: 'Collection period must be at least 1 hour.' };
  }
  return { value: parsed, error: null };
}

export function LibrarySettingsPanel({ isManager }: LibrarySettingsPanelProps) {
  const [settings, setSettings] = useState<LibrarySettings | null>(null);
  const [hoursInput, setHoursInput] = useState<string>('');
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState<boolean>(false);

  const loadSettings = useCallback(async () => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const data = await configurationService.getLibrarySettings();
      setSettings(data);
      setHoursInput(String(data.collectionPeriodHours));
      setFieldError(null);
    } catch (error) {
      setLoadError(
        error instanceof ApiError
          ? error.message
          : 'Unable to load library settings. Please try again.',
      );
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadSettings();
  }, [loadSettings]);

  const parsedCurrent = validateHours(hoursInput);
  const isDirty = Boolean(
    settings && (hoursInput.trim() !== String(settings.collectionPeriodHours)),
  );

  const handleStep = (delta: number) => {
    setSuccessMessage(null);
    setSubmitError(null);
    const base =
      parsedCurrent.value !== null
        ? parsedCurrent.value
        : settings?.collectionPeriodHours ?? DEFAULT_COLLECTION_HOURS;
    const next = Math.max(MIN_COLLECTION_HOURS, base + delta);
    setHoursInput(String(next));
    setFieldError(null);
  };

  const handleCancel = () => {
    if (!settings) return;
    setHoursInput(String(settings.collectionPeriodHours));
    setFieldError(null);
    setSubmitError(null);
    setSuccessMessage(null);
  };

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!isManager || isSaving) return;

    setSuccessMessage(null);
    setSubmitError(null);

    const validation = validateHours(hoursInput);
    if (validation.error || validation.value === null) {
      setFieldError(validation.error);
      return;
    }

    setFieldError(null);
    setIsSaving(true);
    try {
      const updated = await configurationService.updateLibrarySettings({
        collectionPeriodHours: validation.value,
      });
      setSettings(updated);
      setHoursInput(String(updated.collectionPeriodHours));
      setSuccessMessage(`Collection period updated to ${updated.collectionPeriodHours} hours.`);
    } catch (error) {
      if (error instanceof ApiError) {
        const serverFieldError = error.fieldErrors.CollectionPeriodHours?.[0];
        if (serverFieldError) {
          setFieldError(serverFieldError);
        }
        setSubmitError(error.message);
      } else {
        setSubmitError('Unable to save library settings. Please try again.');
      }
    } finally {
      setIsSaving(false);
    }
  };

  if (isLoading) {
    return (
      <div className="card config-loading" role="status" aria-live="polite">
        <span className="config-spinner-sm" aria-hidden="true" />
        <span>Loading library settings…</span>
      </div>
    );
  }

  if (loadError || !settings) {
    return (
      <div className="card">
        <div className="alert alert-danger config-banner" role="alert">
          <span>{loadError ?? 'Library settings could not be loaded.'}</span>
          <button
            type="button"
            className="btn btn-secondary config-btn-sm"
            onClick={() => void loadSettings()}
          >
            Retry
          </button>
        </div>
      </div>
    );
  }

  const numericValueForButton =
    parsedCurrent.value !== null ? parsedCurrent.value : settings.collectionPeriodHours;

  return (
    <div className="config-two-col">
      <section className="card" aria-labelledby="collection-period-heading">
        <h2 id="collection-period-heading" className="config-card-title">
          Reservation Collection Period
        </h2>
        <p className="config-card-subtitle">
          How long an allocated copy is held for pickup before the reservation expires.
        </p>

        <div className="config-settings-summary" aria-label="Current collection period">
          <span className="config-settings-big">{settings.collectionPeriodHours}</span>
          <span className="config-settings-unit">
            {settings.collectionPeriodHours === 1 ? 'hour' : 'hours'}
          </span>
        </div>

        {successMessage && (
          <div className="alert alert-success" role="status" style={{ marginTop: '1rem' }}>
            {successMessage}
          </div>
        )}

        {submitError && (
          <div className="alert alert-danger" role="alert" style={{ marginTop: '1rem' }}>
            {submitError}
          </div>
        )}

        {isManager && (
          <form className="config-form" onSubmit={handleSubmit} noValidate>
            <div className="field">
              <label htmlFor="collection-period-hours">
                Collection period (hours)
                <span className="config-required" aria-hidden="true">*</span>
              </label>
              <div className="config-stepper">
                <button
                  type="button"
                  className="config-stepper-btn"
                  aria-label="Decrease collection period by 1 hour"
                  onClick={() => handleStep(-1)}
                  disabled={isSaving || numericValueForButton <= MIN_COLLECTION_HOURS}
                >
                  &minus;
                </button>
                <input
                  id="collection-period-hours"
                  name="collectionPeriodHours"
                  type="text"
                  inputMode="numeric"
                  className="config-stepper-input"
                  value={hoursInput}
                  onChange={(event) => {
                    setHoursInput(event.target.value);
                    setFieldError(null);
                    setSuccessMessage(null);
                  }}
                  aria-invalid={Boolean(fieldError)}
                  aria-describedby={fieldError ? 'collection-period-error' : 'collection-period-hint'}
                  disabled={isSaving}
                />
                <button
                  type="button"
                  className="config-stepper-btn"
                  aria-label="Increase collection period by 1 hour"
                  onClick={() => handleStep(1)}
                  disabled={isSaving}
                >
                  +
                </button>
                <span className="config-stepper-unit">hours</span>
              </div>
              {fieldError ? (
                <span id="collection-period-error" className="field-error" role="alert">
                  {fieldError}
                </span>
              ) : (
                <span id="collection-period-hint" className="config-field-hint">
                  Enter a whole number of at least 1 hour. Default is 24 hours.
                </span>
              )}
            </div>

            <div className="config-form-actions">
              <button
                type="button"
                className="btn btn-secondary"
                onClick={handleCancel}
                disabled={isSaving || !isDirty}
              >
                Cancel
              </button>
              <button
                type="submit"
                className="btn btn-primary"
                disabled={isSaving || !isDirty}
              >
                {isSaving ? 'Saving…' : 'Save changes'}
              </button>
            </div>
          </form>
        )}

        <div className="config-meta-row">
          <div>
            <span className="config-meta-label">Last Updated</span>
            <span className="config-meta-value">{formatEatDateTime(settings.updatedAt)}</span>
          </div>
          <div>
            <span className="config-meta-label">Updated By</span>
            <span className="config-meta-value">
              {settings.updatedByName ?? 'Default configuration'}
            </span>
          </div>
        </div>
      </section>

      <aside className="config-info-card" aria-label="Expiry rules">
        <h3>Expiry rules</h3>
        <p>
          When a returned copy is allocated to a waiting member, the pickup deadline is set
          using the active collection period.
        </p>
        <ul className="config-info-list">
          <li>Uncollected holds expire automatically after the collection deadline passes.</li>
          <li>
            Changes apply to <strong>subsequent reservation allocations only</strong>. Existing
            allocated holds keep their original deadline.
          </li>
          <li>
            When a hold expires, the copy moves to the next eligible waiting member or returns to
            available stock.
          </li>
        </ul>
        <div className="config-info-facts">
          <div className="config-info-fact">
            <span>Minimum</span>
            <strong>{MIN_COLLECTION_HOURS} hour</strong>
          </div>
          <div className="config-info-fact">
            <span>Default</span>
            <strong>{DEFAULT_COLLECTION_HOURS} hours</strong>
          </div>
        </div>
      </aside>
    </div>
  );
}
