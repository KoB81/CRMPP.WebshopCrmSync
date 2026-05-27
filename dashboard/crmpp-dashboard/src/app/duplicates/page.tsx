import { api } from "@/lib/api";
import ErrorState from "@/components/ui/ErrorState";
import EmptyState from "@/components/ui/EmptyState";
import DismissButton from "@/components/ui/DismissButton";
import Link from "next/link";
import type { MergeCandidate, Customer } from "@/lib/types";

function Signal({ active, label }: { active: boolean; label: string }) {
  return (
    <span
      className={`inline-flex items-center text-xs ${
        active ? "text-green-600" : "text-gray-300"
      }`}
    >
      {active ? "✓" : "✗"} {label}
    </span>
  );
}

function CustomerMiniCard({ customer }: { customer: Customer }) {
  return (
    <div className="min-w-0">
      <Link
        href={`/customers/${customer.id}`}
        className="font-medium text-sky-700 hover:underline text-sm block truncate"
      >
        {customer.fullName ?? "Unknown"}
      </Link>
      <p className="text-xs text-gray-400 truncate">{customer.primaryEmail ?? "—"}</p>
      <p className="text-xs text-gray-400">
        {customer.totalOrders} orders &middot;{" "}
        {new Intl.NumberFormat("hu-HU", {
          style: "currency",
          currency: "HUF",
          maximumFractionDigits: 0,
        }).format(customer.netRevenue)}{" "}
        net
      </p>
    </div>
  );
}

export default async function DuplicatesPage() {
  let candidates: MergeCandidate[];
  try {
    candidates = await api.customers.duplicates();
  } catch {
    return (
      <div>
        <h2 className="text-2xl font-bold mb-6">Duplicate Candidates</h2>
        <ErrorState message="Could not load duplicate candidates." />
      </div>
    );
  }

  return (
    <div>
      <div className="flex items-center justify-between mb-2">
        <h2 className="text-2xl font-bold text-gray-900">Duplicate Candidates</h2>
        <span className="text-sm text-gray-400">{candidates.length} pending</span>
      </div>
      <p className="text-sm text-gray-500 mb-6">
        These customer pairs were flagged as likely duplicates by the normalization
        pipeline. Review and dismiss false positives. Actual merges are performed by
        the backend team.
      </p>

      {candidates.length === 0 ? (
        <EmptyState
          message="No duplicate candidates"
          description="The normalization pipeline has not flagged any pending pairs."
        />
      ) : (
        <div className="space-y-3">
          {candidates.map((c) => (
            <div
              key={c.id}
              className="bg-white rounded-lg border border-gray-200 p-4"
            >
              <div className="flex items-start gap-4">
                {/* Customer A */}
                <div className="flex-1 min-w-0">
                  <p className="text-xs text-gray-400 mb-1">Customer A</p>
                  <CustomerMiniCard customer={c.customerA} />
                </div>

                {/* Match info */}
                <div className="flex flex-col items-center shrink-0 px-4">
                  <span className="text-2xl font-bold text-gray-700">
                    {Math.round(c.matchScore)}
                    <span className="text-sm font-normal text-gray-400">/100</span>
                  </span>
                  <div className="mt-2 space-y-0.5">
                    <Signal active={c.emailMatch} label="email" />
                    <Signal active={c.phoneMatch} label="phone" />
                    <Signal active={c.nameMatch} label="name" />
                  </div>
                </div>

                {/* Customer B */}
                <div className="flex-1 min-w-0">
                  <p className="text-xs text-gray-400 mb-1">Customer B</p>
                  <CustomerMiniCard customer={c.customerB} />
                </div>

                {/* Action */}
                <div className="shrink-0 flex items-center">
                  <DismissButton id={c.id} />
                </div>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
