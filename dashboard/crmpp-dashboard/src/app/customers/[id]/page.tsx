import { api } from "@/lib/api";
import StatusBadge from "@/components/ui/StatusBadge";
import ErrorState from "@/components/ui/ErrorState";
import Link from "next/link";
import { notFound } from "next/navigation";
import type { OrderSummary } from "@/lib/types";

function fmt(v?: number, currency = "HUF"): string {
  if (v === undefined || v === null) return "—";
  return new Intl.NumberFormat("hu-HU", {
    style: "currency",
    currency,
    maximumFractionDigits: 0,
  }).format(v);
}

function fmtDate(iso?: string): string {
  if (!iso) return "—";
  return new Date(iso).toLocaleDateString("hu-HU", {
    year: "numeric",
    month: "short",
    day: "numeric",
  });
}

export default async function CustomerDetailPage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const { id } = await params;

  let customer;
  try {
    customer = await api.customers.get(id);
  } catch (err: unknown) {
    const msg = err instanceof Error ? err.message : "";
    if (msg.includes("404")) notFound();
    return <ErrorState message="Could not load customer." />;
  }

  return (
    <div>
      <div className="flex items-center gap-3 mb-6">
        <Link href="/customers" className="text-sm text-gray-400 hover:text-gray-600">
          ← Customers
        </Link>
        <span className="text-gray-300">/</span>
        <h2 className="text-2xl font-bold text-gray-900">
          {customer.fullName ?? "Unknown Customer"}
        </h2>
        <StatusBadge status={customer.lifecycleStage} />
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6 mb-6">
        {/* Identity card */}
        <div className="bg-white rounded-lg border border-gray-200 p-5">
          <h3 className="text-sm font-semibold text-gray-700 mb-3">Identity</h3>
          <dl className="space-y-2 text-sm">
            <InfoRow label="Email" value={customer.primaryEmail} />
            <InfoRow label="Phone" value={customer.phoneNormalized} />
            <InfoRow label="City" value={customer.city} />
            <InfoRow label="Country" value={customer.countryCode} />
            <InfoRow label="Member since" value={fmtDate(customer.createdAt)} />
          </dl>
        </div>

        {/* Revenue metrics */}
        <div className="bg-white rounded-lg border border-gray-200 p-5">
          <h3 className="text-sm font-semibold text-gray-700 mb-3">Revenue</h3>
          <dl className="space-y-2 text-sm">
            <InfoRow label="Total Orders" value={String(customer.totalOrders)} />
            <InfoRow label="Gross Revenue" value={fmt(customer.grossRevenue)} />
            <InfoRow label="Refunded" value={fmt(customer.refundedAmount)} />
            <InfoRow
              label="Net Revenue"
              value={fmt(customer.netRevenue)}
              highlight
            />
            <InfoRow label="First Order" value={fmtDate(customer.firstOrderAt)} />
            <InfoRow label="Last Order" value={fmtDate(customer.lastOrderAt)} />
          </dl>
        </div>
      </div>

      {/* Identities */}
      {customer.identities && customer.identities.length > 0 && (
        <div className="bg-white rounded-lg border border-gray-200 p-5 mb-6">
          <h3 className="text-sm font-semibold text-gray-700 mb-3">
            System Identities
          </h3>
          <div className="space-y-1">
            {customer.identities.map((identity, i) => (
              <div key={i} className="flex items-center gap-2 text-xs text-gray-600">
                <span className="font-medium">{identity.sourceSystem}</span>
                {identity.externalCustomerId && (
                  <span className="text-gray-400">#{identity.externalCustomerId}</span>
                )}
                {identity.originalEmail && (
                  <span className="text-gray-400">{identity.originalEmail}</span>
                )}
                {identity.isPrimary && (
                  <span className="bg-sky-100 text-sky-700 px-1.5 py-0.5 rounded text-xs">
                    primary
                  </span>
                )}
              </div>
            ))}
          </div>
        </div>
      )}

      {/* Recent orders */}
      <div className="bg-white rounded-lg border border-gray-200 p-5">
        <h3 className="text-sm font-semibold text-gray-700 mb-3">
          Recent Orders
        </h3>
        {customer.orders && customer.orders.length > 0 ? (
          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-gray-200 text-sm">
              <thead>
                <tr>
                  {["Order ID", "Status", "Gross", "Refunded", "Net", "Date"].map(
                    (h) => (
                      <th
                        key={h}
                        className="px-3 py-2 text-left text-xs font-medium text-gray-500 uppercase"
                      >
                        {h}
                      </th>
                    )
                  )}
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100">
                {customer.orders.map((o: OrderSummary) => (
                  <tr key={o.id} className="hover:bg-gray-50">
                    <td className="px-3 py-2">
                      <Link
                        href={`/orders/${o.id}`}
                        className="text-sky-700 hover:underline text-xs font-mono"
                      >
                        {o.webshopOrderId}
                      </Link>
                    </td>
                    <td className="px-3 py-2">
                      <StatusBadge status={o.orderStatus} />
                    </td>
                    <td className="px-3 py-2 text-right">{fmt(o.grossTotal)}</td>
                    <td className="px-3 py-2 text-right text-red-500">
                      {o.refundedTotal > 0 ? `-${fmt(o.refundedTotal)}` : "—"}
                    </td>
                    <td className="px-3 py-2 text-right font-medium">
                      {fmt(o.netTotal)}
                    </td>
                    <td className="px-3 py-2 text-xs text-gray-400">
                      {fmtDate(o.orderedAt)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : (
          <p className="text-sm text-gray-400">No orders found.</p>
        )}
      </div>
    </div>
  );
}

function InfoRow({
  label,
  value,
  highlight = false,
}: {
  label: string;
  value?: string | null;
  highlight?: boolean;
}) {
  return (
    <div className="flex justify-between">
      <dt className="text-gray-500">{label}</dt>
      <dd
        className={`text-right ${highlight ? "font-semibold text-gray-900" : "text-gray-700"}`}
      >
        {value ?? "—"}
      </dd>
    </div>
  );
}
