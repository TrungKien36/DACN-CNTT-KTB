"use client";

import React from "react";
import Link from "next/link";
import { Lesson } from "@/lib/types";
import { Check, Lock, Play, Sparkles, Heart } from "lucide-react";
import { Badge } from "@/components/ui/badge";

interface LearningPathProps {
  lessons: Lesson[];
  courseTitle: string;
  allowReview?: boolean;
}

export function LearningPath({
  lessons,
  courseTitle,
  allowReview = false,
}: LearningPathProps) {
  return (
    <div className="w-full flex flex-col items-center py-6 min-w-0">
      {/* Path Header */}
      <div className="text-center mb-8 px-2">
        <Badge variant="outline" className="mb-2 bg-white text-primary border-blue-200">
          Lộ trình bài học ngắn (Micro-learning)
        </Badge>
        <h2 className="text-xl sm:text-2xl font-bold text-slate-900 break-words">{courseTitle}</h2>
        <p className="text-xs sm:text-sm text-slate-500 mt-1 max-w-sm mx-auto">
          Mỗi bài học kéo dài 3-5 phút với 4 dạng bài tập phản xạ tương tác
        </p>
      </div>

      {/* Nodes Map */}
      <div className="relative flex flex-col items-center gap-8 w-full max-w-md">
        {/* Vertical line connecting nodes */}
        <div className="absolute top-8 bottom-8 left-1/2 -translate-x-1/2 w-1 bg-slate-200 -z-0" />

        {lessons.map((lesson, idx) => {
          const isCompleted = lesson.completed;
          const isLocked = lesson.locked;
          const isActive = !isCompleted && !isLocked;

          // Alternate slight horizontal offset for Duolingo-like path winding
          const offsetClass =
            idx % 3 === 1
              ? "translate-x-4 sm:translate-x-8"
              : idx % 3 === 2
              ? "-translate-x-4 sm:-translate-x-8"
              : "translate-x-0";

          const lessonUrl = isCompleted && allowReview
            ? `/lesson/${lesson.id}?mode=review`
            : `/lesson/${lesson.id}`;

          return (
            <div
              key={lesson.id}
              className={`relative z-10 flex flex-col items-center transition-transform ${offsetClass}`}
            >
              {isActive && (
                <div className="mb-2 bg-primary text-white text-[11px] font-bold px-3 py-0.5 rounded-full shadow-md animate-bounce flex items-center gap-1">
                  <Sparkles className="w-3 h-3" />
                  <span>BÀI HIỆN TẠI</span>
                </div>
              )}

              {isCompleted && allowReview && (
                <div className="mb-1 bg-rose-50 text-rose-700 border border-rose-200 text-[10px] font-bold px-2 py-0.5 rounded-full shadow-xs flex items-center gap-1">
                  <Heart className="w-2.5 h-2.5 fill-rose-500 text-rose-500" />
                  <span>ÔN TẬP HỒI TIM</span>
                </div>
              )}

              {isLocked ? (
                <div
                  className="w-16 h-16 rounded-full bg-slate-200 border-4 border-slate-300 flex items-center justify-center text-slate-400 shadow-sm cursor-not-allowed"
                  title="Bài học đang khóa. Hoàn thành bài trước để mở khóa."
                >
                  <Lock className="w-6 h-6" />
                </div>
              ) : (
                <Link
                  href={lessonUrl}
                  className={`w-16 h-16 rounded-full flex items-center justify-center shadow-lg transition-transform hover:scale-105 active:scale-95 cursor-pointer border-4 ${
                    isCompleted
                      ? "bg-emerald-500 border-emerald-300 text-white"
                      : "bg-primary border-blue-300 text-white animate-pulse"
                  }`}
                  title={
                    isCompleted && allowReview
                      ? `Ôn tập ${lesson.title} để hồi +1 tim`
                      : lesson.title
                  }
                >
                  {isCompleted ? (
                    <Check className="w-8 h-8 stroke-[3]" />
                  ) : (
                    <Play className="w-7 h-7 fill-white translate-x-0.5" />
                  )}
                </Link>
              )}

              <div className="mt-2 text-center max-w-[200px]">
                <h4
                  className={`text-xs sm:text-sm font-semibold line-clamp-2 ${
                    isLocked ? "text-slate-400" : "text-slate-800"
                  }`}
                >
                  {lesson.title}
                </h4>
                <span className="text-[10px] text-slate-500 block">
                  {isCompleted && allowReview
                    ? "Chạm để ôn tập hồi tim (+1 tim)"
                    : isCompleted
                    ? "Đã hoàn thành"
                    : `Chặng ${lesson.order}`}
                </span>
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}
