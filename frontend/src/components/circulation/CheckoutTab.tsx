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
  OpenReturnItem,
} from '../../types/library';
import { formatDateOnly, formatDateTime } from '../../utils/format';
import { StatusPill } from '../StatusPill';
import './checkout-workspace.css';

type WorkflowStep = 1 | 2 | 3 | 4;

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

const MONTH_NAMES = [
  'Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun',
  'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec',
];

function formatTableDate(value?: string | null): string {
  if (!value) return '—';
  const isoMatch = /^(\d{4})-(\d{2})-(\d{2})/.exec(value);
  if (isoMatch) {
    const year = isoMatch[1];
    const month = MONTH_NAMES[Number(isoMatch[2]) - 1];
    const day = isoMatch[3];
    if (month) return `${day} ${month} ${year}`;
  }
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  try {
    const parts = new Intl.DateTimeFormat('en-GB', {
      timeZone: 'Africa/Addis_Ababa',
      day: '2-digit',
      month: 'short',
      year: 'numeric',
    }).formatToParts(date);
    const day = parts.find((p) => p.type === 'day')?.value;
    const month = parts.find((p) => p.type === 'month')?.value;
    const year = parts.find((p) => p.type === 'year')?.value;
    if (day && month && year) return `${day} ${month} ${year}`;
  } catch {
    // Fallback below
  }
  return date.toISOString().slice(0, 10);
}

function formatIdTypeLabel(idType: MemberDetail['idType']): string {
  return idType === 'University' ? 'University ID' : 'National ID';
}

function memberStatusPillClass(status: MemberDetail['status']): string {
  if (status === 'Active') return 'is-active';
  if (status === 'Suspended') return 'is-suspended';
  return 'is-inactive';
}

function SearchIcon() {
  return (
    <svg
      width="16"
      height="16"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <circle cx="11" cy="11" r="7" />
      <path d="m20 20-3.5-3.5" />
    </svg>
  );
}

function formatCopyIdentifier(item: OpenReturnItem): string {
  return item.barcode || `Copy #${item.copyId}`;
}

