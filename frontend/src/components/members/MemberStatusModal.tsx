import { useEffect, useState, type FormEvent } from 'react';
import { memberService } from '../../services/memberService';
import { ApiError } from '../../types/auth';
import type { MemberDetail } from '../../types/library';
import { Modal } from '../Modal';

export type MemberStatusAction = 'suspend' | 'lift-suspension' | 'deactivate' | 'reactivate';

interface MemberStatusModalProps {
  open: boolean;
  action: MemberStatusAction | null;
  member: MemberDetail;
  onClose: () => void;
  onSuccess: (updated: MemberDetail, action: MemberStatusAction) => void;
}

const ACTION_CONFIG: Record<
  MemberStatusAction,
  {
    title: string;
    subtitle: string;
    confirmLabel: string;
    buttonClass: string;
    placeholder: string;
    warning?: string;
  }
> = {
  suspend: {
    title: 'Suspend Member',
    subtitle: 'Blocks new borrowing, renewals, and reservations until lifted.',
    confirmLabel: 'Confirm Suspension',
    buttonClass: 'btn-warning',
    placeholder: 'e.g. Repeated late returns pending library desk review.',
    warning: 'Members with unreturned loans cannot be suspended until all items are returned.',
  },
  'lift-suspension': {
    title: 'Lift Suspension',
    subtitle: 'Restores this Suspended member back to Active status.',
    confirmLabel: 'Lift Suspension',
    buttonClass: 'btn-primary',
    placeholder: 'e.g. Overdue items cleared and desk review completed.',
  },
  deactivate: {
    title: 'Deactivate Member',
    subtitle: 'Manager-only action. Marks this member Inactive and revokes borrowing privileges.',
    confirmLabel: 'Confirm Deactivation',
    buttonClass: 'btn-danger',
    placeholder: 'e.g. Graduated / transferred out of university.',
    warning: 'Members with unreturned loans cannot be deactivated.',
  },
  reactivate: {
    title: 'Reactivate Member',
    subtitle: 'Manager-only action. Restores this Inactive member to Active status and category privileges.',
    confirmLabel: 'Confirm Reactivation',
    buttonClass: 'btn-primary',
    placeholder: 'e.g. Re-enrolled for the new academic semester.',
  },
};

export function MemberStatusModal({
  open,
  action,
  member,
  onClose,
  onSuccess,
}: MemberStatusModalProps) {
  const [reason, setReason] = useState('');
  const [reasonError, setReasonError] = useState<string | null>(null);
  const [serverError, setServerError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    if (open) {
      setReason('');
      setReasonError(null);
      setServerError(null);
    }
  }, [open, action]);

  if (!action) return null;
  const config = ACTION_CONFIG[action];
  const needsZeroOpenLoans =
    (action === 'suspend' || action === 'deactivate') && member.openLoansCount > 0;

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setServerError(null);
    const trimmed = reason.trim();
    if (!trimmed) {
      setReasonError('A reason is required for member status changes.');
      return;
    }
    if (trimmed.length > 300) {
      setReasonError('Reason must not exceed 300 characters.');
      return;
    }

    setSubmitting(true);
    try {
      const payload = { reason: trimmed };
      let updated: MemberDetail;
      if (action === 'suspend') {
        updated = await memberService.suspend(member.memberId, payload);
      } else if (action === 'lift-suspension') {
        updated = await memberService.liftSuspension(member.memberId, payload);
      } else if (action === 'deactivate') {
        updated = await memberService.deactivate(member.memberId, payload);
      } else {
        updated = await memberService.reactivate(member.memberId, payload);
      }
      onSuccess(updated, action);
    } catch (error) {
      if (error instanceof ApiError) {
        setServerError(error.message);
      } else {
        setServerError('Could not update member status.');
      }
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Modal
      open={open}
      title={`${config.title}: ${member.fullName}`}
      subtitle={config.subtitle}
      onClose={onClose}
      maxWidth={500}
    >
      <form className="form-stack" onSubmit={handleSubmit} noValidate>
        {serverError && (
          <div className="alert alert-danger" role="alert">
            {serverError}
          </div>
        )}

        {needsZeroOpenLoans && (
          <div className="alert alert-warning" role="alert">
            This member currently has <strong>{member.openLoansCount}</strong> unreturned{' '}
            {member.openLoansCount === 1 ? 'loan' : 'loans'}. {config.warning}
          </div>
        )}

        <div className="field">
          <label htmlFor="status-reason">Reason (recorded permanently in audit history)</label>
          <textarea
            id="status-reason"
            maxLength={300}
            placeholder={config.placeholder}
            value={reason}
            onChange={(e) => {
              setReason(e.target.value);
              setReasonError(null);
            }}
            aria-invalid={Boolean(reasonError)}
            disabled={submitting}
          />
          <span className="field-hint">{reason.length}/300 characters</span>
          {reasonError && <span className="field-error">{reasonError}</span>}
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
            className={`btn ${config.buttonClass}`}
            disabled={submitting}
          >
            {submitting ? 'Updating…' : config.confirmLabel}
          </button>
        </div>
      </form>
    </Modal>
  );
}
