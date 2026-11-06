"use client";

import React, { useState } from "react";
import { Question } from "@/lib/types";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { CheckCircle2, XCircle } from "lucide-react";

interface FillQuestionProps {
  question: Question;
  onSubmit: (answer: string) => void;
  isSubmitted: boolean;
  isCorrect?: boolean;
  explanation?: string;
  disabled?: boolean;
}

export function FillQuestion({
  question,
  onSubmit,
  isSubmitted,
  isCorrect,
  explanation,
  disabled = false,
}: FillQuestionProps) {
  const [selectedOption, setSelectedOption] = useState<string | null>(null);
  const [typedAnswer, setTypedAnswer] = useState("");

  const hasOptions = question.options && question.options.length > 0;

  const handleConfirm = () => {
    const finalAnswer = hasOptions ? (selectedOption || "") : typedAnswer.trim();
    if (!finalAnswer || isSubmitted || disabled) return;
    onSubmit(finalAnswer);
  };

  return (
    <div className="w-full space-y-6">
      <div className="p-4 bg-slate-50 border border-slate-200 rounded-xl">
        <span className="text-xs font-semibold uppercase tracking-wider text-primary mb-1 block">
          Điền từ vào chỗ trống (Fill in the blank)
        </span>
        <h3 className="text-base sm:text-lg font-semibold text-slate-900 leading-snug">
          {question.prompt}
        </h3>
      </div>

      {hasOptions ? (
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          {question.options?.map((option, index) => {
            const isSelected = selectedOption === option;
            let btnStyle =
              "border-slate-200 bg-white hover:border-slate-300 hover:bg-slate-50 text-slate-800";

            if (isSubmitted) {
              if (isSelected) {
                btnStyle = isCorrect
                  ? "border-emerald-500 bg-emerald-50 text-emerald-900 font-semibold"
                  : "border-rose-500 bg-rose-50 text-rose-900 font-semibold";
              }
            } else if (isSelected) {
              btnStyle =
                "border-primary bg-blue-50 text-primary font-semibold ring-2 ring-primary/20";
            }

            return (
              <button
                key={index}
                type="button"
                disabled={isSubmitted || disabled}
                onClick={() => setSelectedOption(option)}
                className={`w-full text-left p-4 rounded-xl border text-sm sm:text-base transition-all flex items-center justify-between gap-3 ${btnStyle} cursor-pointer`}
              >
                <span>{option}</span>
                {isSubmitted && isSelected && (
                  isCorrect ? (
                    <CheckCircle2 className="w-5 h-5 text-emerald-600 shrink-0" />
                  ) : (
                    <XCircle className="w-5 h-5 text-rose-600 shrink-0" />
                  )
                )}
              </button>
            );
          })}
        </div>
      ) : (
        <div className="space-y-3">
          <label className="text-xs font-semibold text-slate-600 block">
            Nhập từ hoặc cụm từ thích hợp:
          </label>
          <Input
            type="text"
            placeholder="Nhập câu trả lời..."
            value={typedAnswer}
            onChange={(e) => setTypedAnswer(e.target.value)}
            disabled={isSubmitted || disabled}
            className="text-base p-4"
          />
        </div>
      )}

      {!isSubmitted && (
        <div className="flex justify-end pt-2">
          <Button
            size="lg"
            onClick={handleConfirm}
            disabled={
              (hasOptions ? !selectedOption : !typedAnswer.trim()) ||
              isSubmitted ||
              disabled
            }
            className="w-full sm:w-auto px-8"
          >
            Xác nhận câu trả lời
          </Button>
        </div>
      )}

      {isSubmitted && explanation && (
        <div
          className={`p-4 rounded-xl border text-sm space-y-1 ${
            isCorrect
              ? "bg-emerald-50 border-emerald-200 text-emerald-900"
              : "bg-rose-50 border-rose-200 text-rose-900"
          }`}
        >
          <div className="font-semibold flex items-center gap-2">
            {isCorrect ? (
              <CheckCircle2 className="w-4 h-4 text-emerald-600" />
            ) : (
              <XCircle className="w-4 h-4 text-rose-600" />
            )}
            <span>{isCorrect ? "Chính xác!" : "Chưa chính xác"}</span>
          </div>
          <p className="leading-relaxed">{explanation}</p>
        </div>
      )}
    </div>
  );
}
