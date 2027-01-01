import { useEffect, useState, type FormEvent } from 'react';
import { circulationService } from '../../services/circulationService';
import { ApiError } from '../../types/auth';
import type { RenewalDecision, RenewalResult } from '../../types/library';
import { formatDateOnly } from '../../utils/format';
import { Modal } from '../Modal';

export interface RenewalTarget {
  loanId: number;
  loanItemId: number;
  copyId: number;
  barcode?: string | null;
  resourceTitle: string;
  dueDate: string;
  renewalCount: number;
  status: string;
}

interface RenewalModalProps {
  open: boolean;
  target: RenewalTarget | null;
  onClose: () => void;
  onSuccess: (result: RenewalResult) => void;
}

export function RenewalModal({ open, target, onClose, onSuccess }: RenewalModalProps) {
  const [decision, setDecision] = useState<RenewalDecision>('Approved');
  const [reason, setReason] = useState('');
  const [reasonError, setReasonError] = useState<string | null>(null);
  const [serverError, setServerError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    if (open) {
      setDecision('Approved');
      setReason('');
      setReasonError(null);
      setServerError(null);
    }
  }, [open, target?.loanItemId]);

  if (!target) return null;

  const isRejected = decision === 'Rejected';

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setServerError(null);
    const trimmed = reason.trim();

    if (isRejected && !trimmed) {
      setReasonError('A rejection reason is required when rejecting a renewal.');
      return;
    }
    if (trimmed.length > 200) {
      setReasonError('Rejection reason must not exceed 200 characters.');
      return;
    }

    setSubmitting(true);
    try {
      const result = await circulationService.processRenewal(target.loanId, {
        loanItemId: target.loanItemId,
        decision,
        ...(isRejected ? { rejectionReason: trimmed } : {}),
      });
      onSuccess(result);
    } catch (error) {
      setServerError(
        error instanceof ApiError
          ? error.message
          : 'Unable to process renewal decision. Please try again.',
      );
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Modal
      open={open}
      title="Process Loan Renewal"
      subtitle={`${target.resourceTitle} (Loan #${target.loanId} · Item #${target.loanItemId})`}
      onClose={onClose}
      maxWidth={520}
    >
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
          <span>
            <strong>Current Due:</strong> {formatDateOnly(target.dueDate)}
          </span>
          <span>
            <strong>Renewals Used:</strong> {target.renewalCount}
          </span>
        </div>

        <div className="field">
          <span style={{ fontSize: '0.875rem', fontWeight: 600 }}>Decision</span>
          <div className="radio-group" role="radiogroup" aria-label="Renewal decision">
            <label className={`radio-card${decision === 'Approved' ? ' selected' : ''}`}>
              <input
                type="radio"
                name="renewalDecision"
                value="Approved"
                checked={decision === 'Approved'}
                onChange={() => {
                  setDecision('Approved');
                  setReason('');
                  setReasonError(null);
                }}
                disabled={submitting}
              />
              <span>
                <strong style={{ display: 'block' }}>Approve Renewal</strong>
                <span className="cell-secondary">
                  Extends due date per member category if eligible and no reservation waits.
                </span>
              </span>
            </label>

            <label className={`radio-card${decision === 'Rejected' ? ' selected' : ''}`}>
              <input
                type="radio"
                name="renewalDecision"
                value="Rejected"
                checked={decision === 'Rejected'}
                onChange={() => {
                  setDecision('Rejected');
                  setReasonError(null);
                }}
                disabled={submitting}
              />
              <span>
                <strong style={{ display: 'block' }}>Reject Renewal</strong>
                <span className="cell-secondary">
                  Logs the rejection reason in renewal history without changing the due date.
                </span>
              </span>
            </label>
          </div>
        </div>

        {isRejected && (
          <div className="field">
            <label htmlFor="renewal-reason">Rejection Reason (Required)</label>
            <textarea
              id="renewal-reason"
              maxLength={200}
              placeholder="e.g. Another member has a waiting reservation for this title."
              value={reason}
              onChange={(e) => {
                setReason(e.target.value);
                setReasonError(null);
              }}
              aria-invalid={Boolean(reasonError)}
              disabled={submitting}
            />
            <span className="field-hint">{reason.length}/200 characters</span>
            {reasonError && <span className="field-error">{reasonError}</span>}
          </div>
        )}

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
            className={`btn ${isRejected ? 'btn-danger' : 'btn-primary'}`}
            disabled={submitting}
          >
            {submitting
              ? 'Submitting…'
              : isRejected
                ? 'Record Rejection'
                : 'Approve Renewal'}
          </button>
        </div>
      </form>
    </Modal>
  );
}
