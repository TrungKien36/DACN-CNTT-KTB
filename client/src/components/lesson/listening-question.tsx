"use client";

import React, { useState } from "react";
import { Question } from "@/lib/types";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Volume2, CheckCircle2, XCircle, Play, Pause } from "lucide-react";

interface ListeningQuestionProps {
  question: Question;
  onSubmit: (answer: string) => void;
  isSubmitted: boolean;
  isCorrect?: boolean;
  explanation?: string;
  disabled?: boolean;
}

export function ListeningQuestion({
  question,
  onSubmit,
  isSubmitted,
  isCorrect,
  explanation,
  disabled = false,
}: ListeningQuestionProps) {
  const [typedAnswer, setTypedAnswer] = useState("");
  const [isPlaying, setIsPlaying] = useState(false);
  const [speechRate, setSpeechRate] = useState<number>(1.0);

  const audioText =
    question.audioText ||
    "We need to finalize the quarterly budget report before Friday.";

  const playAudio = () => {
    if (typeof window === "undefined" || !("speechSynthesis" in window)) {
      alert("Trình duyệt không hỗ trợ Web Speech Synthesis API.");
      return;
    }

    window.speechSynthesis.cancel();
    const utterance = new SpeechSynthesisUtterance(audioText);
    utterance.lang = "en-US";
    utterance.rate = speechRate;

    utterance.onstart = () => setIsPlaying(true);
    utterance.onend = () => setIsPlaying(false);
    utterance.onerror = () => setIsPlaying(false);

    window.speechSynthesis.speak(utterance);
  };

  const handleConfirm = () => {
    if (!typedAnswer.trim() || isSubmitted || disabled) return;
    onSubmit(typedAnswer.trim());
  };

  return (
    <div className="w-full space-y-6">
      <div className="p-4 bg-slate-50 border border-slate-200 rounded-xl">
        <span className="text-xs font-semibold uppercase tracking-wider text-primary mb-1 block">
          Nghe và điền từ còn thiếu (Listening & Fill)
        </span>
        <h3 className="text-base sm:text-lg font-semibold text-slate-900 leading-snug">
          {question.prompt}
        </h3>
      </div>

      {/* Audio Play Center */}
      <div className="p-6 bg-white border border-slate-200 rounded-xl flex flex-col items-center justify-center gap-4 text-center">
        <div className="flex items-center gap-3">
          <Button
            type="button"
            size="lg"
            variant="default"
            onClick={playAudio}
            className="rounded-full h-16 w-16 p-0 shadow-md hover:scale-105 transition-transform bg-primary"
            title="Nghe câu phát âm tiếng Anh"
          >
            {isPlaying ? (
              <Pause className="w-7 h-7 text-white animate-pulse" />
            ) : (
              <Volume2 className="w-7 h-7 text-white" />
            )}
          </Button>

          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={() => setSpeechRate((r) => (r === 1.0 ? 0.75 : 1.0))}
            className="text-xs h-8"
          >
            Tốc độ: {speechRate}x
          </Button>
        </div>

        <p className="text-xs text-slate-500">
          Nhấn vào biểu tượng loa để nghe giọng đọc chuẩn bản xứ Mỹ (en-US). Bạn có thể bấm nghe lại nhiều lần.
        </p>

        {/* Display sentence with blank */}
        <div className="p-4 bg-slate-50 rounded-lg text-slate-800 text-sm sm:text-base font-medium">
          &ldquo;We need to <span className="underline font-bold text-primary decoration-2 underline-offset-4">[ . . . . . . . . ]</span> the quarterly budget report before Friday.&rdquo;
        </div>
      </div>

      {/* Input area */}
      <div className="space-y-3">
        <label htmlFor="listen-input" className="text-xs font-semibold text-slate-600 uppercase tracking-wide block">
          Nhập từ bạn nghe được:
        </label>
        <div className="flex gap-2">
          <Input
            id="listen-input"
            type="text"
            placeholder="Ví dụ: finalize"
            value={typedAnswer}
            onChange={(e) => setTypedAnswer(e.target.value)}
            disabled={isSubmitted || disabled}
            onKeyDown={(e) => {
              if (e.key === "Enter") {
                handleConfirm();
              }
            }}
            className="text-base"
          />
        </div>

        {/* Quick word suggestions from prompt if available */}
        {question.options && !isSubmitted && (
          <div className="flex flex-wrap items-center gap-2 pt-1">
            <span className="text-xs text-slate-400">Gợi ý từ:</span>
            {question.options.map((opt, i) => (
              <button
                key={i}
                type="button"
                onClick={() => setTypedAnswer(opt)}
                className="text-xs px-2.5 py-1 rounded-md bg-slate-100 text-slate-600 hover:bg-slate-200 transition-colors"
              >
                {opt}
              </button>
            ))}
          </div>
        )}
      </div>

      {!isSubmitted && (
        <div className="flex justify-end pt-2">
          <Button
            size="lg"
            onClick={handleConfirm}
            disabled={!typedAnswer.trim() || disabled}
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
