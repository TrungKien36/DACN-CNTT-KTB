"use client";

import React from "react";
import { useAuthStore } from "@/lib/store/auth-store";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { AlertCircle, CheckCircle2, RefreshCw } from "lucide-react";

export function DemoBanner() {
  const { demoMode, setDemoMode, user, loginDemo } = useAuthStore();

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
      <div className="max-w-7xl mx-auto flex flex-col sm:flex-row sm:items-center justify-between gap-2 min-w-0">
        <div className="flex items-start sm:items-center gap-2 min-w-0">
          {demoMode ? (
            <>
              <Badge variant="demo" className="shrink-0 uppercase text-[10px]">
                Dữ liệu demo
              </Badge>
              <span className="font-medium break-words min-w-0">
                Đang chạy Mock Adapter. Tất cả tương tác (CAT 12 câu, Micro-learning, AI Coach) hoạt động tại client.
              </span>
            </>
          ) : (
            <>
              <Badge variant="default" className="shrink-0 uppercase bg-blue-600 text-[10px]">
                Live API Mode
              </Badge>
              <span className="font-medium break-words min-w-0">
                Kết nối Backend tại <code className="bg-blue-100 px-1 py-0.5 rounded font-mono break-all text-[11px]">http://localhost:4000/api</code>. Khi API lỗi sẽ thông báo lỗi thật.
              </span>
            </>
          )}
        </div>

        <div className="flex items-center gap-2 shrink-0 flex-wrap">
          {demoMode && (
            <div className="flex items-center gap-1">
              <span className="text-slate-600 text-[11px] hidden xs:inline">Đổi vai trò:</span>
              <Button
                variant={user?.role === "student" ? "amber" : "outline"}
                size="sm"
                className="h-6 text-[11px] px-2"
                onClick={() => loginDemo("student")}
              >
                Học viên
              </Button>
              <Button
                variant={user?.role === "admin" ? "amber" : "outline"}
                size="sm"
                className="h-6 text-[11px] px-2"
                onClick={() => loginDemo("admin")}
              >
                Admin
              </Button>
            </div>
          )}

          <Button
            variant="outline"
            size="sm"
            className="h-6 text-[11px] px-2 bg-white border-slate-300 hover:bg-slate-50"
            onClick={() => setDemoMode(!demoMode)}
          >
            <RefreshCw className="w-3 h-3 mr-1" />
            {demoMode ? "Chuyển sang Live API" : "Chuyển về Demo Mode"}
          </Button>
        </div>
      </div>
    </div>
  );
}
