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
  const [unlockedId, setUnlockedId] = useState<string | undefined>(undefined);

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

  const handleAnswerSubmit = async (answerPayload: any) => {
    if (!currentQuestion || isSubmitting) return;

    setIsSubmitting(true);
    const attemptId = `att_${lessonId}_${currentQuestion.id}_${Date.now()}`;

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
      syncStats(res.stats);
    } catch (err: any) {
      if (
        err?.response?.status === 409 ||
        err?.error?.code === "HEARTS_EMPTY" ||
        err?.message?.includes("Hết tim")
      ) {
        setHeartsEmptyModal(true);
      } else {
        alert(err?.error?.message || err?.message || "Lỗi nộp bài.");
      }
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleNextQuestion = async () => {
    if (questionIndex < questions.length - 1) {
      setQuestionIndex((prev) => prev + 1);
      setIsAnswerSubmitted(false);
      setLastCorrect(undefined);
      setLastExplanation(undefined);
    } else {
      // Completed last question! Call completeLesson endpoint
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

          {currentQuestion?.type === "scramble" && (
            <ScrambleQuestion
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

          {/* Next Button Footer after answering */}
          {isAnswerSubmitted && (
            <div className="pt-6 mt-6 border-t border-slate-100 flex items-center justify-end">
              <Button
                size="lg"
                onClick={handleNextQuestion}
                className="bg-primary hover:bg-primary-hover gap-2"
              >
                <span>
                  {questionIndex === questions.length - 1
                    ? "Xem kết quả bài học"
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
                Ôn tập hồi tim ngay (+2)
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
        nextLessonId={unlockedId}
        onClose={() => router.push("/dashboard")}
      />
    </div>
  );
}
