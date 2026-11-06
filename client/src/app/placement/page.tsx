"use client";

import React, { useState, useEffect } from "react";
import Link from "next/link";
import { getApiService } from "@/services";
import { useAuthStore } from "@/lib/store/auth-store";
import {
  PlacementStartResponse,
  PlacementAnswerResponse,
  PlacementResult,
  PlacementQuestion,
} from "@/lib/types";
import { Button } from "@/components/ui/button";
import { Progress } from "@/components/ui/progress";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent } from "@/components/ui/card";
import {
  FileCheck2,
  CheckCircle2,
  XCircle,
  ArrowRight,
  RotateCcw,
  Sparkles,
  Info,
  Loader2,
  TrendingUp,
  Award,
} from "lucide-react";

export default function PlacementPage() {
  const { user } = useAuthStore();
  const [sessionId, setSessionId] = useState<string | null>(null);
  const [currentIndex, setCurrentIndex] = useState(1);
  const [currentLevel, setCurrentLevel] = useState(3);
  const [currentQuestion, setCurrentQuestion] = useState<PlacementQuestion | null>(null);
  const [selectedOption, setSelectedOption] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isLoadingTest, setIsLoadingTest] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Result state after question 12
  const [result, setResult] = useState<PlacementResult | null>(null);

  const startTest = async () => {
    setIsLoadingTest(true);
    setError(null);
    setResult(null);
    try {
      const api = getApiService();
      const res = await api.startPlacement();
      setSessionId(res.sessionId);
      setCurrentIndex(res.index);
      setCurrentLevel(res.level);
      setCurrentQuestion(res.question);
      setSelectedOption(null);
    } catch (err: any) {
      setError(
        err?.error?.message ||
          err?.message ||
          "Không thể khởi động bài kiểm tra thích ứng. Vui lòng thử lại."
      );
    } finally {
      setIsLoadingTest(false);
    }
  };

  useEffect(() => {
    startTest();
  }, []);

  const handleAnswerSubmit = async () => {
    if (!sessionId || !currentQuestion || !selectedOption || isSubmitting) return;

    setIsSubmitting(true);
    setError(null);

    try {
      const api = getApiService();
      const res: PlacementAnswerResponse = await api.submitPlacementAnswer(
        sessionId,
        currentQuestion.id,
        selectedOption
      );

      if (res.result) {
        // Test completed!
        setResult(res.result);
      } else if (res.nextQuestion) {
        // Move to next question
        setCurrentIndex(res.index);
        setCurrentLevel(res.level);
        setCurrentQuestion(res.nextQuestion);
        setSelectedOption(null);
      }
    } catch (err: any) {
      setError(
        err?.error?.message ||
          err?.message ||
          "Gửi câu trả lời thất bại. Vui lòng kiểm tra lại kết nối."
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  const cefrLevels: Record<number, string> = {
    1: "A1 (Cơ bản khởi đầu)",
    2: "A2 (Sơ cấp)",
    3: "B1 (Trung cấp)",
    4: "B2 (Trung cao cấp)",
    5: "C1 (Cao cấp)",
    6: "C2 (Thành thạo)",
  };

  return (
    <div className="max-w-4xl mx-auto px-4 py-8 space-y-6">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 border-b border-slate-200 pb-5">
        <div>
          <div className="flex items-center gap-2">
            <Badge variant="outline" className="bg-blue-50 text-primary border-blue-200">
              Thuật toán CAT thích ứng
            </Badge>
            <span className="text-xs text-slate-500">Chuẩn 12 câu</span>
          </div>
          <h1 className="text-2xl sm:text-3xl font-extrabold text-slate-900 mt-1">
            Kiểm Tra Trình Độ Thích Ứng (CAT)
          </h1>
          <p className="text-xs sm:text-sm text-slate-500 mt-0.5">
            Độ khó tự động hiệu chỉnh sau từng câu dựa trên thuật toán Item Response Theory (IRT)
          </p>
        </div>

        {!result && (
          <Button
            variant="ghost"
            size="sm"
            onClick={startTest}
            disabled={isLoadingTest}
            className="text-slate-500 hover:text-slate-800 self-start sm:self-center"
          >
            <RotateCcw className="w-4 h-4 mr-1.5" />
            Làm lại từ đầu
          </Button>
        )}
      </div>

      {/* Loading state */}
      {isLoadingTest && (
        <div className="py-24 text-center space-y-4">
          <Loader2 className="w-10 h-10 text-primary animate-spin mx-auto" />
          <p className="text-sm font-medium text-slate-600">
            Đang khởi tạo phiên kiểm tra thích ứng...
          </p>
        </div>
      )}

      {/* Error state */}
      {error && (
        <div className="p-4 rounded-xl bg-rose-50 border border-rose-200 text-rose-800 text-sm flex items-start gap-3">
          <XCircle className="w-5 h-5 text-rose-600 shrink-0 mt-0.5" />
          <div className="flex-1">
            <h4 className="font-semibold">Đã xảy ra lỗi</h4>
            <p className="text-xs text-rose-700 mt-0.5">{error}</p>
          </div>
          <Button size="sm" variant="outline" onClick={startTest}>
            Thử lại
          </Button>
        </div>
      )}

      {/* Result View */}
      {result && (
        <div className="space-y-6 animate-in fade-in duration-300">
          <Card className="border-slate-200 shadow-lg overflow-hidden bg-white">
            <div className="bg-gradient-to-r from-blue-600 to-indigo-600 p-8 text-white text-center">
              <Award className="w-16 h-16 mx-auto mb-3 opacity-90" />
              <Badge variant="outline" className="text-white border-white/40 mb-2 uppercase tracking-wider text-xs">
                Hoàn tất 12/12 câu kiểm tra thích ứng
              </Badge>
              <h2 className="text-3xl sm:text-4xl font-extrabold tracking-tight">
                Trình Độ Ước Tính: {result.cefr}
              </h2>
              <p className="text-sm text-blue-100 max-w-lg mx-auto mt-2">
                Hệ thống đã phân tích quỹ đạo trả lời qua 12 câu thích ứng từ A1 đến C2.
              </p>
            </div>

            <CardContent className="p-6 sm:p-8 space-y-8">
              {/* Score Estimates */}
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div className="p-5 rounded-xl bg-slate-50 border border-slate-200 text-center space-y-1">
                  <span className="text-xs font-semibold text-slate-500 uppercase tracking-wide">
                    Quy đổi ước tính TOEIC
                  </span>
                  <div className="text-2xl sm:text-3xl font-extrabold text-slate-900">
                    {result.toeicEstimate.min} - {result.toeicEstimate.max}
                  </div>
                  <span className="text-[11px] text-slate-400">Thang điểm 990</span>
                </div>

                <div className="p-5 rounded-xl bg-slate-50 border border-slate-200 text-center space-y-1">
                  <span className="text-xs font-semibold text-slate-500 uppercase tracking-wide">
                    Quy đổi ước tính IELTS
                  </span>
                  <div className="text-2xl sm:text-3xl font-extrabold text-primary">
                    Band {result.ieltsEstimate.min.toFixed(1)} - {result.ieltsEstimate.max.toFixed(1)}
                  </div>
                  <span className="text-[11px] text-slate-400">Thang điểm 9.0</span>
                </div>
              </div>

              {/* Trajectory Breakdown (History of all 12 questions) */}
              <div className="space-y-3">
                <div className="flex items-center justify-between">
                  <h3 className="text-sm font-bold text-slate-900 flex items-center gap-1.5">
                    <TrendingUp className="w-4 h-4 text-primary" />
                    <span>Quỹ đạo hiệu chỉnh độ khó qua 12 câu (CAT Trajectory)</span>
                  </h3>
                  <span className="text-xs text-slate-500">
                    {result.history.filter((h) => h.correct).length}/12 câu đúng
                  </span>
                </div>

                <div className="grid grid-cols-6 sm:grid-cols-12 gap-2">
                  {result.history.map((item, idx) => (
                    <div
                      key={idx}
                      className={`p-2 rounded-lg border text-center transition-all ${
                        item.correct
                          ? "bg-emerald-50 border-emerald-300 text-emerald-800"
                          : "bg-rose-50 border-rose-300 text-rose-800"
                      }`}
                    >
                      <div className="text-[10px] font-medium text-slate-400">#{idx + 1}</div>
                      <div className="text-xs font-bold">L{item.level}</div>
                      <div className="mt-1">
                        {item.correct ? (
                          <CheckCircle2 className="w-3.5 h-3.5 mx-auto text-emerald-600" />
                        ) : (
                          <XCircle className="w-3.5 h-3.5 mx-auto text-rose-500" />
                        )}
                      </div>
                    </div>
                  ))}
                </div>
              </div>

              {/* Educational Disclaimer */}
              <div className="p-4 rounded-xl bg-amber-50 border border-amber-200 text-xs text-amber-900 flex items-start gap-2.5">
                <Info className="w-4 h-4 shrink-0 text-amber-600 mt-0.5" />
                <p className="leading-relaxed">
                  <strong>Khuyến cáo giáo dục:</strong> Kết quả trên là ước lượng sư phạm phục vụ việc cá nhân hóa bài học trên hệ thống KTB English, không có giá trị pháp lý thay thế các chứng chỉ quốc tế chính thức do IDP, British Council hay ETS cấp.
                </p>
              </div>

              {/* Action */}
              <div className="pt-2 flex flex-col sm:flex-row items-center justify-between gap-4">
                <div className="text-xs text-slate-600">
                  Lộ trình khuyến nghị: <strong className="uppercase text-primary">{result.recommendedTrack} Track</strong>
                </div>

                <Link href="/dashboard" className="w-full sm:w-auto">
                  <Button size="lg" className="w-full sm:w-auto bg-primary hover:bg-primary-hover gap-2">
                    <span>Vào Lộ Trình Học Phù Hợp</span>
                    <ArrowRight className="w-4 h-4" />
                  </Button>
                </Link>
              </div>
            </CardContent>
          </Card>
        </div>
      )}

      {/* Active Question Flow */}
      {!isLoadingTest && !result && currentQuestion && (
        <Card className="border-slate-200 shadow-md bg-white">
          <CardContent className="p-6 sm:p-8 space-y-6">
            {/* Progress & Difficulty Bar */}
            <div className="space-y-2">
              <div className="flex items-center justify-between text-xs">
                <span className="font-semibold text-slate-700">
                  Câu hỏi {currentIndex} / 12
                </span>
                <Badge variant="outline" className="bg-slate-50 text-slate-800 border-slate-300 font-medium">
                  Độ khó hiện tại: Level {currentLevel} • {cefrLevels[currentLevel]}
                </Badge>
              </div>
              <Progress value={currentIndex} max={12} indicatorColor="bg-primary" />
            </div>

            {/* Question Prompt */}
            <div className="p-5 rounded-xl bg-slate-50 border border-slate-200">
              <span className="text-[11px] font-bold text-primary uppercase tracking-wider block mb-1">
                Chọn đáp án chính xác nhất:
              </span>
              <p className="text-base sm:text-lg font-semibold text-slate-900 leading-snug">
                {currentQuestion.prompt}
              </p>
            </div>

            {/* Options */}
            <div className="grid grid-cols-1 gap-3">
              {currentQuestion.options.map((opt, idx) => {
                const isSelected = selectedOption === opt;
                return (
                  <button
                    key={idx}
                    type="button"
                    disabled={isSubmitting}
                    onClick={() => setSelectedOption(opt)}
                    className={`w-full text-left p-4 rounded-xl border text-sm sm:text-base transition-all flex items-center justify-between cursor-pointer ${
                      isSelected
                        ? "bg-blue-50 border-primary text-primary font-semibold ring-2 ring-primary/20"
                        : "bg-white border-slate-200 hover:border-slate-300 hover:bg-slate-50 text-slate-800"
                    }`}
                  >
                    <div className="flex items-center gap-3">
                      <span className="w-7 h-7 rounded-lg border border-slate-200 bg-white flex items-center justify-center text-xs font-bold text-slate-600 shrink-0">
                        {String.fromCharCode(65 + idx)}
                      </span>
                      <span>{opt}</span>
                    </div>
                  </button>
                );
              })}
            </div>

            {/* Submit Action */}
            <div className="pt-4 flex items-center justify-between border-t border-slate-100">
              <span className="text-xs text-slate-400">
                Trả lời cẩn thận; không thể thay đổi sau khi gửi.
              </span>

              <Button
                size="lg"
                onClick={handleAnswerSubmit}
                disabled={!selectedOption || isSubmitting}
                className="bg-primary hover:bg-primary-hover min-w-[140px]"
              >
                {isSubmitting ? (
                  <>
                    <Loader2 className="w-4 h-4 animate-spin mr-2" />
                    <span>Đang tính...</span>
                  </>
                ) : (
                  <>
                    <span>{currentIndex === 12 ? "Hoàn tất bài test" : "Câu tiếp theo"}</span>
                    <ArrowRight className="w-4 h-4 ml-1.5" />
                  </>
                )}
              </Button>
            </div>
          </CardContent>
        </Card>
      )}
    </div>
  );
}
