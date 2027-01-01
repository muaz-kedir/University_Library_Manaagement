import { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { ActiveLoansTab } from '../components/circulation/ActiveLoansTab';
import { CheckoutTab } from '../components/circulation/CheckoutTab';
import { LoanHistoryTab } from '../components/circulation/LoanHistoryTab';
import { OverdueTab } from '../components/circulation/OverdueTab';
import { circulationService } from '../services/circulationService';

type CirculationTab = 'checkout' | 'active' | 'loans' | 'overdue';

const VALID_TABS: CirculationTab[] = ['checkout', 'active', 'loans', 'overdue'];

function parseTab(raw: string | null): CirculationTab {
  if (raw && VALID_TABS.includes(raw as CirculationTab)) {
    return raw as CirculationTab;
  }
  return 'checkout';
}

export function CirculationPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const activeTab = parseTab(searchParams.get('tab'));
  const rawMemberId = searchParams.get('memberId');
  const parsedMemberId = rawMemberId ? Number(rawMemberId) : undefined;
  const initialMemberId =
    parsedMemberId && Number.isInteger(parsedMemberId) && parsedMemberId > 0
      ? parsedMemberId
      : undefined;

  const [overdueCount, setOverdueCount] = useState<number | null>(null);

  useEffect(() => {
    let active = true;
    circulationService
      .listOverdue({ page: 1, pageSize: 1 })
      .then((res) => {
        if (active) setOverdueCount(res.totalCount);
      })
      .catch(() => {
        // Non-critical badge count.
      });
    return () => {
      active = false;
    };
  }, []);

  const selectTab = (tab: CirculationTab) => {
    const next = new URLSearchParams();
    next.set('tab', tab);
    setSearchParams(next, { replace: true });
  };

  return (
    <>
      {activeTab === 'checkout' ? (
        <header className="bw-header">
          <div>
            <nav className="bw-breadcrumb" aria-label="Breadcrumb">
              <span className="bw-breadcrumb-link">Circulation</span>
              <span className="bw-breadcrumb-sep" aria-hidden="true">&rsaquo;</span>
              <span className="bw-breadcrumb-current">Borrowing</span>
            </nav>
            <h1>Borrowing workspace</h1>
            <p>Look up a member and review their eligibility before lending copies.</p>
          </div>
        </header>
      ) : (
        <div className="page-header">
          <h1>Circulation</h1>
          <p>
            Process multi-copy checkouts, manage active loans and renewals, record returns with copy
            condition, and monitor overdue items.
          </p>
        </div>
      )}

      <div className="tabs no-print" role="tablist" aria-label="Circulation sections">
        <button
          type="button"
          role="tab"
          aria-selected={activeTab === 'checkout'}
          className={`tab-btn${activeTab === 'checkout' ? ' active' : ''}`}
          onClick={() => selectTab('checkout')}
        >
          Checkout
        </button>
        <button
          type="button"
          role="tab"
          aria-selected={activeTab === 'active'}
          className={`tab-btn${activeTab === 'active' ? ' active' : ''}`}
          onClick={() => selectTab('active')}
        >
          Active Loans &amp; Returns
        </button>
        <button
          type="button"
          role="tab"
          aria-selected={activeTab === 'loans'}
          className={`tab-btn${activeTab === 'loans' ? ' active' : ''}`}
          onClick={() => selectTab('loans')}
        >
          All Loans &amp; Receipts
        </button>
        <button
          type="button"
          role="tab"
          aria-selected={activeTab === 'overdue'}
          className={`tab-btn${activeTab === 'overdue' ? ' active' : ''}`}
          onClick={() => selectTab('overdue')}
        >
          Overdue Loans
          {overdueCount !== null && overdueCount > 0 && (
            <span className="tab-count">{overdueCount}</span>
          )}
        </button>
      </div>

      <div role="tabpanel">
        {activeTab === 'checkout' && <CheckoutTab initialMemberId={initialMemberId} />}
        {activeTab === 'active' && <ActiveLoansTab />}
        {activeTab === 'loans' && <LoanHistoryTab initialMemberId={initialMemberId} />}
        {activeTab === 'overdue' && <OverdueTab onCountChange={setOverdueCount} />}
      </div>
    </>
  );
}
