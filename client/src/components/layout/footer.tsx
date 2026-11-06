import React from "react";
import Link from "next/link";

export function Footer() {
  return (
    <footer className="border-t border-slate-200 bg-white py-8 text-xs text-slate-500 pb-24 lg:pb-8">
      <div className="max-w-7xl mx-auto px-4 flex flex-col sm:flex-row items-center justify-between gap-4">
        <div className="flex flex-col sm:flex-row items-center gap-2 sm:gap-4 text-center sm:text-left">
          <span className="font-semibold text-slate-700">KTB English Platform</span>
          <span>•</span>
          <span>Đồ án Chuyên ngành Công nghệ Thông tin (DACN-CNTT-KTB)</span>
        </div>
        <div className="flex items-center gap-4 text-slate-400">
          <span>Hệ thống học tiếng Anh Game hóa</span>
          <span>•</span>
          <span>App Router / React 19</span>
        </div>
      </div>
    </footer>
  );
}
