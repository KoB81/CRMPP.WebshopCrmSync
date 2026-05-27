interface StatusBadgeProps {
  status: string;
  className?: string;
}

const STATUS_CLASSES: Record<string, string> = {
  // Sync statuses
  completed: "bg-green-100 text-green-800",
  failed: "bg-red-100 text-red-800",
  in_progress: "bg-blue-100 text-blue-800",
  partial_success: "bg-yellow-100 text-yellow-800",
  // Customer lifecycle
  active_customer: "bg-green-100 text-green-800",
  at_risk: "bg-yellow-100 text-yellow-800",
  lead: "bg-gray-100 text-gray-700",
  // Merge statuses
  pending: "bg-yellow-100 text-yellow-800",
  resolved: "bg-green-100 text-green-800",
  rejected: "bg-gray-100 text-gray-500",
  // Order statuses
  fulfilled: "bg-green-100 text-green-800",
  cancelled: "bg-red-100 text-red-800",
  refunded: "bg-orange-100 text-orange-800",
};

export default function StatusBadge({ status, className = "" }: StatusBadgeProps) {
  const colorClass =
    STATUS_CLASSES[status] ?? "bg-gray-100 text-gray-700";

  const label = status.replace(/_/g, " ");

  return (
    <span
      className={`inline-flex items-center px-2 py-0.5 rounded text-xs font-medium ${colorClass} ${className}`}
    >
      {label}
    </span>
  );
}
