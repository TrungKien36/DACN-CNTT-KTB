"use client";

import React, { useState, useEffect, Suspense } from "react";
import { useParams, useRouter, useSearchParams } from "next/navigation";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { getApiService } from "@/services";
import { useAuthStore } from "@/lib/store/auth-store";
import { Question } from "@/lib/types";
import { generateUUID } from "@/lib/utils";
import { McqQuestion } from "@/components/lesson/mcq-question";
import { MatchingQuestion } from "@/components/lesson/matching-question";
import { ScrambleQuestion } from "@/components/lesson/scramble-question";
import { FillQuestion } from "@/components/lesson/fill-question";
import { ListeningQuestion } from "@/components/lesson/listening-question";
import { CelebrationModal } from "@/components/gamification/celebration-modal";
import { Progress } from "@/components/ui/progress";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import {
  X,
  Heart,
  AlertTriangle,
  RotateCcw,
  ArrowRight,
  Loader2,
  CheckCircle2,
  Sparkles,
} from "lucide-react";

function LessonContent() {
  const params = useParams();
  const router = useRouter();
  const searchParams = useSearchParams();
  const lessonId = String(params.id);
  const isReviewMode = searchParams?.get("mode") === "review";
  const isDemoParam = searchParams?.get("demo") === "true" || searchParams?.get("demo") === "1";

  const { user, demoMode, setDemoMode, syncStats } = useAuthStore();

  useEffect(() => {
    if (isDemoParam && !demoMode) {
      setDemoMode(true);
    }
  }, [isDemoParam, demoMode, setDemoMode]);

  const [questionIndex, setQuestionIndex] = useState(0);
  const [correctQuestionIds, setCorrectQuestionIds] = useState<Set<string>>(new Set());
  const [isAnswerSubmitted, setIsAnswerSubmitted] = useState(false);
  const [lastCorrect, setLastCorrect] = useState<boolean | undefined>(undefined);
  const [lastExplanation, setLastExplanation] = useState<string | undefined>(undefined);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [pendingPayload, setPendingPayload] = useState<any>(null);
  const [revisitNotice, setRevisitNotice] = useState<string | null>(null);
  const [currentAttemptId, setCurrentAttemptId] = useState<string>(generateUUID());
  const [retryToken, setRetryToken] = useState<number>(0);

  const [heartsEmptyModal, setHeartsEmptyModal] = useState(false);
  const [isCompletedCelebration, setIsCompletedCelebration] = useState(false);
  const [xpAwarded, setXpAwarded] = useState(0);
  const [unlockedId, setUnlockedId] = useState<string | null>(null);
  const [reviewSuccessNotice, setReviewSuccessNotice] = useState<string | null>(null);

  // Route lessonId changes must reset parent questionIndex, correctness set, pending attempt and result
  useEffect(() => {
    setQuestionIndex(0);
    setCorrectQuestionIds(new Set());
    setIsAnswerSubmitted(false);
    setLastCorrect(undefined);
    setLastExplanation(undefined);
    setSubmitError(null);
    setPendingPayload(null);
    setRevisitNotice(null);
    setCurrentAttemptId(generateUUID());
    setRetryToken(0);
    setIsCompletedCelebration(false);
    setReviewSuccessNotice(null);
  }, [lessonId]);

  // Fetch lesson data
  const {
    data: lesson,
    isLoading,
    error,
    refetch,
  } = useQuery({
    queryKey: ["lesson", lessonId, demoMode],
    queryFn: () => getApiService().getLesson(lessonId),
  });

  const questions: Question[] = lesson?.questions || [];
  const currentQuestion = questions[questionIndex];
  const hearts = user?.stats?.hearts ?? 5;

  const handleAnswerSubmit = async (answerPayload: any, isRetryOfSameAttempt = false) => {
    if (!currentQuestion || isSubmitting) return;

    setIsSubmitting(true);
    setSubmitError(null);
    setPendingPayload(answerPayload);

    // If retrying network failure: reuse currentAttemptId. Otherwise generate a fresh valid UUID!
    const attemptIdToSend = isRetryOfSameAttempt ? currentAttemptId : generateUUID();
    if (!isRetryOfSameAttempt) {
      setCurrentAttemptId(attemptIdToSend);
    }

    try {
      const api = getApiService();
      const res = await api.submitAnswer(lessonId, {
        questionId: currentQuestion.id,
        answer: answerPayload,
        attemptId: attemptIdToSend,
      });

      setLastCorrect(res.correct);
      setLastExplanation(res.explanation);
      setIsAnswerSubmitted(true);
      setPendingPayload(null);

      if (res.correct) {
        setCorrectQuestionIds((prev) => new Set(prev).add(currentQuestion.id));
      }

      syncStats(res.stats);
    } catch (err: any) {
      const status = err?.response?.status;
      const code = err?.error?.code;

      if (status === 409 && (code === "HEARTS_EMPTY" || err?.message?.includes("Hết tim"))) {
        setHeartsEmptyModal(true);
      } else {
        setSubmitError(
          err?.error?.message ||
            err?.message ||
            "Lỗi gửi câu trả lời. Bạn có thể bấm gửi lại để thử lại với cùng lượt làm."
        );
      }
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleRetryCurrentQuestion = () => {
    setIsAnswerSubmitted(false);
    setLastCorrect(undefined);
    setLastExplanation(undefined);
    setSubmitError(null);
    setPendingPayload(null);
    setCurrentAttemptId(generateUUID());
    // Increment retryToken so the child component is cleanly remounted
    setRetryToken((prev) => prev + 1);
  };

  const handleNextQuestion = async () => {
    if (questionIndex < questions.length - 1) {
      setQuestionIndex((prev) => prev + 1);
      setIsAnswerSubmitted(false);
      setLastCorrect(undefined);
      setLastExplanation(undefined);
      setSubmitError(null);
      setPendingPayload(null);
      setCurrentAttemptId(generateUUID());
      setRetryToken(0);
    } else {
      // At the end of the lesson: check if all questions are answered correctly
      const totalQuestions = questions.length;
      const allCorrect = questions.every((q) => correctQuestionIds.has(q.id));

      if (!allCorrect) {
        // Find first question not yet answered correctly
        const nextIncompleteIdx = questions.findIndex(
          (q) => !correctQuestionIds.has(q.id)
        );
        if (nextIncompleteIdx !== -1) {
          setRevisitNotice(
            `Hệ thống yêu cầu hoàn thành đúng tất cả ${totalQuestions} câu hỏi. Đang chuyển về câu ${nextIncompleteIdx + 1} để làm lại.`
          );
          setTimeout(() => {
            setQuestionIndex(nextIncompleteIdx);
            setIsAnswerSubmitted(false);
            setLastCorrect(undefined);
            setLastExplanation(undefined);
            setSubmitError(null);
            setRevisitNotice(null);
            setCurrentAttemptId(generateUUID());
            setRetryToken((prev) => prev + 1);
          }, 1400);
          return;
        }
      }

      // All questions are answered correctly!
      const api = getApiService();

      // 1. REVIEW MODE FLOW
      if (isReviewMode) {
        try {
          const res = await api.completeReview(lessonId);
          syncStats(res.stats);
          setReviewSuccessNotice(
            `Ôn tập thành công! Đã hồi +${res.heartsRestored} tim. (Mỗi 30 phút chỉ nhận tim ôn tập một lần).`
          );
        } catch (err: any) {
          const code = err?.response?.data?.error?.code || err?.error?.code;
          if (code === "REVIEW_COOLDOWN") {
            alert("Mỗi 30 phút chỉ nhận tim ôn tập một lần. Bạn đã hoàn thành tốt lượt ôn tập này!");
          } else if (code === "HEARTS_FULL") {
            alert("Bạn đã đủ 5/5 tim. Lượt ôn tập đã hoàn tất!");
          } else {
            alert(err?.error?.message || err?.message || "Lỗi ghi nhận bài ôn tập.");
          }
          router.push("/dashboard");
        }
        return;
      }

      // 2. NORMAL LESSON COMPLETION FLOW
      try {
        const res = await api.completeLesson(lessonId);
        syncStats(res.stats);
        setXpAwarded(res.xpAwarded);
        setUnlockedId(res.unlockedLessonId ?? null);
        setIsCompletedCelebration(true);
      } catch (err: any) {
        alert("Lỗi hoàn thành bài học: " + (err?.error?.message || err.message));
      }
    }
  };

  if (isLoading) {
    return (
      <div className="min-h-[70vh] flex flex-col items-center justify-center gap-3">
        <Loader2 className="w-10 h-10 text-primary animate-spin" />
        <p className="text-sm text-slate-500">Đang tải nội dung bài học...</p>
      </div>
    );
  }

  if (error || !lesson) {
    return (
      <div className="max-w-md mx-auto my-16 p-6 bg-white rounded-xl border border-rose-200 text-center space-y-4">
        <AlertTriangle className="w-10 h-10 text-rose-500 mx-auto" />
        <h3 className="text-lg font-bold text-slate-900">Không thể tải bài học</h3>
        <p className="text-xs text-slate-500">
          Vui lòng kiểm tra lại kết nối hoặc quay lại danh sách lộ trình.
        </p>
        <div className="flex justify-center gap-2">
          <Button variant="outline" size="sm" onClick={() => refetch()}>
            Thử lại
          </Button>
          <Link href="/dashboard">
            <Button size="sm">Về Lộ trình</Button>
          </Link>
        </div>
      </div>
    );
  }

  return (
    <div className="max-w-3xl mx-auto px-4 py-6 space-y-6">
      {/* Lesson Header */}
      <div className="flex items-center justify-between gap-4">
        <Link href="/dashboard">
          <Button
            variant="ghost"
            size="icon"
            className="text-slate-400 hover:text-slate-700"
            title="Thoát bài học"
          >
            <X className="w-6 h-6" />
          </Button>
        </Link>

        {/* Progress Bar */}
        <div className="flex-1 px-2">
          <Progress
            value={questionIndex + (isAnswerSubmitted ? 1 : 0)}
            max={questions.length}
            indicatorColor={isReviewMode ? "bg-amber-500" : "bg-emerald-500"}
          />
        </div>

        {/* Mode & Hearts */}
        <div className="flex items-center gap-2">
          {isReviewMode && (
            <Badge variant="outline" className="bg-amber-50 text-amber-800 border-amber-300 text-xs">
              Ôn tập hồi tim
            </Badge>
          )}

          <div className="flex items-center gap-1.5 px-3 py-1 rounded-full bg-rose-50 border border-rose-200 text-rose-600 font-bold text-sm">
            <Heart className="w-4 h-4 fill-rose-500 text-rose-500" />
            <span>{hearts}</span>
          </div>
        </div>
      </div>

      {/* Review Success Banner Modal */}
      {reviewSuccessNotice && (
        <Card className="border-emerald-300 bg-emerald-50 shadow-md">
          <CardContent className="p-6 text-center space-y-4">
            <div className="w-14 h-14 rounded-full bg-emerald-100 text-emerald-600 mx-auto flex items-center justify-center">
              <CheckCircle2 className="w-8 h-8" />
            </div>
            <h3 className="text-lg font-bold text-emerald-900">
              Hoàn thành bài ôn tập xuất sắc!
            </h3>
            <p className="text-sm text-emerald-800 leading-relaxed">
              {reviewSuccessNotice}
            </p>
            <div className="pt-2 flex justify-center">
              <Link href="/dashboard">
                <Button className="bg-emerald-600 hover:bg-emerald-700">
                  Quay về Lộ trình học tập
                </Button>
              </Link>
            </div>
          </CardContent>
        </Card>
      )}

      {/* Question Container */}
      {!reviewSuccessNotice && (
        <Card className="border-slate-200 shadow-md bg-white">
          <CardContent className="p-6 sm:p-8">
            <div className="mb-4 flex items-center justify-between text-xs text-slate-400">
              <span>{lesson.title}</span>
              <span>
                Câu {questionIndex + 1} / {questions.length}
              </span>
            </div>

            {/* Revisit warning notice */}
            {revisitNotice && (
              <div className="mb-4 p-3 rounded-lg bg-amber-50 border border-amber-200 text-amber-800 text-xs flex items-center gap-2 animate-in fade-in">
                <RotateCcw className="w-4 h-4 text-amber-600 shrink-0" />
                <span>{revisitNotice}</span>
              </div>
            )}

            {/* Network submission error & retry with same attemptId */}
            {submitError && (
              <div className="mb-4 p-3.5 rounded-xl bg-rose-50 border border-rose-200 text-rose-800 text-xs space-y-2">
                <div className="flex items-center gap-2">
                  <AlertTriangle className="w-4 h-4 text-rose-600 shrink-0" />
                  <span className="font-semibold">{submitError}</span>
                </div>
                {pendingPayload && (
                  <div className="flex justify-end">
                    <Button
                      size="sm"
                      variant="outline"
                      onClick={() => handleAnswerSubmit(pendingPayload, true)}
                      className="bg-white border-rose-300 text-rose-700 hover:bg-rose-100 text-xs h-8"
                    >
                      Thử gửi lại (Giữ nguyên Attempt ID)
                    </Button>
                  </div>
                )}
              </div>
            )}

            {/* Subcomponents keyed by question ID and retryToken so child local state resets completely */}
            {currentQuestion?.type === "mcq" && (
              <McqQuestion
                key={`${currentQuestion.id}_${retryToken}`}
                question={currentQuestion}
                onSubmit={handleAnswerSubmit}
                isSubmitted={isAnswerSubmitted}
                isCorrect={lastCorrect}
                explanation={lastExplanation}
                disabled={isSubmitting}
              />
            )}

            {currentQuestion?.type === "matching" && (
              <MatchingQuestion
                key={`${currentQuestion.id}_${retryToken}`}
                question={currentQuestion}
                onSubmit={handleAnswerSubmit}
                isSubmitted={isAnswerSubmitted}
                isCorrect={lastCorrect}
                explanation={lastExplanation}
                disabled={isSubmitting}
              />
            )}

            {(currentQuestion?.type === "order" || currentQuestion?.type === "scramble") && (
              <ScrambleQuestion
                key={`${currentQuestion.id}_${retryToken}`}
                question={currentQuestion}
                onSubmit={handleAnswerSubmit}
                isSubmitted={isAnswerSubmitted}
                isCorrect={lastCorrect}
                explanation={lastExplanation}
                disabled={isSubmitting}
              />
            )}

            {currentQuestion?.type === "fill" && (
              <FillQuestion
                key={`${currentQuestion.id}_${retryToken}`}
                question={currentQuestion}
                onSubmit={handleAnswerSubmit}
                isSubmitted={isAnswerSubmitted}
                isCorrect={lastCorrect}
                explanation={lastExplanation}
                disabled={isSubmitting}
              />
            )}

            {currentQuestion?.type === "listening" && (
              <ListeningQuestion
                key={`${currentQuestion.id}_${retryToken}`}
                question={currentQuestion}
                onSubmit={handleAnswerSubmit}
                isSubmitted={isAnswerSubmitted}
                isCorrect={lastCorrect}
                explanation={lastExplanation}
                disabled={isSubmitting}
              />
            )}

            {/* Fallback for unknown type to prevent silent empty screen */}
            {currentQuestion &&
              !["mcq", "matching", "order", "scramble", "fill", "listening"].includes(
                currentQuestion.type
              ) && (
                <McqQuestion
                  key={`${currentQuestion.id}_${retryToken}`}
                  question={currentQuestion}
                  onSubmit={handleAnswerSubmit}
                  isSubmitted={isAnswerSubmitted}
                  isCorrect={lastCorrect}
                  explanation={lastExplanation}
                  disabled={isSubmitting}
                />
              )}

            {/* Next Button Footer after answering */}
            {isAnswerSubmitted && (
              <div className="pt-6 mt-6 border-t border-slate-100 flex flex-wrap items-center justify-between gap-3">
                <div>
                  {!lastCorrect && (
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      onClick={handleRetryCurrentQuestion}
                      className="gap-1.5 text-xs text-amber-700 border-amber-300 hover:bg-amber-50"
                    >
                      <RotateCcw className="w-3.5 h-3.5" />
                      <span>Làm lại câu này ngay</span>
                    </Button>
                  )}
                </div>

                <Button
                  size="lg"
                  onClick={handleNextQuestion}
                  className="bg-primary hover:bg-primary-hover gap-2 ml-auto"
                >
                  <span>
                    {questionIndex === questions.length - 1
                      ? correctQuestionIds.size === questions.length
                        ? isReviewMode
                          ? "Hoàn tất bài ôn tập (+1 tim)"
                          : "Hoàn thành bài học"
                        : "Kiểm tra các câu cần làm lại"
                      : "Câu tiếp theo"}
                  </span>
                  <ArrowRight className="w-4 h-4" />
                </Button>
              </div>
            )}
          </CardContent>
        </Card>
      )}

      {/* Hearts Empty Modal (409 HEARTS_EMPTY) */}
      {heartsEmptyModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-900/60 backdrop-blur-xs">
          <div className="max-w-md w-full bg-white rounded-2xl p-6 text-center space-y-4 shadow-2xl border border-slate-200">
            <div className="w-16 h-16 rounded-full bg-rose-100 text-rose-600 mx-auto flex items-center justify-center">
              <Heart className="w-8 h-8 fill-rose-500" />
            </div>
            <h3 className="text-xl font-bold text-slate-900">Bạn đã hết tim!</h3>
            <p className="text-sm text-slate-600 leading-relaxed">
              Mỗi câu trả lời sai trừ 1 tim. Khi hết tim, bạn cần hoàn thành bài ôn tập trên một bài học đã hoàn thành trước đó để hồi tim.
            </p>
            <div className="flex flex-col sm:flex-row gap-2 pt-2">
              <Link href="/dashboard?pickReview=true" className="w-full">
                <Button className="w-full bg-emerald-600 hover:bg-emerald-700 gap-1.5">
                  <span>Chọn bài đã học để ôn tập (+1 tim)</span>
                </Button>
              </Link>
            </div>
          </div>
        </div>
      )}

      {/* Lesson Complete Celebration Modal */}
      <CelebrationModal
        isOpen={isCompletedCelebration}
        xpAwarded={xpAwarded}
        streak={user?.stats?.streak || 5}
        nextLessonId={unlockedId || undefined}
        onClose={() => router.push("/dashboard")}
      />
    </div>
  );
}

export default function LessonPage() {
  return (
    <Suspense
      fallback={
        <div className="min-h-screen bg-slate-50 flex flex-col items-center justify-center p-4">
          <Loader2 className="w-8 h-8 animate-spin text-indigo-600 mb-2" />
          <p className="text-sm text-slate-500 font-medium">Đang tải bài học...</p>
        </div>
      }
    >
      <LessonContent />
    </Suspense>
  );
}
