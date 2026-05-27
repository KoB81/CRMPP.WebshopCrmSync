import type {
  Customer,
  CustomerDetail,
  MergeCandidate,
  Order,
  OrderDetail,
  SyncRun,
  SyncFailure,
  DailySalesReport,
  MonthlyRevenueReport,
  SyncHealthReport,
  LifecycleDistribution,
  TopCustomer,
  PagedResult,
} from "./types";

// Server-side fetches use API_URL (Docker internal network).
// Client-side / local dev falls back to NEXT_PUBLIC_API_URL.
const API_BASE =
  process.env.API_URL ??
  process.env.NEXT_PUBLIC_API_URL ??
  "http://localhost:5000";

// Public base for constructing direct download links (always localhost for the browser)
const PUBLIC_BASE =
  process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5000";

async function apiFetch<T>(path: string, options?: RequestInit): Promise<T> {
  const res = await fetch(`${API_BASE}${path}`, {
    cache: "no-store",
    ...options,
  });
  if (!res.ok) throw new Error(`API error ${res.status}: ${path}`);
  // Some endpoints return 204 No Content
  if (res.status === 204) return undefined as T;
  return res.json() as Promise<T>;
}

function buildQuery(
  params: Record<string, string | number | boolean | undefined | null>
): string {
  const qs = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== "") {
      qs.set(key, String(value));
    }
  }
  const str = qs.toString();
  return str ? `?${str}` : "";
}

export const api = {
  customers: {
    list: (params?: {
      page?: number;
      pageSize?: number;
      search?: string;
      lifecycleStage?: string;
    }) =>
      apiFetch<PagedResult<Customer>>(
        `/api/customers${buildQuery({ page: params?.page ?? 1, pageSize: params?.pageSize ?? 50, search: params?.search, lifecycleStage: params?.lifecycleStage })}`
      ),

    get: (id: string) =>
      apiFetch<CustomerDetail>(`/api/customers/${id}`),

    duplicates: () =>
      apiFetch<MergeCandidate[]>("/api/customers/duplicates"),

    dismissDuplicate: (id: string) =>
      apiFetch<void>(`/api/customers/duplicates/${id}/dismiss`, {
        method: "POST",
      }),
  },

  orders: {
    list: (params?: {
      page?: number;
      pageSize?: number;
      customerId?: string;
      status?: string;
    }) =>
      apiFetch<PagedResult<Order>>(
        `/api/orders${buildQuery({ page: params?.page ?? 1, pageSize: params?.pageSize ?? 50, customerId: params?.customerId, status: params?.status })}`
      ),

    get: (id: string) =>
      apiFetch<OrderDetail>(`/api/orders/${id}`),
  },

  sync: {
    runs: (params?: { page?: number; pageSize?: number }) =>
      apiFetch<PagedResult<SyncRun>>(
        `/api/sync/runs${buildQuery({ page: params?.page ?? 1, pageSize: params?.pageSize ?? 20 })}`
      ),

    failures: (params?: {
      resolved?: boolean;
      page?: number;
      pageSize?: number;
    }) =>
      apiFetch<PagedResult<SyncFailure>>(
        `/api/sync/failures${buildQuery({ resolved: params?.resolved ?? false, page: params?.page ?? 1, pageSize: params?.pageSize ?? 50 })}`
      ),

    resolveFailure: (id: string) =>
      apiFetch<void>(`/api/sync/failures/${id}/resolve`, { method: "POST" }),

    triggerOrders: () =>
      apiFetch<{ message: string }>("/api/sync/orders", { method: "POST" }),
  },

  reports: {
    daily: (from: string, to: string) =>
      apiFetch<DailySalesReport[]>(`/api/reports/daily?from=${from}&to=${to}`),

    monthly: (year: number) =>
      apiFetch<MonthlyRevenueReport[]>(`/api/reports/monthly?year=${year}`),

    syncHealth: () =>
      apiFetch<SyncHealthReport>("/api/reports/sync-health"),

    lifecycleDistribution: () =>
      apiFetch<LifecycleDistribution>("/api/reports/customers/lifecycle"),

    topCustomers: (count?: number) =>
      apiFetch<TopCustomer[]>(
        `/api/reports/customers/top${buildQuery({ count: count ?? 10 })}`
      ),

    exportDailySalesCsvUrl: (from: string, to: string) =>
      `${PUBLIC_BASE}/api/reports/export/daily-sales?from=${from}&to=${to}`,

    exportCustomerMetricsCsvUrl: () =>
      `${PUBLIC_BASE}/api/reports/export/customer-metrics`,
  },
};
