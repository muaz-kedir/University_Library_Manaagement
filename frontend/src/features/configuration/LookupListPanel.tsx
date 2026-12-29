import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ApiError } from '../../types/auth';
import { ConfirmDialog } from './ConfirmDialog';
import type { LookupStatusFilter } from './configurationTypes';

export interface LookupRecord {
  id: number;
  name: string;
  isActive: boolean;
}

interface LookupListPanelProps {
  title: string;
  singularLabel: string;
  pluralLabel: string;
  columnHeader: string;
  createPath: string;
  editPathFor: (id: number) => string;
  isManager: boolean;
  emptyNote: string;
  listItems: (filter: LookupStatusFilter) => Promise<LookupRecord[]>;
  activateItem: (id: number) => Promise<LookupRecord>;
  deactivateItem: (id: number) => Promise<LookupRecord>;
}

const FILTER_OPTIONS: { value: LookupStatusFilter; label: string }[] = [
  { value: 'all', label: 'All' },
  { value: 'active', label: 'Active' },
  { value: 'inactive', label: 'Inactive' },
];

export function LookupListPanel({
  title,
  singularLabel,
  pluralLabel,
  columnHeader,
  createPath,
  editPathFor,
  isManager,
  emptyNote,
  listItems,
  activateItem,
  deactivateItem,
}: LookupListPanelProps) {
  const [filter, setFilter] = useState<LookupStatusFilter>('all');
  const [items, setItems] = useState<LookupRecord[]>([]);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const [busyId, setBusyId] = useState<number | null>(null);
  const [pendingDeactivate, setPendingDeactivate] = useState<LookupRecord | null>(null);

  const load = useCallback(async () => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const data = await listItems(filter);
      setItems(data);
    } catch (error) {
      setLoadError(
        error instanceof ApiError
          ? error.message
          : `Unable to load ${pluralLabel.toLowerCase()}. Please try again.`,
      );
    } finally {
      setIsLoading(false);
    }
  }, [filter, listItems, pluralLabel]);

  useEffect(() => {
    void load();
  }, [load]);

  const handleActivate = async (record: LookupRecord) => {
    if (!isManager || busyId !== null) return;
    setActionError(null);
    setSuccessMessage(null);
    setBusyId(record.id);
    try {
      await activateItem(record.id);
      setSuccessMessage(`${singularLabel} "${record.name}" is now active.`);
      await load();
    } catch (error) {
      setActionError(
        error instanceof ApiError
          ? error.message
          : `Unable to activate ${singularLabel.toLowerCase()}. Please try again.`,
      );
    } finally {
      setBusyId(null);
    }
  };

  const handleConfirmDeactivate = async () => {
    if (!isManager || !pendingDeactivate || busyId !== null) return;
    const target = pendingDeactivate;
    setActionError(null);
    setSuccessMessage(null);
    setBusyId(target.id);
    try {
      await deactivateItem(target.id);
      setPendingDeactivate(null);
      setSuccessMessage(`${singularLabel} "${target.name}" has been deactivated.`);
      await load();
    } catch (error) {
      setPendingDeactivate(null);
      setActionError(
        error instanceof ApiError
          ? error.message
          : `Unable to deactivate ${singularLabel.toLowerCase()}. Please try again.`,
      );
    } finally {
      setBusyId(null);
    }
  };

  return (
    <section className="card" aria-label={title}>
      <div className="config-toolbar">
        <div className="config-toolbar-left">
          <h2 className="config-toolbar-title">{title}</h2>
          {!isLoading && !loadError && (
            <span className="pill pill-neutral">
              {items.length} {items.length === 1 ? singularLabel.toLowerCase() : pluralLabel.toLowerCase()}
            </span>
          )}
          <div className="config-filter-group" role="group" aria-label={`Filter ${pluralLabel.toLowerCase()} by status`}>
            {FILTER_OPTIONS.map((option) => (
              <button
                key={option.value}
                type="button"
                className="config-filter-btn"
                aria-pressed={filter === option.value}
                onClick={() => {
                  setFilter(option.value);
                  setSuccessMessage(null);
                  setActionError(null);
                }}
              >
                {option.label}
              </button>
            ))}
          </div>
        </div>

        {isManager && (
          <Link to={createPath} className="btn btn-primary config-btn-sm">
            + Add {singularLabel}
          </Link>
        )}
      </div>

      {successMessage && (
        <div className="alert alert-success config-banner" role="status">
          <span>{successMessage}</span>
        </div>
      )}

      {actionError && (
        <div className="alert alert-danger config-banner" role="alert">
          <span>{actionError}</span>
        </div>
      )}

      {isLoading ? (
        <div className="config-loading" role="status" aria-live="polite">
          <span className="config-spinner-sm" aria-hidden="true" />
          <span>Loading {pluralLabel.toLowerCase()}…</span>
        </div>
      ) : loadError ? (
        <div className="alert alert-danger config-banner" role="alert">
          <span>{loadError}</span>
          <button
            type="button"
            className="btn btn-secondary config-btn-sm"
            onClick={() => void load()}
          >
            Retry
          </button>
        </div>
      ) : items.length === 0 ? (
        <div className="config-empty">
          <h3>
            {filter === 'all'
              ? `No ${pluralLabel.toLowerCase()} found`
              : `No ${filter} ${pluralLabel.toLowerCase()} found`}
          </h3>
          <p>{filter === 'all' ? emptyNote : 'Try switching the status filter to view other records.'}</p>
        </div>
      ) : (
        <div className="config-table-wrap">
          <table className="config-table">
            <thead>
              <tr>
                <th scope="col">{columnHeader}</th>
                <th scope="col">Status</th>
                {isManager && (
                  <th scope="col" className="config-th-actions">
                    Actions
                  </th>
                )}
              </tr>
            </thead>
            <tbody>
              {items.map((item) => {
                const isBusy = busyId === item.id;
                return (
                  <tr key={item.id}>
                    <td>
                      <strong>{item.name}</strong>
                    </td>
                    <td>
                      <span className={`pill ${item.isActive ? 'pill-success' : 'pill-neutral'}`}>
                        {item.isActive ? 'Active' : 'Inactive'}
                      </span>
                    </td>
                    {isManager && (
                      <td>
                        <div className="config-table-actions">
                          <Link
                            to={editPathFor(item.id)}
                            className="btn btn-secondary config-btn-sm"
                          >
                            Edit
                          </Link>
                          {item.isActive ? (
                            <button
                              type="button"
                              className="btn config-btn-danger-outline config-btn-sm"
                              onClick={() => setPendingDeactivate(item)}
                              disabled={isBusy || busyId !== null}
                            >
                              Deactivate
                            </button>
                          ) : (
                            <button
                              type="button"
                              className="btn btn-secondary config-btn-sm"
                              onClick={() => void handleActivate(item)}
                              disabled={isBusy || busyId !== null}
                            >
                              {isBusy ? 'Activating…' : 'Activate'}
                            </button>
                          )}
                        </div>
                      </td>
                    )}
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      <ConfirmDialog
        open={Boolean(pendingDeactivate)}
        title={`Deactivate ${singularLabel.toLowerCase()}?`}
        description={
          pendingDeactivate
            ? `Deactivating "${pendingDeactivate.name}" hides it from new catalog assignments while preserving existing library records. You can reactivate it at any time.`
            : ''
        }
        confirmLabel="Deactivate"
        isBusy={busyId !== null}
        tone="danger"
        onConfirm={() => void handleConfirmDeactivate()}
        onCancel={() => {
          if (busyId === null) setPendingDeactivate(null);
        }}
      />
    </section>
  );
}
