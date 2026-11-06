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
          ? "bg-amber-50 border-b border-amber-200 text-amber-900 px-4 py-2 text-xs md:text-sm"
          : "bg-blue-50 border-b border-blue-200 text-blue-900 px-4 py-2 text-xs md:text-sm"
      }
    >
      <div className="max-w-7xl mx-auto flex flex-wrap items-center justify-between gap-2">
        <div className="flex items-center gap-2">
          {demoMode ? (
            <>
              <Badge variant="demo" className="shrink-0 uppercase">
                Dữ liệu demo
              </Badge>
              <span className="font-medium">
                Đang chạy với Mock Adapter. Tất cả tương tác (CAT 12 câu, Micro-learning, AI Speaking/Writing) hoạt động đầy đủ tại client.
              </span>
            </>
          ) : (
            <>
              <Badge variant="default" className="shrink-0 uppercase bg-blue-600">
                Live API Mode
              </Badge>
              <span className="font-medium">
                Đang kết nối API Backend tại <code className="bg-blue-100 px-1 py-0.5 rounded font-mono">http://localhost:4000/api</code>. Khi API lỗi sẽ hiển thị thông báo lỗi thật, không tự động giả lập.
              </span>
            </>
          )}
        </div>

        <div className="flex items-center gap-2">
          {demoMode && (
            <div className="hidden sm:flex items-center gap-1">
              <span className="text-slate-600 text-xs">Đổi vai trò:</span>
              <Button
                variant={user?.role === "student" ? "amber" : "outline"}
                size="sm"
                className="h-7 text-xs px-2"
                onClick={() => loginDemo("student")}
              >
                Học viên (Student)
              </Button>
              <Button
                variant={user?.role === "admin" ? "amber" : "outline"}
                size="sm"
                className="h-7 text-xs px-2"
                onClick={() => loginDemo("admin")}
              >
                Quản trị (Admin)
              </Button>
            </div>
          )}

          <Button
            variant="outline"
            size="sm"
            className="h-7 text-xs bg-white border-slate-300 hover:bg-slate-50"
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
