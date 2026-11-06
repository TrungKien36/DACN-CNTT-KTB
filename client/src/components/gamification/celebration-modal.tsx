"use client";

import React, { useEffect } from "react";
import confetti from "canvas-confetti";
import { Button } from "@/components/ui/button";
import { Zap, Trophy, ArrowRight, Home } from "lucide-react";
import Link from "next/link";

interface CelebrationModalProps {
  isOpen: boolean;
  xpAwarded: number;
  streak: number;
  nextLessonId?: string;
  onClose: () => void;
}

export function CelebrationModal({
  isOpen,
  xpAwarded,
  streak,
  nextLessonId,
  onClose,
}: CelebrationModalProps) {
  useEffect(() => {
    if (isOpen) {
      // Fire confetti bursts
      confetti({
        particleCount: 80,
        spread: 70,
        origin: { y: 0.6 },
      });
    }
  }, [isOpen]);

  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-900/60 backdrop-blur-xs">
      <div className="w-full max-w-md bg-white rounded-2xl p-6 sm:p-8 shadow-2xl border border-slate-200 text-center animate-in zoom-in-95 duration-200">
        <div className="w-16 h-16 rounded-2xl bg-amber-100 border border-amber-200 mx-auto flex items-center justify-center text-amber-600 mb-4 shadow-sm">
          <Trophy className="w-9 h-9" />
        </div>

        <h2 className="text-xl sm:text-2xl font-bold text-slate-900">
          Bài học hoàn thành xuất sắc!
        </h2>
        <p className="text-sm text-slate-500 mt-1">
          Bạn vừa tích lũy thêm kiến thức mới vào lộ trình ngoại ngữ.
        </p>

        {/* Rewards summary */}
        <div className="grid grid-cols-2 gap-3 my-6">
          <div className="p-4 rounded-xl bg-blue-50 border border-blue-200 flex flex-col items-center">
            <div className="flex items-center gap-1 text-blue-600 font-bold text-lg">
              <Zap className="w-5 h-5 fill-blue-500" />
              <span>+{xpAwarded}</span>
            </div>
            <span className="text-xs text-blue-700 font-medium mt-0.5">Điểm kinh nghiệm</span>
          </div>

          <div className="p-4 rounded-xl bg-amber-50 border border-amber-200 flex flex-col items-center">
            <div className="flex items-center gap-1 text-amber-600 font-bold text-lg">
              <span>🔥 {streak}</span>
            </div>
            <span className="text-xs text-amber-700 font-medium mt-0.5">Ngày chuỗi liên tục</span>
          </div>
        </div>

        {/* Action buttons */}
        <div className="flex flex-col sm:flex-row items-center gap-3">
          <Link href="/dashboard" className="w-full">
            <Button
              variant="outline"
              size="lg"
              className="w-full gap-2"
              onClick={onClose}
            >
              <Home className="w-4 h-4" />
              <span>Về Lộ trình</span>
            </Button>
          </Link>

          {nextLessonId && (
            <Link href={`/lesson/${nextLessonId}`} className="w-full">
              <Button
                variant="default"
                size="lg"
                className="w-full gap-2 bg-primary hover:bg-primary-hover"
                onClick={onClose}
              >
                <span>Bài tiếp theo</span>
                <ArrowRight className="w-4 h-4" />
              </Button>
            </Link>
          )}
        </div>
      </div>
    </div>
  );
}
