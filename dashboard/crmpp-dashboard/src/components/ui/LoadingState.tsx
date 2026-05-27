interface LoadingStateProps {
  message?: string;
}

export default function LoadingState({ message = "Loading…" }: LoadingStateProps) {
  return (
    <div className="flex items-center justify-center py-16">
      <p className="text-sm text-gray-400 animate-pulse">{message}</p>
    </div>
  );
}
