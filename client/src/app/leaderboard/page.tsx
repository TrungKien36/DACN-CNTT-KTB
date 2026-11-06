"use client";

import React, { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { getApiService } from "@/services";
import { useAuthStore } from "@/lib/store/auth-store";
import { Card, CardHeader, CardTitle, CardContent } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Trophy,
  Medal,
  Crown,
  Zap,
  Flame,
  AlertCircle,
  RefreshCw,
  UserCheck,
} from "lucide-react";

export default function LeaderboardPage() {
  const { user, demoMode } = useAuthStore();
  const [period, setPeriod] = useState<string>("week");

  const {
    data: leaderboard,
    isLoading,
    error,
    refetch,
  } = useQuery({
    queryKey: ["leaderboard", period, demoMode],
    queryFn: () => getApiService().getLeaderboard(period),
  });

  const entries = leaderboard?.entries || [];
  const top1 = entries[0];
  const top2 = entries[1];
  const top3 = entries[2];

  return (
    <div className="max-w-4xl mx-auto px-4 py-8 space-y-8">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 border-b border-slate-200 pb-5">
        <div>
          <div className="flex items-center gap-2">
            <Badge variant="outline" className="bg-amber-50 text-amber-700 border-amber-200">
              Giải Đấu Tuần
            </Badge>
            <span className="text-xs text-slate-400">Bảng xếp hạng kinh nghiệm (XP)</span>
          </div>
          <h1 className="text-2xl sm:text-3xl font-extrabold text-slate-900 mt-1">
            Bảng Đua Top Học Viên
          </h1>
          <p className="text-xs sm:text-sm text-slate-500">
            Học tập mỗi ngày, hoàn thành bài kiểm tra và micro-learning để thăng hạng trong giải đấu!
          </p>
        </div>

        {/* Period Selector */}
        <div className="flex items-center gap-1 bg-slate-100 p-1 rounded-lg border border-slate-200 self-start sm:self-center">
          <button
            type="button"
            onClick={() => setPeriod("week")}
            className={`px-3 py-1.5 rounded-md text-xs font-semibold transition-all ${
              period === "week"
                ? "bg-white text-slate-900 shadow-xs"
                : "text-slate-500 hover:text-slate-900"
            }`}
          >
            Tuần này
          </button>
          <button
            type="button"
            onClick={() => setPeriod("last-week")}
            className={`px-3 py-1.5 rounded-md text-xs font-semibold transition-all ${
              period === "last-week"
                ? "bg-white text-slate-900 shadow-xs"
                : "text-slate-500 hover:text-slate-900"
            }`}
          >
            Tuần trước
          </button>
        </div>
      </div>

      {isLoading ? (
        <div className="py-20 flex flex-col items-center justify-center gap-3">
          <RefreshCw className="w-8 h-8 text-primary animate-spin" />
          <p className="text-sm text-slate-500">Đang tải bảng xếp hạng...</p>
        </div>
      ) : error ? (
        <div className="p-6 bg-white rounded-xl border border-rose-200 text-center space-y-3">
          <AlertCircle className="w-8 h-8 text-rose-500 mx-auto" />
          <h3 className="font-semibold text-rose-800">Không thể tải dữ liệu xếp hạng</h3>
          <p className="text-xs text-slate-500">
            Máy chủ có thể đang bảo trì hoặc chưa khởi động dịch vụ Redis.
          </p>
          <Button variant="outline" size="sm" onClick={() => refetch()}>
            Thử lại
          </Button>
        </div>
      ) : (
        <div className="space-y-8 animate-in fade-in duration-200">
          {/* Top 3 Podium */}
          {entries.length >= 3 && (
            <div className="grid grid-cols-3 gap-2 sm:gap-4 pt-8 pb-4 items-end max-w-lg mx-auto text-center">
              {/* Rank 2 (Silver) */}
              <div className="flex flex-col items-center space-y-2">
                <div className="relative">
                  <div className="w-14 h-14 sm:w-16 sm:h-16 rounded-full bg-slate-100 border-2 border-slate-300 flex items-center justify-center font-bold text-slate-700 text-sm sm:text-base shadow-sm">
                    {top2.name.split(" ").slice(-1)[0][0]}
                  </div>
                  <span className="absolute -bottom-2 -right-1 w-6 h-6 rounded-full bg-slate-300 text-slate-800 text-xs font-bold flex items-center justify-center shadow-xs">
                    2
                  </span>
                </div>
                <div className="space-y-0.5">
                  <h4 className="text-xs font-bold text-slate-800 line-clamp-1">{top2.name}</h4>
                  <div className="text-[11px] font-bold text-slate-500 flex items-center justify-center gap-0.5">
                    <Zap className="w-3 h-3 text-amber-500 fill-amber-500" />
                    <span>{top2.xp} XP</span>
                  </div>
                </div>
                <div className="w-full h-20 sm:h-24 bg-gradient-to-t from-slate-200 to-slate-100 rounded-t-xl border border-slate-300 flex items-center justify-center text-slate-400 font-bold">
                  BẠC
                </div>
              </div>

              {/* Rank 1 (Gold) */}
              <div className="flex flex-col items-center space-y-2 -translate-y-4">
                <Crown className="w-6 h-6 text-amber-500 fill-amber-400 animate-bounce" />
                <div className="relative">
                  <div className="w-16 h-16 sm:w-20 sm:h-20 rounded-full bg-amber-50 border-3 border-amber-400 flex items-center justify-center font-extrabold text-amber-800 text-base sm:text-lg shadow-md ring-4 ring-amber-100">
                    {top1.name.split(" ").slice(-1)[0][0]}
                  </div>
                  <span className="absolute -bottom-2 -right-1 w-6 h-6 rounded-full bg-amber-500 text-white text-xs font-bold flex items-center justify-center shadow-xs">
                    1
                  </span>
                </div>
                <div className="space-y-0.5">
                  <h4 className="text-xs sm:text-sm font-extrabold text-slate-900 line-clamp-1">{top1.name}</h4>
                  <div className="text-xs font-bold text-amber-600 flex items-center justify-center gap-0.5">
                    <Zap className="w-3.5 h-3.5 text-amber-500 fill-amber-500" />
                    <span>{top1.xp} XP</span>
                  </div>
                </div>
                <div className="w-full h-28 sm:h-32 bg-gradient-to-t from-amber-200 to-amber-100 rounded-t-xl border border-amber-300 flex items-center justify-center text-amber-700 font-extrabold">
                  VÀNG
                </div>
              </div>

              {/* Rank 3 (Bronze) */}
              <div className="flex flex-col items-center space-y-2">
                <div className="relative">
                  <div className="w-14 h-14 sm:w-16 sm:h-16 rounded-full bg-amber-50/50 border-2 border-amber-700/40 flex items-center justify-center font-bold text-amber-900 text-sm sm:text-base shadow-sm">
                    {top3.name.split(" ").slice(-1)[0][0]}
                  </div>
                  <span className="absolute -bottom-2 -right-1 w-6 h-6 rounded-full bg-amber-700 text-white text-xs font-bold flex items-center justify-center shadow-xs">
                    3
                  </span>
                </div>
                <div className="space-y-0.5">
                  <h4 className="text-xs font-bold text-slate-800 line-clamp-1">{top3.name}</h4>
                  <div className="text-[11px] font-bold text-slate-500 flex items-center justify-center gap-0.5">
                    <Zap className="w-3 h-3 text-amber-500 fill-amber-500" />
                    <span>{top3.xp} XP</span>
                  </div>
                </div>
                <div className="w-full h-16 sm:h-20 bg-gradient-to-t from-orange-200 to-orange-100 rounded-t-xl border border-orange-300 flex items-center justify-center text-amber-800 font-bold">
                  ĐỒNG
                </div>
              </div>
            </div>
          )}

          {/* User Rank Card */}
          {leaderboard?.currentUserRank && (
            <Card className="border-primary/40 bg-blue-50/50 shadow-sm">
              <CardContent className="p-4 flex items-center justify-between">
                <div className="flex items-center gap-3">
                  <div className="w-9 h-9 rounded-full bg-primary text-white font-bold flex items-center justify-center text-sm shadow-xs">
                    #{leaderboard.currentUserRank}
                  </div>
                  <div>
                    <span className="text-xs font-bold text-slate-900 block">
                      Thứ hạng hiện tại của bạn
                    </span>
                    <span className="text-[11px] text-slate-500">
                      Chỉ còn cách Top 3 khoảng 810 XP!
                    </span>
                  </div>
                </div>

                <div className="flex items-center gap-1.5 font-bold text-primary">
                  <Zap className="w-4 h-4 fill-primary" />
                  <span>{user?.stats?.weeklyXp || 310} XP</span>
                </div>
              </CardContent>
            </Card>
          )}

          {/* Full Rankings Table */}
          <Card className="border-slate-200 shadow-sm bg-white overflow-hidden">
            <CardHeader className="p-4 pb-2 border-b border-slate-100">
              <CardTitle className="text-sm font-bold text-slate-900">
                Toàn bộ thứ hạng tuần
              </CardTitle>
            </CardHeader>

            <div className="divide-y divide-slate-100">
              {entries.map((entry) => {
                const isCurrentUser = entry.userId === user?.id || entry.rank === leaderboard?.currentUserRank;
                return (
                  <div
                    key={entry.userId}
                    className={`p-4 flex items-center justify-between transition-colors ${
                      isCurrentUser ? "bg-blue-50/70 font-semibold" : "hover:bg-slate-50"
                    }`}
                  >
                    <div className="flex items-center gap-4">
                      <span
                        className={`w-6 text-center text-xs font-bold ${
                          entry.rank === 1
                            ? "text-amber-500"
                            : entry.rank === 2
                            ? "text-slate-400"
                            : entry.rank === 3
                            ? "text-amber-700"
                            : "text-slate-500"
                        }`}
                      >
                        {entry.rank}
                      </span>

                      <div className="w-8 h-8 rounded-full bg-slate-100 border border-slate-200 flex items-center justify-center text-xs font-bold text-slate-600">
                        {entry.name.charAt(0)}
                      </div>

                      <div className="flex items-center gap-2">
                        <span className="text-xs sm:text-sm text-slate-800">
                          {entry.name}
                        </span>
                        {isCurrentUser && (
                          <Badge variant="outline" className="text-[10px] bg-white text-primary border-blue-200">
                            Bạn
                          </Badge>
                        )}
                      </div>
                    </div>

                    <div className="flex items-center gap-1 text-xs sm:text-sm font-bold text-slate-700">
                      <Zap className="w-3.5 h-3.5 text-amber-500 fill-amber-500" />
                      <span>{entry.xp} XP</span>
                    </div>
                  </div>
                );
              })}
            </div>
          </Card>
        </div>
      )}
    </div>
  );
}
