import type { Metadata, Viewport } from "next";
import "./globals.css";
import { QueryProvider } from "@/lib/query-provider";
import { AuthProvider } from "@/components/layout/auth-provider";
import { DemoBanner } from "@/components/layout/demo-banner";
import { Navbar } from "@/components/layout/navbar";
import { MobileNav } from "@/components/layout/mobile-nav";
import { Footer } from "@/components/layout/footer";

export const viewport: Viewport = {
  width: "device-width",
  initialScale: 1,
};

export const metadata: Metadata = {
  title: "KTB English - Nền Tảng Học Tiếng Anh Game Hóa",
  description:
    "Hệ thống website học tiếng Anh tích hợp cơ chế Game hóa, kiểm tra thích ứng CAT 12 câu, luyện thi TOEIC/IELTS và AI Speaking & Writing Coach.",
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html lang="vi">
      <body className="min-h-screen bg-slate-50 text-slate-900 flex flex-col antialiased">
        <QueryProvider>
          <AuthProvider>
            <DemoBanner />
            <Navbar />
            <main className="flex-1 pb-16 lg:pb-0">{children}</main>
            <Footer />
            <MobileNav />
          </AuthProvider>
        </QueryProvider>
      </body>
    </html>
  );
}
