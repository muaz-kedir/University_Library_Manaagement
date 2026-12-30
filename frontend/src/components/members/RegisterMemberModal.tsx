import { useEffect, useState, type FormEvent } from 'react';
import { memberService } from '../../services/memberService';
import { ApiError } from '../../types/auth';
import type { IdType, MemberCategory, MemberDetail } from '../../types/library';
import { Modal } from '../Modal';

interface RegisterMemberModalProps {
  open: boolean;
  categories: MemberCategory[];
  onClose: () => void;
  onSuccess: (member: MemberDetail) => void;
}

interface FormErrors {
  memberCategoryId?: string;
  idNumber?: string;
  fullName?: string;
  email?: string;
  phone?: string;
}

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export function RegisterMemberModal({
  open,
  categories,
  onClose,
  onSuccess,
}: RegisterMemberModalProps) {
  const [categoryId, setCategoryId] = useState<string>('');
  const [idType, setIdType] = useState<IdType>('University');
  const [idNumber, setIdNumber] = useState('');
  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [fieldErrors, setFieldErrors] = useState<FormErrors>({});
  const [serverError, setServerError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const selectedCategory = categories.find(
    (cat) => String(cat.memberCategoryId) === categoryId,
  );

  useEffect(() => {
    if (open) {
      const first = categories[0];
      setCategoryId(first ? String(first.memberCategoryId) : '');
      setIdType(first ? first.idType : 'University');
      setIdNumber('');
      setFullName('');
      setEmail('');
      setPhone('');
      setFieldErrors({});
      setServerError(null);
    }
  }, [open, categories]);

  const handleCategoryChange = (value: string) => {
    setCategoryId(value);
    const match = categories.find((cat) => String(cat.memberCategoryId) === value);
    if (match) {
      setIdType(match.idType);
    }
    setFieldErrors((prev) => ({ ...prev, memberCategoryId: undefined }));
  };

  const validate = (): FormErrors => {
    const errors: FormErrors = {};
    if (!categoryId || Number(categoryId) <= 0) {
      errors.memberCategoryId = 'Select a member category.';
    }
    const trimmedId = idNumber.trim();
    if (!trimmedId) {
      errors.idNumber = 'ID number is required.';
    } else if (trimmedId.length > 30) {
      errors.idNumber = 'ID number must not exceed 30 characters.';
    }
    const trimmedName = fullName.trim();
    if (!trimmedName) {
      errors.fullName = 'Full name is required.';
    } else if (trimmedName.length > 100) {
      errors.fullName = 'Full name must not exceed 100 characters.';
    }
    const trimmedEmail = email.trim();
    if (!trimmedEmail) {
      errors.email = 'Email is required.';
    } else if (!EMAIL_PATTERN.test(trimmedEmail)) {
      errors.email = 'A valid email address is required.';
    } else if (trimmedEmail.length > 150) {
      errors.email = 'Email must not exceed 150 characters.';
    }
    const trimmedPhone = phone.trim();
    if (!trimmedPhone) {
      errors.phone = 'Phone number is required.';
    } else if (trimmedPhone.length > 20) {
      errors.phone = 'Phone number must not exceed 20 characters.';
    }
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
      const created = await memberService.register({
        memberCategoryId: Number(categoryId),
        idType,
        idNumber: idNumber.trim(),
        fullName: fullName.trim(),
        email: email.trim(),
        phone: phone.trim(),
      });
      onSuccess(created);
    } catch (error) {
      if (error instanceof ApiError) {
        setServerError(error.message);
        const mapped: FormErrors = {};
        if (error.fieldErrors.MemberCategoryId?.[0]) {
          mapped.memberCategoryId = error.fieldErrors.MemberCategoryId[0];
        }
        if (error.fieldErrors.IdNumber?.[0]) {
          mapped.idNumber = error.fieldErrors.IdNumber[0];
        }
        if (error.fieldErrors.FullName?.[0]) {
          mapped.fullName = error.fieldErrors.FullName[0];
        }
        if (error.fieldErrors.Email?.[0]) {
          mapped.email = error.fieldErrors.Email[0];
        }
        if (error.fieldErrors.Phone?.[0]) {
          mapped.phone = error.fieldErrors.Phone[0];
        }
        if (Object.keys(mapped).length > 0) setFieldErrors(mapped);
      } else {
        setServerError('Failed to register member. Please try again.');
      }
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Modal
      open={open}
      title="Register New Member"
      subtitle="New members start as Active. ID type and ID number are permanent after registration."
      onClose={onClose}
      maxWidth={580}
    >
      <form className="form-stack" onSubmit={handleSubmit} noValidate>
        {serverError && (
          <div className="alert alert-danger" role="alert">
            {serverError}
          </div>
        )}

        <div className="field">
          <label htmlFor="reg-category">Member Category</label>
          <select
            id="reg-category"
            value={categoryId}
            onChange={(e) => handleCategoryChange(e.target.value)}
            aria-invalid={Boolean(fieldErrors.memberCategoryId)}
            disabled={submitting || categories.length === 0}
          >
            {categories.length === 0 ? (
              <option value="">No member categories available</option>
            ) : (
              categories.map((cat) => (
                <option key={cat.memberCategoryId} value={cat.memberCategoryId}>
                  {cat.categoryName} ({cat.idType} ID)
                </option>
              ))
            )}
          </select>
          {fieldErrors.memberCategoryId && (
            <span className="field-error">{fieldErrors.memberCategoryId}</span>
          )}
        </div>

        {selectedCategory && (
          <div className="policy-summary" aria-label="Category borrowing policy">
            <span>
              <strong>ID Type:</strong> {selectedCategory.idType}
            </span>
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
            <label htmlFor="reg-id-type">ID Type</label>
            <input
              id="reg-id-type"
              type="text"
              value={idType}
              disabled
              readOnly
            />
            <span className="field-hint">Matched automatically to selected category.</span>
          </div>

          <div className="field">
            <label htmlFor="reg-id-number">ID Number</label>
            <input
              id="reg-id-number"
              type="text"
              maxLength={30}
              placeholder={idType === 'University' ? 'e.g. HU/0784/15' : 'e.g. FAN-12345678'}
              value={idNumber}
              onChange={(e) => {
                setIdNumber(e.target.value);
                setFieldErrors((prev) => ({ ...prev, idNumber: undefined }));
              }}
              aria-invalid={Boolean(fieldErrors.idNumber)}
              disabled={submitting}
            />
            {fieldErrors.idNumber && <span className="field-error">{fieldErrors.idNumber}</span>}
          </div>
        </div>

        <div className="field">
          <label htmlFor="reg-full-name">Full Name</label>
          <input
            id="reg-full-name"
            type="text"
            maxLength={100}
            placeholder="e.g. Abebe Bikila"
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

        <div className="form-grid-2">
          <div className="field">
            <label htmlFor="reg-email">Email Address</label>
            <input
              id="reg-email"
              type="email"
              maxLength={150}
              placeholder="member@haramaya.edu.et"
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
            <label htmlFor="reg-phone">Phone Number</label>
            <input
              id="reg-phone"
              type="tel"
              maxLength={20}
              placeholder="+251911000000"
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
            {submitting ? 'Registering…' : 'Register Member'}
          </button>
        </div>
      </form>
    </Modal>
  );
}
