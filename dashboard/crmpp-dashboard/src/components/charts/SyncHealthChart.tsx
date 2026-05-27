"use client";

import { PieChart, Pie, Cell, Tooltip, Legend, ResponsiveContainer } from "recharts";

interface SyncHealthChartProps {
  completed: number;
  failed: number;
  partial: number;
}

const SLICES = [
  { key: "completed", label: "Completed", color: "#22c55e" },
  { key: "failed", label: "Failed", color: "#ef4444" },
  { key: "partial", label: "Partial", color: "#eab308" },
];

export default function SyncHealthChart({
  completed,
  failed,
  partial,
}: SyncHealthChartProps) {
  const values = { completed, failed, partial };
  const data = SLICES.filter((s) => values[s.key as keyof typeof values] > 0).map(
    (s) => ({ name: s.label, value: values[s.key as keyof typeof values], color: s.color })
  );

  if (data.length === 0) {
    return (
      <div className="flex items-center justify-center h-48 text-sm text-gray-400">
        No sync runs yet
      </div>
    );
  }

  return (
    <ResponsiveContainer width="100%" height={240}>
      <PieChart>
        <Pie
          data={data}
          cx="50%"
          cy="50%"
          innerRadius={55}
          outerRadius={85}
          paddingAngle={2}
          dataKey="value"
        >
          {data.map((entry, index) => (
            <Cell key={index} fill={entry.color} />
          ))}
        </Pie>
        <Tooltip formatter={(value: number) => [value, "Runs"]} />
        <Legend />
      </PieChart>
    </ResponsiveContainer>
  );
}
