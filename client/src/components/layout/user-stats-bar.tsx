"use client";

import React, { useState } from "react";
import { useAuthStore } from "@/lib/store/auth-store";
import { Flame, Heart, Zap, Sparkles, PlusCircle } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { getApiService } from "@/services";

export function UserStatsBar() {
  const { user, syncStats } = useAuthStore();
  const [isRestoring, setIsRestoring] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);

  if (!user || !user.stats) return null;

  const { streak, hearts, maxHearts, xp } = user.stats;

  const handleQuickReviewRestore = async () => {
    setIsRestoring(true);
    setNotice(null);
    try {
      const api = getApiService();
      const res = await api.completeReview("lesson_gen_quick_rev");
      syncStats(res.stats);
      setNotice(`Đã hồi +${res.heartsRestored} tim thành công qua bài ôn tập!`);
      setTimeout(() => setNotice(null), 3500);
    } catch (err: any) {
      setNotice(err.message || "Không thể hồi tim lúc này.");
      setTimeout(() => setNotice(null), 3000);
    } finally {
      setIsRestoring(false);
    }
  };

  return (
    <div className="flex items-center gap-3 md:gap-5">
      {/* Streak */}
      <div
        className="flex items-center gap-1.5 px-2.5 py-1 rounded-lg bg-amber-50 border border-amber-200 text-amber-700 font-bold text-sm cursor-default"
        title={`Chuỗi học tập liên tục: ${streak} ngày`}
      >
        <Flame className="w-4 h-4 fill-amber-500 text-amber-500 animate-pulse" />
        <span>{streak}</span>
        <span className="text-xs font-medium text-amber-600 hidden sm:inline">ngày</span>
      </div>

      {/* Hearts */}
      <div
        className="flex items-center gap-1 px-2.5 py-1 rounded-lg bg-rose-50 border border-rose-200 text-rose-700 font-bold text-sm"
        title={`Số tim hiện có: ${hearts}/${maxHearts}`}
      >
        <div className="flex items-center gap-0.5">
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
        <span className="ml-1 text-xs">{hearts}/{maxHearts}</span>

        {hearts < maxHearts && (
          <Button
            variant="ghost"
            size="sm"
            className="h-6 w-6 p-0 ml-1 text-rose-600 hover:bg-rose-100 rounded-full"
            title="Ôn tập nhanh để hồi tim"
            onClick={handleQuickReviewRestore}
            disabled={isRestoring}
          >
            <PlusCircle className={`w-3.5 h-3.5 ${isRestoring ? "animate-spin" : ""}`} />
          </Button>
        )}
      </div>

      {/* XP */}
      <div
        className="flex items-center gap-1.5 px-2.5 py-1 rounded-lg bg-blue-50 border border-blue-200 text-blue-700 font-bold text-sm cursor-default"
        title={`Tổng điểm kinh nghiệm: ${xp} XP`}
      >
        <Zap className="w-4 h-4 fill-blue-500 text-blue-500" />
        <span>{xp}</span>
        <span className="text-xs font-medium text-blue-600 hidden sm:inline">XP</span>
      </div>

      {/* CEFR Level */}
      {user.cefr && (
        <Badge variant="outline" className="hidden sm:inline-flex border-slate-300 bg-white text-slate-700 font-semibold">
          CEFR: {user.cefr}
        </Badge>
      )}

      {notice && (
        <div className="fixed top-14 right-4 z-50 bg-emerald-600 text-white text-xs px-3 py-2 rounded-lg shadow-lg flex items-center gap-2 animate-bounce">
          <Sparkles className="w-4 h-4" />
          <span>{notice}</span>
        </div>
      )}
    </div>
  );
}
