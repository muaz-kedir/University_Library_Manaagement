import { useEffect, useState, type FormEvent } from 'react';
import { memberService } from '../../services/memberService';
import { ApiError } from '../../types/auth';
import type { MemberCategory, MemberDetail } from '../../types/library';
import { Modal } from '../Modal';

interface EditMemberModalProps {
  open: boolean;
  member: MemberDetail;
  categories: MemberCategory[];
  onClose: () => void;
  onSuccess: (updated: MemberDetail) => void;
}

interface FormErrors {
  fullName?: string;
  memberCategoryId?: string;
  email?: string;
  phone?: string;
}

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export function EditMemberModal({
  open,
  member,
  categories,
  onClose,
  onSuccess,
}: EditMemberModalProps) {
  const [fullName, setFullName] = useState(member.fullName);
  const [categoryId, setCategoryId] = useState(String(member.memberCategoryId));
  const [email, setEmail] = useState(member.email);
  const [phone, setPhone] = useState(member.phone);
  const [fieldErrors, setFieldErrors] = useState<FormErrors>({});
  const [serverError, setServerError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const selectedCategory = categories.find(
    (cat) => String(cat.memberCategoryId) === categoryId,
  );

  useEffect(() => {
    if (open) {
      setFullName(member.fullName);
      setCategoryId(String(member.memberCategoryId));
      setEmail(member.email);
      setPhone(member.phone);
      setFieldErrors({});
      setServerError(null);
    }
  }, [open, member]);

  const validate = (): FormErrors => {
    const errors: FormErrors = {};
    if (!fullName.trim()) errors.fullName = 'Full name is required.';
    else if (fullName.trim().length > 100) errors.fullName = 'Full name must not exceed 100 characters.';

    if (!categoryId || Number(categoryId) <= 0) {
      errors.memberCategoryId = 'Select a valid member category.';
    }
    if (!email.trim()) errors.email = 'Email is required.';
    else if (!EMAIL_PATTERN.test(email.trim())) errors.email = 'A valid email address is required.';
    else if (email.trim().length > 150) errors.email = 'Email must not exceed 150 characters.';

    if (!phone.trim()) errors.phone = 'Phone number is required.';
    else if (phone.trim().length > 20) errors.phone = 'Phone number must not exceed 20 characters.';
    return errors;
  };

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setServerError(null);
    const errors = validate();
    if (Object.keys(errors).length > 0) {
      setFieldErrors(errors);
      return;
    }

    setSubmitting(true);
    try {
      const updated = await memberService.update(member.memberId, {
        fullName: fullName.trim(),
        memberCategoryId: Number(categoryId),
        email: email.trim(),
        phone: phone.trim(),
      });
      onSuccess(updated);
    } catch (error) {
      if (error instanceof ApiError) {
        setServerError(error.message);
      } else {
        setServerError('Failed to update member details.');
      }
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Modal
      open={open}
      title="Edit Member & Category"
      subtitle="ID type and ID number are permanent and cannot be modified."
      onClose={onClose}
      maxWidth={560}
    >
      <form className="form-stack" onSubmit={handleSubmit} noValidate>
        {serverError && (
          <div className="alert alert-danger" role="alert">
            {serverError}
          </div>
        )}

        <div className="form-grid-2">
          <div className="field">
            <label htmlFor="edit-id-type">ID Type (Immutable)</label>
            <input id="edit-id-type" type="text" value={member.idType} disabled readOnly />
          </div>
          <div className="field">
            <label htmlFor="edit-id-number">ID Number (Immutable)</label>
            <input id="edit-id-number" type="text" value={member.idNumber} disabled readOnly />
          </div>
        </div>

        <div className="field">
          <label htmlFor="edit-full-name">Full Name</label>
          <input
            id="edit-full-name"
            type="text"
            maxLength={100}
            value={fullName}
            onChange={(e) => {
              setFullName(e.target.value);
              setFieldErrors((prev) => ({ ...prev, fullName: undefined }));
            }}
            aria-invalid={Boolean(fieldErrors.fullName)}
            disabled={submitting}
          />
          {fieldErrors.fullName && <span className="field-error">{fieldErrors.fullName}</span>}
        </div>

        <div className="field">
          <label htmlFor="edit-category">Assigned Category</label>
          <select
            id="edit-category"
            value={categoryId}
            onChange={(e) => {
              setCategoryId(e.target.value);
              setFieldErrors((prev) => ({ ...prev, memberCategoryId: undefined }));
            }}
            aria-invalid={Boolean(fieldErrors.memberCategoryId)}
            disabled={submitting}
          >
            {categories.map((cat) => {
              const incompatible = cat.idType !== member.idType;
              return (
                <option
                  key={cat.memberCategoryId}
                  value={cat.memberCategoryId}
                  disabled={incompatible}
                >
                  {cat.categoryName} ({cat.idType} ID)
                  {incompatible ? ' — incompatible ID type' : ''}
                </option>
              );
            })}
          </select>
          <span className="field-hint">
            Only categories matching {member.idType} ID can be assigned.
          </span>
          {fieldErrors.memberCategoryId && (
            <span className="field-error">{fieldErrors.memberCategoryId}</span>
          )}
        </div>

        {selectedCategory && (
          <div className="policy-summary">
            <span>
              <strong>Max Loans:</strong> {selectedCategory.maxLoans}
            </span>
            <span>
              <strong>Loan Duration:</strong> {selectedCategory.loanDurationDays} days
            </span>
            <span>
              <strong>Renewals:</strong>{' '}
              {selectedCategory.renewalAllowed
                ? `Up to ${selectedCategory.maxRenewals}`
                : 'Not allowed'}
            </span>
          </div>
        )}

        <div className="form-grid-2">
          <div className="field">
            <label htmlFor="edit-email">Email Address</label>
            <input
              id="edit-email"
              type="email"
              maxLength={150}
              value={email}
              onChange={(e) => {
                setEmail(e.target.value);
                setFieldErrors((prev) => ({ ...prev, email: undefined }));
              }}
              aria-invalid={Boolean(fieldErrors.email)}
              disabled={submitting}
            />
            {fieldErrors.email && <span className="field-error">{fieldErrors.email}</span>}
          </div>

          <div className="field">
            <label htmlFor="edit-phone">Phone Number</label>
            <input
              id="edit-phone"
              type="tel"
              maxLength={20}
              value={phone}
              onChange={(e) => {
                setPhone(e.target.value);
                setFieldErrors((prev) => ({ ...prev, phone: undefined }));
              }}
              aria-invalid={Boolean(fieldErrors.phone)}
              disabled={submitting}
            />
            {fieldErrors.phone && <span className="field-error">{fieldErrors.phone}</span>}
          </div>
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
          <button type="submit" className="btn btn-primary" disabled={submitting}>
            {submitting ? 'Saving…' : 'Save Changes'}
          </button>
        </div>
      </form>
    </Modal>
  );
}
