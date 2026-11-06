"use client";

import React, { useState } from "react";
import { Question } from "@/lib/types";
import { Button } from "@/components/ui/button";
import { CheckCircle2, XCircle } from "lucide-react";

interface McqQuestionProps {
  question: Question;
  onSubmit: (answer: string) => void;
  isSubmitted: boolean;
  isCorrect?: boolean;
  explanation?: string;
  disabled?: boolean;
}

export function McqQuestion({
  question,
  onSubmit,
  isSubmitted,
  isCorrect,
  explanation,
  disabled = false,
}: McqQuestionProps) {
  const [selectedOption, setSelectedOption] = useState<string | null>(null);

  const handleSelect = (option: string) => {
    if (isSubmitted || disabled) return;
    setSelectedOption(option);
  };

  const handleConfirm = () => {
    if (!selectedOption || isSubmitted || disabled) return;
    onSubmit(selectedOption);
  };

  return (
    <div className="w-full space-y-6">
      <div className="p-4 bg-slate-50 border border-slate-200 rounded-xl">
        <span className="text-xs font-semibold uppercase tracking-wider text-primary mb-1 block">
          Câu hỏi trắc nghiệm
        </span>
        <h3 className="text-base sm:text-lg font-semibold text-slate-900 leading-snug">
          {question.prompt}
        </h3>
      </div>

      <div className="grid grid-cols-1 gap-3">
        {question.options?.map((option, index) => {
          const isSelected = selectedOption === option;
          let btnStyle = "border-slate-200 bg-white hover:border-slate-300 hover:bg-slate-50 text-slate-800";

          if (isSubmitted) {
            if (isSelected) {
              btnStyle = isCorrect
                ? "border-emerald-500 bg-emerald-50 text-emerald-900 font-semibold"
                : "border-rose-500 bg-rose-50 text-rose-900 font-semibold";
            }
          } else if (isSelected) {
            btnStyle = "border-primary bg-blue-50 text-primary font-semibold ring-2 ring-primary/20";
          }

          return (
            <button
              key={index}
              type="button"
              disabled={isSubmitted || disabled}
              onClick={() => handleSelect(option)}
              className={`w-full text-left p-4 rounded-xl border text-sm sm:text-base transition-all flex items-center justify-between gap-3 ${btnStyle} cursor-pointer`}
            >
              <div className="flex items-center gap-3">
                <span className="w-7 h-7 rounded-lg border border-slate-200 bg-white flex items-center justify-center text-xs font-bold text-slate-600 shrink-0">
                  {String.fromCharCode(65 + index)}
                </span>
                <span>{option}</span>
              </div>

              {isSubmitted && isSelected && (
                <div>
                  {isCorrect ? (
                    <CheckCircle2 className="w-5 h-5 text-emerald-600" />
                  ) : (
                    <XCircle className="w-5 h-5 text-rose-600" />
                  )}
                </div>
              )}
            </button>
          );
        })}
      </div>

      {!isSubmitted && (
        <div className="flex justify-end pt-2">
          <Button
            size="lg"
            onClick={handleConfirm}
            disabled={!selectedOption || disabled}
            className="w-full sm:w-auto px-8"
          >
            Kiểm tra đáp án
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
                <span>Chính xác!</span>
              </>
            ) : (
              <>
                <XCircle className="w-4 h-4 text-rose-600" />
                <span>Chưa chuẩn xác!</span>
              </>
            )}
          </div>
          <p className="leading-relaxed">{explanation}</p>
        </div>
      )}
    </div>
  );
}
