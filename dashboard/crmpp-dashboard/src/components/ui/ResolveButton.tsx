"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import { api } from "@/lib/api";

interface ResolveButtonProps {
  id: string;
}

export default function ResolveButton({ id }: ResolveButtonProps) {
  const router = useRouter();
  const [loading, setLoading] = useState(false);

  const handleResolve = async () => {
    setLoading(true);
    try {
      await api.sync.resolveFailure(id);
      router.refresh();
    } catch {
      alert("Failed to resolve. Please try again.");
    } finally {
      setLoading(false);
    }
  };

  return (
    <button
      onClick={handleResolve}
      disabled={loading}
      className="text-xs px-2 py-1 rounded border border-gray-300 text-gray-600 hover:bg-gray-50 disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
    >
      {loading ? "…" : "Resolve"}
    </button>
  );
}
