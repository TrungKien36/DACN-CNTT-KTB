"use client";

import React, { useState } from "react";
import { getApiService } from "@/services";
import { WritingEvaluation } from "@/lib/types";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Card, CardHeader, CardTitle, CardContent } from "@/components/ui/card";
import {
  PenTool,
  Sparkles,
  CheckCircle2,
  AlertCircle,
  Loader2,
  FileText,
  Info,
  BookOpen,
  ArrowRight,
  RefreshCw,
} from "lucide-react";

export default function WritingCoachPage() {
  const [exam, setExam] = useState<"general" | "ielts" | "toeic">("ielts");
  const [text, setText] = useState<string>(
    "I think that technology is very good for learning. Because students can find many things online and study anytime they want. However, some students play games too much."
  );
  const [isEvaluating, setIsEvaluating] = useState(false);
  const [evaluation, setEvaluation] = useState<WritingEvaluation | null>(null);
  const [error, setError] = useState<string | null>(null);

  const wordCount = text.trim() ? text.trim().split(/\s+/).length : 0;
  const charCount = text.length;

  const samplePrompts = {
    general: "Viết đoạn văn ngắn (50-80 từ) giới thiệu kinh nghiệm làm việc và kế hoạch phát triển bản thân.",
    ielts: "Some people believe that technology has made communication more impersonal. To what extent do you agree or disagree? (Write at least 150 words).",
    toeic: "Write an email to a vendor explaining that a shipment arrived damaged and requesting an immediate replacement.",
  };

  const handleEvaluate = async () => {
    if (!text.trim() || isEvaluating) return;

    setIsEvaluating(true);
    setError(null);

    try {
      const api = getApiService();
      const res = await api.evaluateWriting(text, exam);
      setEvaluation(res);
    } catch (err: any) {
      setError(
        err?.error?.message ||
          err?.message ||
          "Không thể kết nối đến máy chủ chấm điểm AI. Vui lòng thử lại."
      );
    } finally {
      setIsEvaluating(false);
    }
  };

  return (
    <div className="max-w-5xl mx-auto px-4 py-8 space-y-8">
      {/* Header */}
      <div className="space-y-1 border-b border-slate-200 pb-5">
        <div className="flex items-center gap-2">
          <Badge variant="outline" className="bg-blue-50 text-primary border-blue-200">
            AI Writing Assistant
          </Badge>
          <span className="text-xs text-slate-400">DeepSeek / GPT-4o-mini</span>
        </div>
        <h1 className="text-2xl sm:text-3xl font-extrabold text-slate-900">
          Phòng Luyện AI Writing Coach
        </h1>
        <p className="text-xs sm:text-sm text-slate-500">
          Chấm điểm đa tiêu chí theo khung CEFR/IELTS/TOEIC, phân tích lỗi ngữ pháp và đề xuất viết lại câu tự nhiên.
        </p>
      </div>

      {/* Main Grid: Editor & Results */}
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-8 items-start">
        {/* Editor Column (7 cols) */}
        <div className="lg:col-span-7 space-y-4">
          {/* Exam Type Selector */}
          <div className="flex flex-wrap gap-2">
            {[
              { id: "general", label: "General English" },
              { id: "ielts", label: "IELTS Writing Task 2" },
              { id: "toeic", label: "TOEIC Writing" },
            ].map((tab) => (
              <button
                key={tab.id}
                type="button"
                onClick={() => setExam(tab.id as any)}
                className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all cursor-pointer ${
                  exam === tab.id
                    ? "bg-primary text-white shadow-xs"
                    : "bg-white border border-slate-200 text-slate-600 hover:bg-slate-50"
                }`}
              >
                {tab.label}
              </button>
            ))}
          </div>

          {/* Prompt card */}
          <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 text-xs text-slate-700 space-y-1">
            <span className="font-bold text-slate-900 flex items-center gap-1.5">
              <FileText className="w-4 h-4 text-primary" />
              <span>Đề bài mẫu gợi ý ({exam.toUpperCase()}):</span>
            </span>
            <p className="leading-relaxed text-slate-600">{samplePrompts[exam]}</p>
          </div>

          {/* Text Editor */}
          <div className="relative bg-white rounded-xl border border-slate-200 shadow-sm overflow-hidden focus-within:ring-2 focus-within:ring-primary/20 focus-within:border-primary transition-all">
            <textarea
              rows={9}
              className="w-full p-4 text-sm sm:text-base text-slate-900 bg-transparent resize-y outline-none leading-relaxed placeholder:text-slate-400 font-sans"
              placeholder="Nhập bài luận tiếng Anh của bạn tại đây để AI phân tích..."
              value={text}
              onChange={(e) => setText(e.target.value)}
              disabled={isEvaluating}
            />

            <div className="px-4 py-2 bg-slate-50 border-t border-slate-100 flex items-center justify-between text-xs text-slate-500">
              <div className="flex items-center gap-3">
                <span>Số từ: <strong>{wordCount}</strong></span>
                <span>•</span>
                <span>Ký tự: <strong>{charCount}</strong></span>
              </div>

              <button
                type="button"
                onClick={() => setText("")}
                className="text-slate-400 hover:text-rose-600 text-[11px]"
              >
                Xóa văn bản
              </button>
            </div>
          </div>

          {/* Action Button */}
          <div className="flex items-center justify-between gap-4">
            <span className="text-xs text-slate-400 hidden sm:inline">
              Mẹo: Viết tối thiểu 30-50 từ để nhận đánh giá toàn diện nhất.
            </span>

            <Button
              size="lg"
              onClick={handleEvaluate}
              disabled={wordCount === 0 || isEvaluating}
              className="bg-primary hover:bg-primary-hover gap-2 ml-auto w-full sm:w-auto"
            >
              {isEvaluating ? (
                <>
                  <Loader2 className="w-4 h-4 animate-spin" />
                  <span>AI đang chấm bài...</span>
                </>
              ) : (
                <>
                  <Sparkles className="w-4 h-4" />
                  <span>Chấm điểm bài viết</span>
                </>
              )}
            </Button>
          </div>

          {error && (
            <div className="p-4 rounded-xl bg-rose-50 border border-rose-200 text-rose-800 text-xs flex items-start gap-2.5">
              <AlertCircle className="w-4 h-4 text-rose-600 shrink-0 mt-0.5" />
              <div>
                <p className="font-semibold">Lỗi chấm điểm</p>
                <p className="mt-0.5">{error}</p>
              </div>
            </div>
          )}
        </div>

        {/* Results Column (5 cols) */}
        <div className="lg:col-span-5 space-y-4">
          {evaluation ? (
            <div className="space-y-4 animate-in fade-in duration-300">
              {/* Score summary Card */}
              <Card className="border-slate-200 shadow-sm bg-white overflow-hidden">
                <div className="p-4 bg-slate-900 text-white flex items-center justify-between">
                  <div>
                    <span className="text-[10px] uppercase font-bold tracking-wider text-slate-300 block">
                      Kết quả đánh giá
                    </span>
                    <h3 className="text-xl font-bold">
                      {evaluation.estimatedBand !== null && evaluation.estimatedBand !== undefined
                        ? `Band ${evaluation.estimatedBand.toFixed(1)}`
                        : `Trình độ ${evaluation.cefr}`}
                    </h3>
                  </div>
                  <Badge variant="outline" className="text-white border-white/40 text-xs">
                    CEFR: {evaluation.cefr}
                  </Badge>
                </div>

                <CardContent className="p-4 space-y-3">
                  <div className="grid grid-cols-3 gap-2 text-center">
                    <div className="p-2.5 rounded-lg bg-slate-50 border border-slate-200">
                      <span className="text-[10px] text-slate-500 font-semibold block">Ngữ pháp</span>
                      <span className="text-base font-bold text-slate-900">
                        {evaluation.scores.grammar !== null && evaluation.scores.grammar !== undefined
                          ? `${evaluation.scores.grammar.toFixed(1)} / 9.0`
                          : "N/A"}
                      </span>
                    </div>
                    <div className="p-2.5 rounded-lg bg-slate-50 border border-slate-200">
                      <span className="text-[10px] text-slate-500 font-semibold block">Từ vựng</span>
                      <span className="text-base font-bold text-slate-900">
                        {evaluation.scores.vocabulary !== null && evaluation.scores.vocabulary !== undefined
                          ? `${evaluation.scores.vocabulary.toFixed(1)} / 9.0`
                          : "N/A"}
                      </span>
                    </div>
                    <div className="p-2.5 rounded-lg bg-slate-50 border border-slate-200">
                      <span className="text-[10px] text-slate-500 font-semibold block">Mạch lạc</span>
                      <span className="text-base font-bold text-slate-900">
                        {evaluation.scores.coherence !== null && evaluation.scores.coherence !== undefined
                          ? `${evaluation.scores.coherence.toFixed(1)} / 9.0`
                          : "N/A"}
                      </span>
                    </div>
                  </div>

                  {evaluation.disclaimer && (
                    <div className="p-2.5 rounded-lg bg-amber-50 border border-amber-200 text-[11px] text-amber-800 flex items-start gap-1.5">
                      <Info className="w-3.5 h-3.5 text-amber-600 shrink-0 mt-0.5" />
                      <span>{evaluation.disclaimer}</span>
                    </div>
                  )}
                </CardContent>
              </Card>

              {/* Feedback items diff */}
              <div className="space-y-3">
                <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                  Góp ý câu chi tiết ({evaluation.feedback.length} điểm cần sửa)
                </h4>

                {evaluation.feedback.map((item, idx) => (
                  <div key={idx} className="p-3.5 rounded-xl border border-slate-200 bg-white space-y-2 text-xs">
                    <div className="p-2 rounded bg-rose-50/60 border border-rose-200 text-rose-900 line-through">
                      &ldquo;{item.original}&rdquo;
                    </div>

                    <div className="p-2 rounded bg-emerald-50/70 border border-emerald-200 text-emerald-900 font-medium">
                      &ldquo;{item.suggestion}&rdquo;
                    </div>

                    <p className="text-[11px] text-slate-600 italic">
                      💡 {item.reason}
                    </p>
                  </div>
                ))}
              </div>

              {/* Improved Rewrite */}
              {evaluation.rewrite && (
                <Card className="border-slate-200 shadow-sm bg-white">
                  <CardHeader className="p-4 pb-2">
                    <CardTitle className="text-xs font-bold uppercase tracking-wider text-primary flex items-center gap-1.5">
                      <Sparkles className="w-3.5 h-3.5" />
                      <span>Gợi ý phiên bản viết lại (AI Rewrite)</span>
                    </CardTitle>
                  </CardHeader>
                  <CardContent className="p-4 pt-0">
                    <p className="text-xs sm:text-sm text-slate-800 leading-relaxed italic bg-blue-50/40 p-3 rounded-lg border border-blue-100">
                      &ldquo;{evaluation.rewrite}&rdquo;
                    </p>
                  </CardContent>
                </Card>
              )}
            </div>
          ) : (
            <div className="p-8 rounded-xl border-2 border-dashed border-slate-200 bg-white text-center space-y-3">
              <PenTool className="w-10 h-10 text-slate-300 mx-auto" />
              <h4 className="text-sm font-semibold text-slate-700">Chưa có kết quả chấm bài</h4>
              <p className="text-xs text-slate-400 max-w-xs mx-auto">
                Nhập hoặc dán bài viết của bạn vào khung bên trái rồi bấm &ldquo;Chấm điểm bài viết&rdquo;.
              </p>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
