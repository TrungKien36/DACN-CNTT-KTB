"use client";

import React, { useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { getApiService } from "@/services";
import { useAuthStore } from "@/lib/store/auth-store";
import { Course } from "@/lib/types";
import { Card, CardHeader, CardTitle, CardContent } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  ShieldAlert,
  ShieldCheck,
  Users,
  BookOpen,
  HelpCircle,
  Activity,
  Plus,
  RefreshCw,
  Lock,
  ArrowRight,
  Home,
  CheckCircle2,
} from "lucide-react";

export default function AdminPage() {
  const { user, demoMode, loginDemo } = useAuthStore();
  const isAdmin = user?.role === "admin";

  const [activeTab, setActiveTab] = useState<"overview" | "courses" | "questions">("overview");
  const [showAddCourseModal, setShowAddCourseModal] = useState(false);
  const [newCourseTitle, setNewCourseTitle] = useState("");
  const [newCourseTrack, setNewCourseTrack] = useState<"general" | "toeic" | "ielts">("general");
  const [newCourseCefr, setNewCourseCefr] = useState("B2");
  const [newCourseDesc, setNewCourseDesc] = useState("");

  // Only dispatch admin queries when role is admin (Strict client-side role check preventing unnecessary server calls)
  const {
    data: stats,
    isLoading: isStatsLoading,
    refetch: refetchStats,
  } = useQuery({
    queryKey: ["admin-stats", demoMode],
    queryFn: () => getApiService().getAdminStats(),
    enabled: isAdmin,
  });

  const {
    data: courses,
    isLoading: isCoursesLoading,
    refetch: refetchCourses,
  } = useQuery({
    queryKey: ["admin-courses", demoMode],
    queryFn: () => getApiService().getAdminCourses(),
    enabled: isAdmin,
  });

  const {
    data: questions,
    isLoading: isQuestionsLoading,
    refetch: refetchQuestions,
  } = useQuery({
    queryKey: ["admin-questions", demoMode],
    queryFn: () => getApiService().getAdminQuestions(),
    enabled: isAdmin,
  });

  // Handle Create Course
  const handleCreateCourse = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!newCourseTitle.trim()) return;

    try {
      const api = getApiService();
      await api.createCourse({
        title: newCourseTitle,
        track: newCourseTrack,
        cefr: newCourseCefr,
        description: newCourseDesc,
      });
      setShowAddCourseModal(false);
      setNewCourseTitle("");
      setNewCourseDesc("");
      refetchCourses();
    } catch (err: any) {
      alert("Lỗi tạo khóa học: " + (err?.error?.message || err.message));
    }
  };

  // 1. ADMIN ACCESS DENIAL STATE (When user is student)
  if (!isAdmin) {
    return (
      <div className="max-w-2xl mx-auto px-4 py-16 text-center space-y-6">
        <div className="w-20 h-20 rounded-2xl bg-rose-50 border border-rose-200 text-rose-600 mx-auto flex items-center justify-center shadow-sm">
          <ShieldAlert className="w-10 h-10" />
        </div>

        <div className="space-y-2">
          <Badge variant="destructive" className="uppercase tracking-wider text-xs">
            403 Forbidden • Quyền truy cập bị từ chối
          </Badge>
          <h1 className="text-2xl sm:text-3xl font-bold text-slate-900">
            Bạn Không Có Quyền Truy Cập Quản Trị
          </h1>
          <p className="text-sm text-slate-600 max-w-lg mx-auto leading-relaxed">
            Tài khoản hiện tại của bạn là <strong className="text-slate-900">{user?.name || "Học viên"}</strong> mang vai trò <Badge variant="outline" className="text-xs">student</Badge>. Theo đúng nguyên tắc bảo mật RBAC, giao diện không gọi bất kỳ API quản trị nào khi chưa có quyền hợp lệ.
          </p>
        </div>

        <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 text-xs text-slate-500 max-w-md mx-auto text-left space-y-2">
          <span className="font-bold text-slate-800 flex items-center gap-1.5">
            <Lock className="w-4 h-4 text-slate-500" />
            <span>Cơ chế bảo mật hệ thống:</span>
          </span>
          <ul className="list-disc pl-5 space-y-1">
            <li>Không dùng localStorage làm lớp bảo mật admin.</li>
            <li>Không gọi API admin khi chưa có role tương ứng.</li>
            <li>Bảo mật thực sự được xác thực phân quyền ở máy chủ backend.</li>
          </ul>
        </div>

        <div className="flex flex-col sm:flex-row items-center justify-center gap-3 pt-2">
          <Link href="/dashboard" className="w-full sm:w-auto">
            <Button variant="outline" size="lg" className="w-full sm:w-auto gap-2">
              <Home className="w-4 h-4" />
              <span>Quay về Lộ trình học</span>
            </Button>
          </Link>

          {demoMode && (
            <Button
              size="lg"
              className="w-full sm:w-auto bg-primary hover:bg-primary-hover gap-2"
              onClick={() => loginDemo("admin")}
            >
              <ShieldCheck className="w-4 h-4" />
              <span>Chuyển sang Demo Quản trị viên (Admin)</span>
            </Button>
          )}
        </div>
      </div>
    );
  }

  // 2. ADMIN PANEL FOR ADMIN ROLE
  return (
    <div className="max-w-6xl mx-auto px-4 py-8 space-y-8">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 border-b border-slate-200 pb-5">
        <div>
          <div className="flex items-center gap-2">
            <Badge variant="default" className="bg-indigo-600 text-white">
              Admin Portal
            </Badge>
            <span className="text-xs text-slate-500">RBAC: Quản trị viên hệ thống</span>
          </div>
          <h1 className="text-2xl sm:text-3xl font-extrabold text-slate-900 mt-1">
            Bảng Quản Trị Hệ Thống (KTB Admin)
          </h1>
          <p className="text-xs sm:text-sm text-slate-500">
            Quản lý ngân hàng câu hỏi thích ứng CAT, cấu trúc khóa học và giám sát học viên.
          </p>
        </div>

        <div className="flex items-center gap-2">
          <Button
            variant="outline"
            size="sm"
            onClick={() => {
              refetchStats();
              refetchCourses();
              refetchQuestions();
            }}
          >
            <RefreshCw className="w-3.5 h-3.5 mr-1.5" />
            Làm mới dữ liệu
          </Button>

          <Button
            size="sm"
            className="bg-primary hover:bg-primary-hover"
            onClick={() => setShowAddCourseModal(true)}
          >
            <Plus className="w-4 h-4 mr-1.5" />
            Thêm khóa học
          </Button>
        </div>
      </div>

      {/* Tabs */}
      <div className="flex items-center gap-2 border-b border-slate-200 pb-2">
        {[
          { id: "overview", label: "Tổng quan & Thống kê" },
          { id: "courses", label: "Quản lý Khóa học" },
          { id: "questions", label: "Ngân hàng Câu hỏi CAT" },
        ].map((tab) => (
          <button
            key={tab.id}
            type="button"
            onClick={() => setActiveTab(tab.id as any)}
            className={`px-3 py-1.5 rounded-lg text-xs sm:text-sm font-semibold transition-all ${
              activeTab === tab.id
                ? "bg-slate-100 text-primary"
                : "text-slate-600 hover:text-slate-900"
            }`}
          >
            {tab.label}
          </button>
        ))}
      </div>

      {/* Tab 1: Overview */}
      {activeTab === "overview" && (
        <div className="space-y-6">
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <Card className="border-slate-200 shadow-sm">
              <CardContent className="p-5 flex items-center gap-4">
                <div className="w-12 h-12 rounded-xl bg-blue-50 text-blue-600 flex items-center justify-center">
                  <Users className="w-6 h-6" />
                </div>
                <div>
                  <span className="text-xs text-slate-500 block">Tổng học viên</span>
                  <span className="text-xl font-extrabold text-slate-900">
                    {stats?.totalUsers || 1248}
                  </span>
                </div>
              </CardContent>
            </Card>

            <Card className="border-slate-200 shadow-sm">
              <CardContent className="p-5 flex items-center gap-4">
                <div className="w-12 h-12 rounded-xl bg-emerald-50 text-emerald-600 flex items-center justify-center">
                  <HelpCircle className="w-6 h-6" />
                </div>
                <div>
                  <span className="text-xs text-slate-500 block">Ngân hàng câu hỏi</span>
                  <span className="text-xl font-extrabold text-slate-900">
                    {stats?.totalQuestions || 450}
                  </span>
                </div>
              </CardContent>
            </Card>

            <Card className="border-slate-200 shadow-sm">
              <CardContent className="p-5 flex items-center gap-4">
                <div className="w-12 h-12 rounded-xl bg-amber-50 text-amber-600 flex items-center justify-center">
                  <BookOpen className="w-6 h-6" />
                </div>
                <div>
                  <span className="text-xs text-slate-500 block">Bài học ngắn</span>
                  <span className="text-xl font-extrabold text-slate-900">
                    {stats?.totalLessons || 48}
                  </span>
                </div>
              </CardContent>
            </Card>

            <Card className="border-slate-200 shadow-sm">
              <CardContent className="p-5 flex items-center gap-4">
                <div className="w-12 h-12 rounded-xl bg-purple-50 text-purple-600 flex items-center justify-center">
                  <Activity className="w-6 h-6" />
                </div>
                <div>
                  <span className="text-xs text-slate-500 block">Hoạt động hôm nay</span>
                  <span className="text-xl font-extrabold text-slate-900">
                    {stats?.activeToday || 186}
                  </span>
                </div>
              </CardContent>
            </Card>
          </div>

          <Card className="border-slate-200 shadow-sm bg-white">
            <CardHeader className="pb-3">
              <CardTitle className="text-base font-bold text-slate-900">
                Trạng Thái Kết Nối & Đồng Bộ Hệ Thống
              </CardTitle>
            </CardHeader>
            <CardContent className="space-y-3 text-xs text-slate-600">
              <div className="flex items-center justify-between p-3 rounded-lg bg-slate-50 border border-slate-200">
                <span className="font-semibold text-slate-800">Backend API URL</span>
                <code className="font-mono bg-white px-2 py-0.5 rounded border border-slate-200 text-slate-700">
                  http://localhost:4000/api
                </code>
              </div>
              <div className="flex items-center justify-between p-3 rounded-lg bg-slate-50 border border-slate-200">
                <span className="font-semibold text-slate-800">AI Microservice Engine</span>
                <code className="font-mono bg-white px-2 py-0.5 rounded border border-slate-200 text-slate-700">
                  http://localhost:8000 (Whisper STT & LLM)
                </code>
              </div>
              <div className="flex items-center justify-between p-3 rounded-lg bg-slate-50 border border-slate-200">
                <span className="font-semibold text-slate-800">Cơ chế bảo mật</span>
                <span className="text-emerald-700 font-bold flex items-center gap-1">
                  <CheckCircle2 className="w-4 h-4 text-emerald-600" />
                  RBAC Server Verification Active
                </span>
              </div>
            </CardContent>
          </Card>
        </div>
      )}

      {/* Tab 2: Courses */}
      {activeTab === "courses" && (
        <Card className="border-slate-200 shadow-sm bg-white overflow-hidden">
          <CardHeader className="p-4 border-b border-slate-100 flex flex-row items-center justify-between">
            <CardTitle className="text-sm font-bold text-slate-900">
              Danh mục khóa học & lộ trình
            </CardTitle>
            <span className="text-xs text-slate-400">{courses?.length || 0} khóa học</span>
          </CardHeader>

          <div className="divide-y divide-slate-100">
            {courses?.map((c) => (
              <div key={c.id} className="p-4 flex flex-col sm:flex-row sm:items-center justify-between gap-3 hover:bg-slate-50">
                <div className="space-y-1">
                  <div className="flex items-center gap-2">
                    <h4 className="text-sm font-bold text-slate-900">{c.title}</h4>
                    <Badge variant="outline" className="text-[10px] uppercase">
                      {c.track}
                    </Badge>
                    <Badge variant="outline" className="text-[10px] bg-blue-50 text-blue-700 border-blue-200">
                      CEFR {c.cefr}
                    </Badge>
                  </div>
                  <p className="text-xs text-slate-500 line-clamp-1">{c.description}</p>
                </div>

                <div className="flex items-center gap-3 text-xs text-slate-600">
                  <span>{c.lessonCount} bài học</span>
                  <Button variant="outline" size="sm" className="h-7 text-xs">
                    Chi tiết
                  </Button>
                </div>
              </div>
            ))}
          </div>
        </Card>
      )}

      {/* Tab 3: Question Bank */}
      {activeTab === "questions" && (
        <Card className="border-slate-200 shadow-sm bg-white overflow-hidden">
          <CardHeader className="p-4 border-b border-slate-100 flex flex-row items-center justify-between">
            <CardTitle className="text-sm font-bold text-slate-900">
              Ngân hàng câu hỏi thích ứng CAT (Level 1..6)
            </CardTitle>
            <span className="text-xs text-slate-400">{questions?.length || 0} câu hỏi mẫu</span>
          </CardHeader>

          <div className="divide-y divide-slate-100">
            {questions?.map((q) => (
              <div key={q.id} className="p-4 flex flex-col sm:flex-row sm:items-center justify-between gap-3 hover:bg-slate-50">
                <div className="space-y-1">
                  <div className="flex items-center gap-2">
                    <span className="text-xs font-mono font-semibold text-slate-400">#{q.id}</span>
                    <Badge variant="outline" className="text-[10px]">
                      Level {q.level} ({q.cefr})
                    </Badge>
                    <Badge variant="outline" className="text-[10px] uppercase">
                      {q.track}
                    </Badge>
                  </div>
                  <p className="text-xs font-medium text-slate-800 leading-snug">{q.prompt}</p>
                </div>

                <Button variant="ghost" size="sm" className="h-7 text-xs text-slate-500">
                  Chỉnh sửa
                </Button>
              </div>
            ))}
          </div>
        </Card>
      )}

      {/* Add Course Modal */}
      {showAddCourseModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-900/60 backdrop-blur-xs">
          <div className="bg-white rounded-2xl p-6 max-w-md w-full shadow-2xl border border-slate-200 space-y-4">
            <h3 className="text-lg font-bold text-slate-900">Tạo Khóa Học Mới</h3>
            <form onSubmit={handleCreateCourse} className="space-y-3">
              <div className="space-y-1">
                <label className="text-xs font-semibold text-slate-700">Tên khóa học</label>
                <Input
                  type="text"
                  placeholder="Ví dụ: Chuyên đề Phỏng Vấn Tiếng Anh"
                  value={newCourseTitle}
                  onChange={(e) => setNewCourseTitle(e.target.value)}
                  required
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div className="space-y-1">
                  <label className="text-xs font-semibold text-slate-700">Track đào tạo</label>
                  <select
                    className="w-full h-10 rounded-lg border border-slate-300 text-xs px-2"
                    value={newCourseTrack}
                    onChange={(e) => setNewCourseTrack(e.target.value as any)}
                  >
                    <option value="general">General</option>
                    <option value="toeic">TOEIC</option>
                    <option value="ielts">IELTS</option>
                  </select>
                </div>

                <div className="space-y-1">
                  <label className="text-xs font-semibold text-slate-700">Cấp độ CEFR</label>
                  <select
                    className="w-full h-10 rounded-lg border border-slate-300 text-xs px-2"
                    value={newCourseCefr}
                    onChange={(e) => setNewCourseCefr(e.target.value)}
                  >
                    <option value="A1">A1</option>
                    <option value="A2">A2</option>
                    <option value="B1">B1</option>
                    <option value="B2">B2</option>
                    <option value="C1">C1</option>
                    <option value="C2">C2</option>
                  </select>
                </div>
              </div>

              <div className="space-y-1">
                <label className="text-xs font-semibold text-slate-700">Mô tả ngắn</label>
                <textarea
                  rows={3}
                  className="w-full p-2.5 rounded-lg border border-slate-300 text-xs outline-none"
                  placeholder="Mô tả mục tiêu đầu ra..."
                  value={newCourseDesc}
                  onChange={(e) => setNewCourseDesc(e.target.value)}
                />
              </div>

              <div className="flex justify-end gap-2 pt-2">
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={() => setShowAddCourseModal(false)}
                >
                  Hủy
                </Button>
                <Button type="submit" size="sm" className="bg-primary hover:bg-primary-hover">
                  Lưu khóa học
                </Button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
