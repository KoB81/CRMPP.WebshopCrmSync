interface MetricCardProps {
  label: string;
  value: string | number;
  subtext?: string;
}

export default function MetricCard({ label, value, subtext }: MetricCardProps) {
  return (
    <div className="bg-white rounded-lg border border-gray-200 p-5">
      <p className="text-xs font-medium text-gray-500 uppercase tracking-wide">
        {label}
      </p>
      <p className="mt-2 text-3xl font-bold text-gray-900 tabular-nums">
        {value}
      </p>
      {subtext && (
        <p className="mt-1 text-xs text-gray-400">{subtext}</p>
      )}
    </div>
  );
}
