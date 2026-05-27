import { api } from "@/lib/api";
import MetricCard from "@/components/ui/MetricCard";
import RevenueChart from "@/components/charts/RevenueChart";
import SyncHealthChart from "@/components/charts/SyncHealthChart";
import LifecycleDistributionChart from "@/components/charts/LifecycleDistributionChart";
import ErrorState from "@/components/ui/ErrorState";
import type { DailySalesReport } from "@/lib/types";

function formatDate(d: Date): string {
  return d.toISOString().split("T")[0];
}

function relativeDate(iso?: string): string {
  if (!iso) return "Never";
  const diff = Date.now() - new Date(iso).getTime();
  const minutes = Math.floor(diff / 60000);
  if (minutes < 1) return "Just now";
  if (minutes < 60) return `${minutes}m ago`;
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return `${hours}h ago`;
  return `${Math.floor(hours / 24)}d ago`;
}

export default async function OverviewPage() {
  const today = new Date();
  const thirtyDaysAgo = new Date(today);
  thirtyDaysAgo.setDate(thirtyDaysAgo.getDate() - 30);

  let health, lifecycle, daily;
  try {
    [health, lifecycle, daily] = await Promise.all([
      api.reports.syncHealth(),
      api.reports.lifecycleDistribution(),
      api.reports.daily(formatDate(thirtyDaysAgo), formatDate(today)),
    ]);
  } catch {
    return (
      <div>
        <h2 className="text-2xl font-bold mb-6">Operational Overview</h2>
        <ErrorState message="Could not connect to the API. Make sure the backend is running at the configured address." />
      </div>
    );
  }

  const revenueData = (daily as DailySalesReport[]).map((r) => ({
    label: r.reportDate,
    gross: r.grossRevenue,
    net: r.netRevenue,
  }));

  const successRatePct = Math.round(health.successRate * 100);

  return (
    <div>
      <h2 className="text-2xl font-bold text-gray-900 mb-6">
        Operational Overview
      </h2>

      {/* KPI row */}
      <div className="grid grid-cols-2 lg:grid-cols-4 gap-4 mb-8">
        <MetricCard label="Total Sync Runs" value={health.totalSyncRuns} />
        <MetricCard
          label="Success Rate"
          value={`${successRatePct}%`}
          subtext={`${health.completedRuns} completed`}
        />
        <MetricCard
          label="Records Processed"
          value={health.totalRecordsProcessed.toLocaleString()}
          subtext={`${health.totalRecordsFailed} failed`}
        />
        <MetricCard
          label="Last Sync"
          value={relativeDate(health.lastSyncAt)}
          subtext={
            health.lastSuccessfulSyncAt
              ? `Last success: ${relativeDate(health.lastSuccessfulSyncAt)}`
              : undefined
          }
        />
      </div>

      {/* Charts row */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6 mb-8">
        <div className="lg:col-span-2 bg-white rounded-lg border border-gray-200 p-5">
          <h3 className="text-sm font-semibold text-gray-700 mb-4">
            Revenue — Last 30 Days
          </h3>
          <RevenueChart data={revenueData} />
        </div>
        <div className="bg-white rounded-lg border border-gray-200 p-5">
          <h3 className="text-sm font-semibold text-gray-700 mb-4">
            Sync Run Outcomes
          </h3>
          <SyncHealthChart
            completed={health.completedRuns}
            failed={health.failedRuns}
            partial={health.partialRuns}
          />
        </div>
      </div>

      {/* Lifecycle distribution */}
      <div className="bg-white rounded-lg border border-gray-200 p-5 mb-8">
        <h3 className="text-sm font-semibold text-gray-700 mb-1">
          Customer Lifecycle Distribution
        </h3>
        <p className="text-xs text-gray-400 mb-4">
          {lifecycle.totalCustomers} active customers
        </p>
        <LifecycleDistributionChart data={lifecycle.stages} />
      </div>

      {/* Recent failures */}
      {health.recentFailures.length > 0 && (
        <div className="bg-white rounded-lg border border-gray-200 p-5">
          <h3 className="text-sm font-semibold text-gray-700 mb-3">
            Recent Failures
          </h3>
          <ul className="divide-y divide-gray-100 text-sm">
            {health.recentFailures.slice(0, 5).map((f, i) => (
              <li key={i} className="py-2">
                <span className="font-medium text-gray-700">{f.entityType}</span>
                {f.externalReference && (
                  <span className="ml-2 text-gray-400 text-xs">
                    #{f.externalReference}
                  </span>
                )}
                <span className="ml-2 text-red-600 text-xs">{f.errorMessage}</span>
              </li>
            ))}
          </ul>
        </div>
      )}
    </div>
  );
}
