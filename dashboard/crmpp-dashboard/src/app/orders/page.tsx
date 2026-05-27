import { api } from "@/lib/api";
import DataTable from "@/components/ui/DataTable";
import StatusBadge from "@/components/ui/StatusBadge";
import ErrorState from "@/components/ui/ErrorState";
import Link from "next/link";
import type { Order } from "@/lib/types";

function fmt(v: number): string {
  return new Intl.NumberFormat("hu-HU", {
    style: "currency",
    currency: "HUF",
    maximumFractionDigits: 0,
  }).format(v);
}

function fmtDate(iso: string): string {
  return new Date(iso).toLocaleDateString("hu-HU", {
    year: "numeric",
    month: "short",
    day: "numeric",
  });
}

export default async function OrdersPage({
  searchParams,
}: {
  searchParams: Promise<{ page?: string; status?: string }>;
}) {
  const params = await searchParams;
  const page = Number(params.page ?? 1);
  const status = params.status ?? "";

  let result;
  try {
    result = await api.orders.list({ page, status: status || undefined });
  } catch {
    return (
      <div>
        <h2 className="text-2xl font-bold mb-6">Orders</h2>
        <ErrorState message="Could not load orders." />
      </div>
    );
  }

  const columns = [
    {
      header: "Order ID",
      render: (o: Order) => (
        <Link
          href={`/orders/${o.id}`}
          className="text-sky-700 hover:underline font-mono text-xs"
        >
          {o.webshopOrderId}
        </Link>
      ),
    },
    {
      header: "Customer",
      render: (o: Order) =>
        o.customerId ? (
          <Link
            href={`/customers/${o.customerId}`}
            className="text-sky-700 hover:underline text-sm"
          >
            {o.customerName ?? "Unknown"}
          </Link>
        ) : (
          <span className="text-gray-400 text-sm">—</span>
        ),
    },
    {
      header: "Status",
      render: (o: Order) => <StatusBadge status={o.orderStatus} />,
    },
    {
      header: "Gross",
      render: (o: Order) => fmt(o.grossTotal),
      className: "text-right",
    },
    {
      header: "Net",
      render: (o: Order) => (
        <span className="font-medium">{fmt(o.netTotal)}</span>
      ),
      className: "text-right",
    },
    {
      header: "Date",
      render: (o: Order) => (
        <span className="text-xs text-gray-400">{fmtDate(o.orderedAt)}</span>
      ),
    },
  ];

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h2 className="text-2xl font-bold text-gray-900">Orders</h2>
        <span className="text-sm text-gray-400">{result.total} total</span>
      </div>
      <DataTable
        columns={columns}
        rows={result.data}
        keyFn={(o) => o.id}
        emptyMessage="No orders found."
      />
    </div>
  );
}
