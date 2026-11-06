"use client";

import React, { useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useAuthStore } from "@/lib/store/auth-store";
import { getApiService } from "@/services";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Card, CardHeader, CardTitle, CardDescription, CardContent, CardFooter } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { BookOpen, AlertCircle, Loader2 } from "lucide-react";

export default function RegisterPage() {
  const router = useRouter();
  const { demoMode, loginDemo, registerLive } = useAuthStore();
  const [name, setName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsLoading(true);

    try {
      if (demoMode) {
        await loginDemo("student");
      } else {
        await registerLive(name, email, password);
      }
      router.push("/dashboard");
    } catch (err: any) {
      setError(
        err?.error?.message ||
          err?.message ||
          "Đăng ký thất bại. Vui lòng kiểm tra lại dịch vụ hoặc chuyển sang chế độ Demo."
      );
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="min-h-[80vh] flex items-center justify-center p-4">
      <Card className="w-full max-w-md border-slate-200 shadow-lg">
        <CardHeader className="text-center pb-4">
          <div className="w-12 h-12 rounded-2xl bg-primary text-white mx-auto flex items-center justify-center mb-2 shadow-sm">
            <BookOpen className="w-6 h-6" />
          </div>
          <CardTitle className="text-2xl font-bold text-slate-900">Tạo Tài Khoản</CardTitle>
          <CardDescription className="text-xs sm:text-sm text-slate-500">
            Bắt đầu hành trình học tiếng Anh Game hóa
          </CardDescription>
          {demoMode && (
            <Badge variant="demo" className="mx-auto mt-2 text-[10px] uppercase">
              Chế độ Demo (Tự động kích hoạt tài khoản thử nghiệm)
            </Badge>
          )}
        </CardHeader>

        <CardContent className="space-y-4">
          {error && (
            <div className="p-3 rounded-lg bg-rose-50 border border-rose-200 text-rose-800 text-xs flex items-start gap-2">
              <AlertCircle className="w-4 h-4 shrink-0 mt-0.5 text-rose-600" />
              <span>{error}</span>
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-3">
            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-slate-700">Họ và tên</label>
              <Input
                type="text"
                placeholder="Nguyễn Văn A"
                value={name}
                onChange={(e) => setName(e.target.value)}
                required
              />
            </div>

            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-slate-700">Email học tập</label>
              <Input
                type="email"
                placeholder="nguyenvana@gmail.com"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                required
              />
            </div>

            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-slate-700">Mật khẩu</label>
              <Input
                type="password"
                placeholder="Tối thiểu 10 ký tự"
                minLength={10}
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                required
              />
            </div>

            <Button
              type="submit"
              size="lg"
              className="w-full bg-primary hover:bg-primary-hover mt-3"
              disabled={isLoading}
            >
              {isLoading ? (
                <>
                  <Loader2 className="w-4 h-4 animate-spin mr-2" />
                  <span>Đang khởi tạo...</span>
                </>
              ) : (
                <span>Đăng Ký Tài Khoản</span>
              )}
            </Button>
          </form>
        </CardContent>

        <CardFooter className="flex flex-col gap-2 border-t border-slate-100 pt-4 text-center">
          <p className="text-xs text-slate-500">
            Đã có tài khoản?{" "}
            <Link href="/auth/login" className="text-primary font-semibold hover:underline">
              Đăng nhập tại đây
            </Link>
          </p>
        </CardFooter>
      </Card>
    </div>
  );
}
