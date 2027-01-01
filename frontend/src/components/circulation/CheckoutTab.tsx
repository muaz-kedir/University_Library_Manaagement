import { useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { circulationService } from '../../services/circulationService';
import { memberService } from '../../services/memberService';
import { ApiError } from '../../types/auth';
import type {
  CopySummary,
  LoanReceipt,
  MemberDetail,
  MemberSummary,
} from '../../types/library';
import { formatDateOnly, formatDateTime } from '../../utils/format';
import { StatusPill } from '../StatusPill';

interface BasketEntry {
  key: string;
  kind: 'barcode' | 'copyId';
  value: string;
  label: string;
  sublabel?: string;
}

interface CheckoutTabProps {
  initialMemberId?: number;
}

export function CheckoutTab({ initialMemberId }: CheckoutTabProps) {
  // Member lookup state
  const [memberSearch, setMemberSearch] = useState('');
  const [memberResults, setMemberResults] = useState<MemberSummary[]>([]);
  const [searchingMembers, setSearchingMembers] = useState(false);
  const [selectedMember, setSelectedMember] = useState<MemberDetail | null>(null);
  const [memberLookupError, setMemberLookupError] = useState<string | null>(null);

  // Copy entry & lookup state
  const [barcodeInput, setBarcodeInput] = useState('');
  const [copyIdInput, setCopyIdInput] = useState('');
  const [copySearch, setCopySearch] = useState('');
  const [copyResults, setCopyResults] = useState<CopySummary[]>([]);
  const [searchingCopies, setSearchingCopies] = useState(false);
  const [basket, setBasket] = useState<BasketEntry[]>([]);
  const [basketNotice, setBasketNotice] = useState<string | null>(null);

  // Submission / receipt state
  const [submitting, setSubmitting] = useState(false);
  const [checkoutError, setCheckoutError] = useState<string | null>(null);
  const [receipt, setReceipt] = useState<LoanReceipt | null>(null);

  useEffect(() => {
    if (!initialMemberId || !Number.isInteger(initialMemberId) || initialMemberId <= 0) return;
    let active = true;
    memberService
      .getById(initialMemberId)
      .then((detail) => {
        if (active) setSelectedMember(detail);
      })
      .catch((err) => {
        if (active) {
          setMemberLookupError(
            err instanceof ApiError ? err.message : 'Unable to load preselected member.',
          );
        }
      });
    return () => {
      active = false;
    };
  }, [initialMemberId]);

  const handleMemberSearch = async (event: FormEvent) => {
    event.preventDefault();
    setMemberLookupError(null);
    const trimmed = memberSearch.trim();
    if (!trimmed) {
      setMemberResults([]);
      return;
    }
    setSearchingMembers(true);
    try {
      const page = await memberService.list({ search: trimmed, page: 1, pageSize: 8 });
      setMemberResults(page.items);
    } catch (err) {
      setMemberLookupError(err instanceof ApiError ? err.message : 'Member search failed.');
    } finally {
      setSearchingMembers(false);
    }
  };

  const handleSelectMember = async (summary: MemberSummary) => {
    setMemberLookupError(null);
    try {
      const detail = await memberService.getById(summary.memberId);
      setSelectedMember(detail);
      setMemberResults([]);
      setCheckoutError(null);
    } catch (err) {
      setMemberLookupError(err instanceof ApiError ? err.message : 'Could not load member details.');
    }
  };

  const addBarcode = (rawBarcode: string, labelOverride?: string, sublabel?: string) => {
    setBasketNotice(null);
    const trimmed = rawBarcode.trim();
    if (!trimmed) return;
    if (trimmed.length > 50) {
      setBasketNotice('Barcode must not exceed 50 characters.');
      return;
    }
    const key = `barcode:${trimmed}`;
    if (basket.some((item) => item.key === key)) {
      setBasketNotice(`Barcode "${trimmed}" is already in the checkout list.`);
      return;
    }
    setBasket((prev) => [
      ...prev,
      {
        key,
        kind: 'barcode',
        value: trimmed,
        label: labelOverride ?? `Barcode: ${trimmed}`,
        sublabel: sublabel ?? trimmed,
      },
    ]);
    setBarcodeInput('');
  };

  const addCopyId = (rawId: string, labelOverride?: string, sublabel?: string) => {
    setBasketNotice(null);
    const num = Number(rawId.trim());
    if (!Number.isInteger(num) || num <= 0) {
      setBasketNotice('Enter a valid positive Copy ID.');
      return;
    }
    const key = `copyId:${num}`;
    if (basket.some((item) => item.key === key)) {
      setBasketNotice(`Copy #${num} is already in the checkout list.`);
      return;
    }
    setBasket((prev) => [
      ...prev,
      {
        key,
        kind: 'copyId',
        value: String(num),
        label: labelOverride ?? `Copy #${num}`,
        sublabel,
      },
    ]);
    setCopyIdInput('');
  };

  const handleBarcodeSubmit = (event: FormEvent) => {
    event.preventDefault();
    addBarcode(barcodeInput);
  };

  const handleCopyIdSubmit = (event: FormEvent) => {
    event.preventDefault();
    addCopyId(copyIdInput);
  };

  const handleCopySearch = async (event: FormEvent) => {
    event.preventDefault();
    setBasketNotice(null);
    const trimmed = copySearch.trim();
    if (!trimmed) {
      setCopyResults([]);
      return;
    }
    setSearchingCopies(true);
    try {
      const page = await circulationService.searchCopies({
        search: trimmed,
        status: 'Available',
        page: 1,
        pageSize: 8,
      });
      setCopyResults(page.items);
    } catch (err) {
      setBasketNotice(err instanceof ApiError ? err.message : 'Copy search failed.');
    } finally {
      setSearchingCopies(false);
    }
  };

  const handleAddCopyFromSearch = (copy: CopySummary) => {
    if (copy.barcode) {
      addBarcode(copy.barcode, copy.resourceTitle, `Copy #${copy.copyId} · ${copy.barcode}`);
    } else {
      addCopyId(String(copy.copyId), copy.resourceTitle, `Copy #${copy.copyId}`);
    }
  };

  const removeBasketItem = (key: string) => {
    setBasket((prev) => prev.filter((item) => item.key !== key));
  };

  const handleCheckout = async () => {
    setCheckoutError(null);
    if (!selectedMember) {
      setCheckoutError('Select a member before completing checkout.');
      return;
    }
    if (basket.length === 0) {
      setCheckoutError('Add at least one copy ID or barcode to checkout.');
      return;
    }

    const copyIds = basket.filter((b) => b.kind === 'copyId').map((b) => Number(b.value));
    const barcodes = basket.filter((b) => b.kind === 'barcode').map((b) => b.value);

    setSubmitting(true);
    try {
      const created = await circulationService.checkout({
        memberId: selectedMember.memberId,
        ...(copyIds.length > 0 ? { copyIds } : {}),
        ...(barcodes.length > 0 ? { barcodes } : {}),
      });
      setReceipt(created);
      setBasket([]);
      setCopyResults([]);
      // Refresh member open-loan count
      memberService
        .getById(selectedMember.memberId)
        .then(setSelectedMember)
        .catch(() => {});
    } catch (err) {
      setCheckoutError(
        err instanceof ApiError ? err.message : 'Checkout failed. Please verify eligibility.',
      );
    } finally {
      setSubmitting(false);
    }
  };

  const handleStartNewCheckout = () => {
    setReceipt(null);
    setSelectedMember(null);
    setMemberSearch('');
    setMemberResults([]);
    setBasket([]);
    setCopyResults([]);
    setCheckoutError(null);
    setBasketNotice(null);
  };

  if (receipt) {
    return (
      <section className="card receipt-card" aria-label="Checkout receipt">
        <div className="card-header">
          <div>
            <h2>Checkout Receipt #{receipt.loanId}</h2>
            <p>
              Checked out on {formatDateTime(receipt.checkoutAt)} by{' '}
              <strong>{receipt.checkedOutByName}</strong>.
            </p>
          </div>
          <span className="pill pill-success">Completed</span>
        </div>

        <dl className="info-list" style={{ marginBottom: '1.15rem' }}>
          <div className="info-item">
            <dt>Member</dt>
            <dd>
              <Link to={`/members/${receipt.memberId}`}>{receipt.memberName}</Link>
            </dd>
          </div>
          <div className="info-item">
            <dt>ID</dt>
            <dd className="cell-mono">
              {receipt.memberIdNumber} ({receipt.memberIdType})
            </dd>
          </div>
          <div className="info-item">
            <dt>Category</dt>
            <dd>{receipt.memberCategoryName}</dd>
          </div>
          <div className="info-item">
            <dt>Loan Duration</dt>
            <dd>{receipt.loanDurationDays} days</dd>
          </div>
        </dl>

        <div className="table-wrap" style={{ marginBottom: '1.15rem' }}>
          <table className="data-table">
            <thead>
              <tr>
                <th>Item #</th>
                <th>Resource Title</th>
                <th>Copy / Barcode</th>
                <th>Due Date</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              {receipt.items.map((item) => (
                <tr key={item.loanItemId}>
                  <td className="cell-mono">#{item.loanItemId}</td>
                  <td className="cell-primary">{item.resourceTitle}</td>
                  <td className="cell-mono">
                    Copy #{item.copyId}
                    {item.barcode ? ` · ${item.barcode}` : ''}
                  </td>
                  <td>{formatDateOnly(item.dueDate)}</td>
                  <td>
                    <StatusPill value={item.status} />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="page-actions no-print">
          <Link to={`/circulation/loans/${receipt.loanId}`} className="btn btn-primary">
            View Full Loan Details
          </Link>
          <button
            type="button"
            className="btn btn-secondary"
            onClick={() => window.print()}
          >
            Print Receipt
          </button>
          <button
            type="button"
            className="btn btn-secondary"
            onClick={handleStartNewCheckout}
          >
            New Checkout
          </button>
        </div>
      </section>
    );
  }

  const exceedsLimit =
    selectedMember !== null &&
    selectedMember.openLoansCount + basket.length > selectedMember.maxLoans;
  const memberIneligible = selectedMember !== null && selectedMember.status !== 'Active';

  return (
    <div className="checkout-grid">
      {/* Step 1: Member Selection */}
      <section className="card" aria-label="Select borrowing member">
        <div className="card-header">
          <div>
            <h2>1. Select Member</h2>
            <p>Search by name, ID number, email, or phone.</p>
          </div>
        </div>

        <form className="toolbar" onSubmit={handleMemberSearch}>
          <div className="field toolbar-grow">
            <label htmlFor="checkout-member-search">Find Member</label>
            <input
              id="checkout-member-search"
              type="search"
              placeholder="e.g. HU/0784/15 or Abebe"
              value={memberSearch}
              onChange={(e) => setMemberSearch(e.target.value)}
            />
          </div>
          <button
            type="submit"
            className="btn btn-secondary btn-sm"
            style={{ minHeight: 40 }}
            disabled={searchingMembers}
          >
            {searchingMembers ? 'Searching…' : 'Search'}
          </button>
        </form>

        {memberLookupError && (
          <div className="alert alert-danger" role="alert" style={{ marginTop: '0.75rem' }}>
            {memberLookupError}
          </div>
        )}

        {memberResults.length > 0 && (
          <ul className="lookup-results" aria-label="Member search results">
            {memberResults.map((m) => (
              <li key={m.memberId} className="lookup-result-row">
                <div>
                  <div className="cell-primary">{m.fullName}</div>
                  <div className="cell-secondary">
                    <span className="cell-mono">{m.idNumber}</span> &middot; {m.memberCategoryName}
                  </div>
                </div>
                <div className="cell-actions">
                  <StatusPill value={m.status} />
                  <button
                    type="button"
                    className="btn btn-primary btn-sm"
                    onClick={() => void handleSelectMember(m)}
                  >
                    Select
                  </button>
                </div>
              </li>
            ))}
          </ul>
        )}

        {selectedMember && (
          <div className="selected-member-box" style={{ marginTop: '1rem' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.5rem' }}>
              <div>
                <div className="cell-primary" style={{ fontSize: '1rem' }}>
                  {selectedMember.fullName}
                </div>
                <div className="cell-secondary">
                  <span className="cell-mono">{selectedMember.idNumber}</span> &middot;{' '}
                  {selectedMember.memberCategoryName}
                </div>
              </div>
              <div className="cell-actions">
                <StatusPill value={selectedMember.status} />
                <button
                  type="button"
                  className="btn-link"
                  onClick={() => setSelectedMember(null)}
                >
                  Change
                </button>
              </div>
            </div>

            <div style={{ display: 'flex', gap: '1rem', flexWrap: 'wrap', fontSize: '0.84rem' }}>
              <span>
                <strong>Open Loans:</strong> {selectedMember.openLoansCount} /{' '}
                {selectedMember.maxLoans}
              </span>
              <span>
                <strong>Duration:</strong> {selectedMember.loanDurationDays} days
              </span>
              <span>
                <strong>Remaining Quota:</strong>{' '}
                {Math.max(0, selectedMember.maxLoans - selectedMember.openLoansCount)}
              </span>
            </div>

            {memberIneligible && (
              <div className="alert alert-danger" role="alert">
                This member is <strong>{selectedMember.status}</strong> and cannot borrow items.
              </div>
            )}
            {exceedsLimit && !memberIneligible && (
              <div className="alert alert-warning" role="alert">
                Adding {basket.length} {basket.length === 1 ? 'item' : 'items'} would exceed this
                member&apos;s limit of {selectedMember.maxLoans} concurrent loans.
              </div>
            )}
          </div>
        )}
      </section>

      {/* Step 2: Copy Scanning & Basket */}
      <section className="card" aria-label="Add copies to checkout">
        <div className="card-header">
          <div>
            <h2>2. Add Copies</h2>
            <p>Scan a barcode, enter a Copy ID, or search available copies.</p>
          </div>
        </div>

        <div className="form-stack">
          <form className="toolbar" onSubmit={handleBarcodeSubmit}>
            <div className="field toolbar-grow">
              <label htmlFor="checkout-barcode">Scan or Enter Barcode</label>
              <input
                id="checkout-barcode"
                type="text"
                maxLength={50}
                placeholder="Focus here for USB barcode scanner…"
                value={barcodeInput}
                onChange={(e) => setBarcodeInput(e.target.value)}
              />
            </div>
            <button type="submit" className="btn btn-secondary btn-sm" style={{ minHeight: 40 }}>
              Add Barcode
            </button>
          </form>

          <form className="toolbar" onSubmit={handleCopyIdSubmit}>
            <div className="field toolbar-grow">
              <label htmlFor="checkout-copy-id">Add by Copy ID</label>
              <input
                id="checkout-copy-id"
                type="number"
                min={1}
                placeholder="Numeric Copy ID"
                value={copyIdInput}
                onChange={(e) => setCopyIdInput(e.target.value)}
              />
            </div>
            <button type="submit" className="btn btn-secondary btn-sm" style={{ minHeight: 40 }}>
              Add ID
            </button>
          </form>

          <form className="toolbar" onSubmit={handleCopySearch}>
            <div className="field toolbar-grow">
              <label htmlFor="checkout-copy-search">Search Available Copies</label>
              <input
                id="checkout-copy-search"
                type="search"
                placeholder="Title, barcode, or Copy ID…"
                value={copySearch}
                onChange={(e) => setCopySearch(e.target.value)}
              />
            </div>
            <button
              type="submit"
              className="btn btn-secondary btn-sm"
              style={{ minHeight: 40 }}
              disabled={searchingCopies}
            >
              {searchingCopies ? 'Finding…' : 'Find Copies'}
            </button>
          </form>

          {basketNotice && (
            <div className="alert alert-warning" role="status">
              {basketNotice}
            </div>
          )}

          {copyResults.length > 0 && (
            <ul className="lookup-results" aria-label="Available copy search results">
              {copyResults.map((copy) => (
                <li key={copy.copyId} className="lookup-result-row">
                  <div>
                    <div className="cell-primary">{copy.resourceTitle}</div>
                    <div className="cell-secondary">
                      Copy #{copy.copyId}
                      {copy.barcode ? ` · ${copy.barcode}` : ''}
                      {copy.resourceShelfLocation ? ` · ${copy.resourceShelfLocation}` : ''}
                    </div>
                  </div>
                  <button
                    type="button"
                    className="btn btn-primary btn-sm"
                    onClick={() => handleAddCopyFromSearch(copy)}
                  >
                    Add
                  </button>
                </li>
              ))}
            </ul>
          )}

          <div>
            <div
              style={{
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'center',
                marginBottom: '0.5rem',
              }}
            >
              <strong style={{ fontSize: '0.9rem' }}>
                Checkout List ({basket.length})
              </strong>
              {basket.length > 0 && (
                <button
                  type="button"
                  className="btn-link"
                  onClick={() => setBasket([])}
                >
                  Clear all
                </button>
              )}
            </div>

            {basket.length === 0 ? (
              <div
                style={{
                  border: '1px dashed var(--color-border)',
                  borderRadius: 'var(--radius-sm)',
                  padding: '1rem',
                  textAlign: 'center',
                  fontSize: '0.86rem',
                  color: 'var(--color-ink-muted)',
                }}
              >
                No copies added yet.
              </div>
            ) : (
              <ul className="basket-list" aria-label="Copies ready for checkout">
                {basket.map((item) => (
                  <li key={item.key} className="basket-item">
                    <div>
                      <div className="cell-primary">{item.label}</div>
                      {item.sublabel && (
                        <div className="cell-secondary cell-mono">{item.sublabel}</div>
                      )}
                    </div>
                    <button
                      type="button"
                      className="btn btn-secondary btn-sm"
                      onClick={() => removeBasketItem(item.key)}
                    >
                      Remove
                    </button>
                  </li>
                ))}
              </ul>
            )}
          </div>

          {checkoutError && (
            <div className="alert alert-danger" role="alert">
              {checkoutError}
            </div>
          )}

          <button
            type="button"
            className="btn btn-primary"
            disabled={submitting || !selectedMember || basket.length === 0}
            onClick={() => void handleCheckout()}
          >
            {submitting
              ? 'Processing Checkout…'
              : `Complete Checkout (${basket.length} ${basket.length === 1 ? 'copy' : 'copies'})`}
          </button>
        </div>
      </section>
    </div>
  );
}
