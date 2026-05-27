"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

const navItems = [
  { href: "/", label: "Overview" },
  { href: "/sync", label: "Sync Runs" },
  { href: "/sync/failures", label: "Failed Jobs" },
  { href: "/customers", label: "Customers" },
  { href: "/duplicates", label: "Duplicates" },
  { href: "/orders", label: "Orders" },
  { href: "/reports", label: "Reports" },
];

export default function Sidebar() {
  const pathname = usePathname();

  const isActive = (href: string) => {
    if (href === "/") return pathname === "/";
    return pathname.startsWith(href);
  };

  return (
    <aside className="w-56 bg-white border-r border-gray-200 flex flex-col shrink-0">
      <div className="px-4 py-5 border-b border-gray-200">
        <span className="text-base font-bold text-sky-900 tracking-tight">
          CRMPP Ops
        </span>
      </div>
      <nav className="flex-1 py-4 px-2 space-y-0.5">
        {navItems.map((item) => (
          <Link
            key={item.href}
            href={item.href}
            className={`flex items-center px-3 py-2 rounded-md text-sm transition-colors ${
              isActive(item.href)
                ? "bg-sky-50 text-sky-700 font-medium"
                : "text-gray-600 hover:bg-gray-100 hover:text-gray-900"
            }`}
          >
            {item.label}
          </Link>
        ))}
      </nav>
      <div className="px-4 py-3 border-t border-gray-200">
        <p className="text-xs text-gray-400">Internal operations tool</p>
      </div>
    </aside>
  );
}
