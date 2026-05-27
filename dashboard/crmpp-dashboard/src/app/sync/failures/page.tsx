import { api } from "@/lib/api";
import ErrorState from "@/components/ui/ErrorState";
import ResolveButton from "@/components/ui/ResolveButton";
import type { SyncFailure } from "@/lib/types";

function formatDateTime(iso: string): string {
  return new Date(iso).toLocaleString("hu-HU", {
    dateStyle: "short",
    timeStyle: "short",
  });
}

export default async function FailedJobsPage({
  searchParams,
}: {
  searchParams: Promise<{ page?: string }>;
}) {
  const params = await searchParams;
  const page = Number(params.page ?? 1);

  let result;
  try {
    result = await api.sync.failures({ resolved: false, page });
  } catch {
    return (
      <div>
        <h2 className="text-2xl font-bold mb-6">Failed Jobs</h2>
        <ErrorState message="Could not load failures." />
      </div>
    );
  }

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h2 className="text-2xl font-bold text-gray-900">Failed Jobs</h2>
        <span className="text-sm text-gray-400">
          {result.total} unresolved
        </span>
      </div>

      {result.data.length === 0 ? (
        <div className="bg-green-50 border border-green-200 rounded-lg p-6 text-center">
          <p className="text-green-700 font-medium">No unresolved failures</p>
          <p className="text-green-500 text-sm mt-1">Everything looks healthy</p>
        </div>
      ) : (
        <div className="bg-white rounded-lg border border-gray-200 overflow-x-auto">
          <table className="min-w-full divide-y divide-gray-200 text-sm">
            <thead className="bg-gray-50">
              <tr>
                {["Entity", "Reference", "Stage", "Error", "Retries", "Created", ""].map(
                  (h) => (
                    <th
                      key={h}
                      className="px-4 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider"
                    >
                      {h}
                    </th>
                  )
                )}
              </tr>
            </thead>
            <tbody className="bg-white divide-y divide-gray-100">
              {result.data.map((f: SyncFailure) => (
                <tr key={f.id} className="hover:bg-gray-50">
                  <td className="px-4 py-3 font-medium text-gray-800">
                    {f.entityType}
                  </td>
                  <td className="px-4 py-3 text-gray-500 text-xs">
                    {f.externalReference ?? "—"}
                  </td>
                  <td className="px-4 py-3 text-gray-500 text-xs">
                    {f.failureStage ?? "—"}
                  </td>
                  <td className="px-4 py-3 max-w-xs">
                    <span
                      className="text-red-600 text-xs truncate block"
                      title={f.errorMessage}
                    >
                      {f.errorMessage}
                    </span>
                  </td>
                  <td className="px-4 py-3 text-gray-500 text-center">
                    {f.retryCount}
                  </td>
                  <td className="px-4 py-3 text-gray-400 text-xs whitespace-nowrap">
                    {formatDateTime(f.createdAt)}
                  </td>
                  <td className="px-4 py-3">
                    <ResolveButton id={f.id} />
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
