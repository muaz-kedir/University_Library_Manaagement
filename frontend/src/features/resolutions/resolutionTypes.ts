export interface PendingCopyResolution {
  copyId: number;
  barcode: string | null;
  resourceId: number;
  resourceTitle: string;
  resourceType: string;
  status: 'Damaged' | 'Lost';
  notes: string | null;
  latestLoanItem: {
    loanItemId: number;
    loanId: number;
    dueDate: string;
    status: string;
    returnedAt: string | null;
    returnCondition: string | null;
    returnNote: string | null;
  } | null;
}

export interface CopyResolution {
  resolutionId: number;
  copyId: number;
  copyStatusBefore: 'Damaged' | 'Lost';
  decision: 'Repair' | 'Replace' | 'Write-off';
  reason: string;
  replacementCopyId: number | null;
  replacementCopy: {
    copyId: number;
    resourceId: number;
    barcode: string | null;
    status: string;
    createdAt: string;
  } | null;
  resolvedBy: number;
  resolvedByName: string;
  resolvedAt: string;
}
