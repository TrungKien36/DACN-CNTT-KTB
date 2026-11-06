"use client";

import React, { useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useAuthStore } from "@/lib/store/auth-store";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Card, CardHeader, CardTitle, CardDescription, CardContent, CardFooter } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { BookOpen, UserCheck, ShieldCheck, AlertCircle, ArrowRight, Loader2 } from "lucide-react";

export default function LoginPage() {
  const router = useRouter();
  const { loginDemo, loginLive, isLoading, error, clearError } = useAuthStore();
  const [activeTab, setActiveTab] = useState<"live" | "demo">("live");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");

  const handleDemoLogin = async (role: "student" | "admin") => {
    clearError();
    await loginDemo(role);
    if (role === "admin") {
      router.push("/admin");
    } else {
      router.push("/dashboard");
    }
  };

  const handleLiveSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!email || !password) return;
    try {
      await loginLive(email, password);
      router.push("/dashboard");
    } catch {
      // error is handled in store
    }
  };

  return (
    <div className="min-h-[80vh] flex items-center justify-center p-4">
      <Card className="w-full max-w-md border-slate-200 shadow-lg">
        <CardHeader className="text-center pb-4">
          <div className="w-12 h-12 rounded-2xl bg-primary text-white mx-auto flex items-center justify-center mb-2 shadow-sm">
            <BookOpen className="w-6 h-6" />
          </div>
          <CardTitle className="text-2xl font-bold text-slate-900">Đăng Nhập</CardTitle>
          <CardDescription className="text-xs sm:text-sm text-slate-500">
            Hệ thống học tiếng Anh Game hóa KTB
          </CardDescription>

          {/* Mode Switcher Tabs */}
          <div className="grid grid-cols-2 p-1 bg-slate-100 rounded-lg mt-4 border border-slate-200 text-xs font-semibold">
            <button
              type="button"
              onClick={() => {
                setActiveTab("demo");
                clearError();
              }}
              className={`py-2 rounded-md transition-all ${
                activeTab === "demo"
                  ? "bg-white text-slate-900 shadow-xs"
                  : "text-slate-500 hover:text-slate-900"
              }`}
            >
              Chế độ Demo (Mô phỏng)
            </button>
            <button
              type="button"
              onClick={() => {
                setActiveTab("live");
                clearError();
              }}
              className={`py-2 rounded-md transition-all ${
                activeTab === "live"
                  ? "bg-white text-slate-900 shadow-xs"
                  : "text-slate-500 hover:text-slate-900"
              }`}
            >
              Kết nối Live API
            </button>
          </div>
        </CardHeader>

        <CardContent className="space-y-4">
          {error && (
            <div className="p-3 rounded-lg bg-rose-50 border border-rose-200 text-rose-800 text-xs flex items-start gap-2">
              <AlertCircle className="w-4 h-4 shrink-0 mt-0.5 text-rose-600" />
              <div>
                <p className="font-semibold">Lỗi xác thực</p>
                <p className="text-rose-700 mt-0.5">{error}</p>
                {activeTab === "live" && (
                  <button
                    type="button"
                    onClick={() => setActiveTab("demo")}
                    className="text-primary underline font-medium mt-1 inline-block"
                  >
                    Chuyển sang Chế độ Demo để trải nghiệm ngay
                  </button>
                )}
              </div>
            </div>
          )}

          {activeTab === "demo" ? (
            <div className="space-y-3">
              <div className="p-3 rounded-lg bg-amber-50 border border-amber-200 text-amber-900 text-xs">
                <Badge variant="demo" className="mb-1 uppercase text-[10px]">
                  Dữ liệu demo
                </Badge>
                <p>
                  Chế độ demo cho phép bạn trải nghiệm toàn diện tất cả tính năng mà không cần khởi chạy máy chủ backend. Chọn vai trò đăng nhập dưới đây:
                </p>
              </div>

              <div className="grid grid-cols-1 gap-2.5 pt-1">
                <Button
                  type="button"
                  size="lg"
                  className="w-full justify-between bg-primary hover:bg-primary-hover"
                  onClick={() => handleDemoLogin("student")}
                  disabled={isLoading}
                >
                  <div className="flex items-center gap-2">
                    <UserCheck className="w-5 h-5" />
                    <span>Đăng nhập Học viên (Student)</span>
                  </div>
                  <ArrowRight className="w-4 h-4" />
                </Button>

                <Button
                  type="button"
                  variant="outline"
                  size="lg"
                  className="w-full justify-between border-slate-300 hover:bg-slate-50"
                  onClick={() => handleDemoLogin("admin")}
                  disabled={isLoading}
                >
                  <div className="flex items-center gap-2">
                    <ShieldCheck className="w-5 h-5 text-indigo-600" />
                    <span>Đăng nhập Quản trị viên (Admin)</span>
                  </div>
                  <ArrowRight className="w-4 h-4" />
                </Button>
              </div>
            </div>
          ) : (
            <form onSubmit={handleLiveSubmit} className="space-y-3">
              <div className="p-2.5 rounded-lg bg-blue-50 border border-blue-200 text-blue-900 text-xs">
                Kết nối đến endpoint thực tế: <code className="font-mono font-semibold">http://localhost:4000/api/auth/login</code>
              </div>

              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-slate-700">Email</label>
                <Input
                  type="email"
                  placeholder="student@ktb.edu.vn"
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  required
                />
              </div>

              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-slate-700">Mật khẩu</label>
                <Input
                  type="password"
                  placeholder="••••••••"
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  required
                />
              </div>

              <Button
                type="submit"
                size="lg"
                className="w-full bg-primary hover:bg-primary-hover mt-2"
                disabled={isLoading}
              >
                {isLoading ? (
                  <>
                    <Loader2 className="w-4 h-4 animate-spin mr-2" />
                    <span>Đang kết nối...</span>
                  </>
                ) : (
                  <span>Đăng nhập Live API</span>
                )}
              </Button>
            </form>
          )}
        </CardContent>

        <CardFooter className="flex flex-col gap-2 border-t border-slate-100 pt-4 text-center">
          <p className="text-xs text-slate-500">
            Chưa có tài khoản?{" "}
            <Link href="/auth/register" className="text-primary font-semibold hover:underline">
              Đăng ký tài khoản mới
            </Link>
          </p>
        </CardFooter>
      </Card>
    </div>
  );
}
