import { api } from "@/lib/api";
import RevenueChart from "@/components/charts/RevenueChart";
import LifecycleDistributionChart from "@/components/charts/LifecycleDistributionChart";
import ErrorState from "@/components/ui/ErrorState";
import type { DailySalesReport, MonthlyRevenueReport, LifecycleStageCount } from "@/lib/types";

const MONTH_NAMES = [
  "Jan", "Feb", "Mar", "Apr", "May", "Jun",
  "Jul", "Aug", "Sep", "Oct", "Nov", "Dec",
];

function fmt(v?: number): string {
  if (v === undefined || v === null) return "—";
  return new Intl.NumberFormat("hu-HU", {
    style: "currency",
    currency: "HUF",
    maximumFractionDigits: 0,
  }).format(v);
}

export default async function ReportsPage({
  searchParams,
}: {
  searchParams: Promise<{ year?: string }>;
}) {
  const params = await searchParams;
  const year = Number(params.year ?? new Date().getFullYear());

  const today = new Date();
  const firstOfYear = `${year}-01-01`;
  const todayStr = today.toISOString().split("T")[0];
  const thirtyDaysAgo = new Date(today);
  thirtyDaysAgo.setDate(thirtyDaysAgo.getDate() - 30);
  const thirtyDaysAgoStr = thirtyDaysAgo.toISOString().split("T")[0];

  let daily: DailySalesReport[], monthly: MonthlyRevenueReport[], lifecycle: { stages: LifecycleStageCount[] };
  try {
    [daily, monthly, lifecycle] = await Promise.all([
      api.reports.daily(thirtyDaysAgoStr, todayStr),
      api.reports.monthly(year),
      api.reports.lifecycleDistribution(),
    ]) as [DailySalesReport[], MonthlyRevenueReport[], { stages: LifecycleStageCount[] }];
  } catch {
    return (
      <div>
        <h2 className="text-2xl font-bold mb-6">Reports</h2>
        <ErrorState message="Could not load reports." />
      </div>
    );
  }

  const dailyChartData = daily.slice(-30).map((r) => ({
    label: r.reportDate,
    gross: r.grossRevenue,
    net: r.netRevenue,
  }));

  const monthlyChartData = monthly.map((r) => ({
    label: MONTH_NAMES[r.month - 1],
    gross: r.grossRevenue,
    net: r.netRevenue,
  }));

  const exportDailyUrl = api.reports.exportDailySalesCsvUrl(
    firstOfYear,
    todayStr
  );
  const exportMetricsUrl = api.reports.exportCustomerMetricsCsvUrl();

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h2 className="text-2xl font-bold text-gray-900">Reports</h2>
        <div className="flex gap-2">
          <a
            href={exportDailyUrl}
            download
            className="text-xs px-3 py-1.5 border border-gray-300 rounded-md text-gray-600 hover:bg-gray-50 transition-colors"
          >
            Export Daily Sales CSV
          </a>
          <a
            href={exportMetricsUrl}
            download
            className="text-xs px-3 py-1.5 border border-gray-300 rounded-md text-gray-600 hover:bg-gray-50 transition-colors"
          >
            Export Customer Metrics CSV
          </a>
        </div>
      </div>

      {/* Daily Revenue */}
      <section className="mb-8">
        <h3 className="text-base font-semibold text-gray-700 mb-3">
          Daily Revenue — Last 30 Days
        </h3>
        <div className="bg-white rounded-lg border border-gray-200 p-5 mb-4">
          <RevenueChart data={dailyChartData} />
        </div>
        <div className="bg-white rounded-lg border border-gray-200 overflow-x-auto">
          <table className="min-w-full divide-y divide-gray-200 text-sm">
            <thead className="bg-gray-50">
              <tr>
                {["Date", "Gross", "Refunded", "Net", "Orders", "Avg Order", "New", "Repeat"].map(
                  (h) => (
                    <th
                      key={h}
                      className="px-4 py-2 text-left text-xs font-medium text-gray-500 uppercase"
                    >
                      {h}
                    </th>
                  )
                )}
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100">
              {daily.slice(-30).reverse().map((r) => (
                <tr key={r.reportDate} className="hover:bg-gray-50">
                  <td className="px-4 py-2 font-mono text-xs text-gray-600">
                    {r.reportDate}
                  </td>
                  <td className="px-4 py-2 text-right">{fmt(r.grossRevenue)}</td>
                  <td className="px-4 py-2 text-right text-red-500">
                    {r.refundedAmount > 0 ? `-${fmt(r.refundedAmount)}` : "—"}
                  </td>
                  <td className="px-4 py-2 text-right font-medium">
                    {fmt(r.netRevenue)}
                  </td>
                  <td className="px-4 py-2 text-right">{r.orderCount}</td>
                  <td className="px-4 py-2 text-right text-gray-400">
                    {fmt(r.averageOrderValue)}
                  </td>
                  <td className="px-4 py-2 text-right">{r.newCustomers}</td>
                  <td className="px-4 py-2 text-right">{r.repeatCustomers}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      {/* Monthly Revenue */}
      <section className="mb-8">
        <div className="flex items-center justify-between mb-3">
          <h3 className="text-base font-semibold text-gray-700">
            Monthly Revenue — {year}
          </h3>
          <form method="GET" className="flex gap-1">
            <input
              type="number"
              name="year"
              defaultValue={year}
              min={2020}
              max={2030}
              className="w-20 border border-gray-300 rounded px-2 py-1 text-xs"
            />
            <button
              type="submit"
              className="px-2 py-1 bg-sky-600 text-white text-xs rounded hover:bg-sky-700"
            >
              Go
            </button>
          </form>
        </div>
        <div className="bg-white rounded-lg border border-gray-200 p-5 mb-4">
          <RevenueChart data={monthlyChartData} />
        </div>
        <div className="bg-white rounded-lg border border-gray-200 overflow-x-auto">
          <table className="min-w-full divide-y divide-gray-200 text-sm">
            <thead className="bg-gray-50">
              <tr>
                {["Month", "Gross", "Refunded", "Net", "Orders", "Avg Order", "New", "Repeat"].map(
                  (h) => (
                    <th
                      key={h}
                      className="px-4 py-2 text-left text-xs font-medium text-gray-500 uppercase"
                    >
                      {h}
                    </th>
                  )
                )}
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100">
              {monthly.map((r) => (
                <tr key={`${r.year}-${r.month}`} className="hover:bg-gray-50">
                  <td className="px-4 py-2 font-medium text-gray-800">
                    {MONTH_NAMES[r.month - 1]} {r.year}
                  </td>
                  <td className="px-4 py-2 text-right">{fmt(r.grossRevenue)}</td>
                  <td className="px-4 py-2 text-right text-red-500">
                    {r.refundedAmount > 0 ? `-${fmt(r.refundedAmount)}` : "—"}
                  </td>
                  <td className="px-4 py-2 text-right font-medium">
                    {fmt(r.netRevenue)}
                  </td>
                  <td className="px-4 py-2 text-right">{r.orderCount}</td>
                  <td className="px-4 py-2 text-right text-gray-400">
                    {fmt(r.averageOrderValue)}
                  </td>
                  <td className="px-4 py-2 text-right">{r.newCustomers}</td>
                  <td className="px-4 py-2 text-right">{r.repeatCustomers}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      {/* Lifecycle Distribution */}
      <section>
        <h3 className="text-base font-semibold text-gray-700 mb-3">
          Customer Lifecycle Distribution
        </h3>
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-4">
          <div className="bg-white rounded-lg border border-gray-200 p-5">
            <LifecycleDistributionChart data={lifecycle.stages} />
          </div>
          <div className="bg-white rounded-lg border border-gray-200 overflow-x-auto">
            <table className="min-w-full divide-y divide-gray-200 text-sm">
              <thead className="bg-gray-50">
                <tr>
                  {["Stage", "Count", "%"].map((h) => (
                    <th
                      key={h}
                      className="px-4 py-2 text-left text-xs font-medium text-gray-500 uppercase"
                    >
                      {h}
                    </th>
                  ))}
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100">
                {lifecycle.stages.map((s: LifecycleStageCount) => (
                  <tr key={s.stage} className="hover:bg-gray-50">
                    <td className="px-4 py-2 text-gray-700">
                      {s.stage.replace(/_/g, " ")}
                    </td>
                    <td className="px-4 py-2 text-right font-medium">{s.count}</td>
                    <td className="px-4 py-2 text-right text-gray-400">
                      {s.percentage.toFixed(1)}%
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      </section>
    </div>
  );
}
