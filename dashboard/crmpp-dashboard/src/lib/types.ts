// ── Core entity types ────────────────────────────────────────────────────────

export interface Customer {
  id: string;
  fullName?: string;
  primaryEmail?: string;
  lifecycleStage: string;
  totalOrders: number;
  netRevenue: number;
  lastOrderAt?: string;
  createdAt: string;
}

export interface CustomerDetail extends Customer {
  phoneNormalized?: string;
  city?: string;
  countryCode?: string;
  grossRevenue: number;
  refundedAmount: number;
  firstOrderAt?: string;
  updatedAt: string;
  identities: CustomerIdentityInfo[];
  orders: OrderSummary[];
}

export interface CustomerIdentityInfo {
  sourceSystem: string;
  externalCustomerId?: string;
  originalEmail?: string;
  isPrimary: boolean;
}

export interface MergeCandidate {
  id: string;
  customerA: Customer;
  customerB: Customer;
  matchScore: number;
  emailMatch: boolean;
  phoneMatch: boolean;
  nameMatch: boolean;
  mergeStatus: string;
  createdAt: string;
}

export interface Order {
  id: string;
  webshopOrderId: string;
  customerId?: string;
  customerName?: string;
  orderStatus: string;
  grossTotal: number;
  refundedTotal: number;
  netTotal: number;
  orderedAt: string;
}

export interface OrderSummary {
  id: string;
  webshopOrderId: string;
  orderStatus: string;
  grossTotal: number;
  netTotal: number;
  refundedTotal: number;
  orderedAt: string;
}

export interface OrderDetail extends Order {
  currency: string;
  subtotalAmount: number;
  shippingAmount: number;
  discountAmount: number;
  taxAmount: number;
  paymentProvider?: string;
  items: OrderItem[];
  refunds: RefundItem[];
}

export interface OrderItem {
  id: string;
  productName?: string;
  sku?: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
}

export interface RefundItem {
  id: string;
  refundedAt: string;
  refundAmount: number;
  refundReason?: string;
}

export interface SyncRun {
  id: string;
  syncType: string;
  syncStatus: string;
  startedAt: string;
  finishedAt?: string;
  recordsProcessed: number;
  recordsFailed: number;
  errorSummary?: string;
}

export interface SyncFailure {
  id: string;
  syncRunId?: string;
  entityType: string;
  externalReference?: string;
  failureStage?: string;
  errorMessage: string;
  retryCount: number;
  resolved: boolean;
  createdAt: string;
  resolvedAt?: string;
}

// ── Report DTOs ──────────────────────────────────────────────────────────────

export interface DailySalesReport {
  reportDate: string;
  grossRevenue: number;
  refundedAmount: number;
  netRevenue: number;
  orderCount: number;
  averageOrderValue?: number;
  newCustomers: number;
  repeatCustomers: number;
  generatedAt: string;
}

export interface MonthlyRevenueReport {
  year: number;
  month: number;
  grossRevenue: number;
  refundedAmount: number;
  netRevenue: number;
  orderCount: number;
  averageOrderValue?: number;
  newCustomers: number;
  repeatCustomers: number;
}

export interface SyncHealthReport {
  totalSyncRuns: number;
  completedRuns: number;
  failedRuns: number;
  partialRuns: number;
  totalRecordsProcessed: number;
  totalRecordsFailed: number;
  successRate: number;
  lastSuccessfulSyncAt?: string;
  lastSyncAt?: string;
  recentFailures: SyncFailureSummary[];
  generatedAt: string;
}

export interface SyncFailureSummary {
  syncRunId?: string;
  entityType: string;
  externalReference?: string;
  errorMessage: string;
  failureStage?: string;
  createdAt: string;
}

export interface LifecycleDistribution {
  stages: LifecycleStageCount[];
  totalCustomers: number;
  generatedAt: string;
}

export interface LifecycleStageCount {
  stage: string;
  count: number;
  percentage: number;
}

export interface TopCustomer {
  customerId: string;
  name?: string;
  email?: string;
  totalOrders: number;
  netRevenue: number;
  customerSegment?: string;
  lifecycleStage?: string;
}

// ── Pagination ───────────────────────────────────────────────────────────────

export interface PagedResult<T> {
  total: number;
  page: number;
  pageSize: number;
  data: T[];
}
