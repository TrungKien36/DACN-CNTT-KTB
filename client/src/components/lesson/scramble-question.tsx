"use client";

import React, { useState, useEffect } from "react";
import { Question } from "@/lib/types";
import { Button } from "@/components/ui/button";
import { CheckCircle2, XCircle, RotateCcw } from "lucide-react";

interface ScrambleQuestionProps {
  question: Question;
  onSubmit: (answer: string[]) => void;
  isSubmitted: boolean;
  isCorrect?: boolean;
  explanation?: string;
  disabled?: boolean;
}

export function ScrambleQuestion({
  question,
  onSubmit,
  isSubmitted,
  isCorrect,
  explanation,
  disabled = false,
}: ScrambleQuestionProps) {
  const originalTokens = question.tokens || [];
  const [placedTokens, setPlacedTokens] = useState<Array<{ id: number; text: string }>>([]);
  const [bankTokens, setBankTokens] = useState<Array<{ id: number; text: string }>>([]);

  useEffect(() => {
    // Shuffle tokens initially with unique ids
    const tokensWithId = originalTokens.map((text, id) => ({ id, text }));
    const shuffled = [...tokensWithId].sort(() => Math.random() - 0.5);
    setBankTokens(shuffled);
    setPlacedTokens([]);
  }, [question]);

  const handlePick = (item: { id: number; text: string }) => {
    if (isSubmitted || disabled) return;
    setBankTokens((prev) => prev.filter((t) => t.id !== item.id));
    setPlacedTokens((prev) => [...prev, item]);
  };

  const handleReturn = (item: { id: number; text: string }) => {
    if (isSubmitted || disabled) return;
    setPlacedTokens((prev) => prev.filter((t) => t.id !== item.id));
    setBankTokens((prev) => [...prev, item]);
  };

  const handleReset = () => {
    if (isSubmitted || disabled) return;
    const tokensWithId = originalTokens.map((text, id) => ({ id, text }));
    const shuffled = [...tokensWithId].sort(() => Math.random() - 0.5);
    setBankTokens(shuffled);
    setPlacedTokens([]);
  };

  const handleCheck = () => {
    if (placedTokens.length === 0 || isSubmitted || disabled) return;
    onSubmit(placedTokens.map((t) => t.text));
  };

  return (
    <div className="w-full space-y-6">
      <div className="p-4 bg-slate-50 border border-slate-200 rounded-xl">
        <span className="text-xs font-semibold uppercase tracking-wider text-primary mb-1 block">
          Sắp xếp từ thành câu hoàn chỉnh
        </span>
        <h3 className="text-base sm:text-lg font-semibold text-slate-900 leading-snug">
          {question.prompt}
        </h3>
      </div>

      {/* Target sentence area */}
      <div className="min-h-[72px] p-4 bg-white border-2 border-dashed border-slate-300 rounded-xl flex flex-wrap items-center gap-2">
        {placedTokens.length === 0 ? (
          <span className="text-sm text-slate-400 italic">
            Chạm vào các từ bên dưới để ghép thành câu hoàn chỉnh...
          </span>
        ) : (
          placedTokens.map((item) => (
            <button
              key={item.id}
              type="button"
              disabled={isSubmitted || disabled}
              onClick={() => handleReturn(item)}
              className="px-3 py-1.5 rounded-lg bg-blue-50 border border-primary/40 text-primary font-semibold text-sm sm:text-base hover:bg-rose-50 hover:border-rose-300 hover:text-rose-600 transition-colors shadow-xs cursor-pointer"
              title="Nhấn để trả lại thẻ từ"
            >
              {item.text}
            </button>
          ))
        )}
      </div>

      {/* Token bank */}
      <div className="space-y-2">
        <span className="text-xs font-semibold text-slate-500 uppercase tracking-wide">
          Ngân hàng từ vựng
        </span>
        <div className="flex flex-wrap gap-2.5 min-h-[48px]">
          {bankTokens.map((item) => (
            <button
              key={item.id}
              type="button"
              disabled={isSubmitted || disabled}
              onClick={() => handlePick(item)}
              className="px-3.5 py-2 rounded-xl bg-white border border-slate-200 text-slate-800 font-medium text-sm sm:text-base hover:border-slate-300 hover:bg-slate-50 transition-all shadow-xs active:scale-95 cursor-pointer"
            >
              {item.text}
            </button>
          ))}
        </div>
      </div>

      {!isSubmitted && (
        <div className="flex justify-between items-center pt-2">
          <Button
            type="button"
            variant="ghost"
            size="sm"
            onClick={handleReset}
            disabled={placedTokens.length === 0 || disabled}
            className="text-slate-500 hover:text-slate-800"
          >
            <RotateCcw className="w-4 h-4 mr-1.5" />
            Làm lại câu
          </Button>

          <Button
            size="lg"
            onClick={handleCheck}
            disabled={placedTokens.length === 0 || disabled}
            className="w-full sm:w-auto px-8"
          >
            Kiểm tra câu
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
            {isCorrect ? (
              <>
                <CheckCircle2 className="w-4 h-4 text-emerald-600" />
                <span>Tuyệt vời! Cấu trúc câu chuẩn xác.</span>
              </>
            ) : (
              <>
                <XCircle className="w-4 h-4 text-rose-600" />
                <span>Chưa đúng trật tự từ!</span>
              </>
            )}
          </div>
          <p className="leading-relaxed">{explanation}</p>
        </div>
      )}
    </div>
  );
}
