"use client";

import React from "react";
import { useAuthStore } from "@/lib/store/auth-store";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { AlertCircle, CheckCircle2, RefreshCw } from "lucide-react";

export function DemoBanner() {
  const { demoMode: selectedDemoMode, setDemoMode, user, loginDemo } = useAuthStore();
  const demoOnly = process.env.NEXT_PUBLIC_DEMO_ONLY === "true";
  const demoMode = demoOnly || selectedDemoMode;

  return (
    <div
      role="region"
      aria-label="Thông báo chế độ dữ liệu"
      className={
        demoMode
          ? "bg-amber-50 border-b border-amber-200 text-amber-900 px-3 sm:px-4 py-2 text-xs w-full"
          : "bg-blue-50 border-b border-blue-200 text-blue-900 px-3 sm:px-4 py-2 text-xs w-full"
      }
    >
      <div className="max-w-7xl mx-auto flex flex-col sm:flex-row sm:items-center justify-between gap-1.5 sm:gap-2 min-w-0">
        <div className="flex items-center gap-1.5 sm:gap-2 min-w-0 flex-wrap">
          {demoMode ? (
            <>
              <Badge variant="demo" className="shrink-0 uppercase text-[9px] sm:text-[10px] px-1.5 py-0.5">
                Dữ liệu demo
              </Badge>
              <span className="font-medium text-[11px] sm:text-xs text-amber-800 break-words min-w-0">
                {demoOnly ? "Bản trình diễn cục bộ — dữ liệu minh họa." : "Dữ liệu minh họa, không lưu vào cơ sở dữ liệu."}
              </span>
            </>
          ) : (
            <>
              <Badge variant="default" className="shrink-0 uppercase bg-blue-600 text-[9px] sm:text-[10px] px-1.5 py-0.5">
                Live API Mode
              </Badge>
              <span className="font-medium text-[11px] sm:text-xs text-blue-800 break-words min-w-0">
                Backend: <code className="bg-blue-100 px-1 py-0.5 rounded font-mono text-[10px] sm:text-[11px]">localhost:4000/api</code>
              </span>
            </>
          )}
        </div>

        <div className="flex items-center gap-1.5 sm:gap-2 shrink-0 flex-wrap">
          {demoMode && (
            <div className="flex items-center gap-1">
              <Button
                variant={user?.role === "student" ? "amber" : "outline"}
                size="sm"
                className="h-6 text-[10px] sm:text-[11px] px-1.5 sm:px-2"
                onClick={() => loginDemo("student")}
              >
                Học viên
              </Button>
              <Button
                variant={user?.role === "admin" ? "amber" : "outline"}
                size="sm"
                className="h-6 text-[10px] sm:text-[11px] px-1.5 sm:px-2"
                onClick={() => loginDemo("admin")}
              >
                Admin
              </Button>
            </div>
          )}

          {!demoOnly && <Button
            variant="outline"
            size="sm"
            className="h-6 text-[10px] sm:text-[11px] px-1.5 sm:px-2 bg-white border-slate-300 hover:bg-slate-50"
            onClick={() => setDemoMode(!demoMode)}
          >
            <RefreshCw className="w-2.5 h-2.5 sm:w-3 sm:h-3 mr-1 shrink-0" />
            <span className="hidden sm:inline">{demoMode ? "Chuyển sang Live API" : "Chuyển về Demo Mode"}</span>
            <span className="sm:hidden">{demoMode ? "Live API" : "Demo"}</span>
          </Button>}
        </div>
      </div>
    </div>
  );
}
