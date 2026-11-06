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
  // Support both Record<string, string> from backend and Array<{ left: string; right: string }>
  const pairs = React.useMemo<Array<{ left: string; right: string }>>(() => {
    if (!question.pairs) return [];
    if (Array.isArray(question.pairs)) {
      return question.pairs;
    }
    return Object.entries(question.pairs).map(([left, right]) => ({ left, right }));
  }, [question.pairs]);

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
  }, [question, pairs]);

  const handleLeftClick = (left: string) => {
    if (isSubmitted || disabled) return;
    if (matchedPairs[left]) {
      // Unmatch
      setMatchedPairs((prev) => {
        const next = { ...prev };
        delete next[left];
        return next;
      });
      return;
    }
    setSelectedLeft(left);
    setMismatchError(false);

    if (selectedRight) {
      pairUp(left, selectedRight);
    }
  };

  const handleRightClick = (right: string) => {
    if (isSubmitted || disabled) return;
    const existingLeft = Object.keys(matchedPairs).find((k) => matchedPairs[k] === right);
    if (existingLeft) {
      // Unmatch
      setMatchedPairs((prev) => {
        const next = { ...prev };
        delete next[existingLeft];
        return next;
      });
      return;
    }
    setSelectedRight(right);
    setMismatchError(false);

    if (selectedLeft) {
      pairUp(selectedLeft, right);
    }
  };

  const pairUp = (left: string, right: string) => {
    setMatchedPairs((prev) => ({ ...prev, [left]: right }));
    setSelectedLeft(null);
    setSelectedRight(null);
  };

  const allMatched = pairs.length > 0 && Object.keys(matchedPairs).length === pairs.length;

  const handleFinish = () => {
    if (!allMatched || isSubmitted || disabled) return;
    onSubmit(matchedPairs);
  };

  const handleResetPairs = () => {
    if (disabled) return;
    setMatchedPairs({});
    setSelectedLeft(null);
    setSelectedRight(null);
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
          className={`p-4 rounded-xl border text-sm space-y-2 ${
            isCorrect
              ? "bg-emerald-50 border-emerald-200 text-emerald-900"
              : "bg-rose-50 border-rose-200 text-rose-900"
          }`}
        >
          <div className="font-semibold flex items-center justify-between">
            <div className="flex items-center gap-2">
              <CheckCircle2 className={`w-4 h-4 ${isCorrect ? "text-emerald-600" : "text-rose-600"}`} />
              <span>{isCorrect ? "Ghép cặp chính xác!" : "Ghép cặp chưa đúng"}</span>
            </div>
            {!isCorrect && (
              <Button
                type="button"
                variant="outline"
                size="sm"
                onClick={handleResetPairs}
                className="h-7 text-xs bg-white text-rose-700 border-rose-300 hover:bg-rose-50"
              >
                Ghép lại
              </Button>
            )}
          </div>
          <p className="leading-relaxed">{explanation}</p>
        </div>
      )}
    </div>
  );
}
