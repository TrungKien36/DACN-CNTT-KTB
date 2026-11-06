"use client";

import React, { useState } from "react";
import { getApiService } from "@/services";
import { SpeakingEvaluation } from "@/lib/types";
import { AudioVisualizer } from "@/components/audio/audio-visualizer";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Card, CardHeader, CardTitle, CardContent } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import {
  Mic,
  Sparkles,
  FileText,
  AlertCircle,
  Loader2,
  CheckCircle2,
  Info,
  Volume2,
  ArrowRight,
} from "lucide-react";

export default function SpeakingCoachPage() {
  const [exam, setExam] = useState<"general" | "ielts" | "toeic">("ielts");
  const [mode, setMode] = useState<"audio" | "text">("audio");
  const [audioBlob, setAudioBlob] = useState<Blob | null>(null);
  const [manualText, setManualText] = useState(
    "I believe continuous learning is essential for career development."
  );
  const [isEvaluating, setIsEvaluating] = useState(false);
  const [evaluation, setEvaluation] = useState<SpeakingEvaluation | null>(null);
  const [error, setError] = useState<string | null>(null);

  const speakingPrompts = {
    general: "Introduce yourself and talk about what you enjoy doing in your spare time.",
    ielts: "Describe a memorable journey you took. You should say where you went, who you were with, and why it was memorable.",
    toeic: "Express your opinion: Do you think companies should allow employees to work remotely permanently?",
  };

  const handleRecordingComplete = (blob: Blob) => {
    setAudioBlob(blob);
  };

  const handleResetAudio = () => {
    setAudioBlob(null);
    setEvaluation(null);
  };

  const handleEvaluate = async () => {
    if (mode === "audio" && !audioBlob) return;
    if (mode === "text" && !manualText.trim()) return;

    setIsEvaluating(true);
    setError(null);

    try {
      const api = getApiService();
      const payload =
        mode === "audio"
          ? { audioBlob: audioBlob!, exam }
          : { text: manualText.trim(), exam };

      const res = await api.evaluateSpeaking(payload);
      setEvaluation(res);
    } catch (err: any) {
      setError(
        err?.error?.message ||
          err?.message ||
          "Không thể chấm điểm bài nói. Vui lòng kiểm tra lại dịch vụ."
      );
    } finally {
      setIsEvaluating(false);
    }
  };

  return (
    <div className="max-w-5xl mx-auto px-4 py-8 space-y-8">
      {/* Header */}
      <div className="space-y-1 border-b border-slate-200 pb-5">
        <div className="flex items-center gap-2">
          <Badge variant="outline" className="bg-blue-50 text-primary border-blue-200">
            AI Speaking Assistant
          </Badge>
          <span className="text-xs text-slate-400">OpenAI Whisper + LLM</span>
        </div>
        <h1 className="text-2xl sm:text-3xl font-extrabold text-slate-900">
          Phòng Luyện AI Speaking Coach
        </h1>
        <p className="text-xs sm:text-sm text-slate-500">
          Thu âm trực tiếp với sóng âm (Waveform), nhận xét phát âm, độ trôi chảy và gợi ý cải thiện ngữ điệu.
        </p>
      </div>

      {/* Main Layout */}
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-8 items-start">
        {/* Input column (7 cols) */}
        <div className="lg:col-span-7 space-y-5">
          {/* Exam selector */}
          <div className="flex flex-wrap gap-2">
            {[
              { id: "general", label: "General Speaking" },
              { id: "ielts", label: "IELTS Speaking Part 2" },
              { id: "toeic", label: "TOEIC Speaking" },
            ].map((tab) => (
              <button
                key={tab.id}
                type="button"
                onClick={() => setExam(tab.id as any)}
                className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all cursor-pointer ${
                  exam === tab.id
                    ? "bg-primary text-white shadow-xs"
                    : "bg-white border border-slate-200 text-slate-600 hover:bg-slate-50"
                }`}
              >
                {tab.label}
              </button>
            ))}
          </div>

          {/* Prompt card */}
          <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 text-xs text-slate-700 space-y-1">
            <span className="font-bold text-slate-900 flex items-center gap-1.5">
              <Volume2 className="w-4 h-4 text-primary" />
              <span>Chủ đề luyện nói ({exam.toUpperCase()}):</span>
            </span>
            <p className="leading-relaxed text-slate-600">{speakingPrompts[exam]}</p>
          </div>

          {/* Mode Switcher */}
          <div className="flex items-center gap-3 border-b border-slate-200 pb-2">
            <button
              type="button"
              onClick={() => {
                setMode("audio");
                setEvaluation(null);
              }}
              className={`text-xs font-bold pb-1 transition-all ${
                mode === "audio"
                  ? "text-primary border-b-2 border-primary"
                  : "text-slate-500 hover:text-slate-800"
              }`}
            >
              Thu âm Micro (Sóng âm)
            </button>
            <button
              type="button"
              onClick={() => {
                setMode("text");
                setEvaluation(null);
              }}
              className={`text-xs font-bold pb-1 transition-all ${
                mode === "text"
                  ? "text-primary border-b-2 border-primary"
                  : "text-slate-500 hover:text-slate-800"
              }`}
            >
              Nhập văn bản (Text-only)
            </button>
          </div>

          {mode === "audio" ? (
            <div className="space-y-4">
              <AudioVisualizer
                onRecordingComplete={handleRecordingComplete}
                onReset={handleResetAudio}
                disabled={isEvaluating}
              />

              <div className="flex justify-end">
                <Button
                  size="lg"
                  onClick={handleEvaluate}
                  disabled={!audioBlob || isEvaluating}
                  className="bg-primary hover:bg-primary-hover gap-2 w-full sm:w-auto"
                >
                  {isEvaluating ? (
                    <>
                      <Loader2 className="w-4 h-4 animate-spin" />
                      <span>Đang phân tích âm thanh...</span>
                    </>
                  ) : (
                    <>
                      <Sparkles className="w-4 h-4" />
                      <span>Chấm điểm phát âm & ngữ điệu</span>
                    </>
                  )}
                </Button>
              </div>
            </div>
          ) : (
            <div className="space-y-4">
              <div className="p-3 rounded-lg bg-amber-50 border border-amber-200 text-xs text-amber-900 flex items-start gap-2">
                <Info className="w-4 h-4 text-amber-600 shrink-0 mt-0.5" />
                <p>
                  <strong>Lưu ý quan trọng:</strong> Ở chế độ văn bản thuần túy (Text-only), hệ thống <strong>không giả mạo điểm phát âm</strong> và sẽ trả về <code className="font-mono font-bold">pronunciation: null</code> theo đúng hợp đồng API.
                </p>
              </div>

              <textarea
                rows={5}
                className="w-full p-4 text-sm text-slate-900 bg-white rounded-xl border border-slate-200 focus:outline-none focus:ring-2 focus:ring-primary/20 focus:border-primary leading-relaxed"
                placeholder="Nhập nội dung bạn đã nói..."
                value={manualText}
                onChange={(e) => setManualText(e.target.value)}
                disabled={isEvaluating}
              />

              <div className="flex justify-end">
                <Button
                  size="lg"
                  onClick={handleEvaluate}
                  disabled={!manualText.trim() || isEvaluating}
                  className="bg-primary hover:bg-primary-hover gap-2 w-full sm:w-auto"
                >
                  {isEvaluating ? (
                    <>
                      <Loader2 className="w-4 h-4 animate-spin" />
                      <span>Đang phân tích nội dung...</span>
                    </>
                  ) : (
                    <>
                      <Sparkles className="w-4 h-4" />
                      <span>Đánh giá nội dung nói</span>
                    </>
                  )}
                </Button>
              </div>
            </div>
          )}

          {error && (
            <div className="p-4 rounded-xl bg-rose-50 border border-rose-200 text-rose-800 text-xs flex items-start gap-2.5">
              <AlertCircle className="w-4 h-4 text-rose-600 shrink-0 mt-0.5" />
              <div>
                <p className="font-semibold">Lỗi chấm điểm Speaking</p>
                <p className="mt-0.5">{error}</p>
              </div>
            </div>
          )}
        </div>

        {/* Evaluation Result Column (5 cols) */}
        <div className="lg:col-span-5 space-y-4">
          {evaluation ? (
            <div className="space-y-4 animate-in fade-in duration-300">
              {/* Score breakdown card */}
              <Card className="border-slate-200 shadow-sm bg-white overflow-hidden">
                <div className="p-4 bg-slate-900 text-white flex items-center justify-between">
                  <div>
                    <span className="text-[10px] uppercase font-bold tracking-wider text-slate-300 block">
                      Khung CEFR ước tính
                    </span>
                    <h3 className="text-xl font-bold">
                      Cấp độ {evaluation.cefr}
                      {evaluation.estimatedBand !== null && evaluation.estimatedBand !== undefined && (
                        <span className="text-sm font-normal text-slate-300 ml-2">
                          (IELTS Band {evaluation.estimatedBand.toFixed(1)})
                        </span>
                      )}
                    </h3>
                  </div>
                  <Badge variant="outline" className="text-white border-white/40 text-xs">
                    {evaluation.mode === "mock"
                      ? "AI Mock Demo"
                      : mode === "audio"
                      ? "Live Whisper + AI"
                      : "Live AI (Văn bản)"}
                  </Badge>
                </div>

                <CardContent className="p-4 space-y-4">
                  {/* Scores Grid (0..9 Scale per Backend API Contract) */}
                  <div className="grid grid-cols-2 gap-2 text-center">
                    <div className="p-2.5 rounded-lg bg-slate-50 border border-slate-200">
                      <span className="text-[10px] text-slate-500 font-semibold block">Độ trôi chảy (Fluency)</span>
                      {evaluation.scores.fluency !== null && evaluation.scores.fluency !== undefined ? (
                        <span className="text-base font-bold text-slate-900">
                          {evaluation.scores.fluency.toFixed(1)} / 9.0
                        </span>
                      ) : (
                        <span className="text-xs font-semibold text-slate-400">
                          N/A (Chỉ văn bản)
                        </span>
                      )}
                    </div>

                    <div className="p-2.5 rounded-lg bg-slate-50 border border-slate-200">
                      <span className="text-[10px] text-slate-500 font-semibold block">Phát âm (Pronunciation)</span>
                      {evaluation.scores.pronunciation !== null && evaluation.scores.pronunciation !== undefined ? (
                        <span className="text-base font-bold text-slate-900">
                          {evaluation.scores.pronunciation.toFixed(1)} / 9.0
                        </span>
                      ) : (
                        <span className="text-xs font-semibold text-slate-400">
                          N/A (Chỉ văn bản)
                        </span>
                      )}
                    </div>

                    <div className="p-2.5 rounded-lg bg-slate-50 border border-slate-200">
                      <span className="text-[10px] text-slate-500 font-semibold block">Ngữ pháp (Grammar)</span>
                      {evaluation.scores.grammar !== null && evaluation.scores.grammar !== undefined ? (
                        <span className="text-base font-bold text-slate-900">
                          {evaluation.scores.grammar.toFixed(1)} / 9.0
                        </span>
                      ) : (
                        <span className="text-xs font-semibold text-slate-400">N/A</span>
                      )}
                    </div>

                    <div className="p-2.5 rounded-lg bg-slate-50 border border-slate-200">
                      <span className="text-[10px] text-slate-500 font-semibold block">Từ vựng (Vocabulary)</span>
                      {evaluation.scores.vocabulary !== null && evaluation.scores.vocabulary !== undefined ? (
                        <span className="text-base font-bold text-slate-900">
                          {evaluation.scores.vocabulary.toFixed(1)} / 9.0
                        </span>
                      ) : (
                        <span className="text-xs font-semibold text-slate-400">N/A</span>
                      )}
                    </div>
                  </div>

                  {/* Transcript */}
                  {evaluation.transcript ? (
                    <div className="p-3 rounded-lg bg-slate-50 border border-slate-200 space-y-1">
                      <span className="text-[11px] font-bold text-slate-600 uppercase block">
                        Văn bản nhận diện (Transcript):
                      </span>
                      <p className="text-xs text-slate-800 italic leading-relaxed">
                        &ldquo;{evaluation.transcript}&rdquo;
                      </p>
                    </div>
                  ) : (
                    <div className="p-3 rounded-lg bg-slate-50 border border-slate-200 text-xs text-slate-500 italic">
                      Văn bản nhận diện không khả dụng ở chế độ thử nghiệm hiện tại.
                    </div>
                  )}

                  {/* AI Feedback (Renders Correction[] safely) */}
                  <div className="p-3.5 rounded-lg bg-blue-50/60 border border-blue-200 space-y-2">
                    <span className="text-xs font-bold text-primary flex items-center gap-1.5">
                      <Sparkles className="w-3.5 h-3.5" />
                      <span>Nhận xét sư phạm từ AI Coach:</span>
                    </span>
                    {Array.isArray(evaluation.feedback) && evaluation.feedback.length > 0 ? (
                      <div className="space-y-2">
                        {evaluation.feedback.map((item, idx) => (
                          <div key={idx} className="p-2.5 rounded-md bg-white border border-slate-200 text-xs space-y-1">
                            {item.original && (
                              <div className="text-rose-700 line-through text-[11px]">
                                &ldquo;{item.original}&rdquo;
                              </div>
                            )}
                            {item.suggestion && (
                              <div className="text-emerald-700 font-medium">
                                Gợi ý: &ldquo;{item.suggestion}&rdquo;
                              </div>
                            )}
                            {item.reason && (
                              <p className="text-[11px] text-slate-600 italic">
                                💡 {item.reason}
                              </p>
                            )}
                          </div>
                        ))}
                      </div>
                    ) : (
                      <p className="text-xs text-slate-700 leading-relaxed">
                        Chưa có góp ý chi tiết cho bản thu này.
                      </p>
                    )}
                  </div>

                  {evaluation.disclaimer && (
                    <p className="text-[10px] text-slate-400 italic">
                      * {evaluation.disclaimer}
                    </p>
                  )}
                </CardContent>
              </Card>
            </div>
          ) : (
            <div className="p-8 rounded-xl border-2 border-dashed border-slate-200 bg-white text-center space-y-3">
              <Mic className="w-10 h-10 text-slate-300 mx-auto" />
              <h4 className="text-sm font-semibold text-slate-700">Chưa có kết quả thu âm</h4>
              <p className="text-xs text-slate-400 max-w-xs mx-auto">
                Thu âm giọng nói hoặc nhập nội dung ở khung bên trái rồi bấm &ldquo;Chấm điểm&rdquo;.
              </p>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
