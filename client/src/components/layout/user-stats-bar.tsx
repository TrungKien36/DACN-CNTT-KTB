"use client";

import React from "react";
import Link from "next/link";
import { useAuthStore } from "@/lib/store/auth-store";
import { Flame, Heart, Zap, PlusCircle } from "lucide-react";
import { Badge } from "@/components/ui/badge";

export function UserStatsBar() {
  const { user } = useAuthStore();

  if (!user || !user.stats) return null;

  const { streak, hearts, maxHearts, xp } = user.stats;

  return (
    <div className="flex items-center gap-1 sm:gap-2 shrink-0">
      {/* Streak */}
      <div
        className="flex items-center gap-0.5 sm:gap-1 px-1 py-0.5 sm:px-2 sm:py-1 rounded-md bg-amber-50 border border-amber-200 text-amber-700 font-bold text-[10px] sm:text-xs cursor-default shrink-0"
        title={`Chuỗi học tập liên tục: ${streak} ngày`}
      >
        <Flame className="w-3 h-3 sm:w-3.5 sm:h-3.5 fill-amber-500 text-amber-500 shrink-0" />
        <span>{streak}</span>
        <span className="text-[11px] font-medium text-amber-600 hidden md:inline">ngày</span>
      </div>

      {/* Hearts */}
      <div
        className="flex items-center gap-0.5 sm:gap-1 px-1 py-0.5 sm:px-2 sm:py-1 rounded-md bg-rose-50 border border-rose-200 text-rose-700 font-bold text-[10px] sm:text-xs shrink-0"
        title={`Số tim hiện có: ${hearts}/${maxHearts}`}
      >
        {/* Mobile: single compact heart icon */}
        <div className="flex sm:hidden items-center">
          <Heart className="w-3 h-3 fill-rose-500 text-rose-500 shrink-0" />
        </div>

        {/* Desktop: row of hearts */}
        <div className="hidden sm:flex items-center gap-0.5">
          {Array.from({ length: maxHearts }).map((_, i) => (
            <Heart
              key={i}
              className={`w-3.5 h-3.5 ${
                i < hearts
                  ? "fill-rose-500 text-rose-500"
                  : "text-rose-300 stroke-rose-300 fill-transparent"
              }`}
            />
          ))}
        </div>

        <span className="text-[10px] sm:text-xs">{hearts}/{maxHearts}</span>

        {hearts < maxHearts && (
          <Link
            href="/dashboard?pickReview=true"
            title="Ôn tập bài đã học để hồi +1 tim (cần trả lời đúng tất cả câu hỏi)"
            className="inline-flex items-center"
          >
            <span className="h-3.5 w-3.5 p-0 ml-0.5 inline-flex items-center justify-center text-rose-600 hover:bg-rose-100 rounded-full cursor-pointer">
              <PlusCircle className="w-2.5 h-2.5 sm:w-3 sm:h-3" />
            </span>
          </Link>
        )}
      </div>

      {/* XP */}
      <div
        className="flex items-center gap-0.5 sm:gap-1 px-1 py-0.5 sm:px-2 sm:py-1 rounded-md bg-blue-50 border border-blue-200 text-blue-700 font-bold text-[10px] sm:text-xs cursor-default shrink-0"
        title={`Tổng điểm kinh nghiệm: ${xp} XP`}
      >
        <Zap className="w-3 h-3 sm:w-3.5 sm:h-3.5 fill-blue-500 text-blue-500 shrink-0" />
        <span>{xp}</span>
        <span className="text-[11px] font-medium text-blue-600 hidden md:inline">XP</span>
      </div>

      {/* CEFR Level */}
      {user.cefr && (
        <Badge
          variant="outline"
          className="hidden xl:inline-flex border-slate-300 bg-white text-slate-700 font-semibold text-xs"
        >
          CEFR: {user.cefr}
        </Badge>
      )}
    </div>
  );
}
