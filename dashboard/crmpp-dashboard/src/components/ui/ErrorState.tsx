interface ErrorStateProps {
  message?: string;
}

export default function ErrorState({
  message = "An error occurred while loading data.",
}: ErrorStateProps) {
  return (
    <div className="rounded-md border border-red-200 bg-red-50 px-4 py-3">
      <p className="text-sm text-red-700">{message}</p>
    </div>
  );
}
