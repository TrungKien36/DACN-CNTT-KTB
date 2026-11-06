"use client";

import React from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useAuthStore } from "@/lib/store/auth-store";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent } from "@/components/ui/card";
import {
  Compass,
  FileCheck2,
  Sparkles,
  Flame,
  Heart,
  Zap,
  ArrowRight,
  CheckCircle2,
  Headphones,
  Award,
  ShieldCheck,
  PlayCircle,
} from "lucide-react";

export default function LandingPage() {
  const router = useRouter();
  const { loginDemo } = useAuthStore();

  const handleStartDemo = async (role: "student" | "admin" = "student") => {
    await loginDemo(role);
    router.push("/dashboard");
  };

  return (
    <div className="flex flex-col min-h-screen bg-slate-50">
      {/* Hero Section */}
      <section className="relative overflow-hidden bg-white border-b border-slate-200 py-16 sm:py-24">
        <div className="max-w-5xl mx-auto px-4 sm:px-6 text-center space-y-6">
          <Badge
            variant="outline"
            className="px-3 py-1 text-xs font-semibold uppercase tracking-wider text-primary border-blue-200 bg-blue-50"
          >
            Đồ án chuyên ngành CNTT • Nhóm KTB
          </Badge>

          <h1 className="text-3xl sm:text-5xl font-extrabold text-slate-900 tracking-tight leading-tight">
            Nền Tảng Học Tiếng Anh <br className="hidden sm:inline" />
            <span className="text-primary">Tích Hợp Cơ Chế Game Hóa</span>
          </h1>

          <p className="max-w-2xl mx-auto text-base sm:text-lg text-slate-600 leading-relaxed">
            Học tiếng Anh với nhịp điệu tương tác tinh tế: Micro-learning 3-5 phút, bài kiểm tra thích ứng CAT 12 câu, luyện phản xạ và gia sư AI Speaking/Writing thông minh.
          </p>

          <div className="flex flex-col sm:flex-row items-center justify-center gap-3 pt-4">
            <Button
              size="lg"
              className="w-full sm:w-auto h-12 px-8 text-base font-semibold bg-primary hover:bg-primary-hover shadow-md gap-2"
              onClick={() => handleStartDemo("student")}
            >
              <PlayCircle className="w-5 h-5" />
              <span>Trải nghiệm Demo Học viên</span>
            </Button>

            <Link href="/auth/login" className="w-full sm:w-auto">
              <Button
                variant="outline"
                size="lg"
                className="w-full sm:w-auto h-12 px-8 text-base font-medium border-slate-300 hover:bg-slate-50"
              >
                <span>Đăng nhập / Kết nối Live API</span>
                <ArrowRight className="w-4 h-4 ml-1.5" />
              </Button>
            </Link>
          </div>

          <div className="pt-8 flex flex-wrap items-center justify-center gap-6 text-xs text-slate-500">
            <div className="flex items-center gap-1.5">
              <CheckCircle2 className="w-4 h-4 text-emerald-600" />
              <span>Không cần cài đặt phức tạp</span>
            </div>
            <div className="flex items-center gap-1.5">
              <CheckCircle2 className="w-4 h-4 text-emerald-600" />
              <span>Chế độ Demo đầy đủ tương tác</span>
            </div>
            <div className="flex items-center gap-1.5">
              <CheckCircle2 className="w-4 h-4 text-emerald-600" />
              <span>Sẵn sàng kết nối Backend Live</span>
            </div>
          </div>
        </div>
      </section>

      {/* Gamification Core Highlights */}
      <section className="py-16 max-w-6xl mx-auto px-4 sm:px-6 w-full">
        <div className="text-center mb-12">
          <Badge variant="outline" className="mb-2 bg-white text-slate-700">
            Trải nghiệm Vừa học Vừa chơi
          </Badge>
          <h2 className="text-2xl sm:text-3xl font-bold text-slate-900">
            Cơ Chế Trò Chơi Hóa Giáo Dục Tối Giản
          </h2>
          <p className="text-sm text-slate-500 mt-2 max-w-xl mx-auto">
            Không màu sắc lòe loẹt, tập trung vào nhịp điệu tương tác tích cực và tạo thói quen học tập bền vững.
          </p>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
          <Card className="border-slate-200 hover:shadow-md transition-shadow">
            <CardContent className="p-6 space-y-4">
              <div className="w-12 h-12 rounded-xl bg-amber-100 flex items-center justify-center text-amber-600">
                <Flame className="w-6 h-6 fill-amber-500 text-amber-500" />
              </div>
              <h3 className="text-lg font-bold text-slate-900">Streak & Tim Năng Lượng</h3>
              <p className="text-sm text-slate-600 leading-relaxed">
                Duy trì chuỗi ngày học để giữ ngọn lửa Streak. Mỗi câu trả lời sai trừ 1 tim (5 tim tối đa). Khi hết tim, học viên hoàn thành bài ôn tập để nạp lại năng lượng.
              </p>
            </CardContent>
          </Card>

          <Card className="border-slate-200 hover:shadow-md transition-shadow">
            <CardContent className="p-6 space-y-4">
              <div className="w-12 h-12 rounded-xl bg-blue-100 flex items-center justify-center text-blue-600">
                <Zap className="w-6 h-6 fill-blue-500 text-blue-500" />
              </div>
              <h3 className="text-lg font-bold text-slate-900">Điểm XP & Bảng Xếp Hạng</h3>
              <p className="text-sm text-slate-600 leading-relaxed">
                Tích lũy điểm kinh nghiệm (XP) sau mỗi câu trả lời đúng và bài học hoàn tất để đua top bảng xếp hạng tuần cùng các học viên khác.
              </p>
            </CardContent>
          </Card>

          <Card className="border-slate-200 hover:shadow-md transition-shadow">
            <CardContent className="p-6 space-y-4">
              <div className="w-12 h-12 rounded-xl bg-emerald-100 flex items-center justify-center text-emerald-600">
                <FileCheck2 className="w-6 h-6 text-emerald-600" />
              </div>
              <h3 className="text-lg font-bold text-slate-900">Test Thích Ứng (CAT 12 câu)</h3>
              <p className="text-sm text-slate-600 leading-relaxed">
                Thuật toán Computer Adaptive Testing khởi đầu ở B1 (Level 3), tự động nâng độ khó khi làm đúng và giảm khi làm sai để ước tính chính xác trình độ CEFR/TOEIC/IELTS.
              </p>
            </CardContent>
          </Card>
        </div>
      </section>

      {/* 4 Microlearning Interaction Types */}
      <section className="py-16 bg-white border-y border-slate-200">
        <div className="max-w-6xl mx-auto px-4 sm:px-6">
          <div className="text-center mb-12">
            <Badge variant="outline" className="mb-2 bg-slate-50 text-primary border-blue-200">
              Micro-learning Đa Dạng
            </Badge>
            <h2 className="text-2xl sm:text-3xl font-bold text-slate-900">
              4 Dạng Bài Tập Tương Tác Phản Xạ
            </h2>
            <p className="text-sm text-slate-500 mt-2">
              Thiết kế theo chuẩn EdTech tối giản, phản hồi tức thì với màu xanh ngọc và đỏ san hô nhẹ.
            </p>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <div className="p-5 rounded-xl border border-slate-200 bg-slate-50 space-y-2">
              <div className="text-xs font-bold text-primary uppercase">Dạng 1</div>
              <h4 className="font-semibold text-slate-900">Trắc nghiệm (MCQ)</h4>
              <p className="text-xs text-slate-500 leading-relaxed">
                Chọn phương án ngữ pháp hoặc mẫu câu tình huống chuẩn xác nhất với giải thích chi tiết.
              </p>
            </div>

            <div className="p-5 rounded-xl border border-slate-200 bg-slate-50 space-y-2">
              <div className="text-xs font-bold text-primary uppercase">Dạng 2</div>
              <h4 className="font-semibold text-slate-900">Ghép thẻ từ vựng</h4>
              <p className="text-xs text-slate-500 leading-relaxed">
                Chạm ghép các cặp từ vựng tiếng Anh và định nghĩa tiếng Việt tương ứng theo thời gian thực.
              </p>
            </div>

            <div className="p-5 rounded-xl border border-slate-200 bg-slate-50 space-y-2">
              <div className="text-xs font-bold text-primary uppercase">Dạng 3</div>
              <h4 className="font-semibold text-slate-900">Sắp xếp câu hoàn chỉnh</h4>
              <p className="text-xs text-slate-500 leading-relaxed">
                Chạm vào các thẻ từ trong ngân hàng để ghép thành câu hoàn chỉnh theo ngữ pháp chuẩn.
              </p>
            </div>

            <div className="p-5 rounded-xl border border-slate-200 bg-slate-50 space-y-2">
              <div className="text-xs font-bold text-primary uppercase">Dạng 4</div>
              <h4 className="font-semibold text-slate-900">Nghe & Điền khuyết</h4>
              <p className="text-xs text-slate-500 leading-relaxed">
                Nghe phát âm chuẩn bản xứ (Web Speech API) và điền từ vựng còn thiếu vào chỗ trống.
              </p>
            </div>
          </div>
        </div>
      </section>

      {/* AI Coach Callout */}
      <section className="py-16 max-w-5xl mx-auto px-4 sm:px-6 w-full text-center">
        <div className="p-8 sm:p-12 rounded-2xl bg-gradient-to-b from-blue-50/50 to-white border border-blue-200 shadow-sm space-y-4">
          <div className="w-12 h-12 rounded-xl bg-primary text-white mx-auto flex items-center justify-center shadow-sm">
            <Sparkles className="w-6 h-6" />
          </div>
          <h2 className="text-2xl sm:text-3xl font-bold text-slate-900">
            AI Speaking & Writing Coach
          </h2>
          <p className="max-w-2xl mx-auto text-sm sm:text-base text-slate-600 leading-relaxed">
            Thu âm qua microphone với hiển thị sóng âm trực quan (Waveform Visualizer), nhận xét điểm phát âm, ngữ điệu, độ trôi chảy và chấm bài viết luận theo chuẩn IELTS/TOEIC.
          </p>
          <div className="pt-4 flex flex-wrap items-center justify-center gap-3">
            <Link href="/coach/speaking">
              <Button size="lg" className="bg-primary hover:bg-primary-hover gap-2">
                <span>Thử AI Speaking</span>
                <ArrowRight className="w-4 h-4" />
              </Button>
            </Link>
            <Link href="/coach/writing">
              <Button size="lg" variant="outline" className="border-slate-300">
                <span>Thử AI Writing</span>
              </Button>
            </Link>
          </div>
        </div>
      </section>
    </div>
  );
}
