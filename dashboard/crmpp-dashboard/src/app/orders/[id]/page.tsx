import { api } from "@/lib/api";
import StatusBadge from "@/components/ui/StatusBadge";
import ErrorState from "@/components/ui/ErrorState";
import Link from "next/link";
import { notFound } from "next/navigation";
import type { OrderItem, RefundItem } from "@/lib/types";

function fmt(v?: number, currency = "HUF"): string {
  if (v === undefined || v === null) return "—";
  return new Intl.NumberFormat("hu-HU", {
    style: "currency",
    currency,
    maximumFractionDigits: 0,
  }).format(v);
}

function fmtDate(iso: string): string {
  return new Date(iso).toLocaleString("hu-HU", {
    dateStyle: "medium",
    timeStyle: "short",
  });
}

export default async function OrderDetailPage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const { id } = await params;

  let order;
  try {
    order = await api.orders.get(id);
  } catch (err: unknown) {
    const msg = err instanceof Error ? err.message : "";
    if (msg.includes("404")) notFound();
    return <ErrorState message="Could not load order." />;
  }

  return (
    <div>
      <div className="flex items-center gap-3 mb-6">
        <Link href="/orders" className="text-sm text-gray-400 hover:text-gray-600">
          ← Orders
        </Link>
        <span className="text-gray-300">/</span>
        <h2 className="text-2xl font-bold text-gray-900 font-mono">
          {order.webshopOrderId}
        </h2>
        <StatusBadge status={order.orderStatus} />
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6 mb-6">
        {/* Order header */}
        <div className="bg-white rounded-lg border border-gray-200 p-5">
          <h3 className="text-sm font-semibold text-gray-700 mb-3">Order Info</h3>
          <dl className="space-y-2 text-sm">
            <Row label="Customer">
              {order.customerId ? (
                <Link
                  href={`/customers/${order.customerId}`}
                  className="text-sky-700 hover:underline"
                >
                  {order.customerName ?? "Unknown"}
                </Link>
              ) : (
                "—"
              )}
            </Row>
            <Row label="Ordered At">{fmtDate(order.orderedAt)}</Row>
            <Row label="Currency">{order.currency}</Row>
            <Row label="Payment">{order.paymentProvider ?? "—"}</Row>
          </dl>
        </div>

        {/* Amounts */}
        <div className="bg-white rounded-lg border border-gray-200 p-5">
          <h3 className="text-sm font-semibold text-gray-700 mb-3">Amounts</h3>
          <dl className="space-y-2 text-sm">
            <Row label="Subtotal">{fmt(order.subtotalAmount)}</Row>
            <Row label="Shipping">{fmt(order.shippingAmount)}</Row>
            <Row label="Discount">
              {order.discountAmount > 0 ? `-${fmt(order.discountAmount)}` : "—"}
            </Row>
            <Row label="Tax">{fmt(order.taxAmount)}</Row>
            <Row label="Gross Total">{fmt(order.grossTotal)}</Row>
            {order.refundedTotal > 0 && (
              <Row label="Refunded">
                <span className="text-red-600">-{fmt(order.refundedTotal)}</span>
              </Row>
            )}
            <Row label="Net Total">
              <span className="font-bold text-gray-900">{fmt(order.netTotal)}</span>
            </Row>
          </dl>
        </div>
      </div>

      {/* Order items */}
      <div className="bg-white rounded-lg border border-gray-200 p-5 mb-6">
        <h3 className="text-sm font-semibold text-gray-700 mb-3">
          Items ({order.items?.length ?? 0})
        </h3>
        {order.items && order.items.length > 0 ? (
          <table className="min-w-full text-sm divide-y divide-gray-200">
            <thead>
              <tr>
                {["Product", "SKU", "Qty", "Unit Price", "Total"].map((h) => (
                  <th
                    key={h}
                    className="px-3 py-2 text-left text-xs font-medium text-gray-500 uppercase"
                  >
                    {h}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100">
              {order.items.map((item: OrderItem) => (
                <tr key={item.id} className="hover:bg-gray-50">
                  <td className="px-3 py-2 font-medium text-gray-800">
                    {item.productName ?? "—"}
                  </td>
                  <td className="px-3 py-2 text-gray-400 text-xs font-mono">
                    {item.sku ?? "—"}
                  </td>
                  <td className="px-3 py-2 text-center">{item.quantity}</td>
                  <td className="px-3 py-2 text-right">{fmt(item.unitPrice)}</td>
                  <td className="px-3 py-2 text-right font-medium">
                    {fmt(item.lineTotal)}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : (
          <p className="text-sm text-gray-400">No items.</p>
        )}
      </div>

      {/* Refunds */}
      {order.refunds && order.refunds.length > 0 && (
        <div className="bg-white rounded-lg border border-gray-200 p-5">
          <h3 className="text-sm font-semibold text-gray-700 mb-3">
            Refunds ({order.refunds.length})
          </h3>
          <table className="min-w-full text-sm divide-y divide-gray-200">
            <thead>
              <tr>
                {["Date", "Amount", "Reason"].map((h) => (
                  <th
                    key={h}
                    className="px-3 py-2 text-left text-xs font-medium text-gray-500 uppercase"
                  >
                    {h}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100">
              {order.refunds.map((r: RefundItem) => (
                <tr key={r.id}>
                  <td className="px-3 py-2 text-xs text-gray-400">
                    {fmtDate(r.refundedAt)}
                  </td>
                  <td className="px-3 py-2 text-red-600 font-medium">
                    -{fmt(r.refundAmount)}
                  </td>
                  <td className="px-3 py-2 text-gray-500">
                    {r.refundReason ?? "—"}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

function Row({
  label,
  children,
}: {
  label: string;
  children: React.ReactNode;
}) {
  return (
    <div className="flex justify-between">
      <dt className="text-gray-500">{label}</dt>
      <dd className="text-right text-gray-700">{children}</dd>
    </div>
  );
}
