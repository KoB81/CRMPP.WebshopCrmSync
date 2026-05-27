interface EmptyStateProps {
  message?: string;
  description?: string;
}

export default function EmptyState({
  message = "No data found",
  description,
}: EmptyStateProps) {
  return (
    <div className="flex flex-col items-center justify-center py-16 text-center">
      <p className="text-gray-400 font-medium">{message}</p>
      {description && (
        <p className="mt-1 text-sm text-gray-300">{description}</p>
      )}
    </div>
  );
}
