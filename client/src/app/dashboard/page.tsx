"use client";

import React, { useState, useEffect, Suspense } from "react";
import Link from "next/link";
import { useSearchParams } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { getApiService } from "@/services";
import { useAuthStore } from "@/lib/store/auth-store";
import { LearningPath } from "@/components/gamification/learning-path";
import { Card, CardHeader, CardTitle, CardContent } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import {
  FileCheck2,
  Sparkles,
  Flame,
  CheckCircle2,
  AlertCircle,
  RefreshCw,
  BookOpen,
  ArrowRight,
  Target,
  Trophy,
  LogIn,
  PlayCircle,
  Heart,
  ShieldCheck,
} from "lucide-react";

function DashboardContent() {
  const { user, demoMode, setDemoMode, loginDemo } = useAuthStore();
  const searchParams = useSearchParams();
  const isPickReview = searchParams?.get("pickReview") === "true";
  const isDemoParam = searchParams?.get("demo") === "true" || searchParams?.get("demo") === "1";

  // Auto opt-in demo if requested via query param (e.g. from demo shortcuts or test runners)
  useEffect(() => {
    if (isDemoParam && !demoMode) {
      setDemoMode(true);
    }
  }, [isDemoParam, demoMode, setDemoMode]);

  // Dynamic selection initialized from fetched course list, never hardcoded
  const [selectedCourseId, setSelectedCourseId] = useState<string | null>(null);

  // Fetch courses list
  const {
    data: coursesData,
    isLoading: isCoursesLoading,
    error: coursesError,
    refetch: refetchCourses,
  } = useQuery({
    queryKey: ["courses", demoMode],
    queryFn: () => getApiService().getCourses(),
  });

  const courses = coursesData?.courses || [];

  // Reset or initialize course selection when course list or demo mode/user changes
  useEffect(() => {
    if (courses.length > 0) {
      const isValid = selectedCourseId && courses.some((c) => c.id === selectedCourseId);
      if (!isValid) {
        // Choose the first accessible course
        setSelectedCourseId(courses[0].id);
      }
    } else {
      setSelectedCourseId(null);
    }
  }, [courses, selectedCourseId, demoMode, user]);

  // Fetch selected course detail with lessons (disabled until a valid course ID exists)
  const {
    data: courseDetail,
    isLoading: isDetailLoading,
    error: detailError,
    refetch: refetchDetail,
  } = useQuery({
    queryKey: ["course-detail", selectedCourseId, demoMode],
    queryFn: () => (selectedCourseId ? getApiService().getCourse(selectedCourseId) : Promise.reject()),
    enabled: !!selectedCourseId,
  });

  const isAuthenticated = !!user;
  const hearts = user?.stats?.hearts ?? 5;

  return (
    <div className="max-w-7xl mx-auto px-3 sm:px-4 py-6 sm:py-8 space-y-6 sm:space-y-8 min-w-0">
      {/* 1. ANONYMOUS DASHBOARD BANNER */}
      {!isAuthenticated ? (
        <div className="flex flex-col md:flex-row items-start md:items-center justify-between gap-4 p-5 sm:p-6 rounded-2xl bg-gradient-to-r from-blue-50 to-indigo-50 border border-blue-200 shadow-sm min-w-0">
          <div className="space-y-1.5 min-w-0 w-full md:w-auto">
            <div className="flex items-center gap-2">
              <Badge variant="outline" className="bg-white text-primary border-blue-200 text-xs">
                Chưa đăng nhập
              </Badge>
              <span className="text-xs text-slate-500">Khám phá lộ trình học tập</span>
            </div>
            <h1 className="text-lg sm:text-2xl font-bold text-slate-900 break-words">
              Chào mừng bạn đến với KTB English!
            </h1>
            <p className="text-xs sm:text-sm text-slate-600 max-w-xl break-words">
              Đăng nhập hoặc Bật Chế độ Demo để lưu tiến độ Streak, số tim năng lượng, tích lũy XP và làm bài kiểm tra thích ứng CAT 12 câu.
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-2.5 w-full md:w-auto shrink-0">
            <Button
              size="default"
              className="bg-primary hover:bg-primary-hover shadow-sm gap-2 font-medium w-full sm:w-auto"
              onClick={() => loginDemo("student")}
            >
              <PlayCircle className="w-4 h-4 shrink-0" />
              <span>Bật Demo Học viên (1-Click)</span>
            </Button>
            <Link href="/auth/login" className="w-full sm:w-auto">
              <Button variant="outline" size="default" className="w-full sm:w-auto gap-2 bg-white border-slate-300">
                <LogIn className="w-4 h-4 shrink-0" />
                <span>Đăng nhập</span>
              </Button>
            </Link>
          </div>
        </div>
      ) : (
        /* 2. AUTHENTICATED USER BANNER */
        <div className="flex flex-col md:flex-row items-start md:items-center justify-between gap-4 p-4 sm:p-6 rounded-2xl bg-white border border-slate-200 shadow-sm min-w-0">
          <div className="space-y-1 min-w-0 w-full md:w-auto">
            <div className="flex items-center gap-2">
              <span className="text-xs font-semibold uppercase tracking-wider text-primary">
                {demoMode ? "Chế độ Demo" : "Học viên KTB"}
              </span>
            </div>
            <h1 className="text-lg sm:text-2xl font-bold text-slate-900 break-words">
              Chào {user.name}, sẵn sàng chinh phục mục tiêu!
            </h1>
            <p className="text-xs sm:text-sm text-slate-600 break-words">
              {user.stats ? (
                <>
                  Duy trì chuỗi học tập <strong>{user.stats.streak} ngày</strong> liên tiếp để giữ vững ngọn lửa phong độ.
                </>
              ) : (
                <>Bắt đầu bài học ngay hôm nay để tích lũy điểm kinh nghiệm XP.</>
              )}
            </p>
          </div>

          <Link href="/placement" className="shrink-0 w-full md:w-auto min-w-0">
            <Button
              size="default"
              variant="default"
              className="w-full md:w-auto bg-primary hover:bg-primary-hover shadow-sm gap-2 font-medium"
            >
              <FileCheck2 className="w-4 h-4 sm:w-5 sm:h-5 shrink-0" />
              <span className="truncate">Test Thích Ứng (CAT 12 câu)</span>
            </Button>
          </Link>
        </div>
      )}

      {/* Review Banner if user has lost hearts */}
      {isAuthenticated && (isPickReview || hearts < 5) && (
        <div className="p-4 rounded-xl bg-rose-50 border border-rose-200 text-rose-900 flex flex-col sm:flex-row items-start sm:items-center justify-between gap-3 text-xs sm:text-sm">
          <div className="flex items-center gap-2.5">
            <Heart className="w-5 h-5 fill-rose-500 text-rose-500 shrink-0" />
            <div>
              <span className="font-bold block">
                Số tim hiện tại: {hearts}/5 tim.
              </span>
              <span className="text-rose-700 text-xs">
                Để hồi tim (+1 tim), hãy chọn bất kỳ bài học nào đã hoàn thành bên dưới để ôn tập và trả lời đúng tất cả câu hỏi.
              </span>
            </div>
          </div>
        </div>
      )}

      {/* Main Grid: Track Selection & Learning Path + Sidebar */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6 sm:gap-8 items-start min-w-0">
        {/* Left Column: Track Switcher & Learning Path (2 cols on desktop) */}
        <div className="lg:col-span-2 space-y-6 min-w-0">
          {/* Track Selector Tabs */}
          <div className="space-y-3 min-w-0">
            <div className="flex items-center justify-between">
              <span className="text-xs font-bold uppercase tracking-wider text-slate-500">
                Chọn Lộ trình đào tạo
              </span>
              <span className="text-xs text-slate-400">
                {courses.length} chương trình khả dụng
              </span>
            </div>

            {isCoursesLoading ? (
              <div className="h-16 bg-slate-100 animate-pulse rounded-xl" />
            ) : coursesError ? (
              <div className="p-4 rounded-xl bg-rose-50 border border-rose-200 text-rose-800 text-xs flex items-center justify-between">
                <div className="flex items-center gap-2">
                  <AlertCircle className="w-4 h-4 text-rose-600 shrink-0" />
                  <span>Không thể tải danh sách khóa học từ backend.</span>
                </div>
                <Button size="sm" variant="outline" onClick={() => refetchCourses()}>
                  <RefreshCw className="w-3.5 h-3.5 mr-1" />
                  Thử lại
                </Button>
              </div>
            ) : courses.length === 0 ? (
              <div className="p-6 bg-white rounded-xl border border-slate-200 text-center text-xs text-slate-400">
                Chưa có khóa học nào.
              </div>
            ) : (
              <div className="grid grid-cols-1 sm:grid-cols-3 gap-2.5 sm:gap-3 min-w-0">
                {courses.map((c) => {
                  const isSelected = selectedCourseId === c.id;
                  return (
                    <button
                      key={c.id}
                      type="button"
                      onClick={() => setSelectedCourseId(c.id)}
                      className={`p-3.5 rounded-xl border text-left transition-all cursor-pointer min-w-0 ${
                        isSelected
                          ? "bg-white border-primary shadow-sm ring-2 ring-primary/20"
                          : "bg-white/60 border-slate-200 hover:border-slate-300 hover:bg-white"
                      }`}
                    >
                      <div className="flex items-center justify-between mb-1.5 gap-1">
                        <Badge
                          variant="outline"
                          className={
                            c.track === "general"
                              ? "bg-emerald-50 text-emerald-700 border-emerald-200 text-[10px]"
                              : c.track === "toeic"
                              ? "bg-blue-50 text-blue-700 border-blue-200 text-[10px]"
                              : "bg-purple-50 text-purple-700 border-purple-200 text-[10px]"
                          }
                        >
                          CEFR {c.cefr}
                        </Badge>
                        <span className="text-[11px] text-slate-400 font-medium whitespace-nowrap">
                          {c.completedCount}/{c.lessonCount} bài
                        </span>
                      </div>
                      <h4 className="text-xs sm:text-sm font-bold text-slate-900 truncate">
                        {c.title}
                      </h4>
                    </button>
                  );
                })}
              </div>
            )}
          </div>

          {/* Interactive Learning Path Map */}
          <Card className="border-slate-200 shadow-sm bg-white overflow-hidden min-w-0">
            <CardContent className="p-3 sm:p-6 min-w-0">
              {!selectedCourseId ? (
                <div className="py-16 text-center text-slate-400 text-xs">
                  Vui lòng chọn một khóa học phía trên để xem các chặng bài học.
                </div>
              ) : isDetailLoading ? (
                <div className="py-20 flex flex-col items-center justify-center gap-3">
                  <RefreshCw className="w-8 h-8 text-primary animate-spin" />
                  <span className="text-sm text-slate-500">Đang tải chặng học...</span>
                </div>
              ) : detailError ? (
                <div className="py-12 px-4 text-center space-y-3">
                  <AlertCircle className="w-8 h-8 text-rose-500 mx-auto" />
                  <p className="text-sm font-semibold text-rose-800">
                    Không thể kết nối lộ trình bài học từ máy chủ.
                  </p>
                  <Button variant="outline" size="sm" onClick={() => refetchDetail()}>
                    Thử lại
                  </Button>
                </div>
              ) : courseDetail ? (
                <LearningPath
                  lessons={courseDetail.lessons}
                  courseTitle={courseDetail.course.title}
                  allowReview={isAuthenticated && hearts < 5}
                />
              ) : (
                <div className="py-12 text-center text-slate-400 text-sm">
                  Chưa có bài học nào trong lộ trình này.
                </div>
              )}
            </CardContent>
          </Card>
        </div>

        {/* Right Column: Quests or Platform Overview for Anonymous */}
        <div className="space-y-6">
          {isAuthenticated ? (
            /* Daily Quests Card for Authenticated */
            <Card className="border-slate-200 shadow-sm bg-white">
              <CardHeader className="pb-3">
                <div className="flex items-center justify-between">
                  <CardTitle className="text-base font-bold flex items-center gap-2 text-slate-900">
                    <Target className="w-5 h-5 text-amber-500" />
                    <span>Nhiệm vụ hàng ngày</span>
                  </CardTitle>
                  <Badge variant="outline" className="text-[10px] bg-amber-50 text-amber-700 border-amber-200">
                    +45 XP tối đa
                  </Badge>
                </div>
              </CardHeader>
              <CardContent className="space-y-3">
                <div className="p-3 rounded-xl bg-slate-50 border border-slate-200 flex items-center justify-between text-xs">
                  <div className="flex items-center gap-2.5">
                    <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0" />
                    <div>
                      <span className="font-semibold text-slate-800 block">Hoàn thành 1 bài Micro-learning</span>
                      <span className="text-slate-400 text-[11px]">+30 XP</span>
                    </div>
                  </div>
                  <Badge variant="success" className="text-[10px]">Đạt</Badge>
                </div>

                <div className="p-3 rounded-xl bg-slate-50 border border-slate-200 flex items-center justify-between text-xs">
                  <div className="flex items-center gap-2.5">
                    <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0" />
                    <div>
                      <span className="font-semibold text-slate-800 block">Giữ chuỗi Streak liên tục</span>
                      <span className="text-slate-400 text-[11px]">+10 XP</span>
                    </div>
                  </div>
                  <Badge variant="success" className="text-[10px]">
                    {user?.stats?.streak ?? 1} ngày
                  </Badge>
                </div>

                <div className="p-3 rounded-xl bg-slate-50 border border-slate-200 flex items-center justify-between text-xs">
                  <div className="flex items-center gap-2.5">
                    <div className="w-4 h-4 rounded-full border border-slate-300 shrink-0" />
                    <div>
                      <span className="font-semibold text-slate-800 block">Luyện phát âm với AI Speaking</span>
                      <span className="text-slate-400 text-[11px]">+15 XP</span>
                    </div>
                  </div>
                  <Link href="/coach/speaking">
                    <Button size="sm" variant="outline" className="h-6 text-[10px] px-2">
                      Luyện ngay
                    </Button>
                  </Link>
                </div>
              </CardContent>
            </Card>
          ) : (
            /* Platform Overview Card for Anonymous */
            <Card className="border-slate-200 shadow-sm bg-white">
              <CardHeader className="pb-3">
                <CardTitle className="text-base font-bold flex items-center gap-2 text-slate-900">
                  <Sparkles className="w-5 h-5 text-primary" />
                  <span>Cơ chế Game hóa KTB</span>
                </CardTitle>
              </CardHeader>
              <CardContent className="space-y-3 text-xs text-slate-600">
                <div className="p-3 rounded-xl bg-slate-50 border border-slate-200 space-y-1">
                  <div className="flex items-center gap-1.5 font-bold text-amber-700">
                    <Flame className="w-4 h-4 fill-amber-500 text-amber-500" />
                    <span>Chuỗi ngày học liên tục (Streak)</span>
                  </div>
                  <p className="text-[11px] text-slate-500 leading-relaxed">
                    Học mỗi ngày để giữ ngọn lửa phong độ. Hệ thống lưu vết chuỗi liên tục trên Redis tốc độ cao.
                  </p>
                </div>

                <div className="p-3 rounded-xl bg-slate-50 border border-slate-200 space-y-1">
                  <div className="flex items-center gap-1.5 font-bold text-rose-700">
                    <Heart className="w-4 h-4 fill-rose-500 text-rose-500" />
                    <span>5 Tim Năng Lượng & Ôn tập hồi tim</span>
                  </div>
                  <p className="text-[11px] text-slate-500 leading-relaxed">
                    Mỗi câu sai trừ 1 tim. Tim tự hồi 1 tim mỗi 30 phút hoặc hồi tức thì khi làm đúng bài ôn tập.
                  </p>
                </div>

                <div className="p-3 rounded-xl bg-slate-50 border border-slate-200 space-y-1">
                  <div className="flex items-center gap-1.5 font-bold text-blue-700">
                    <Trophy className="w-4 h-4 text-blue-600" />
                    <span>Bảng Xếp Hạng XP Đua Top Tuần</span>
                  </div>
                  <p className="text-[11px] text-slate-500 leading-relaxed">
                    Cạnh tranh vị trí Top 3 giải đấu tuần cùng học viên trên toàn hệ thống.
                  </p>
                </div>
              </CardContent>
            </Card>
          )}

          {/* AI Coach Quick Navigation */}
          <Card className="border-slate-200 shadow-sm bg-white">
            <CardHeader className="pb-3">
              <CardTitle className="text-base font-bold flex items-center gap-2 text-slate-900">
                <Sparkles className="w-5 h-5 text-primary" />
                <span>Phòng Luyện AI 1-on-1</span>
              </CardTitle>
            </CardHeader>
            <CardContent className="space-y-2.5">
              <Link
                href="/coach/speaking"
                className="p-3 rounded-xl border border-slate-200 hover:border-primary/40 hover:bg-blue-50/40 transition-colors flex items-center justify-between block group"
              >
                <div>
                  <h4 className="text-xs sm:text-sm font-semibold text-slate-900 group-hover:text-primary">
                    AI Speaking Coach (Sóng âm)
                  </h4>
                  <p className="text-[11px] text-slate-500">
                    Thu âm và nhận xét phát âm, độ trôi chảy trực tiếp
                  </p>
                </div>
                <ArrowRight className="w-4 h-4 text-slate-400 group-hover:text-primary" />
              </Link>

              <Link
                href="/coach/writing"
                className="p-3 rounded-xl border border-slate-200 hover:border-primary/40 hover:bg-blue-50/40 transition-colors flex items-center justify-between block group"
              >
                <div>
                  <h4 className="text-xs sm:text-sm font-semibold text-slate-900 group-hover:text-primary">
                    AI Writing Coach (Chấm luận)
                  </h4>
                  <p className="text-[11px] text-slate-500">
                    Phân tích ngữ pháp, từ vựng & viết lại chuẩn CEFR
                  </p>
                </div>
                <ArrowRight className="w-4 h-4 text-slate-400 group-hover:text-primary" />
              </Link>
            </CardContent>
          </Card>

          {/* Leaderboard Teaser */}
          <Card className="border-slate-200 shadow-sm bg-white">
            <CardHeader className="pb-2">
              <CardTitle className="text-base font-bold flex items-center gap-2 text-slate-900">
                <Trophy className="w-5 h-5 text-amber-500" />
                <span>Bảng Đua Top Tuần</span>
              </CardTitle>
            </CardHeader>
            <CardContent className="space-y-2">
              <p className="text-xs text-slate-500">
                {isAuthenticated ? (
                  <>
                    Bạn đang tích lũy <strong>{user?.stats?.weeklyXp ?? 0} XP</strong> tuần này.
                  </>
                ) : (
                  <>Tham gia học tập để ghi danh vào bảng xếp hạng kinh nghiệm tuần.</>
                )}
              </p>
              <Link href="/leaderboard">
                <Button variant="outline" size="sm" className="w-full text-xs mt-2">
                  Xem bảng xếp hạng đầy đủ
                </Button>
              </Link>
            </CardContent>
          </Card>
        </div>
      </div>
    </div>
  );
}

export default function DashboardPage() {
  return (
    <Suspense
      fallback={
        <div className="p-8 text-center text-muted-foreground flex items-center justify-center min-h-[400px]">
          <RefreshCw className="w-6 h-6 animate-spin mr-2" />
          <span>Đang tải lộ trình học...</span>
        </div>
      }
    >
      <DashboardContent />
    </Suspense>
  );
}
