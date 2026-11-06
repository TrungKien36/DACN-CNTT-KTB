"use client";

import React, { useState, useId } from "react";
import { useParams, useRouter } from "next/navigation";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { getApiService } from "@/services";
import { useAuthStore } from "@/lib/store/auth-store";
import { Question } from "@/lib/types";
import { McqQuestion } from "@/components/lesson/mcq-question";
import { MatchingQuestion } from "@/components/lesson/matching-question";
import { ScrambleQuestion } from "@/components/lesson/scramble-question";
import { ListeningQuestion } from "@/components/lesson/listening-question";
import { FillQuestion } from "@/components/lesson/fill-question";
import { CelebrationModal } from "@/components/gamification/celebration-modal";
import { Progress } from "@/components/ui/progress";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import {
  X,
  Heart,
  AlertTriangle,
  RotateCcw,
  Sparkles,
  ArrowRight,
  Loader2,
} from "lucide-react";

export default function LessonPage() {
  const params = useParams();
  const router = useRouter();
  const lessonId = String(params.id);
  const { user, demoMode, syncStats } = useAuthStore();

  const [questionIndex, setQuestionIndex] = useState(0);
  const [isAnswerSubmitted, setIsAnswerSubmitted] = useState(false);
  const [lastCorrect, setLastCorrect] = useState<boolean | undefined>(undefined);
  const [lastExplanation, setLastExplanation] = useState<string | undefined>(undefined);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [heartsEmptyModal, setHeartsEmptyModal] = useState(false);
  const [isCompletedCelebration, setIsCompletedCelebration] = useState(false);
  const [xpAwarded, setXpAwarded] = useState(50);
  const [unlockedId, setUnlockedId] = useState<string | null | undefined>(undefined);

  // Attempt UUID and network error retry state
  const [currentAttemptId, setCurrentAttemptId] = useState<string>(() =>
    typeof crypto !== "undefined" && crypto.randomUUID ? crypto.randomUUID() : "00000000-0000-0000-0000-000000000001"
  );
  const [pendingPayload, setPendingPayload] = useState<any>(null);
  const [submitError, setSubmitError] = useState<string | null>(null);

  // Track correctly answered questions to ensure full completion before ending
  const [correctQuestionIds, setCorrectQuestionIds] = useState<Set<string>>(() => new Set());
  const [revisitNotice, setRevisitNotice] = useState<string | null>(null);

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
  const maxHearts = user?.stats?.maxHearts ?? 5;

  const handleAnswerSubmit = async (answerPayload: any, isNetworkRetry = false) => {
    if (!currentQuestion || isSubmitting) return;

    setIsSubmitting(true);
    setSubmitError(null);
    setRevisitNotice(null);

    // Retain attemptId on network retry of same payload; new semantic attempt gets new UUID
    let attemptId = currentAttemptId;
    if (!isNetworkRetry) {
      attemptId =
        typeof crypto !== "undefined" && crypto.randomUUID
          ? crypto.randomUUID()
          : "00000000-0000-0000-0000-000000000001";
      setCurrentAttemptId(attemptId);
      setPendingPayload(answerPayload);
    }

    try {
      const api = getApiService();
      const res = await api.submitAnswer(lessonId, {
        questionId: currentQuestion.id,
        answer: answerPayload,
        attemptId,
      });

      setLastCorrect(res.correct);
      setLastExplanation(res.explanation);
      setIsAnswerSubmitted(true);
      setPendingPayload(null);
      syncStats(res.stats);

      if (res.correct) {
        setCorrectQuestionIds((prev) => new Set(prev).add(currentQuestion.id));
      }
    } catch (err: any) {
      if (
        err?.response?.status === 409 ||
        err?.error?.code === "HEARTS_EMPTY" ||
        err?.message?.includes("Hết tim")
      ) {
        setHeartsEmptyModal(true);
      } else {
        const msg = err?.error?.message || err?.message || "Lỗi nộp bài qua mạng.";
        setSubmitError(msg);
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
    // New semantic attempt gets a fresh UUID
    if (typeof crypto !== "undefined" && crypto.randomUUID) {
      setCurrentAttemptId(crypto.randomUUID());
    }
  };

  const handleNextQuestion = async () => {
    // If current was wrong, require retry or schedule revisit
    if (!lastCorrect) {
      setRevisitNotice("Câu trả lời chưa đúng. Bạn có thể làm lại câu này ngay hoặc tiếp tục và ôn lại trước khi hoàn thành.");
    }

    if (questionIndex < questions.length - 1) {
      setQuestionIndex((prev) => prev + 1);
      setIsAnswerSubmitted(false);
      setLastCorrect(undefined);
      setLastExplanation(undefined);
      setSubmitError(null);
      setRevisitNotice(null);
      if (typeof crypto !== "undefined" && crypto.randomUUID) {
        setCurrentAttemptId(crypto.randomUUID());
      }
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
            `Backend yêu cầu hoàn thành đúng tất cả ${totalQuestions} câu hỏi. Đang chuyển về câu ${nextIncompleteIdx + 1} để làm lại.`
          );
          setTimeout(() => {
            setQuestionIndex(nextIncompleteIdx);
            setIsAnswerSubmitted(false);
            setLastCorrect(undefined);
            setLastExplanation(undefined);
            setSubmitError(null);
            setRevisitNotice(null);
            if (typeof crypto !== "undefined" && crypto.randomUUID) {
              setCurrentAttemptId(crypto.randomUUID());
            }
          }, 1500);
          return;
        }
      }

      // All questions are answered correctly: proceed to complete
      try {
        const api = getApiService();
        const res = await api.completeLesson(lessonId);
        syncStats(res.stats);
        setXpAwarded(res.xpAwarded);
        setUnlockedId(res.unlockedLessonId);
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
            indicatorColor="bg-emerald-500"
          />
        </div>

        {/* Hearts */}
        <div className="flex items-center gap-1.5 px-3 py-1 rounded-full bg-rose-50 border border-rose-200 text-rose-600 font-bold text-sm">
          <Heart className="w-4 h-4 fill-rose-500 text-rose-500" />
          <span>{hearts}</span>
        </div>
      </div>

      {/* Question Container */}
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

          {currentQuestion?.type === "mcq" && (
            <McqQuestion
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
              question={currentQuestion}
              onSubmit={handleAnswerSubmit}
              isSubmitted={isAnswerSubmitted}
              isCorrect={lastCorrect}
              explanation={lastExplanation}
              disabled={isSubmitting}
            />
          )}

          {/* Fallback for any unknown question type to prevent silent empty screen */}
          {currentQuestion &&
            !["mcq", "matching", "order", "scramble", "fill", "listening"].includes(
              currentQuestion.type
            ) && (
              <McqQuestion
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
                      ? "Hoàn thành bài học"
                      : "Kiểm tra các câu cần làm lại"
                    : "Câu tiếp theo"}
                </span>
                <ArrowRight className="w-4 h-4" />
              </Button>
            </div>
          )}
        </CardContent>
      </Card>

      {/* Hearts Empty Modal (409 HEARTS_EMPTY) */}
      {heartsEmptyModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-900/60 backdrop-blur-xs">
          <div className="max-w-md w-full bg-white rounded-2xl p-6 text-center space-y-4 shadow-2xl border border-slate-200">
            <div className="w-16 h-16 rounded-full bg-rose-100 text-rose-600 mx-auto flex items-center justify-center">
              <Heart className="w-8 h-8 fill-rose-500" />
            </div>
            <h3 className="text-xl font-bold text-slate-900">Bạn đã hết tim!</h3>
            <p className="text-sm text-slate-600 leading-relaxed">
              Mỗi câu trả lời sai trừ 1 tim. Để tiếp tục hành trình học, bạn có thể hoàn thành bài ôn tập nhanh để hồi tim.
            </p>
            <div className="flex flex-col sm:flex-row gap-2 pt-2">
              <Link href="/dashboard" className="w-full">
                <Button variant="outline" className="w-full">
                  Về Lộ trình
                </Button>
              </Link>
              <Button
                className="w-full bg-emerald-600 hover:bg-emerald-700"
                onClick={async () => {
                  try {
                    const api = getApiService();
                    const res = await api.completeReview("review_quick");
                    syncStats(res.stats);
                    setHeartsEmptyModal(false);
                  } catch (err: any) {
                    alert(err.message || "Không thể hồi tim lúc này.");
                  }
                }}
              >
                Về lộ trình ôn tập hồi tim
              </Button>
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
