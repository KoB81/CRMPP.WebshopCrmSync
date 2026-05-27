import { api } from "@/lib/api";
import DataTable from "@/components/ui/DataTable";
import StatusBadge from "@/components/ui/StatusBadge";
import ErrorState from "@/components/ui/ErrorState";
import type { SyncRun } from "@/lib/types";

function formatDateTime(iso: string): string {
  return new Date(iso).toLocaleString("hu-HU", {
    dateStyle: "short",
    timeStyle: "short",
  });
}

function durationLabel(run: SyncRun): string {
  if (!run.finishedAt) return "Running…";
  const ms = new Date(run.finishedAt).getTime() - new Date(run.startedAt).getTime();
  const s = Math.round(ms / 1000);
  if (s < 60) return `${s}s`;
  return `${Math.floor(s / 60)}m ${s % 60}s`;
}

export default async function SyncRunsPage({
  searchParams,
}: {
  searchParams: Promise<{ page?: string }>;
}) {
  const params = await searchParams;
  const page = Number(params.page ?? 1);

  let result;
  try {
    result = await api.sync.runs({ page });
  } catch {
    return (
      <div>
        <h2 className="text-2xl font-bold mb-6">Sync Runs</h2>
        <ErrorState message="Could not load sync runs." />
      </div>
    );
  }

  const columns = [
    {
      header: "Type",
      render: (r: SyncRun) => (
        <span className="font-medium text-gray-800">{r.syncType}</span>
      ),
    },
    {
      header: "Status",
      render: (r: SyncRun) => <StatusBadge status={r.syncStatus} />,
    },
    {
      header: "Started",
      render: (r: SyncRun) => formatDateTime(r.startedAt),
    },
    {
      header: "Duration",
      render: (r: SyncRun) => durationLabel(r),
    },
    {
      header: "Processed",
      render: (r: SyncRun) => r.recordsProcessed.toLocaleString(),
      className: "text-right",
    },
    {
      header: "Failed",
      render: (r: SyncRun) =>
        r.recordsFailed > 0 ? (
          <span className="text-red-600 font-medium">{r.recordsFailed}</span>
        ) : (
          <span className="text-gray-400">0</span>
        ),
      className: "text-right",
    },
    {
      header: "Error",
      render: (r: SyncRun) =>
        r.errorSummary ? (
          <span
            className="text-xs text-red-600 max-w-xs truncate block"
            title={r.errorSummary}
          >
            {r.errorSummary}
          </span>
        ) : (
          <span className="text-gray-300">—</span>
        ),
    },
  ];

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h2 className="text-2xl font-bold text-gray-900">Sync Runs</h2>
        <span className="text-sm text-gray-400">{result.total} total</span>
      </div>
      <DataTable
        columns={columns}
        rows={result.data}
        keyFn={(r) => r.id}
        emptyMessage="No sync runs found."
      />
    </div>
  );
}
