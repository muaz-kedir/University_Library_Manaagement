import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { ApiError } from '../../types/auth';
import { copyService } from '../copies/copyService';
import type { Copy } from '../copies/copyTypes';
import { memberService } from '../members/memberService';
import type { MemberDetail, MemberSummary } from '../members/memberTypes';
import { circulationService } from './circulationService';
import type { LoanReceipt, LoanSummary, OpenReturnItem, OverdueLoanItem, RenewalHistory } from './circulationTypes';
import '../catalog/feature-pages.css';

type CirculationSection = 'checkout' | 'loans' | 'returns' | 'overdue';
const PAGE_SIZE = 10;

function messageFor(error: unknown): string {
  return error instanceof ApiError ? error.message : 'The request could not be completed. Try again.';
}

function dateLabel(value: string): string {
  if (!value) return '—';
  const normalized = value.length === 10 ? `${value}T12:00:00` : value;
  const parsed = new Date(normalized);
  return Number.isNaN(parsed.getTime()) ? value : parsed.toLocaleDateString();
}

export function CirculationPage() {
  const [section, setSection] = useState<CirculationSection>('checkout');
  const [memberQuery, setMemberQuery] = useState('');
  const [memberResults, setMemberResults] = useState<MemberSummary[]>([]);
  const [member, setMember] = useState<MemberDetail | null>(null);
  const [copyQuery, setCopyQuery] = useState('');
  const [availableCopies, setAvailableCopies] = useState<Copy[]>([]);
  const [selectedCopyIds, setSelectedCopyIds] = useState<number[]>([]);
  const [barcodeInput, setBarcodeInput] = useState('');
  const [checkoutResult, setCheckoutResult] = useState<LoanReceipt | null>(null);
  const [loanItems, setLoanItems] = useState<LoanSummary[]>([]);
  const [loansForMember, setLoansForMember] = useState<number | undefined>(undefined);
  const [selectedLoan, setSelectedLoan] = useState<LoanReceipt | null>(null);
  const [renewalItemId, setRenewalItemId] = useState('');
  const [renewalDecision, setRenewalDecision] = useState<'Approved' | 'Rejected'>('Approved');
  const [renewalReason, setRenewalReason] = useState('');
  const [renewalHistory, setRenewalHistory] = useState<RenewalHistory[]>([]);
  const [returnQuery, setReturnQuery] = useState('');
  const [returnSearchBy, setReturnSearchBy] = useState<'loanItemId' | 'copyId' | 'barcode' | 'resourceTitle'>('loanItemId');
  const [openReturns, setOpenReturns] = useState<OpenReturnItem[]>([]);
  const [selectedReturn, setSelectedReturn] = useState<OpenReturnItem | null>(null);
  const [returnCondition, setReturnCondition] = useState('Good');
  const [returnNote, setReturnNote] = useState('');
  const [returnResult, setReturnResult] = useState<string | null>(null);
  const [overdueItems, setOverdueItems] = useState<OverdueLoanItem[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(0);
  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const loadLoans = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const result = await circulationService.listLoans(loansForMember, page, PAGE_SIZE);
      setLoanItems(result.items);
      setTotalPages(result.totalPages);
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setLoading(false);
    }
  }, [loansForMember, page]);

  const loadReturns = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const trimmed = returnQuery.trim();
      const numeric = /^\d+$/.test(trimmed) ? Number(trimmed) : undefined;
      const result = await circulationService.listOpenReturns({
        loanItemId: returnSearchBy === 'loanItemId' ? numeric : undefined,
        copyId: returnSearchBy === 'copyId' ? numeric : undefined,
        barcode: returnSearchBy === 'barcode' && trimmed ? trimmed : undefined,
        resourceTitle: returnSearchBy === 'resourceTitle' && trimmed ? trimmed : undefined,
        page: 1,
        pageSize: 50,
      });
      setOpenReturns(result.items);
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setLoading(false);
    }
  }, [returnQuery, returnSearchBy]);

  const loadOverdue = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const result = await circulationService.listOverdue(page, PAGE_SIZE);
      setOverdueItems(result.items);
      setTotalPages(result.totalPages);
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setLoading(false);
    }
  }, [page]);

  useEffect(() => {
    if (section === 'loans') void loadLoans();
    if (section === 'returns') void loadReturns();
    if (section === 'overdue') void loadOverdue();
  }, [section, loadLoans, loadReturns, loadOverdue]);

  const searchMembers = async () => {
    const search = memberQuery.trim();
    if (!search) {
      setError('Enter a member name, ID number, email, or phone to search.');
      return;
    }
    setError('');
    try {
      const result = await memberService.list({ search, page: 1, pageSize: 10 });
      setMemberResults(result.items);
      if (result.items.length === 0) setSuccess('No matching members found.');
    } catch (requestError) {
      setError(messageFor(requestError));
    }
  };

  const selectMember = async (item: MemberSummary) => {
    setError('');
    setSuccess('');
    try {
      const detail = await memberService.get(item.memberId);
      setMember(detail);
      setSelectedCopyIds([]);
      setCheckoutResult(null);
      setAvailableCopies([]);
    } catch (requestError) {
      setError(messageFor(requestError));
    }
  };

  const searchCopies = async () => {
    setError('');
    try {
      const result = await copyService.listCopies({
        search: copyQuery.trim() || undefined,
        status: 'Available',
        page: 1,
        pageSize: 50,
      });
      setAvailableCopies(result.items);
      if (result.items.length === 0) setSuccess('No available copies matched that search.');
    } catch (requestError) {
      setError(messageFor(requestError));
    }
  };

  const checkout = async (event: FormEvent) => {
    event.preventDefault();
    if (!member) return setError('Select a registered member first.');
    const barcodes = barcodeInput.split(/[\n,;]/).map((item) => item.trim()).filter(Boolean);
    if (!selectedCopyIds.length && !barcodes.length) return setError('Select at least one available copy or scan a barcode.');
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      const receipt = await circulationService.checkout(member.memberId, selectedCopyIds, barcodes);
      setCheckoutResult(receipt);
      setSelectedCopyIds([]);
      setBarcodeInput('');
      setSuccess(`Checkout completed. Receipt #${receipt.loanId}.`);
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  };

  const selectLoan = async (loanId: number) => {
    setError('');
    setSuccess('');
    try {
      const [receipt, renewals] = await Promise.all([
        circulationService.getLoan(loanId),
        circulationService.renewalHistory(loanId, 1, 50),
      ]);
      setSelectedLoan(receipt);
      setRenewalHistory(renewals.items);
      setRenewalItemId(String(receipt.items[0]?.loanItemId ?? ''));
    } catch (requestError) {
      setError(messageFor(requestError));
    }
  };

  const processRenewal = async (event: FormEvent) => {
    event.preventDefault();
    if (!selectedLoan || !renewalItemId) {
      setError('Select a loan item to process.');
      return;
    }
    if (renewalDecision === 'Rejected' && !renewalReason.trim()) {
      setError('A rejection reason is required.');
      return;
    }
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      const result = await circulationService.processRenewal(
        selectedLoan.loanId,
        Number(renewalItemId),
        renewalDecision,
        renewalDecision === 'Rejected' ? renewalReason.trim() : undefined,
      );
      setSuccess(
        result.renewal.decision === 'Approved'
          ? `Renewal approved. New due date: ${dateLabel(result.dueDate)}.`
          : `Renewal rejected: ${result.renewal.rejectionReason ?? 'No reason returned.'}`,
      );
      const [refreshed, history] = await Promise.all([
        circulationService.getLoan(selectedLoan.loanId),
        circulationService.renewalHistory(selectedLoan.loanId, 1, 50),
      ]);
      setSelectedLoan(refreshed);
      setRenewalHistory(history.items);
      setRenewalReason('');
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  };

  const processReturn = async (event: FormEvent) => {
    event.preventDefault();
    if (!selectedReturn) return setError('Select an outstanding loan item.');
    if (returnCondition !== 'Good' && !returnNote.trim()) return setError('A note is required for Damaged or Lost/Missing returns.');
    setSaving(true);
    setError('');
    setSuccess('');
    try {
      const result = await circulationService.processReturn(
        selectedReturn.loanItemId,
        returnCondition,
        returnNote.trim() || null,
      );
      setReturnResult(`Return recorded for copy #${result.copyId}. Copy status: ${result.copyStatus}. Overdue days recorded: ${result.overdueDays}.`);
      setSuccess('Return processed successfully.');
      setSelectedReturn(null);
      setReturnNote('');
      await loadReturns();
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  };

  const tabs: Array<[CirculationSection, string]> = [
    ['checkout', 'Checkout'],
    ['loans', 'Loans & renewals'],
    ['returns', 'Returns'],
    ['overdue', 'Overdue'],
  ];

  return <div className="feature-page">
    <header className="page-header feature-page-header"><div><p className="eyebrow">Task 22 · Staff operations</p><h1>Circulation</h1><p>Process checkout, loan renewals, returns, and overdue follow-up through backend workflows.</p></div></header>
    {error && <div className="alert alert-danger" role="alert">{error}</div>}
    {success && <div className="alert alert-success" role="status">{success}</div>}
    <div className="settings-tabs" role="tablist" aria-label="Circulation workflows">
      {tabs.map(([key, label]) => <button type="button" key={key} role="tab" aria-selected={section === key} className={`settings-tab${section === key ? ' active' : ''}`} onClick={() => { setSection(key); setPage(1); setError(''); setSuccess(''); }}>{label}</button>)}
    </div>

    {section === 'checkout' && <div className="circulation-grid">
      <section className="card">
        <div className="section-heading"><div><h2>1. Find member</h2><p>Search registered member records; members do not log in.</p></div></div>
        <form className="inline-search-form" onSubmit={(event) => { event.preventDefault(); void searchMembers(); }}><div className="field"><label htmlFor="checkout-member-search">Member name, ID, email, or phone</label><input id="checkout-member-search" value={memberQuery} onChange={(event) => setMemberQuery(event.target.value)} /></div><button className="btn btn-primary" type="submit">Search</button></form>
        {memberResults.length > 0 && <div className="selection-list">{memberResults.map((item) => <button key={item.memberId} type="button" className={`selection-row${member?.memberId === item.memberId ? ' selected' : ''}`} onClick={() => void selectMember(item)}><span><strong>{item.fullName}</strong><small>{item.idType} · {item.idNumber} · {item.memberCategoryName}</small></span><span className={`pill ${item.status === 'Active' ? 'pill-success' : item.status === 'Suspended' ? 'pill-warning' : 'pill-neutral'}`}>{item.status}</span></button>)}</div>}
        {member && <div className="selected-member-panel"><p className="eyebrow">Selected member #{member.memberId}</p><h3>{member.fullName}</h3><p>{member.memberCategoryName} · {member.status}</p><dl className="compact-details"><div><dt>Open loans</dt><dd>{member.openLoansCount} / {member.maxLoans}</dd></div><div><dt>Category loan period</dt><dd>{member.loanDurationDays} days</dd></div></dl><p className="field-hint">Eligibility is revalidated atomically by the checkout API when submitted.</p></div>}
      </section>
      <section className="card">
        <div className="section-heading"><div><h2>2. Select available copies</h2><p>Copy availability shown here is informational; checkout is revalidated by the backend.</p></div></div>
        <form className="inline-search-form" onSubmit={(event) => { event.preventDefault(); void searchCopies(); }}><div className="field"><label htmlFor="available-copy-search">Search Copy ID, barcode, or title</label><input id="available-copy-search" value={copyQuery} onChange={(event) => setCopyQuery(event.target.value)} /></div><button className="btn btn-secondary" type="submit">Find copies</button></form>
        <div className="selection-list">{availableCopies.map((copy) => <label key={copy.copyId} className="selection-row"><span><strong>Copy #{copy.copyId} · {copy.resourceTitle}</strong><small>{copy.barcode || 'No barcode'} · Shelf {copy.resourceShelfLocation || 'not recorded'}</small></span><input type="checkbox" checked={selectedCopyIds.includes(copy.copyId)} onChange={() => setSelectedCopyIds((ids) => ids.includes(copy.copyId) ? ids.filter((id) => id !== copy.copyId) : [...ids, copy.copyId])} /></label>)}{availableCopies.length === 0 && <p className="field-hint">Search for currently Available copies to select them.</p>}</div>
        <form className="circulation-checkout-form" onSubmit={checkout}><div className="field"><label htmlFor="checkout-barcodes">Scanned barcodes</label><textarea id="checkout-barcodes" rows={3} value={barcodeInput} onChange={(event) => setBarcodeInput(event.target.value)} placeholder="Scan or enter one barcode per line" /><span className="field-hint">USB barcode scanners act as keyboard input. Barcodes are sent to the checkout API without client-generated loan rules.</span></div><p className="field-hint">{selectedCopyIds.length} selected copy IDs; {barcodeInput.split(/[\n,;]/).filter((item) => item.trim()).length} barcode entries.</p><button className="btn btn-primary" type="submit" disabled={saving || !member}>{saving ? 'Processing checkout…' : 'Complete checkout'}</button></form>
      </section>
      {checkoutResult && <section className="card detail-card circulation-wide" aria-label="Checkout receipt"><div className="section-heading"><div><p className="eyebrow">Checkout receipt #{checkoutResult.loanId}</p><h2>{checkoutResult.memberName}</h2><p>{checkoutResult.memberCategoryName} · {new Date(checkoutResult.checkoutAt).toLocaleString()}</p></div><span className="pill pill-success">Checkout complete</span></div><p className="field-hint">The due dates below were returned by the server using the library's local calendar date and the member-category policy.</p><div className="table-scroll"><table className="data-table"><thead><tr><th>Loan item</th><th>Resource</th><th>Copy / barcode</th><th>Due date</th><th>Status</th></tr></thead><tbody>{checkoutResult.items.map((item) => <tr key={item.loanItemId}><td>#{item.loanItemId}</td><td>{item.resourceTitle}</td><td>#{item.copyId} · {item.barcode || 'No barcode'}</td><td>{dateLabel(item.dueDate)}</td><td>{item.status}</td></tr>)}</tbody></table></div></section>}
    </div>}

    {section === 'loans' && <section className="card"><div className="section-heading"><div><h2>Loan transactions</h2><p>Filter by member ID to inspect that member's borrowing history.</p></div><button type="button" className="btn btn-secondary" onClick={() => void loadLoans()} disabled={loading}>Refresh</button></div>
      <form className="inline-search-form" onSubmit={(event) => { event.preventDefault(); const value = (event.currentTarget.elements.namedItem('loan-member-id') as HTMLInputElement).value.trim(); setLoansForMember(value ? Number(value) : undefined); setPage(1); }}><div className="field"><label htmlFor="loan-member-id">Member ID (optional)</label><input id="loan-member-id" inputMode="numeric" defaultValue={loansForMember ?? ''} /></div><button type="submit" className="btn btn-primary">Load history</button><button type="button" className="btn btn-secondary" onClick={() => { setLoansForMember(undefined); setPage(1); }}>All members</button></form>
      {loading ? <div className="inline-loading" role="status">Loading loan history…</div> : loanItems.length === 0 ? <div className="empty-state"><h3>No loan transactions</h3><p>Transactions appear after completed checkout operations.</p></div> : <div className="table-scroll"><table className="data-table"><thead><tr><th>Receipt</th><th>Member</th><th>Checked out</th><th>Items</th><th></th></tr></thead><tbody>{loanItems.map((loan) => <tr key={loan.loanId}><td>#{loan.loanId}</td><td>{loan.memberName}<span className="table-subtext">{loan.memberIdNumber} · member #{loan.memberId}</span></td><td>{new Date(loan.checkoutAt).toLocaleString()}</td><td>{loan.itemCount}</td><td><button type="button" className="btn btn-secondary btn-small" onClick={() => void selectLoan(loan.loanId)}>Details</button></td></tr>)}</tbody></table></div>}
      {totalPages > 1 && <div className="pagination"><button className="btn btn-secondary btn-small" type="button" disabled={page <= 1} onClick={() => setPage((value) => value - 1)}>Previous</button><span>Page {page} of {totalPages}</span><button className="btn btn-secondary btn-small" type="button" disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)}>Next</button></div>}
      {selectedLoan && <div className="loan-detail"><div className="section-heading"><div><p className="eyebrow">Receipt #{selectedLoan.loanId}</p><h3>{selectedLoan.memberName}</h3><p>{selectedLoan.memberIdType} · {selectedLoan.memberIdNumber} · {selectedLoan.memberCategoryName}</p></div><button type="button" className="icon-button" aria-label="Close loan details" onClick={() => setSelectedLoan(null)}>Close</button></div><div className="table-scroll"><table className="data-table"><thead><tr><th>Item</th><th>Resource</th><th>Copy</th><th>Due date</th><th>Status</th><th>Renewals</th></tr></thead><tbody>{selectedLoan.items.map((item) => <tr key={item.loanItemId}><td>#{item.loanItemId}</td><td>{item.resourceTitle}</td><td>#{item.copyId} {item.barcode}</td><td>{dateLabel(item.dueDate)}</td><td>{item.status}</td><td>{item.renewalCount}</td></tr>)}</tbody></table></div>
        <form className="renewal-form" onSubmit={processRenewal}><h3>Process renewal</h3><div className="form-grid form-grid-narrow"><div className="field"><label htmlFor="renewal-item">Loan item</label><select id="renewal-item" value={renewalItemId} onChange={(event) => setRenewalItemId(event.target.value)}>{selectedLoan.items.map((item) => <option key={item.loanItemId} value={item.loanItemId}>#{item.loanItemId} · {item.resourceTitle} · due {dateLabel(item.dueDate)}</option>)}</select></div><div className="field"><label htmlFor="renewal-decision">Decision</label><select id="renewal-decision" value={renewalDecision} onChange={(event) => setRenewalDecision(event.target.value as 'Approved' | 'Rejected')}><option value="Approved">Request approval</option><option value="Rejected">Record rejection</option></select></div>{renewalDecision === 'Rejected' && <div className="field field-wide"><label htmlFor="renewal-reason">Rejection reason *</label><input id="renewal-reason" maxLength={200} value={renewalReason} onChange={(event) => setRenewalReason(event.target.value)} /></div>}<button className="btn btn-primary field-wide" type="submit" disabled={saving || selectedLoan.items.length === 0}>{saving ? 'Processing…' : 'Submit renewal decision'}</button></div><p className="field-hint">Approval eligibility, pending reservations, renewal limit, and new due date are determined by the backend.</p></form>
        <h3>Renewal history</h3>{renewalHistory.length === 0 ? <p className="field-hint">No renewal decisions recorded.</p> : <div className="table-scroll"><table className="data-table"><thead><tr><th>Item</th><th>Decision</th><th>Old / new due date</th><th>Reason</th><th>Requested</th></tr></thead><tbody>{renewalHistory.map((item) => <tr key={item.renewalId}><td>#{item.loanItemId}</td><td><span className={`pill ${item.decision === 'Approved' ? 'pill-success' : 'pill-warning'}`}>{item.decision}</span></td><td>{dateLabel(item.oldDueDate)} / {dateLabel(item.newDueDate ?? '')}</td><td>{item.rejectionReason ?? '—'}</td><td>{new Date(item.requestedAt).toLocaleString()}</td></tr>)}</tbody></table></div>}
      </div>}
    </section>}

    {section === 'returns' && <section className="card"><div className="section-heading"><div><h2>Open loan items</h2><p>Find a loan item by item/copy ID, barcode, or resource title.</p></div><button type="button" className="btn btn-secondary" onClick={() => void loadReturns()} disabled={loading}>Refresh</button></div>
      <form className="inline-search-form return-search-form" onSubmit={(event) => { event.preventDefault(); void loadReturns(); }}><div className="field"><label htmlFor="return-search-by">Search by</label><select id="return-search-by" value={returnSearchBy} onChange={(event) => setReturnSearchBy(event.target.value as typeof returnSearchBy)}><option value="loanItemId">Loan item ID</option><option value="copyId">Copy ID</option><option value="barcode">Barcode</option><option value="resourceTitle">Resource title</option></select></div><div className="field"><label htmlFor="return-search">Search outstanding items</label><input id="return-search" value={returnQuery} onChange={(event) => setReturnQuery(event.target.value)} /></div><button className="btn btn-primary" type="submit">Find loans</button></form>
      {loading ? <div className="inline-loading" role="status">Loading open loan items…</div> : openReturns.length === 0 ? <div className="empty-state"><h3>No open items found</h3><p>Search by a different ID, barcode, or title.</p></div> : <div className="table-scroll"><table className="data-table"><thead><tr><th>Member</th><th>Resource / copy</th><th>Due date</th><th>Loan status</th><th>Overdue</th><th></th></tr></thead><tbody>{openReturns.map((item) => <tr key={item.loanItemId}><td>{item.memberName}<span className="table-subtext">{item.memberIdType} · {item.memberIdNumber}</span></td><td>{item.resourceTitle}<span className="table-subtext">Item #{item.loanItemId} · Copy #{item.copyId} · {item.barcode || 'No barcode'}</span></td><td>{dateLabel(item.dueDate)}</td><td>{item.status}</td><td>{item.overdueDays > 0 ? <span className="pill pill-danger">{item.overdueDays} days</span> : '—'}</td><td><button type="button" className="btn btn-secondary btn-small" onClick={() => { setSelectedReturn(item); setReturnResult(null); }}>Process return</button></td></tr>)}</tbody></table></div>}
      {returnResult && <div className="alert alert-success" role="status">{returnResult}</div>}
      {selectedReturn && <form className="return-editor" onSubmit={processReturn}><div className="section-heading"><div><h3>Return copy #{selectedReturn.copyId}</h3><p>{selectedReturn.resourceTitle} · loan item #{selectedReturn.loanItemId}</p></div><button type="button" className="icon-button" aria-label="Cancel return" onClick={() => setSelectedReturn(null)}>Close</button></div><div className="form-grid form-grid-narrow"><div className="field"><label htmlFor="return-condition">Return condition *</label><select id="return-condition" value={returnCondition} onChange={(event) => setReturnCondition(event.target.value)}><option value="Good">Good</option><option value="Damaged">Damaged</option><option value="Lost/Missing">Lost/Missing</option></select></div><div className="field"><label htmlFor="return-note">Condition note {returnCondition !== 'Good' ? '*' : '(optional)'}</label><textarea id="return-note" rows={3} maxLength={300} value={returnNote} onChange={(event) => setReturnNote(event.target.value)} /></div><div className="field-wide"><button className="btn btn-primary" type="submit" disabled={saving}>{saving ? 'Processing return…' : 'Confirm return'}</button></div></div><p className="field-hint">The backend closes the loan item, records overdue days, and performs any reservation allocation atomically.</p></form>}
    </section>}

    {section === 'overdue' && <section className="card"><div className="section-heading"><div><h2>Overdue items</h2><p>Overdue days and status are supplied by the backend; no fines are calculated.</p></div><button type="button" className="btn btn-secondary" onClick={() => void loadOverdue()} disabled={loading}>Refresh</button></div>
      {loading ? <div className="inline-loading" role="status">Loading overdue items…</div> : overdueItems.length === 0 ? <div className="empty-state"><h3>No overdue loan items</h3><p>Overdue items appear after the scheduled overdue processing job runs.</p></div> : <div className="table-scroll"><table className="data-table"><thead><tr><th>Member</th><th>Resource / copy</th><th>Due date</th><th>Days overdue</th><th>Renewals</th></tr></thead><tbody>{overdueItems.map((item) => <tr key={item.loanItemId}><td>{item.memberName}<span className="table-subtext">{item.memberCategoryName} · {item.memberIdType} {item.memberIdNumber}</span></td><td>{item.resourceTitle}<span className="table-subtext">Loan #{item.loanId} · Item #{item.loanItemId} · Copy #{item.copyId} · {item.barcode || 'No barcode'}</span></td><td>{dateLabel(item.dueDate)}</td><td><span className="pill pill-danger">{item.overdueDays}</span></td><td>{item.renewalCount}</td></tr>)}</tbody></table></div>}
      {totalPages > 1 && <div className="pagination"><button className="btn btn-secondary btn-small" type="button" disabled={page <= 1} onClick={() => setPage((value) => value - 1)}>Previous</button><span>Page {page} of {totalPages}</span><button className="btn btn-secondary btn-small" type="button" disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)}>Next</button></div>}
    </section>}
  </div>;
}
