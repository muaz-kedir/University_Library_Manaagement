import { apiClient } from '../api/client';
import type { StaffRole } from '../types/auth';
import type {
  DashboardMetric,
  DashboardSnapshot,
  LibrarySettingsSummary,
  PagedCountResult,
} from '../types/dashboard';

interface MetricQueryDefinition {
  key: string;
  label: string;
  navKey: string;
  description: string;
  tone: DashboardMetric['tone'];
  managerOnly?: boolean;
  fetchValue: () => Promise<{ rawValue: number; formatted: string }>;
}

function formatError(reason: unknown): string {
  if (reason instanceof Error && reason.message.trim().length > 0) {
    return reason.message;
  }
  return 'Unable to load this metric right now.';
}

async function fetchPagedTotal(path: string, params?: Record<string, string | number>): Promise<number> {
  const { data } = await apiClient.get<PagedCountResult>(path, {
    params: {
      page: 1,
      pageSize: 1,
      ...params,
    },
  });
  return typeof data?.totalCount === 'number' ? data.totalCount : 0;
}

function buildMetricQueries(role: StaffRole): MetricQueryDefinition[] {
  const queries: MetricQueryDefinition[] = [
    {
      key: 'active-resources',
      label: 'Active Resources',
      navKey: 'catalog',
      description: 'Non-archived bibliographic records in the catalog.',
      tone: 'default',
      fetchValue: async () => {
        const total = await fetchPagedTotal('/resources', { status: 'Active' });
        return { rawValue: total, formatted: total.toLocaleString() };
      },
    },
    {
      key: 'active-members',
      label: 'Active Members',
      navKey: 'members',
      description: 'Registered members eligible for desk services.',
      tone: 'success',
      fetchValue: async () => {
        const total = await fetchPagedTotal('/members', { status: 'Active' });
        return { rawValue: total, formatted: total.toLocaleString() };
      },
    },
    {
      key: 'open-loan-items',
      label: 'Open Loan Items',
      navKey: 'circulation',
      description: 'Borrowed copies not yet returned.',
      tone: 'info',
      fetchValue: async () => {
        const total = await fetchPagedTotal('/returns/open-items');
        return { rawValue: total, formatted: total.toLocaleString() };
      },
    },
    {
      key: 'overdue-items',
      label: 'Overdue Items',
      navKey: 'circulation',
      description: 'Past-due unreturned loan items.',
      tone: 'danger',
      fetchValue: async () => {
        const total = await fetchPagedTotal('/overdue');
        return { rawValue: total, formatted: total.toLocaleString() };
      },
    },
    {
      key: 'waiting-reservations',
      label: 'Waiting Reservations',
      navKey: 'reservations',
      description: 'Queued hold requests awaiting a copy.',
      tone: 'warning',
      fetchValue: async () => {
        const total = await fetchPagedTotal('/reservations', { status: 'Waiting' });
        return { rawValue: total, formatted: total.toLocaleString() };
      },
    },
    {
      key: 'collection-period',
      label: 'Hold Collection Window',
      navKey: 'configuration',
      description: 'Current reservation pickup period (hours).',
      tone: 'default',
      fetchValue: async () => {
        const { data } = await apiClient.get<LibrarySettingsSummary>('/settings');
        const hours = typeof data?.collectionPeriodHours === 'number' ? data.collectionPeriodHours : 0;
        return { rawValue: hours, formatted: `${hours}h` };
      },
    },
  ];

  // Strictly gate ManagerOnly endpoints so Assistants never trigger 403 requests.
  if (role === 'Manager') {
    queries.push(
      {
        key: 'pending-resolutions',
        label: 'Pending Resolutions',
        navKey: 'resolutions',
        description: 'Damaged or lost copies awaiting Manager action.',
        tone: 'warning',
        managerOnly: true,
        fetchValue: async () => {
          const { data } = await apiClient.get<unknown[]>('/copy-resolutions/pending');
          const count = Array.isArray(data) ? data.length : 0;
          return { rawValue: count, formatted: count.toLocaleString() };
        },
      },
      {
        key: 'staff-accounts',
        label: 'Staff Accounts',
        navKey: 'staff',
        description: 'Total registered Manager and Assistant accounts.',
        tone: 'info',
        managerOnly: true,
        fetchValue: async () => {
          const total = await fetchPagedTotal('/staff');
          return { rawValue: total, formatted: total.toLocaleString() };
        },
      },
    );
  }

  return queries;
}

/**
 * Fetches accurate real-time dashboard counts strictly from approved existing APIs
 * using page=1&pageSize=1 queries (no unnecessary row downloads, no fake values).
 */
export const dashboardService = {
  async loadSnapshot(role: StaffRole): Promise<DashboardSnapshot> {
    const definitions = buildMetricQueries(role);
    const settled = await Promise.allSettled(definitions.map((def) => def.fetchValue()));

    let failedCount = 0;
    const metrics: DashboardMetric[] = definitions.map((def, index) => {
      const result = settled[index];
      if (result.status === 'fulfilled') {
        return {
          key: def.key,
          label: def.label,
          value: result.value.formatted,
          rawValue: result.value.rawValue,
          navKey: def.navKey,
          description: def.description,
          tone: def.tone,
          managerOnly: def.managerOnly,
        };
      }

      failedCount += 1;
      return {
        key: def.key,
        label: def.label,
        value: null,
        rawValue: null,
        navKey: def.navKey,
        description: def.description,
        tone: def.tone,
        managerOnly: def.managerOnly,
        error: formatError(result.reason),
      };
    });

    return {
      metrics,
      loadedAtIso: new Date().toISOString(),
      failedCount,
    };
  },
};
