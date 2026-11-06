"use client";

import React from "react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { Compass, FileCheck2, Sparkles, Trophy, ShieldAlert } from "lucide-react";
import { useAuthStore } from "@/lib/store/auth-store";

export function MobileNav() {
  const pathname = usePathname();
  const { user } = useAuthStore();

  const items = [
    { href: "/dashboard", label: "Lộ trình", icon: Compass },
    { href: "/placement", label: "Test CAT", icon: FileCheck2 },
    { href: "/coach/speaking", label: "AI Coach", icon: Sparkles },
    { href: "/leaderboard", label: "Xếp hạng", icon: Trophy },
    { href: "/admin", label: "Quản trị", icon: ShieldAlert },
  ];

  return (
    <nav
      aria-label="Điều hướng di động"
      className="lg:hidden fixed bottom-0 left-0 right-0 z-40 bg-white/95 backdrop-blur border-t border-slate-200 safe-area-bottom w-full max-w-full"
    >
      <div className="grid grid-cols-5 h-16 w-full max-w-md mx-auto px-1">
        {items.map((item) => {
          const Icon = item.icon;
          const isActive = pathname.startsWith(item.href);

          return (
            <Link
              key={item.href}
              href={item.href}
              className={`flex flex-col items-center justify-center gap-1 transition-colors select-none min-w-0 ${
                isActive
                  ? "text-primary font-semibold"
                  : "text-slate-500 hover:text-slate-900"
              }`}
            >
              <div className="relative">
                <Icon className={`w-5 h-5 ${isActive ? "text-primary" : "text-slate-400"}`} />
                {item.href === "/admin" && user?.role === "admin" && (
                  <span className="absolute -top-1 -right-1 w-2 h-2 rounded-full bg-primary" />
                )}
              </div>
              <span className="text-[10px] leading-none tracking-tight truncate max-w-full px-0.5">{item.label}</span>
            </Link>
          );
        })}
      </div>
    </nav>
  );
}
