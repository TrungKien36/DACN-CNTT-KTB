"use client";

import React, { useState } from "react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { useAuthStore } from "@/lib/store/auth-store";
import { UserStatsBar } from "./user-stats-bar";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import {
  Compass,
  FileCheck2,
  Sparkles,
  Trophy,
  ShieldAlert,
  LogOut,
  Menu,
  X,
  BookOpen,
  Mic,
  PenTool,
} from "lucide-react";

export function Navbar() {
  const pathname = usePathname();
  const { user, logout } = useAuthStore();
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);

  const navItems = [
    { href: "/dashboard", label: "Lộ trình", icon: Compass },
    { href: "/placement", label: "Test CAT (12 câu)", icon: FileCheck2 },
    { href: "/coach/writing", label: "AI Writing", icon: PenTool },
    { href: "/coach/speaking", label: "AI Speaking", icon: Mic },
    { href: "/leaderboard", label: "Xếp hạng", icon: Trophy },
    { href: "/admin", label: "Quản trị", icon: ShieldAlert, badge: user?.role === "admin" ? "Admin" : undefined },
  ];

  return (
    <header className="sticky top-0 z-40 w-full bg-white/95 backdrop-blur border-b border-slate-200">
      <div className="max-w-7xl mx-auto px-4 h-16 flex items-center justify-between gap-4">
        {/* Brand */}
        <div className="flex items-center gap-6">
          <Link href="/dashboard" className="flex items-center gap-2.5 font-bold text-slate-900 text-lg tracking-tight">
            <div className="w-9 h-9 rounded-xl bg-primary flex items-center justify-center text-white shadow-sm">
              <BookOpen className="w-5 h-5" />
            </div>
            <div className="flex flex-col">
              <span className="leading-tight">KTB English</span>
              <span className="text-[10px] font-medium text-slate-400">EdTech Gamified</span>
            </div>
          </Link>

          {/* Desktop Nav */}
          <nav className="hidden lg:flex items-center gap-1">
            {navItems.map((item) => {
              const Icon = item.icon;
              const isActive = pathname.startsWith(item.href);
              return (
                <Link
                  key={item.href}
                  href={item.href}
                  className={`flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-sm font-medium transition-colors ${
                    isActive
                      ? "bg-slate-100 text-primary font-semibold"
                      : "text-slate-600 hover:text-slate-900 hover:bg-slate-50"
                  }`}
                >
                  <Icon className={`w-4 h-4 ${isActive ? "text-primary" : "text-slate-400"}`} />
                  <span>{item.label}</span>
                  {item.badge && (
                    <Badge variant="default" className="text-[10px] h-4 px-1 py-0 ml-1">
                      {item.badge}
                    </Badge>
                  )}
                </Link>
              );
            })}
          </nav>
        </div>

        {/* Stats & User Info */}
        <div className="flex items-center gap-3">
          <UserStatsBar />

          {user && (
            <div className="hidden sm:flex items-center gap-2 border-l border-slate-200 pl-3">
              <div className="flex flex-col text-right">
                <span className="text-xs font-semibold text-slate-800 leading-tight">
                  {user.name}
                </span>
                <span className="text-[11px] text-slate-400">
                  {user.role === "admin" ? "Quản trị viên" : "Học viên"}
                </span>
              </div>
              <Button
                variant="ghost"
                size="icon"
                className="h-8 w-8 text-slate-400 hover:text-rose-600"
                onClick={() => logout()}
                title="Đăng xuất"
              >
                <LogOut className="w-4 h-4" />
              </Button>
            </div>
          )}

          {/* Mobile menu trigger */}
          <Button
            variant="ghost"
            size="icon"
            className="lg:hidden h-9 w-9 text-slate-700"
            onClick={() => setMobileMenuOpen(!mobileMenuOpen)}
            aria-label="Mở menu"
          >
            {mobileMenuOpen ? <X className="w-5 h-5" /> : <Menu className="w-5 h-5" />}
          </Button>
        </div>
      </div>

      {/* Mobile Drawer Dropdown */}
      {mobileMenuOpen && (
        <div className="lg:hidden border-t border-slate-200 bg-white px-4 py-3 shadow-lg animate-in slide-in-from-top duration-200">
          <div className="flex flex-col gap-1">
            {navItems.map((item) => {
              const Icon = item.icon;
              const isActive = pathname.startsWith(item.href);
              return (
                <Link
                  key={item.href}
                  href={item.href}
                  onClick={() => setMobileMenuOpen(false)}
                  className={`flex items-center justify-between px-3 py-2.5 rounded-lg text-sm font-medium ${
                    isActive
                      ? "bg-slate-100 text-primary font-semibold"
                      : "text-slate-700 hover:bg-slate-50"
                  }`}
                >
                  <div className="flex items-center gap-2.5">
                    <Icon className="w-4 h-4 text-slate-500" />
                    <span>{item.label}</span>
                  </div>
                  {item.badge && (
                    <Badge variant="default" className="text-[10px] h-4 px-1 py-0">
                      {item.badge}
                    </Badge>
                  )}
                </Link>
              );
            })}

            {user && (
              <div className="pt-2 mt-2 border-t border-slate-100 flex items-center justify-between px-3">
                <div className="text-xs text-slate-600">
                  Đăng nhập: <strong className="text-slate-900">{user.name}</strong> ({user.role})
                </div>
                <Button
                  variant="outline"
                  size="sm"
                  className="h-8 text-xs text-rose-600 border-rose-200 hover:bg-rose-50"
                  onClick={() => {
                    logout();
                    setMobileMenuOpen(false);
                  }}
                >
                  <LogOut className="w-3.5 h-3.5 mr-1" />
                  Đăng xuất
                </Button>
              </div>
            )}
          </div>
        </div>
      )}
    </header>
  );
}
