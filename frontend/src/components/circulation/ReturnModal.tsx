import { useEffect, useState, type FormEvent } from 'react';
import { circulationService } from '../../services/circulationService';
import { ApiError } from '../../types/auth';
import type { ReturnCondition, ReturnResult } from '../../types/library';
import { formatDateOnly, formatDateTime } from '../../utils/format';
import { Modal } from '../Modal';
import { StatusPill } from '../StatusPill';

export interface ReturnTarget {
  loanId: number;
  loanItemId: number;
  copyId: number;
  barcode?: string | null;
  resourceTitle: string;
  memberName?: string;
  dueDate: string;
  overdueDays?: number;
}

interface ReturnModalProps {
  open: boolean;
  target: ReturnTarget | null;
  onClose: () => void;
  onSuccess: (result: ReturnResult) => void;
}

const CONDITIONS: { value: ReturnCondition; label: string; hint: string }[] = [
  {
    value: 'Good',
    label: 'Good',
    hint: 'Copy returns to Available (or auto-allocates to next waiting reservation).',
  },
  {
    value: 'Damaged',
    label: 'Damaged',
    hint: 'Note required. Copy marked Damaged pending Manager resolution.',
  },
  {
    value: 'Lost/Missing',
    label: 'Lost / Missing',
    hint: 'Note required. Copy marked Lost pending Manager resolution.',
  },
];

