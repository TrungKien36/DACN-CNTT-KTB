"use client";

import React, { useState, useEffect, Suspense } from "react";
import Link from "next/link";
import { useSearchParams } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { getApiService } from "@/services";
import { useAuthStore } from "@/lib/store/auth-store";
import { Course, Question } from "@/lib/types";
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
  Trash2,
  Edit2,
  AlertCircle,
  X,
  FileCheck,
} from "lucide-react";

function AdminContent() {
  const { user, demoMode, setDemoMode, loginDemo } = useAuthStore();
  const searchParams = useSearchParams();
  const isDemoAdminParam = searchParams?.get("demo") === "admin";

  useEffect(() => {
    if (isDemoAdminParam && (!demoMode || user?.role !== "admin")) {
      setDemoMode(true);
      loginDemo("admin");
    }
  }, [isDemoAdminParam, demoMode, user?.role, setDemoMode, loginDemo]);

  const isAdmin = user?.role === "admin";

  const [activeTab, setActiveTab] = useState<"overview" | "courses" | "questions">("overview");
  const [actionError, setActionError] = useState<string | null>(null);
  const [actionSuccess, setActionSuccess] = useState<string | null>(null);

  // Course Modal state
  const [showCourseModal, setShowCourseModal] = useState(false);
  const [editingCourseId, setEditingCourseId] = useState<string | null>(null);
  const [courseTitle, setCourseTitle] = useState("");
  const [courseTrack, setCourseTrack] = useState<"general" | "toeic" | "ielts">("general");
  const [courseCefr, setCourseCefr] = useState("B2");
  const [courseDesc, setCourseDesc] = useState("");

  // Question Modal state
  const [showQuestionModal, setShowQuestionModal] = useState(false);
  const [editingQuestionId, setEditingQuestionId] = useState<string | null>(null);
  const [questionType, setQuestionType] = useState<"mcq" | "fill" | "order" | "matching" | "listening">("mcq");
  const [questionLevel, setQuestionLevel] = useState<number>(3);
  const [questionPrompt, setQuestionPrompt] = useState("");
  const [questionOptions, setQuestionOptions] = useState("");
  const [questionTokens, setQuestionTokens] = useState("");
  const [questionPairs, setQuestionPairs] = useState("");
  const [questionAudioText, setQuestionAudioText] = useState("");
  const [questionAnswer, setQuestionAnswer] = useState("");
  const [questionExplanation, setQuestionExplanation] = useState("");
  const [questionPlacement, setQuestionPlacement] = useState(false);

  // Queries only dispatched when role is admin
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

  // Course handlers
  const handleOpenAddCourse = () => {
    setEditingCourseId(null);
    setCourseTitle("");
    setCourseTrack("general");
    setCourseCefr("B1");
    setCourseDesc("");
    setActionError(null);
    setShowCourseModal(true);
  };

  const handleOpenEditCourse = (c: Course) => {
    setEditingCourseId(c.id);
    setCourseTitle(c.title);
    setCourseTrack(c.track);
    setCourseCefr(c.cefr);
    setCourseDesc(c.description || "");
    setActionError(null);
    setShowCourseModal(true);
  };

  const handleSaveCourse = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!courseTitle.trim()) return;
    setActionError(null);
    try {
      const api = getApiService();
      if (editingCourseId) {
        await api.updateCourse(editingCourseId, {
          title: courseTitle.trim(),
          track: courseTrack,
          cefr: courseCefr,
          description: courseDesc.trim(),
        });
        setActionSuccess("Cập nhật khóa học thành công!");
      } else {
        await api.createCourse({
          title: courseTitle.trim(),
          track: courseTrack,
          cefr: courseCefr,
          description: courseDesc.trim(),
        });
        setActionSuccess("Tạo khóa học mới thành công!");
      }
      setShowCourseModal(false);
      refetchCourses();
      refetchStats();
      setTimeout(() => setActionSuccess(null), 3000);
    } catch (err: any) {
      setActionError(err?.error?.message || err?.message || "Lưu khóa học thất bại.");
    }
  };

  const handleDeleteCourse = async (id: string) => {
    if (!confirm("Bạn có chắc chắn muốn xóa khóa học này?")) return;
    setActionError(null);
    try {
      const api = getApiService();
      await api.deleteCourse(id);
      setActionSuccess("Đã xóa khóa học.");
      refetchCourses();
      refetchStats();
      setTimeout(() => setActionSuccess(null), 3000);
    } catch (err: any) {
      setActionError(err?.error?.message || err?.message || "Xóa khóa học thất bại.");
    }
  };

  // Question handlers
  const handleOpenAddQuestion = () => {
    setEditingQuestionId(null);
    setQuestionType("mcq");
    setQuestionLevel(3);
    setQuestionPrompt("");
    setQuestionOptions("Option A, Option B, Option C, Option D");
    setQuestionTokens("");
    setQuestionPairs("");
    setQuestionAudioText("");
    setQuestionAnswer("Option A");
    setQuestionExplanation("Giải thích lý do chọn phương án...");
    setQuestionPlacement(true);
    setActionError(null);
    setShowQuestionModal(true);
  };

  const handleOpenEditQuestion = (q: any) => {
    setEditingQuestionId(q.id);
    setQuestionType(q.type || "mcq");
    setQuestionLevel(q.level || 3);
    setQuestionPrompt(q.prompt || "");
    setQuestionOptions(Array.isArray(q.options) ? q.options.join(", ") : "");
    setQuestionTokens(Array.isArray(q.tokens) ? q.tokens.join(", ") : "");
    setQuestionPairs(
      q.pairs ? (typeof q.pairs === "string" ? q.pairs : JSON.stringify(q.pairs)) : ""
    );
    setQuestionAudioText(q.audioText || "");
    setQuestionAnswer(typeof q.answer === "string" ? q.answer : JSON.stringify(q.answer || ""));
    setQuestionExplanation(q.explanation || "");
    setQuestionPlacement(!!q.placement);
    setActionError(null);
    setShowQuestionModal(true);
  };

  const handleSaveQuestion = async (e: React.FormEvent) => {
    e.preventDefault();
    setActionError(null);

    if (!questionPrompt.trim()) {
      setActionError("Nội dung câu hỏi (Prompt) không được để trống.");
      return;
    }
    if (!questionExplanation.trim()) {
      setActionError("Giải thích chi tiết (Explanation) không được để trống.");
      return;
    }

    const payload: any = {
      type: questionType,
      level: Number(questionLevel),
      prompt: questionPrompt.trim(),
      explanation: questionExplanation.trim(),
      placement: questionPlacement,
    };

    // Type-specific parsing and validation
    if (questionType === "mcq") {
      const parsedOptions = questionOptions.split(",").map((s) => s.trim()).filter(Boolean);
      if (parsedOptions.length < 2) {
        setActionError("Câu hỏi trắc nghiệm cần tối thiểu 2 phương án lựa chọn phân cách bởi dấu phẩy.");
        return;
      }
      const ans = questionAnswer.trim();
      if (!ans) {
        setActionError("Vui lòng nhập đáp án chuẩn cho câu hỏi.");
        return;
      }
      if (!parsedOptions.includes(ans)) {
        setActionError(`Đáp án chuẩn "${ans}" phải trùng khớp với một trong các lựa chọn đã nhập (${parsedOptions.join(", ")}).`);
        return;
      }
      payload.options = parsedOptions;
      payload.answer = ans;
    } else if (questionType === "order") {
      const parsedTokens = questionTokens.split(",").map((s) => s.trim()).filter(Boolean);
      if (parsedTokens.length < 2) {
        setActionError("Dạng sắp xếp câu cần tối thiểu 2 từ vựng (tokens) phân cách bởi dấu phẩy.");
        return;
      }
      payload.tokens = parsedTokens;
      payload.answer = questionAnswer.trim() || parsedTokens.join(" ");
    } else if (questionType === "matching") {
      // Must validate JSON object for pairs and answer
      if (!questionPairs.trim()) {
        setActionError("Vui lòng nhập các cặp từ nối (Pairs) dạng JSON Object.");
        return;
      }
      let parsedPairsObj: Record<string, string>;
      try {
        parsedPairsObj = JSON.parse(questionPairs);
        if (typeof parsedPairsObj !== "object" || Array.isArray(parsedPairsObj) || parsedPairsObj === null) {
          throw new Error();
        }
        if (Object.keys(parsedPairsObj).length === 0) {
          setActionError("Cặp từ nối (Pairs) cần có ít nhất 1 cặp key-value.");
          return;
        }
      } catch {
        setActionError('Định dạng Cặp từ nối (Pairs) không hợp lệ. Phải là JSON Object, ví dụ: {"Colleague": "Đồng nghiệp", "Deadline": "Hạn chót"}');
        return;
      }

      let parsedAnswerObj: Record<string, string>;
      if (!questionAnswer.trim()) {
        parsedAnswerObj = parsedPairsObj;
      } else {
        try {
          parsedAnswerObj = JSON.parse(questionAnswer);
          if (typeof parsedAnswerObj !== "object" || Array.isArray(parsedAnswerObj) || parsedAnswerObj === null) {
            throw new Error();
          }
        } catch {
          setActionError('Đáp án cho câu hỏi Matching phải là đối tượng JSON map các cặp từ tương ứng, ví dụ: {"Colleague": "Đồng nghiệp"}');
          return;
        }
      }

      payload.pairs = parsedPairsObj;
      payload.answer = parsedAnswerObj; // Crucial: submit object map, not string!
    } else if (questionType === "listening") {
      if (!questionAudioText.trim()) {
        setActionError("Câu hỏi nghe cần có đoạn văn bản phát âm (Audio Text).");
        return;
      }
      if (!questionAnswer.trim()) {
        setActionError("Vui lòng nhập từ khóa cần điền của câu hỏi nghe.");
        return;
      }
      payload.audioText = questionAudioText.trim();
      payload.answer = questionAnswer.trim();
      if (questionOptions.trim()) {
        payload.options = questionOptions.split(",").map((s) => s.trim()).filter(Boolean);
      }
    } else if (questionType === "fill") {
      if (!questionAnswer.trim()) {
        setActionError("Vui lòng nhập từ cần điền.");
        return;
      }
      payload.answer = questionAnswer.trim();
      if (questionOptions.trim()) {
        payload.options = questionOptions.split(",").map((s) => s.trim()).filter(Boolean);
      }
    }

    try {
      const api = getApiService();
      if (editingQuestionId) {
        await api.updateQuestion(editingQuestionId, payload);
        setActionSuccess("Cập nhật câu hỏi thành công!");
      } else {
        await api.createQuestion(payload);
        setActionSuccess("Tạo câu hỏi mới thành công!");
      }
      setShowQuestionModal(false);
      refetchQuestions();
      refetchStats();
      setTimeout(() => setActionSuccess(null), 3000);
    } catch (err: any) {
      setActionError(err?.error?.message || err?.message || "Lưu câu hỏi thất bại.");
    }
  };

  const handleDeleteQuestion = async (id: string) => {
    if (!confirm("Bạn có chắc muốn xóa câu hỏi này?")) return;
    setActionError(null);
    try {
      const api = getApiService();
      await api.deleteQuestion(id);
      setActionSuccess("Đã xóa câu hỏi.");
      refetchQuestions();
      refetchStats();
      setTimeout(() => setActionSuccess(null), 3000);
    } catch (err: any) {
      // Backend error code 409 QUESTION_IN_USE handled gracefully
      const msg =
        err?.error?.code === "QUESTION_IN_USE"
          ? "Không thể xóa: Câu hỏi đã được sử dụng trong bài kiểm tra lịch sử của học viên."
          : err?.error?.message || err?.message || "Xóa câu hỏi thất bại.";
      setActionError(msg);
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
          <Badge variant="destructive" className="uppercase tracking-wider text-xs px-3 py-1">
            403 Forbidden - Quyền Truy Cập Bị Từ Chối
          </Badge>
          <h1 className="text-2xl sm:text-3xl font-extrabold text-slate-900 tracking-tight">
            Khu Vực Dành Riêng Cho Quản Trị Viên (Admin)
          </h1>
          <p className="text-xs sm:text-sm text-slate-600 max-w-md mx-auto leading-relaxed">
            Tài khoản hiện tại của bạn là <strong>{user?.role || "Khách / Học viên"}</strong>.
            Hệ thống tuân thủ chặt chẽ nguyên tắc bảo mật: Không phát lệnh gọi API quản trị khi vai trò chưa phải là Admin.
          </p>
        </div>

        <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 text-xs text-slate-500 max-w-md mx-auto text-left space-y-1.5">
          <span className="font-semibold text-slate-700 block">Quy chuẩn bảo mật RBAC:</span>
          <p>• Phân quyền thực sự tại Server thông qua Bearer JWT token.</p>
          <p>• Trình duyệt chặn hoàn toàn các request nhạy cảm khi role !== &quot;admin&quot;.</p>
        </div>

        <div className="flex flex-wrap items-center justify-center gap-3 pt-4">
          <Link href="/dashboard">
            <Button variant="outline" className="gap-2">
              <Home className="w-4 h-4" />
              <span>Về Lộ trình học</span>
            </Button>
          </Link>
          <Button
            variant="default"
            className="bg-amber-600 hover:bg-amber-700 gap-2"
            onClick={() => loginDemo("admin")}
          >
            <ShieldCheck className="w-4 h-4" />
            <span>Thử Đăng nhập vai trò Admin (Demo)</span>
          </Button>
        </div>
      </div>
    );
  }

  // 2. ADMIN DASHBOARD (When user is admin)
  return (
    <div className="max-w-7xl mx-auto px-4 py-8 space-y-8">
      {/* Header */}
      <div className="flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4 border-b border-slate-200 pb-5">
        <div className="space-y-1">
          <div className="flex items-center gap-2">
            <Badge variant="default" className="bg-primary text-xs">
              Admin Portal
            </Badge>
            <span className="text-xs text-slate-400">Hệ thống KTB Core RBAC</span>
          </div>
          <h1 className="text-2xl sm:text-3xl font-extrabold text-slate-900">
            Bảng Quản Trị & Vận Hành Khóa Học
          </h1>
          <p className="text-xs sm:text-sm text-slate-500">
            Giám sát số liệu, quản lý ngân hàng câu hỏi thích ứng CAT và lộ trình đào tạo TOEIC/IELTS.
          </p>
        </div>

        <div className="flex items-center gap-2">
          {activeTab === "courses" && (
            <Button
              size="sm"
              onClick={handleOpenAddCourse}
              className="bg-primary hover:bg-primary-hover gap-1.5"
            >
              <Plus className="w-4 h-4" />
              <span>Thêm Khóa Học</span>
            </Button>
          )}

          {activeTab === "questions" && (
            <Button
              size="sm"
              onClick={handleOpenAddQuestion}
              className="bg-primary hover:bg-primary-hover gap-1.5"
            >
              <Plus className="w-4 h-4" />
              <span>Thêm Câu Hỏi</span>
            </Button>
          )}

          <Button
            variant="outline"
            size="sm"
            onClick={() => {
              refetchStats();
              refetchCourses();
              refetchQuestions();
            }}
            className="gap-1.5"
          >
            <RefreshCw className="w-3.5 h-3.5" />
            <span>Đồng bộ</span>
          </Button>
        </div>
      </div>

      {/* Global Alerts */}
      {actionError && (
        <div className="p-4 rounded-xl bg-rose-50 border border-rose-200 text-rose-800 text-xs flex items-start justify-between gap-2">
          <div className="flex items-center gap-2">
            <AlertCircle className="w-4 h-4 text-rose-600 shrink-0" />
            <span>{actionError}</span>
          </div>
          <button onClick={() => setActionError(null)} className="text-rose-500 hover:text-rose-800">
            <X className="w-4 h-4" />
          </button>
        </div>
      )}

      {actionSuccess && (
        <div className="p-4 rounded-xl bg-emerald-50 border border-emerald-200 text-emerald-800 text-xs flex items-center gap-2">
          <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0" />
          <span>{actionSuccess}</span>
        </div>
      )}

      {/* Admin Tabs */}
      <div className="flex items-center gap-2 border-b border-slate-200">
        {[
          { id: "overview", label: "Tổng quan & Thống kê" },
          { id: "courses", label: `Khóa học (${courses?.length || 0})` },
          { id: "questions", label: `Ngân hàng câu hỏi (${questions?.length || 0})` },
        ].map((tab) => (
          <button
            key={tab.id}
            type="button"
            onClick={() => {
              setActiveTab(tab.id as any);
              setActionError(null);
            }}
            className={`pb-3 px-2 text-sm font-semibold transition-all border-b-2 cursor-pointer ${
              activeTab === tab.id
                ? "border-primary text-primary"
                : "border-transparent text-slate-500 hover:text-slate-900"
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
                  <span className="text-xs text-slate-500 block">Tổng người dùng (users)</span>
                  <span className="text-xl font-extrabold text-slate-900">
                    {stats?.users ?? 0}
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
                  <span className="text-xs text-slate-500 block">Tổng khóa học (courses)</span>
                  <span className="text-xl font-extrabold text-slate-900">
                    {stats?.courses ?? 0}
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
                  <span className="text-xs text-slate-500 block">Ngân hàng câu hỏi (questions)</span>
                  <span className="text-xl font-extrabold text-slate-900">
                    {stats?.questions ?? 0}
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
                  <span className="text-xs text-slate-500 block">Lượt học hoàn thành (completed)</span>
                  <span className="text-xl font-extrabold text-slate-900">
                    {stats?.completedLessons ?? 0}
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
                <span className="font-semibold text-slate-800">Admin RBAC Authentication</span>
                <span className="text-emerald-700 font-bold flex items-center gap-1">
                  <CheckCircle2 className="w-4 h-4 text-emerald-600" />
                  Đã xác thực quyền Quản trị viên (Bearer Token)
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
              Danh mục khóa học & lộ trình ({courses?.length || 0})
            </CardTitle>
            <Button size="sm" onClick={handleOpenAddCourse} className="h-8 text-xs gap-1">
              <Plus className="w-3.5 h-3.5" />
              Thêm khóa học
            </Button>
          </CardHeader>

          <div className="divide-y divide-slate-100">
            {courses && courses.length > 0 ? (
              courses.map((c) => (
                <div
                  key={c.id}
                  className="p-4 flex flex-col sm:flex-row sm:items-center justify-between gap-3 hover:bg-slate-50"
                >
                  <div className="space-y-1 min-w-0">
                    <div className="flex items-center gap-2 flex-wrap">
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

                  <div className="flex items-center gap-2 text-xs text-slate-600 shrink-0">
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => handleOpenEditCourse(c)}
                      className="h-8 text-xs gap-1"
                    >
                      <Edit2 className="w-3 h-3" />
                      Sửa
                    </Button>
                    <Button
                      variant="ghost"
                      size="sm"
                      onClick={() => handleDeleteCourse(c.id)}
                      className="h-8 text-xs text-rose-600 hover:bg-rose-50 gap-1"
                    >
                      <Trash2 className="w-3 h-3" />
                      Xóa
                    </Button>
                  </div>
                </div>
              ))
            ) : (
              <div className="p-8 text-center text-xs text-slate-400">
                Chưa có khóa học nào được khởi tạo.
              </div>
            )}
          </div>
        </Card>
      )}

      {/* Tab 3: Question Bank */}
      {activeTab === "questions" && (
        <Card className="border-slate-200 shadow-sm bg-white overflow-hidden">
          <CardHeader className="p-4 border-b border-slate-100 flex flex-row items-center justify-between">
            <CardTitle className="text-sm font-bold text-slate-900">
              Ngân hàng câu hỏi thích ứng CAT ({questions?.length || 0})
            </CardTitle>
            <Button size="sm" onClick={handleOpenAddQuestion} className="h-8 text-xs gap-1">
              <Plus className="w-3.5 h-3.5" />
              Thêm câu hỏi
            </Button>
          </CardHeader>

          <div className="divide-y divide-slate-100">
            {questions && questions.length > 0 ? (
              questions.map((q) => (
                <div
                  key={q.id}
                  className="p-4 flex flex-col sm:flex-row sm:items-center justify-between gap-3 hover:bg-slate-50"
                >
                  <div className="space-y-1 min-w-0">
                    <div className="flex items-center gap-2 flex-wrap">
                      <span className="text-xs font-mono font-semibold text-slate-400">#{q.id}</span>
                      <Badge variant="outline" className="text-[10px]">
                        Level {q.level || 3}
                      </Badge>
                      <Badge variant="outline" className="text-[10px] uppercase bg-slate-100">
                        {q.type}
                      </Badge>
                      {q.placement && (
                        <Badge variant="default" className="text-[10px] bg-emerald-600">
                          CAT Placement
                        </Badge>
                      )}
                    </div>
                    <p className="text-xs font-medium text-slate-800 leading-snug">{q.prompt}</p>
                    {q.explanation && (
                      <p className="text-[11px] text-slate-400 italic line-clamp-1">
                        💡 {q.explanation}
                      </p>
                    )}
                  </div>

                  <div className="flex items-center gap-2 text-xs text-slate-600 shrink-0">
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => handleOpenEditQuestion(q)}
                      className="h-8 text-xs gap-1"
                    >
                      <Edit2 className="w-3 h-3" />
                      Sửa
                    </Button>
                    <Button
                      variant="ghost"
                      size="sm"
                      onClick={() => handleDeleteQuestion(q.id)}
                      className="h-8 text-xs text-rose-600 hover:bg-rose-50 gap-1"
                    >
                      <Trash2 className="w-3 h-3" />
                      Xóa
                    </Button>
                  </div>
                </div>
              ))
            ) : (
              <div className="p-8 text-center text-xs text-slate-400">
                Chưa có câu hỏi nào trong ngân hàng.
              </div>
            )}
          </div>
        </Card>
      )}

      {/* Add / Edit Course Modal */}
      {showCourseModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-900/60 backdrop-blur-xs">
          <div className="bg-white rounded-2xl p-6 max-w-md w-full shadow-2xl border border-slate-200 space-y-4">
            <h3 className="text-lg font-bold text-slate-900">
              {editingCourseId ? "Chỉnh Sửa Khóa Học" : "Tạo Khóa Học Mới"}
            </h3>
            <form onSubmit={handleSaveCourse} className="space-y-3">
              <div className="space-y-1">
                <label className="text-xs font-semibold text-slate-700">Tên khóa học</label>
                <Input
                  type="text"
                  placeholder="Ví dụ: Chuyên đề Phỏng Vấn Tiếng Anh"
                  value={courseTitle}
                  onChange={(e) => setCourseTitle(e.target.value)}
                  required
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div className="space-y-1">
                  <label className="text-xs font-semibold text-slate-700">Track đào tạo</label>
                  <select
                    className="w-full h-10 rounded-lg border border-slate-300 text-xs px-2"
                    value={courseTrack}
                    onChange={(e) => setCourseTrack(e.target.value as any)}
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
                    value={courseCefr}
                    onChange={(e) => setCourseCefr(e.target.value)}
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
                  value={courseDesc}
                  onChange={(e) => setCourseDesc(e.target.value)}
                />
              </div>

              <div className="flex justify-end gap-2 pt-2">
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={() => setShowCourseModal(false)}
                >
                  Hủy
                </Button>
                <Button type="submit" size="sm" className="bg-primary hover:bg-primary-hover">
                  {editingCourseId ? "Lưu thay đổi" : "Lưu khóa học"}
                </Button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Add / Edit Question Modal */}
      {showQuestionModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-900/60 backdrop-blur-xs">
          <div className="bg-white rounded-2xl p-6 max-w-lg w-full shadow-2xl border border-slate-200 space-y-4 max-h-[90vh] overflow-y-auto">
            <h3 className="text-lg font-bold text-slate-900">
              {editingQuestionId ? "Chỉnh Sửa Câu Hỏi" : "Tạo Câu Hỏi Mới"}
            </h3>
            <form onSubmit={handleSaveQuestion} className="space-y-3 text-xs">
              <div className="grid grid-cols-2 gap-3">
                <div className="space-y-1">
                  <label className="font-semibold text-slate-700">Loại câu hỏi</label>
                  <select
                    className="w-full h-9 rounded-lg border border-slate-300 px-2"
                    value={questionType}
                    onChange={(e) => setQuestionType(e.target.value as any)}
                  >
                    <option value="mcq">Trắc nghiệm (mcq)</option>
                    <option value="fill">Điền từ (fill)</option>
                    <option value="order">Sắp xếp câu (order)</option>
                    <option value="matching">Ghép thẻ (matching)</option>
                    <option value="listening">Nghe (listening)</option>
                  </select>
                </div>

                <div className="space-y-1">
                  <label className="font-semibold text-slate-700">Cấp độ (1..6)</label>
                  <select
                    className="w-full h-9 rounded-lg border border-slate-300 px-2"
                    value={questionLevel}
                    onChange={(e) => setQuestionLevel(Number(e.target.value))}
                  >
                    {[1, 2, 3, 4, 5, 6].map((lvl) => (
                      <option key={lvl} value={lvl}>
                        Level {lvl}
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <div className="space-y-1">
                <label className="font-semibold text-slate-700">Nội dung câu hỏi (Prompt)</label>
                <textarea
                  rows={2}
                  className="w-full p-2.5 rounded-lg border border-slate-300 outline-none"
                  placeholder="Nhập câu hỏi hoặc câu khuyết..."
                  value={questionPrompt}
                  onChange={(e) => setQuestionPrompt(e.target.value)}
                  required
                />
              </div>

              {(questionType === "mcq" || questionType === "fill") && (
                <div className="space-y-1">
                  <label className="font-semibold text-slate-700">
                    Các lựa chọn (Options, phân cách bởi dấu phẩy)
                  </label>
                  <Input
                    type="text"
                    placeholder="goes, go, going, gone"
                    value={questionOptions}
                    onChange={(e) => setQuestionOptions(e.target.value)}
                  />
                </div>
              )}

              {questionType === "order" && (
                <div className="space-y-1">
                  <label className="font-semibold text-slate-700">
                    Các từ cần xếp (Tokens, phân cách bởi dấu phẩy)
                  </label>
                  <Input
                    type="text"
                    placeholder="The, cat, sat, on, the, mat"
                    value={questionTokens}
                    onChange={(e) => setQuestionTokens(e.target.value)}
                  />
                </div>
              )}

              {questionType === "listening" && (
                <div className="space-y-1">
                  <label className="font-semibold text-slate-700">
                    Văn bản phát âm mẫu (Audio Text)
                  </label>
                  <Input
                    type="text"
                    placeholder="We need to finalize the quarterly budget report before Friday."
                    value={questionAudioText}
                    onChange={(e) => setQuestionAudioText(e.target.value)}
                  />
                </div>
              )}

              {questionType === "matching" && (
                <div className="space-y-1">
                  <label className="font-semibold text-slate-700">
                    Cặp từ nối JSON (Pairs: Record&lt;string, string&gt;)
                  </label>
                  <Input
                    type="text"
                    placeholder='{"Colleague": "Đồng nghiệp", "Deadline": "Hạn chót"}'
                    value={questionPairs}
                    onChange={(e) => {
                      setQuestionPairs(e.target.value);
                      if (!questionAnswer || questionAnswer === questionPairs) {
                        setQuestionAnswer(e.target.value);
                      }
                    }}
                  />
                  <p className="text-[10px] text-slate-400">
                    Nhập đối tượng JSON chứa các cặp từ tiếng Anh và nghĩa tiếng Việt tương ứng.
                  </p>
                </div>
              )}

              <div className="space-y-1">
                <label className="font-semibold text-slate-700">
                  {questionType === "matching"
                    ? 'Đáp án chuẩn dạng JSON Map (để trống sẽ tự lấy từ Pairs)'
                    : 'Đáp án chuẩn (Answer)'}
                </label>
                <Input
                  type="text"
                  placeholder={
                    questionType === "matching"
                      ? '{"Colleague": "Đồng nghiệp", "Deadline": "Hạn chót"}'
                      : "Đáp án đúng..."
                  }
                  value={questionAnswer}
                  onChange={(e) => setQuestionAnswer(e.target.value)}
                />
              </div>

              <div className="space-y-1">
                <label className="font-semibold text-slate-700">Giải thích chi tiết (Explanation)</label>
                <textarea
                  rows={2}
                  className="w-full p-2.5 rounded-lg border border-slate-300 outline-none"
                  placeholder="Giải thích ngữ pháp hoặc từ vựng..."
                  value={questionExplanation}
                  onChange={(e) => setQuestionExplanation(e.target.value)}
                  required
                />
              </div>

              <div className="flex items-center gap-2 pt-1">
                <input
                  type="checkbox"
                  id="chkPlacement"
                  checked={questionPlacement}
                  onChange={(e) => setQuestionPlacement(e.target.checked)}
                  className="w-4 h-4 rounded text-primary"
                />
                <label htmlFor="chkPlacement" className="text-slate-700 cursor-pointer">
                  Dùng trong bài kiểm tra thích ứng CAT 12 câu
                </label>
              </div>

              <div className="flex justify-end gap-2 pt-3">
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={() => setShowQuestionModal(false)}
                >
                  Hủy
                </Button>
                <Button type="submit" size="sm" className="bg-primary hover:bg-primary-hover">
                  {editingQuestionId ? "Lưu thay đổi" : "Lưu câu hỏi"}
                </Button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}

export default function AdminPage() {
  return (
    <Suspense
      fallback={
        <div className="p-8 text-center text-muted-foreground flex items-center justify-center min-h-[400px]">
          <RefreshCw className="w-6 h-6 animate-spin mr-2 text-primary" />
          <span>Đang tải bảng quản trị...</span>
        </div>
      }
    >
      <AdminContent />
    </Suspense>
  );
}