export function CheckoutTab({ initialMemberId }: CheckoutTabProps) {
  const [step, setStep] = useState<WorkflowStep>(1);

  // Step 1: Member lookup & active loans state
  const [memberSearch, setMemberSearch] = useState('');
  const [memberResults, setMemberResults] = useState<MemberSummary[]>([]);
  const [searchingMembers, setSearchingMembers] = useState(false);
  const [selectedMember, setSelectedMember] = useState<MemberDetail | null>(null);
  const [activeLoans, setActiveLoans] = useState<OpenReturnItem[]>([]);
  const [loadingLoans, setLoadingLoans] = useState(false);
  const [memberLookupError, setMemberLookupError] = useState<string | null>(null);

  // Step 3: Copy entry & basket state
  const [barcodeInput, setBarcodeInput] = useState('');
  const [copyIdInput, setCopyIdInput] = useState('');
  const [copySearch, setCopySearch] = useState('');
  const [copyResults, setCopyResults] = useState<CopySummary[]>([]);
  const [searchingCopies, setSearchingCopies] = useState(false);
  const [basket, setBasket] = useState<BasketEntry[]>([]);
  const [basketNotice, setBasketNotice] = useState<string | null>(null);

  // Step 4: Submission / receipt state
  const [submitting, setSubmitting] = useState(false);
  const [checkoutError, setCheckoutError] = useState<string | null>(null);
  const [receipt, setReceipt] = useState<LoanReceipt | null>(null);

  const loadMemberOpenLoans = (memberId: number) => {
    setLoadingLoans(true);
    const request = circulationService.listOpenItems?.({
      memberId,
      page: 1,
      pageSize: 50,
    });
    if (!request) {
      setActiveLoans([]);
      setLoadingLoans(false);
      return;
    }
    request
      .then((res) => {
        setActiveLoans(res?.items ?? []);
      })
      .catch(() => {
        setActiveLoans([]);
      })
      .finally(() => {
        setLoadingLoans(false);
      });
  };

  useEffect(() => {
    if (!initialMemberId || !Number.isInteger(initialMemberId) || initialMemberId <= 0) return;
    let active = true;
    memberService
      .getById(initialMemberId)
      .then((detail) => {
        if (!active) return;
        setSelectedMember(detail);
        setMemberSearch(detail.idNumber);
        loadMemberOpenLoans(detail.memberId);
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
      if (page.items.length === 0) {
        setMemberLookupError(`No members matched "${trimmed}".`);
      }
    } catch (err) {
      setMemberLookupError(err instanceof ApiError ? err.message : 'Member search failed.');
    } finally {
      setSearchingMembers(false);
    }
  };

  const handleSelectMember = async (summary: MemberSummary) => {
    setMemberLookupError(null);
    setCheckoutError(null);
    try {
      const detail = await memberService.getById(summary.memberId);
      setSelectedMember(detail);
      setMemberResults([]);
      setMemberSearch(detail.idNumber);
      loadMemberOpenLoans(detail.memberId);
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
      // Refresh member open-loan count and active loans list
      memberService
        .getById(selectedMember.memberId)
        .then(setSelectedMember)
        .catch(() => {});
      loadMemberOpenLoans(selectedMember.memberId);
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
    setActiveLoans([]);
    setMemberSearch('');
    setMemberResults([]);
    setBasket([]);
    setCopyResults([]);
    setCheckoutError(null);
    setBasketNotice(null);
    setStep(1);
  };

  // Eligibility evaluation mirroring LoanService.CheckoutAsync (BR-06, BR-12, BR-32)
  const overdueCount = activeLoans.filter(
    (item) => item.status === 'Overdue' || item.overdueDays > 0,
  ).length;
  const openCount = selectedMember ? selectedMember.openLoansCount : 0;
  const remainingQuota = selectedMember
    ? Math.max(0, selectedMember.maxLoans - openCount)
    : 0;
  const isMemberActive = selectedMember?.status === 'Active';
  const hasOverdue = overdueCount > 0;
  const isAtLoanLimit = selectedMember !== null && openCount >= selectedMember.maxLoans;
  const isEligibleToBorrow = Boolean(
    selectedMember && isMemberActive && !hasOverdue && !isAtLoanLimit,
  );
  const exceedsLimit =
    selectedMember !== null && openCount + basket.length > selectedMember.maxLoans;

  const eligibilityMessage = !selectedMember
    ? ''
    : !isMemberActive
      ? `Member account is ${selectedMember.status}. Only Active members may borrow copies.`
      : hasOverdue
        ? `${overdueCount} overdue ${overdueCount === 1 ? 'loan must' : 'loans must'} be returned before borrowing again.`
        : isAtLoanLimit
          ? `${openCount} of ${selectedMember.maxLoans} simultaneous loans in use. Borrowing limit reached.`
          : `${openCount} of ${selectedMember.maxLoans} simultaneous loans in use. No overdue loans.`;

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
          <button type="button" className="btn btn-secondary" onClick={() => window.print()}>
            Print Receipt
          </button>
          <button type="button" className="btn btn-secondary" onClick={handleStartNewCheckout}>
            New Checkout
          </button>
        </div>
      </section>
    );
  }

  const steps: Array<{ id: WorkflowStep; label: string }> = [
    { id: 1, label: 'Borrowing workspace' },
    { id: 2, label: 'Member eligibility' },
    { id: 3, label: 'Copy selection' },
    { id: 4, label: 'Review & confirm' },
  ];

  const canGoToStep = (target: WorkflowStep): boolean => {
    if (target === 1) return true;
    if (!selectedMember) return false;
    if (target === 4) return basket.length > 0;
    return true;
  };

  return (
    <div className="bw-page">
      {/* 4-Step Workflow Indicator */}
      <nav className="bw-stepper" aria-label="Borrowing workflow steps">
        {steps.map((item) => {
          const active = step === item.id;
          const completed = step > item.id;
          return (
            <button
              key={item.id}
              type="button"
              className={`bw-step${active ? ' is-active' : ''}${completed ? ' is-complete' : ''}`}
              aria-current={active ? 'step' : undefined}
              aria-label={`Step ${item.id}: ${item.label}`}
              disabled={!canGoToStep(item.id)}
              onClick={() => setStep(item.id)}
            >
              <span className="bw-step-num" aria-hidden="true">
                {item.id}
              </span>
              <span>{item.label}</span>
            </button>
          );
        })}
      </nav>

      {/* Step 1: Borrowing Workspace */}
      {step === 1 && (
        <>
          <section className="bw-card" aria-label="Find borrowing member">
            <form onSubmit={handleMemberSearch}>
              <label htmlFor="checkout-member-search" className="bw-search-label">
                University ID or National ID
              </label>
              <div className="bw-search-row">
                <div className="bw-search-wrap">
                  <span className="bw-search-icon">
                    <SearchIcon />
                  </span>
                  <input
                    id="checkout-member-search"
                    type="search"
                    className="bw-search-input"
                    placeholder="e.g. HU-ST-24 or member name"
                    value={memberSearch}
                    onChange={(e) => setMemberSearch(e.target.value)}
                  />
                </div>
                <button
                  type="submit"
                  className="bw-btn-sage"
                  disabled={searchingMembers}
                >
                  {searchingMembers ? 'Searching…' : 'Search'}
                </button>
              </div>
            </form>

            {memberLookupError && (
              <div className="alert alert-danger" role="alert" style={{ marginTop: '0.85rem' }}>
                {memberLookupError}
              </div>
            )}

            {memberResults.length > 0 && (
              <ul className="bw-lookup-list" aria-label="Member search results">
                {memberResults.map((m) => (
                  <li key={m.memberId} className="bw-lookup-row">
                    <div>
                      <div className="bw-lookup-title">{m.fullName}</div>
                      <div className="bw-lookup-sub">
                        {m.idNumber} &middot; {m.memberCategoryName}
                      </div>
                    </div>
                    <div className="cell-actions">
                      <span className={`bw-pill ${memberStatusPillClass(m.status)}`}>
                        <span className="bw-pill-dot" aria-hidden="true" />
                        <span>{m.status}</span>
                      </span>
                      <button
                        type="button"
                        className="bw-btn-primary"
                        style={{ minHeight: 34, padding: '0.3rem 0.85rem', fontSize: '0.82rem' }}
                        onClick={() => void handleSelectMember(m)}
                      >
                        Select
                      </button>
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </section>

          {!selectedMember ? (
            <div className="bw-placeholder-card">
              <strong>No member selected</strong>
              Search by University ID, National ID, or name above to inspect eligibility and active loans.
            </div>
          ) : (
            <>
              <div className="bw-summary-grid">
                <section className="bw-card" aria-label="Selected member summary">
                  <div className="bw-member-head">
                    <div>
                      <h2 className="bw-member-name">{selectedMember.fullName}</h2>
                      <p className="bw-member-sub">Selected member</p>
                    </div>
                    <span className={`bw-pill ${memberStatusPillClass(selectedMember.status)}`}>
                      <span className="bw-pill-dot" aria-hidden="true" />
                      <span>{selectedMember.status}</span>
                    </span>
                  </div>

                  <dl className="bw-member-meta">
                    <div>
                      <dt>{formatIdTypeLabel(selectedMember.idType)}</dt>
                      <dd>{selectedMember.idNumber}</dd>
                    </div>
                    <div>
                      <dt>Member category</dt>
                      <dd>{selectedMember.memberCategoryName}</dd>
                    </div>
                    <div>
                      <dt>Category loan duration</dt>
                      <dd>{selectedMember.loanDurationDays} days</dd>
                    </div>
                  </dl>
                </section>

                <section className="bw-card bw-eligibility-card" aria-label="Borrowing eligibility">
                  <h2 className="bw-eligibility-title">Borrowing eligibility</h2>
                  <span
                    className={`bw-eligibility-badge ${
                      isEligibleToBorrow ? 'is-eligible' : 'is-blocked'
                    }`}
                  >
                    {isEligibleToBorrow ? 'Eligible to borrow' : 'Not eligible'}
                  </span>
                  <p className="bw-eligibility-copy">{eligibilityMessage}</p>
                </section>
              </div>

              <section className="bw-card bw-card-flush" aria-label="Current active loans">
                <div className="bw-loans-head">
                  <h3>Current active loans</h3>
                  <p>
                    {activeLoans.length} active {activeLoans.length === 1 ? 'loan' : 'loans'} &middot;{' '}
                    {overdueCount} overdue
                  </p>
                </div>

                {loadingLoans ? (
                  <div className="bw-empty-loans">Loading active loans…</div>
                ) : activeLoans.length === 0 ? (
                  <div className="bw-empty-loans">
                    This member has no active loans at the moment.
                  </div>
                ) : (
                  <div className="bw-table-scroll">
                    <table className="bw-table">
                      <thead>
                        <tr>
                          <th>Resource title</th>
                          <th>Copy ID</th>
                          <th>Borrowed on</th>
                          <th>Due date</th>
                          <th>Copy status</th>
                        </tr>
                      </thead>
                      <tbody>
                        {activeLoans.map((loan) => {
                          const isOverdue = loan.status === 'Overdue' || loan.overdueDays > 0;
                          return (
                            <tr key={loan.loanItemId}>
                              <td className="bw-table-title">{loan.resourceTitle}</td>
                              <td>{formatCopyIdentifier(loan)}</td>
                              <td>{formatTableDate(loan.checkoutAt)}</td>
                              <td>{formatTableDate(loan.dueDate)}</td>
                              <td>
                                <span
                                  className={`bw-pill ${isOverdue ? 'is-overdue' : 'is-borrowed'}`}
                                >
                                  <span className="bw-pill-dot" aria-hidden="true" />
                                  <span>{isOverdue ? 'Overdue' : 'Borrowed'}</span>
                                </span>
                              </td>
                            </tr>
                          );
                        })}
                      </tbody>
                    </table>
                  </div>
                )}
              </section>

              <div className="bw-footer-actions">
                <button
                  type="button"
                  className="bw-btn-primary"
                  disabled={!isEligibleToBorrow}
                  onClick={() => setStep(3)}
                >
                  Select copies
                </button>
              </div>
            </>
          )}
        </>
      )}

      {/* Step 2: Member Eligibility Details */}
      {step === 2 && selectedMember && (
        <>
          <section className="bw-card" aria-label="Detailed member eligibility">
            <div className="bw-member-head">
              <div>
                <h2 className="bw-member-name">{selectedMember.fullName}</h2>
                <p className="bw-member-sub">
                  {selectedMember.idNumber} &middot; {selectedMember.memberCategoryName}
                </p>
              </div>
              <span
                className={`bw-eligibility-badge ${
                  isEligibleToBorrow ? 'is-eligible' : 'is-blocked'
                }`}
              >
                {isEligibleToBorrow ? 'Eligible to borrow' : 'Not eligible'}
              </span>
            </div>

            <div className="bw-rule-list">
              <div className="bw-rule-row">
                <div>
                  <strong>Account status (BR-06)</strong>
                  <span>Current status: {selectedMember.status}</span>
                </div>
                <span className={`bw-pill ${isMemberActive ? 'is-active' : 'is-overdue'}`}>
                  <span className="bw-pill-dot" aria-hidden="true" />
                  <span>{isMemberActive ? 'Pass' : 'Blocked'}</span>
                </span>
              </div>

              <div className="bw-rule-row">
                <div>
                  <strong>Overdue loans check (BR-32)</strong>
                  <span>
                    {hasOverdue
                      ? `${overdueCount} overdue ${overdueCount === 1 ? 'loan' : 'loans'} found`
                      : 'No overdue loans'}
                  </span>
                </div>
                <span className={`bw-pill ${!hasOverdue ? 'is-active' : 'is-overdue'}`}>
                  <span className="bw-pill-dot" aria-hidden="true" />
                  <span>{!hasOverdue ? 'Pass' : 'Blocked'}</span>
                </span>
              </div>

              <div className="bw-rule-row">
                <div>
                  <strong>Simultaneous loan quota (BR-12)</strong>
                  <span>
                    {openCount} of {selectedMember.maxLoans} in use ({remainingQuota} remaining)
                  </span>
                </div>
                <span className={`bw-pill ${!isAtLoanLimit ? 'is-active' : 'is-overdue'}`}>
                  <span className="bw-pill-dot" aria-hidden="true" />
                  <span>{!isAtLoanLimit ? 'Pass' : 'Limit reached'}</span>
                </span>
              </div>

              <div className="bw-rule-row">
                <div>
                  <strong>Category policy (BR-04)</strong>
                  <span>
                    {selectedMember.loanDurationDays} days loan duration &middot;{' '}
                    {selectedMember.renewalAllowed
                      ? `Up to ${selectedMember.maxRenewals} renewals`
                      : 'Renewals not allowed'}
                  </span>
                </div>
                <span className="bw-pill is-borrowed">
                  <span className="bw-pill-dot" aria-hidden="true" />
                  <span>Policy</span>
                </span>
              </div>
            </div>
          </section>

          <div className="bw-footer-actions is-between">
            <button type="button" className="bw-btn-outline" onClick={() => setStep(1)}>
              Back to workspace
            </button>
            <button
              type="button"
              className="bw-btn-primary"
              disabled={!isEligibleToBorrow}
              onClick={() => setStep(3)}
            >
              Select copies
            </button>
          </div>
        </>
      )}

      {/* Step 3: Copy Selection */}
      {step === 3 && selectedMember && (
        <>
          <div className="bw-copy-grid">
            <section className="bw-card" aria-label="Add copies to checkout">
              <div className="bw-member-head" style={{ marginBottom: '1rem' }}>
                <div>
                  <h2 style={{ margin: 0, fontSize: '1.15rem' }}>Add copies</h2>
                  <p className="bw-member-sub">
                    Scan a barcode, enter a Copy ID, or search available copies.
                  </p>
                </div>
                <span className="bw-pill is-active">
                  {remainingQuota} slot{remainingQuota === 1 ? '' : 's'} left
                </span>
              </div>

              <div className="bw-copy-form-stack">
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
                  <button type="submit" className="bw-btn-sage">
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
                  <button type="submit" className="bw-btn-sage">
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
                  <button type="submit" className="bw-btn-sage" disabled={searchingCopies}>
                    {searchingCopies ? 'Finding…' : 'Find Copies'}
                  </button>
                </form>

                {basketNotice && (
                  <div className="alert alert-warning" role="status">
                    {basketNotice}
                  </div>
                )}

                {copyResults.length > 0 && (
                  <ul className="bw-lookup-list" aria-label="Available copy search results">
                    {copyResults.map((copy) => (
                      <li key={copy.copyId} className="bw-lookup-row">
                        <div>
                          <div className="bw-lookup-title">{copy.resourceTitle}</div>
                          <div className="bw-lookup-sub">
                            Copy #{copy.copyId}
                            {copy.barcode ? ` · ${copy.barcode}` : ''}
                            {copy.resourceShelfLocation ? ` · ${copy.resourceShelfLocation}` : ''}
                          </div>
                        </div>
                        <button
                          type="button"
                          className="bw-btn-primary"
                          style={{ minHeight: 34, padding: '0.3rem 0.85rem', fontSize: '0.82rem' }}
                          onClick={() => handleAddCopyFromSearch(copy)}
                        >
                          Add
                        </button>
                      </li>
                    ))}
                  </ul>
                )}
              </div>
            </section>

            <section className="bw-card" aria-label="Selected checkout list">
              <div className="bw-member-head" style={{ marginBottom: '0.5rem' }}>
                <div>
                  <h2 style={{ margin: 0, fontSize: '1.1rem' }}>
                    Selected copies ({basket.length})
                  </h2>
                  <p className="bw-member-sub">
                    For {selectedMember.fullName} ({selectedMember.idNumber})
                  </p>
                </div>
                {basket.length > 0 && (
                  <button type="button" className="btn-link" onClick={() => setBasket([])}>
                    Clear all
                  </button>
                )}
              </div>

              {exceedsLimit && (
                <div className="alert alert-warning" role="alert" style={{ marginTop: '0.75rem' }}>
                  Adding {basket.length} {basket.length === 1 ? 'copy' : 'copies'} exceeds the
                  limit of {selectedMember.maxLoans} simultaneous loans.
                </div>
              )}

              {basket.length === 0 ? (
                <div className="bw-empty-loans">No copies added yet.</div>
              ) : (
                <ul className="bw-basket-list" aria-label="Copies ready for checkout">
                  {basket.map((item) => (
                    <li key={item.key} className="bw-basket-item">
                      <div>
                        <div className="bw-lookup-title">{item.label}</div>
                        {item.sublabel && <div className="bw-lookup-sub">{item.sublabel}</div>}
                      </div>
                      <button
                        type="button"
                        className="bw-btn-outline"
                        style={{ minHeight: 32, padding: '0.2rem 0.7rem', fontSize: '0.8rem' }}
                        onClick={() => removeBasketItem(item.key)}
                      >
                        Remove
                      </button>
                    </li>
                  ))}
                </ul>
              )}
            </section>
          </div>

          <div className="bw-footer-actions is-between">
            <button type="button" className="bw-btn-outline" onClick={() => setStep(1)}>
              Back to workspace
            </button>
            <button
              type="button"
              className="bw-btn-primary"
              disabled={basket.length === 0 || exceedsLimit}
              onClick={() => setStep(4)}
            >
              Review &amp; confirm
            </button>
          </div>
        </>
      )}

      {/* Step 4: Review & Confirm */}
      {step === 4 && selectedMember && (
        <>
          <section className="bw-card" aria-label="Review checkout">
            <div className="bw-member-head">
              <div>
                <h2 className="bw-member-name">Review &amp; confirm</h2>
                <p className="bw-member-sub">
                  Confirm member and selected copies before recording the loan transaction.
                </p>
              </div>
              <span className="bw-pill is-active">
                {basket.length} {basket.length === 1 ? 'copy' : 'copies'}
              </span>
            </div>

            <dl className="bw-member-meta" style={{ marginBottom: '1.15rem' }}>
              <div>
                <dt>Member</dt>
                <dd>{selectedMember.fullName}</dd>
              </div>
              <div>
                <dt>{formatIdTypeLabel(selectedMember.idType)}</dt>
                <dd>{selectedMember.idNumber}</dd>
              </div>
              <div>
                <dt>Loan duration</dt>
                <dd>{selectedMember.loanDurationDays} days</dd>
              </div>
            </dl>

            <ul className="bw-basket-list">
              {basket.map((item) => (
                <li key={item.key} className="bw-basket-item">
                  <div>
                    <div className="bw-lookup-title">{item.label}</div>
                    {item.sublabel && <div className="bw-lookup-sub">{item.sublabel}</div>}
                  </div>
                  <span className="bw-pill is-borrowed">
                    <span className="bw-pill-dot" aria-hidden="true" />
                    <span>Ready</span>
                  </span>
                </li>
              ))}
            </ul>

            {checkoutError && (
              <div className="alert alert-danger" role="alert" style={{ marginTop: '1rem' }}>
                {checkoutError}
              </div>
            )}
          </section>

          <div className="bw-footer-actions is-between">
            <button type="button" className="bw-btn-outline" onClick={() => setStep(3)}>
              Back to copy selection
            </button>
            <button
              type="button"
              className="bw-btn-primary"
              disabled={submitting || basket.length === 0 || !isEligibleToBorrow}
              onClick={() => void handleCheckout()}
            >
              {submitting
                ? 'Processing Checkout…'
                : `Complete Checkout (${basket.length} ${basket.length === 1 ? 'copy' : 'copies'})`}
            </button>
          </div>
        </>
      )}
    </div>
  );
}