export function ReturnModal({ open, target, onClose, onSuccess }: ReturnModalProps) {
  const [condition, setCondition] = useState<ReturnCondition>('Good');
  const [note, setNote] = useState('');
  const [noteError, setNoteError] = useState<string | null>(null);
  const [serverError, setServerError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [completed, setCompleted] = useState<ReturnResult | null>(null);

  useEffect(() => {
    if (open) {
      setCondition('Good');
      setNote('');
      setNoteError(null);
      setServerError(null);
      setCompleted(null);
    }
  }, [open, target?.loanItemId]);

  if (!target) return null;

  const noteRequired = condition === 'Damaged' || condition === 'Lost/Missing';

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setServerError(null);
    const trimmed = note.trim();

    if (noteRequired && !trimmed) {
      setNoteError(`A return note is required when condition is ${condition}.`);
      return;
    }
    if (trimmed.length > 300) {
      setNoteError('Return note must not exceed 300 characters.');
      return;
    }

    setSubmitting(true);
    try {
      const result = await circulationService.processReturn({
        loanItemId: target.loanItemId,
        returnCondition: condition,
        returnNote: trimmed || undefined,
      });
      setCompleted(result);
    } catch (error) {
      setServerError(
        error instanceof ApiError ? error.message : 'Unable to process return. Please try again.',
      );
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Modal
      open={open}
      title={completed ? 'Return Processed' : 'Process Return & Record Condition'}
      subtitle={
        completed
          ? `Loan item #${completed.loanItemId} is now closed.`
          : `${target.resourceTitle} (Loan #${target.loanId} · Item #${target.loanItemId})`
      }
      onClose={() => {
        if (completed) onSuccess(completed);
        else onClose();
      }}
      maxWidth={560}
    >
      {completed ? (
        <div className="form-stack">
          <div className="alert alert-success" role="status">
            Return recorded as <strong>{completed.returnCondition}</strong>. Physical copy #
            {completed.copyId} status is now <strong>{completed.copyStatus}</strong>.
          </div>

          {completed.allocation && (
            <div className="alert alert-info" role="status">
              <strong>Reservation Hold Automatically Allocated!</strong> Copy #
              {completed.allocation.copyId} has been reserved for Member #
              {completed.allocation.memberId} (Reservation #{completed.allocation.reservationId}).
              Collection deadline:{' '}
              <strong>{formatDateTime(completed.allocation.collectionDeadline)}</strong>.
            </div>
          )}

          <dl className="info-list">
            <div className="info-item">
              <dt>Item Status</dt>
              <dd>
                <StatusPill value={completed.status} />
              </dd>
            </div>
            <div className="info-item">
              <dt>Copy Status</dt>
              <dd>
                <StatusPill value={completed.copyStatus} />
              </dd>
            </div>
            <div className="info-item">
              <dt>Due Date</dt>
              <dd>{formatDateOnly(completed.dueDate)}</dd>
            </div>
            <div className="info-item">
              <dt>Overdue Days</dt>
              <dd>{completed.overdueDays}</dd>
            </div>
            <div className="info-item">
              <dt>Returned At</dt>
              <dd>{formatDateTime(completed.returnedAt)}</dd>
            </div>
            {completed.returnNote && (
              <div className="info-item" style={{ gridColumn: '1 / -1' }}>
                <dt>Return Note</dt>
                <dd>{completed.returnNote}</dd>
              </div>
            )}
          </dl>

          <div className="modal-footer">
            <button
              type="button"
              className="btn btn-primary"
              onClick={() => onSuccess(completed)}
            >
              Done
            </button>
          </div>
        </div>
      ) : (
        <form className="form-stack" onSubmit={handleSubmit} noValidate>
          {serverError && (
            <div className="alert alert-danger" role="alert">
              {serverError}
            </div>
          )}

          <div className="policy-summary">
            <span>
              <strong>Copy:</strong> #{target.copyId}
              {target.barcode ? ` (${target.barcode})` : ''}
            </span>
            {target.memberName && (
              <span>
                <strong>Member:</strong> {target.memberName}
              </span>
            )}
            <span>
              <strong>Due:</strong> {formatDateOnly(target.dueDate)}
            </span>
            {typeof target.overdueDays === 'number' && target.overdueDays > 0 && (
              <span style={{ color: 'var(--color-danger-text)', fontWeight: 700 }}>
                {target.overdueDays} {target.overdueDays === 1 ? 'day' : 'days'} overdue
              </span>
            )}
          </div>

          <div className="field">
            <span style={{ fontSize: '0.875rem', fontWeight: 600 }}>Return Condition</span>
            <div className="radio-group" role="radiogroup" aria-label="Return condition">
              {CONDITIONS.map((opt) => (
                <label
                  key={opt.value}
                  className={`radio-card${condition === opt.value ? ' selected' : ''}`}
                >
                  <input
                    type="radio"
                    name="returnCondition"
                    value={opt.value}
                    checked={condition === opt.value}
                    onChange={() => {
                      setCondition(opt.value);
                      setNoteError(null);
                    }}
                    disabled={submitting}
                  />
                  <span>
                    <strong style={{ display: 'block' }}>{opt.label}</strong>
                    <span className="cell-secondary">{opt.hint}</span>
                  </span>
                </label>
              ))}
            </div>
          </div>

          <div className="field">
            <label htmlFor="return-note">
              Condition Note {noteRequired ? '(Required)' : '(Optional)'}
            </label>
            <textarea
              id="return-note"
              maxLength={300}
              placeholder={
                condition === 'Damaged'
                  ? 'Describe damage (e.g. torn pages, water stain, broken spine).'
                  : condition === 'Lost/Missing'
                    ? 'Record loss circumstances reported by member or staff.'
                    : 'Optional note about the physical condition.'
              }
              value={note}
              onChange={(e) => {
                setNote(e.target.value);
                setNoteError(null);
              }}
              aria-invalid={Boolean(noteError)}
              disabled={submitting}
            />
            <span className="field-hint">{note.length}/300 characters</span>
            {noteError && <span className="field-error">{noteError}</span>}
          </div>

          <div className="modal-footer">
            <button
              type="button"
              className="btn btn-secondary"
              onClick={onClose}
              disabled={submitting}
            >
              Cancel
            </button>
            <button
              type="submit"
              className={`btn ${noteRequired ? 'btn-warning' : 'btn-primary'}`}
              disabled={submitting}
            >
              {submitting ? 'Processing…' : 'Confirm Return'}
            </button>
          </div>
        </form>
      )}
    </Modal>
  );
}
