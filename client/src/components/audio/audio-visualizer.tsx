"use client";

import React, { useRef, useState, useEffect, useCallback } from "react";
import { Button } from "@/components/ui/button";
import { Mic, Square, RotateCcw, AlertTriangle, CheckCircle, Volume2, Loader2 } from "lucide-react";

interface AudioVisualizerProps {
  onRecordingComplete: (blob: Blob) => void;
  onReset: () => void;
  disabled?: boolean;
}

export function AudioVisualizer({
  onRecordingComplete,
  onReset,
  disabled = false,
}: AudioVisualizerProps) {
  const [isRecording, setIsRecording] = useState(false);
  const [isAcquiring, setIsAcquiring] = useState(false);
  const [hasRecorded, setHasRecorded] = useState(false);
  const [recordDuration, setRecordDuration] = useState(0);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const canvasRef = useRef<HTMLCanvasElement | null>(null);
  const mediaStreamRef = useRef<MediaStream | null>(null);
  const audioContextRef = useRef<AudioContext | null>(null);
  const analyserRef = useRef<AnalyserNode | null>(null);
  const animationFrameRef = useRef<number | null>(null);
  const mediaRecorderRef = useRef<MediaRecorder | null>(null);
  const audioChunksRef = useRef<Blob[]>([]);
  const timerRef = useRef<NodeJS.Timeout | null>(null);

  // Request generation counter & acquiring ref to guard in-flight getUserMedia race conditions
  const requestGenerationRef = useRef<number>(0);
  const isAcquiringRef = useRef<boolean>(false);

  // Clean up all tracks and context thoroughly; discard callbacks from inactive or canceled runs
  const cleanupMicrophone = useCallback(() => {
    // Invalidate any in-flight getUserMedia promise
    requestGenerationRef.current++;
    isAcquiringRef.current = false;
    setIsAcquiring(false);

    if (animationFrameRef.current) {
      cancelAnimationFrame(animationFrameRef.current);
      animationFrameRef.current = null;
    }

    if (timerRef.current) {
      clearInterval(timerRef.current);
      timerRef.current = null;
    }

    if (mediaRecorderRef.current) {
      mediaRecorderRef.current.onstop = null;
      mediaRecorderRef.current.ondataavailable = null;
      if (mediaRecorderRef.current.state !== "inactive") {
        try {
          mediaRecorderRef.current.stop();
        } catch {
          // Ignore error if already stopped
        }
      }
      mediaRecorderRef.current = null;
    }

    if (mediaStreamRef.current) {
      mediaStreamRef.current.getTracks().forEach((track) => {
        track.stop();
      });
      mediaStreamRef.current = null;
    }

    if (audioContextRef.current && audioContextRef.current.state !== "closed") {
      audioContextRef.current.close().catch(() => {});
      audioContextRef.current = null;
    }
  }, []);

  useEffect(() => {
    return () => {
      cleanupMicrophone();
    };
  }, [cleanupMicrophone]);

  const drawIdleWaveform = useCallback(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    const ctx = canvas.getContext("2d");
    if (!ctx) return;

    ctx.clearRect(0, 0, canvas.width, canvas.height);
    ctx.strokeStyle = "#CBD5E1";
    ctx.lineWidth = 2;
    ctx.beginPath();
    const midY = canvas.height / 2;
    ctx.moveTo(0, midY);
    ctx.lineTo(canvas.width, midY);
    ctx.stroke();
  }, []);

  useEffect(() => {
    drawIdleWaveform();
  }, [drawIdleWaveform]);

  const startRecording = async () => {
    // Guard repeated clicks while getUserMedia is pending or already active
    if (isAcquiringRef.current || isRecording || disabled) return;

    setErrorMessage(null);
    setIsAcquiring(true);
    isAcquiringRef.current = true;

    const currentGeneration = ++requestGenerationRef.current;

    // Check browser support
    if (
      typeof window === "undefined" ||
      !navigator.mediaDevices ||
      !navigator.mediaDevices.getUserMedia
    ) {
      setIsAcquiring(false);
      isAcquiringRef.current = false;
      setErrorMessage(
        "Trình duyệt hiện tại không hỗ trợ API ghi âm MediaDevices. Vui lòng sử dụng Chrome, Firefox, Edge, Safari hiện đại hoặc chuyển sang chế độ gõ văn bản."
      );
      return;
    }

    try {
      const stream = await navigator.mediaDevices.getUserMedia({
        audio: {
          echoCancellation: true,
          noiseSuppression: true,
        },
      });

      // Cancellation check: If request generation changed while getUserMedia was awaiting
      // (user clicked reset, unmounted, or started another request), stop this stream immediately!
      if (currentGeneration !== requestGenerationRef.current) {
        stream.getTracks().forEach((track) => track.stop());
        return;
      }

      mediaStreamRef.current = stream;

      // Audio Context setup for real-time waveform visualization
      const AudioCtx = window.AudioContext || (window as any).webkitAudioContext;
      const audioCtx = new AudioCtx();
      audioContextRef.current = audioCtx;

      const analyser = audioCtx.createAnalyser();
      analyser.fftSize = 256;
      analyserRef.current = analyser;

      const source = audioCtx.createMediaStreamSource(stream);
      source.connect(analyser);

      // MediaRecorder setup
      const mediaRecorder = new MediaRecorder(stream);
      mediaRecorderRef.current = mediaRecorder;
      audioChunksRef.current = [];

      mediaRecorder.ondataavailable = (event) => {
        if (event.data.size > 0) {
          audioChunksRef.current.push(event.data);
        }
      };

      mediaRecorder.onstop = () => {
        // Discard blob if run was invalidated
        if (currentGeneration !== requestGenerationRef.current) return;

        const audioBlob = new Blob(audioChunksRef.current, {
          type: mediaRecorder.mimeType || "audio/webm",
        });

        // 10 MB server limit matching multer in backend
        if (audioBlob.size > 10 * 1024 * 1024) {
          setErrorMessage("Dung lượng âm thanh vượt quá giới hạn 10 MB của máy chủ. Vui lòng thu âm ngắn hơn.");
          resetRecording();
          return;
        }

        setHasRecorded(true);
        onRecordingComplete(audioBlob);
      };

      mediaRecorder.start(100);
      setIsRecording(true);
      setRecordDuration(0);

      // Start duration timer with 60-second limit
      timerRef.current = setInterval(() => {
        setRecordDuration((prev) => {
          if (prev >= 60) {
            stopRecording();
            return prev;
          }
          return prev + 1;
        });
      }, 1000);

      // Start canvas waveform drawing loop
      const bufferLength = analyser.frequencyBinCount;
      const dataArray = new Uint8Array(bufferLength);

      const draw = () => {
        const canvas = canvasRef.current;
        if (!canvas) return;
        const ctx = canvas.getContext("2d");
        if (!ctx) return;

        animationFrameRef.current = requestAnimationFrame(draw);

        analyser.getByteFrequencyData(dataArray);

        ctx.fillStyle = "#F8FAFC";
        ctx.fillRect(0, 0, canvas.width, canvas.height);

        const barWidth = (canvas.width / bufferLength) * 2.5;
        let x = 0;

        for (let i = 0; i < bufferLength; i++) {
          const barHeight = (dataArray[i] / 255) * canvas.height * 0.85;

          // Gradient color: Blue to Emerald
          ctx.fillStyle = i % 2 === 0 ? "#2563EB" : "#10B981";
          ctx.fillRect(
            x,
            canvas.height / 2 - barHeight / 2,
            Math.max(2, barWidth - 1),
            Math.max(2, barHeight)
          );

          x += barWidth + 1;
        }
      };

      draw();
    } catch (err: any) {
      if (currentGeneration !== requestGenerationRef.current) return;

      cleanupMicrophone();
      setIsRecording(false);
      if (err.name === "NotAllowedError" || err.name === "PermissionDeniedError") {
        setErrorMessage(
          "Quyền truy cập Microphone bị từ chối. Vui lòng nhấn vào biểu tượng ổ khóa trên thanh địa chỉ trình duyệt để cấp quyền micro."
        );
      } else if (err.name === "NotFoundError" || err.name === "DevicesNotFoundError") {
        setErrorMessage("Không tìm thấy thiết bị Microphone trên máy của bạn (NotFoundError).");
      } else {
        setErrorMessage(`Lỗi khởi tạo Microphone: ${err.message || "Không xác định"}`);
      }
    } finally {
      if (currentGeneration === requestGenerationRef.current) {
        setIsAcquiring(false);
        isAcquiringRef.current = false;
      }
    }
  };

  const stopRecording = () => {
    if (timerRef.current) {
      clearInterval(timerRef.current);
      timerRef.current = null;
    }
    if (animationFrameRef.current) {
      cancelAnimationFrame(animationFrameRef.current);
      animationFrameRef.current = null;
    }
    if (mediaRecorderRef.current && mediaRecorderRef.current.state !== "inactive") {
      try {
        mediaRecorderRef.current.stop();
      } catch {}
    }
    if (mediaStreamRef.current) {
      mediaStreamRef.current.getTracks().forEach((track) => track.stop());
      mediaStreamRef.current = null;
    }
    if (audioContextRef.current && audioContextRef.current.state !== "closed") {
      audioContextRef.current.close().catch(() => {});
      audioContextRef.current = null;
    }
    setIsRecording(false);
  };

  const resetRecording = () => {
    cleanupMicrophone();
    setIsRecording(false);
    setIsAcquiring(false);
    isAcquiringRef.current = false;
    setHasRecorded(false);
    setRecordDuration(0);
    setErrorMessage(null);
    audioChunksRef.current = [];
    drawIdleWaveform();
    onReset();
  };

  const formatSecs = (s: number) => {
    const mins = Math.floor(s / 60);
    const secs = s % 60;
    return `${mins}:${secs < 10 ? "0" : ""}${secs}`;
  };

  return (
    <div className="w-full flex flex-col items-center gap-4 p-5 bg-white rounded-xl border border-slate-200">
      {/* Waveform Canvas */}
      <div className="relative w-full h-24 bg-slate-50 rounded-lg border border-slate-200 overflow-hidden flex items-center justify-center">
        <canvas
          ref={canvasRef}
          width={600}
          height={96}
          className="w-full h-full object-cover"
        />

        {/* Status overlay */}
        <div className="absolute top-2 right-3 flex items-center gap-2 bg-white/90 backdrop-blur px-2.5 py-1 rounded-full text-xs font-semibold shadow-xs border border-slate-200">
          {isAcquiring ? (
            <>
              <Loader2 className="w-3.5 h-3.5 text-primary animate-spin" />
              <span className="text-primary font-medium">Đang xin quyền micro...</span>
            </>
          ) : isRecording ? (
            <>
              <span className="w-2 h-2 rounded-full bg-rose-500 animate-ping" />
              <span className="text-rose-600">Đang thu: {formatSecs(recordDuration)}</span>
            </>
          ) : hasRecorded ? (
            <>
              <CheckCircle className="w-3.5 h-3.5 text-emerald-600" />
              <span className="text-emerald-700">Đã thu ({formatSecs(recordDuration)})</span>
            </>
          ) : (
            <>
              <Volume2 className="w-3.5 h-3.5 text-slate-400" />
              <span className="text-slate-500">Sẵn sàng</span>
            </>
          )}
        </div>
      </div>

      {/* Error Message */}
      {errorMessage && (
        <div className="w-full p-3 rounded-lg bg-rose-50 border border-rose-200 text-rose-700 text-xs flex items-start gap-2">
          <AlertTriangle className="w-4 h-4 shrink-0 mt-0.5" />
          <span>{errorMessage}</span>
        </div>
      )}

      {/* Controls */}
      <div className="flex flex-wrap items-center justify-center gap-3">
        {!isRecording ? (
          <Button
            type="button"
            variant="default"
            size="lg"
            onClick={startRecording}
            disabled={disabled || isRecording || isAcquiring}
            className="bg-primary hover:bg-primary-hover gap-2"
          >
            {isAcquiring ? (
              <>
                <Loader2 className="w-5 h-5 animate-spin" />
                <span>Đang kết nối Micro...</span>
              </>
            ) : (
              <>
                <Mic className="w-5 h-5" />
                <span>{hasRecorded ? "Thu âm lại" : "Bắt đầu thu âm"}</span>
              </>
            )}
          </Button>
        ) : (
          <Button
            type="button"
            variant="destructive"
            size="lg"
            onClick={stopRecording}
            className="gap-2"
          >
            <Square className="w-4 h-4 fill-white" />
            <span>Dừng thu ({formatSecs(recordDuration)})</span>
          </Button>
        )}

        {(hasRecorded || isRecording || isAcquiring) && (
          <Button
            type="button"
            variant="outline"
            size="default"
            onClick={resetRecording}
            disabled={disabled}
            className="gap-1.5"
          >
            <RotateCcw className="w-4 h-4 text-slate-500" />
            <span>Đặt lại (Reset)</span>
          </Button>
        )}
      </div>

      <p className="text-[11px] text-slate-500 text-center">
        Nói rõ ràng vào microphone trong 10-30 giây. Micro sẽ được tự động ngắt và giải phóng tài nguyên sau khi dừng hoặc hoàn thành.
      </p>
    </div>
  );
}
