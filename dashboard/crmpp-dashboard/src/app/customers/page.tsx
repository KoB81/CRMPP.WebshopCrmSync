import { api } from "@/lib/api";
import DataTable from "@/components/ui/DataTable";
import StatusBadge from "@/components/ui/StatusBadge";
import ErrorState from "@/components/ui/ErrorState";
import Link from "next/link";
import type { Customer } from "@/lib/types";

function formatCurrency(value: number): string {
  return new Intl.NumberFormat("hu-HU", {
    style: "currency",
    currency: "HUF",
    maximumFractionDigits: 0,
  }).format(value);
}

function formatDate(iso?: string): string {
  if (!iso) return "—";
  return new Date(iso).toLocaleDateString("hu-HU");
}

export default async function CustomersPage({
  searchParams,
}: {
  searchParams: Promise<{ search?: string; lifecycleStage?: string; page?: string }>;
}) {
  const params = await searchParams;
  const search = params.search ?? "";
  const lifecycleStage = params.lifecycleStage ?? "";
  const page = Number(params.page ?? 1);

  let result;
  try {
    result = await api.customers.list({ search, lifecycleStage, page });
  } catch {
    return (
      <div>
        <h2 className="text-2xl font-bold mb-6">Customers</h2>
        <ErrorState message="Could not load customers." />
      </div>
    );
  }

  const columns = [
    {
      header: "Name",
      render: (c: Customer) => (
        <Link
          href={`/customers/${c.id}`}
          className="font-medium text-sky-700 hover:underline"
        >
          {c.fullName ?? "Unknown"}
        </Link>
      ),
    },
    {
      header: "Email",
      render: (c: Customer) => (
        <span className="text-gray-500 text-xs">{c.primaryEmail ?? "—"}</span>
      ),
    },
    {
      header: "Lifecycle",
      render: (c: Customer) => <StatusBadge status={c.lifecycleStage} />,
    },
    {
      header: "Orders",
      render: (c: Customer) => c.totalOrders,
      className: "text-right",
    },
    {
      header: "Net Revenue",
      render: (c: Customer) => formatCurrency(c.netRevenue),
      className: "text-right",
    },
    {
      header: "Last Order",
      render: (c: Customer) => (
        <span className="text-xs text-gray-400">{formatDate(c.lastOrderAt)}</span>
      ),
    },
  ];

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h2 className="text-2xl font-bold text-gray-900">Customers</h2>
        <span className="text-sm text-gray-400">{result.total} total</span>
      </div>

      {/* Search form — pure HTML, no JS needed */}
      <form method="GET" className="mb-4 flex gap-2">
        <input
          type="text"
          name="search"
          defaultValue={search}
          placeholder="Search by name or email…"
          className="flex-1 max-w-sm border border-gray-300 rounded-md px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-sky-400"
        />
        <button
          type="submit"
          className="px-4 py-2 bg-sky-600 text-white text-sm rounded-md hover:bg-sky-700 transition-colors"
        >
          Search
        </button>
        {search && (
          <a
            href="/customers"
            className="px-4 py-2 border border-gray-300 text-sm rounded-md text-gray-600 hover:bg-gray-50 transition-colors"
          >
            Clear
          </a>
        )}
      </form>

      <DataTable
        columns={columns}
        rows={result.data}
        keyFn={(c) => c.id}
        emptyMessage="No customers found."
      />
    </div>
  );
}
