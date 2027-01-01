interface StatusPillProps {
  value: string;
}

const VARIANT_MAP: Record<string, 'success' | 'info' | 'warning' | 'danger' | 'neutral'> = {
  Active: 'success',
  Available: 'success',
  Approved: 'success',
  Good: 'success',
  Closed: 'neutral',
  Archived: 'neutral',
  Inactive: 'neutral',
  Reserved: 'info',
  Borrowed: 'info',
  Suspended: 'warning',
  Damaged: 'warning',
  Overdue: 'danger',
  Rejected: 'danger',
  Lost: 'danger',
  'Lost/Missing': 'danger',
};

export function StatusPill({ value }: StatusPillProps) {
  const variant = VARIANT_MAP[value] ?? 'neutral';
  return <span className={`pill pill-${variant}`}>{value}</span>;
}
