"use client";

import React, { useState, useEffect } from "react";
import { Question } from "@/lib/types";
import { Button } from "@/components/ui/button";
import { CheckCircle2, Shuffle } from "lucide-react";

interface MatchingQuestionProps {
  question: Question;
  onSubmit: (answer: any) => void;
  isSubmitted: boolean;
  isCorrect?: boolean;
  explanation?: string;
  disabled?: boolean;
}

export function MatchingQuestion({
  question,
  onSubmit,
  isSubmitted,
  isCorrect,
  explanation,
  disabled = false,
}: MatchingQuestionProps) {
  const pairs = question.pairs || [];
  const [selectedLeft, setSelectedLeft] = useState<string | null>(null);
  const [selectedRight, setSelectedRight] = useState<string | null>(null);
  const [matchedPairs, setMatchedPairs] = useState<Record<string, string>>({});
  const [shuffledRights, setShuffledRights] = useState<string[]>([]);
  const [mismatchError, setMismatchError] = useState(false);

  useEffect(() => {
    // Shuffle right column
    const rights = pairs.map((p) => p.right);
    const shuffled = [...rights].sort(() => Math.random() - 0.5);
    setShuffledRights(shuffled);
    setMatchedPairs({});
    setSelectedLeft(null);
    setSelectedRight(null);
  }, [question]);

  const handleLeftClick = (left: string) => {
    if (isSubmitted || disabled || matchedPairs[left]) return;
    setSelectedLeft(left);
    setMismatchError(false);

    if (selectedRight) {
      checkMatch(left, selectedRight);
    }
  };

  const handleRightClick = (right: string) => {
    if (
      isSubmitted ||
      disabled ||
      Object.values(matchedPairs).includes(right)
    )
      return;
    setSelectedRight(right);
    setMismatchError(false);

    if (selectedLeft) {
      checkMatch(selectedLeft, right);
    }
  };

  const checkMatch = (left: string, right: string) => {
    const found = pairs.find((p) => p.left === left && p.right === right);
    if (found) {
      setMatchedPairs((prev) => ({ ...prev, [left]: right }));
      setSelectedLeft(null);
      setSelectedRight(null);
    } else {
      setMismatchError(true);
      setTimeout(() => {
        setSelectedLeft(null);
        setSelectedRight(null);
        setMismatchError(false);
      }, 700);
    }
  };

  const allMatched = pairs.length > 0 && Object.keys(matchedPairs).length === pairs.length;

  const handleFinish = () => {
    if (!allMatched || isSubmitted || disabled) return;
    onSubmit(matchedPairs);
  };

  return (
    <div className="w-full space-y-6">
      <div className="p-4 bg-slate-50 border border-slate-200 rounded-xl">
        <span className="text-xs font-semibold uppercase tracking-wider text-primary mb-1 block">
          Ghép thẻ từ vựng (Matching Pairs)
        </span>
        <h3 className="text-base sm:text-lg font-semibold text-slate-900 leading-snug">
          {question.prompt}
        </h3>
      </div>

      <div className="grid grid-cols-2 gap-3 sm:gap-4">
        {/* Left column (English) */}
        <div className="space-y-2.5">
          <span className="text-xs font-semibold text-slate-500 uppercase tracking-wide">
            Từ tiếng Anh
          </span>
          {pairs.map((p, idx) => {
            const isMatched = !!matchedPairs[p.left];
            const isSelected = selectedLeft === p.left;

            let style = "bg-white border-slate-200 hover:border-slate-300 text-slate-800";
            if (isMatched) {
              style = "bg-emerald-50 border-emerald-400 text-emerald-800 opacity-80 cursor-default";
            } else if (isSelected) {
              style = mismatchError
                ? "bg-rose-50 border-rose-400 text-rose-800 animate-shake"
                : "bg-blue-50 border-primary text-primary font-semibold ring-2 ring-primary/20";
            }

            return (
              <button
                key={idx}
                type="button"
                disabled={isMatched || isSubmitted || disabled}
                onClick={() => handleLeftClick(p.left)}
                className={`w-full p-3.5 rounded-xl border text-sm sm:text-base font-medium transition-all text-left flex items-center justify-between cursor-pointer ${style}`}
              >
                <span>{p.left}</span>
                {isMatched && <CheckCircle2 className="w-4 h-4 text-emerald-600" />}
              </button>
            );
          })}
        </div>

        {/* Right column (Vietnamese) */}
        <div className="space-y-2.5">
          <span className="text-xs font-semibold text-slate-500 uppercase tracking-wide">
            Nghĩa tiếng Việt
          </span>
          {shuffledRights.map((right, idx) => {
            const isMatched = Object.values(matchedPairs).includes(right);
            const isSelected = selectedRight === right;

            let style = "bg-white border-slate-200 hover:border-slate-300 text-slate-800";
            if (isMatched) {
              style = "bg-emerald-50 border-emerald-400 text-emerald-800 opacity-80 cursor-default";
            } else if (isSelected) {
              style = mismatchError
                ? "bg-rose-50 border-rose-400 text-rose-800 animate-shake"
                : "bg-blue-50 border-primary text-primary font-semibold ring-2 ring-primary/20";
            }

            return (
              <button
                key={idx}
                type="button"
                disabled={isMatched || isSubmitted || disabled}
                onClick={() => handleRightClick(right)}
                className={`w-full p-3.5 rounded-xl border text-sm sm:text-base font-medium transition-all text-left flex items-center justify-between cursor-pointer ${style}`}
              >
                <span>{right}</span>
                {isMatched && <CheckCircle2 className="w-4 h-4 text-emerald-600" />}
              </button>
            );
          })}
        </div>
      </div>

      {!isSubmitted && (
        <div className="flex justify-between items-center pt-2">
          <div className="text-xs text-slate-500">
            Đã ghép: <strong>{Object.keys(matchedPairs).length}</strong>/{pairs.length} cặp
          </div>
          <Button
            size="lg"
            onClick={handleFinish}
            disabled={!allMatched || disabled}
            className="w-full sm:w-auto px-8"
          >
            Xác nhận hoàn tất
          </Button>
        </div>
      )}

      {isSubmitted && explanation && (
        <div
          className={`p-4 rounded-xl border text-sm ${
            isCorrect
              ? "bg-emerald-50 border-emerald-200 text-emerald-900"
              : "bg-rose-50 border-rose-200 text-rose-900"
          }`}
        >
          <div className="font-semibold mb-1 flex items-center gap-2">
            <CheckCircle2 className="w-4 h-4 text-emerald-600" />
            <span>Ghép cặp chính xác!</span>
          </div>
          <p className="leading-relaxed">{explanation}</p>
        </div>
      )}
    </div>
  );
}
