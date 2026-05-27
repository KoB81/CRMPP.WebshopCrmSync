"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import { api } from "@/lib/api";

interface DismissButtonProps {
  id: string;
}

export default function DismissButton({ id }: DismissButtonProps) {
  const router = useRouter();
  const [loading, setLoading] = useState(false);

  const handleDismiss = async () => {
    setLoading(true);
    try {
      await api.customers.dismissDuplicate(id);
      router.refresh();
    } catch {
      alert("Failed to dismiss. Please try again.");
    } finally {
      setLoading(false);
    }
  };

  return (
    <button
      onClick={handleDismiss}
      disabled={loading}
      className="text-xs px-2 py-1 rounded border border-gray-300 text-gray-600 hover:bg-gray-50 disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
    >
      {loading ? "…" : "Dismiss"}
    </button>
  );
}
