/** Subset of backend Library.Application.Common.PagedResult<T> used for accurate counts. */
export interface PagedCountResult {
  totalCount: number;
}

/** Subset of backend LibrarySettingsResponseDto. */
export interface LibrarySettingsSummary {
  settingId: number;
  collectionPeriodHours: number;
  updatedAt: string;
}

export type MetricTone = 'default' | 'success' | 'info' | 'warning' | 'danger';

export interface DashboardMetric {
  key: string;
  label: string;
  /** Real value formatted for display, or null when the API call failed. */
  value: string | null;
  /** Raw numeric value for tests / accessibility context. */
  rawValue: number | null;
  /** Navigation module key matching NAV_ITEMS in utils/navigation.ts. */
  navKey: string;
  description: string;
  tone: MetricTone;
  /** True when only Library Managers are authorized to view this metric. */
  managerOnly?: boolean;
  /** Safe error message when this metric could not be loaded. */
  error?: string;
}

export interface DashboardSnapshot {
  metrics: DashboardMetric[];
  loadedAtIso: string;
  failedCount: number;
}
