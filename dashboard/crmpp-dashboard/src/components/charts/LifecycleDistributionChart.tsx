"use client";

import {
  BarChart,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  ResponsiveContainer,
  Cell,
} from "recharts";
import type { LifecycleStageCount } from "@/lib/types";

interface LifecycleDistributionChartProps {
  data: LifecycleStageCount[];
}

const COLORS = [
  "#0ea5e9",
  "#10b981",
  "#f59e0b",
  "#ef4444",
  "#8b5cf6",
  "#ec4899",
];

function formatStageLabel(stage: string): string {
  return stage.replace(/_/g, " ").replace(/\b\w/g, (c) => c.toUpperCase());
}

export default function LifecycleDistributionChart({
  data,
}: LifecycleDistributionChartProps) {
  if (data.length === 0) {
    return (
      <div className="flex items-center justify-center h-48 text-sm text-gray-400">
        No lifecycle data available
      </div>
    );
  }

  const chartData = data.map((d) => ({
    ...d,
    label: formatStageLabel(d.stage),
  }));

  return (
    <ResponsiveContainer width="100%" height={240}>
      <BarChart
        data={chartData}
        layout="vertical"
        margin={{ top: 5, right: 20, left: 80, bottom: 5 }}
      >
        <CartesianGrid strokeDasharray="3 3" stroke="#f0f0f0" horizontal={false} />
        <XAxis
          type="number"
          tick={{ fontSize: 11, fill: "#6b7280" }}
          tickLine={false}
          axisLine={false}
        />
        <YAxis
          type="category"
          dataKey="label"
          tick={{ fontSize: 11, fill: "#6b7280" }}
          tickLine={false}
          axisLine={false}
          width={75}
        />
        <Tooltip
          formatter={(value: number, _name: string, props: { payload?: { percentage?: number } }) => [
            `${value} (${props.payload?.percentage?.toFixed(1) ?? 0}%)`,
            "Customers",
          ]}
        />
        <Bar dataKey="count" radius={[0, 4, 4, 0]}>
          {chartData.map((_entry, index) => (
            <Cell key={index} fill={COLORS[index % COLORS.length]} />
          ))}
        </Bar>
      </BarChart>
    </ResponsiveContainer>
  );
}
