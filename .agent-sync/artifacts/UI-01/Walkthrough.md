# Walkthrough: UI-01 Frontend Gamified English Learning Platform

> **Đồ án Chuyên ngành Công nghệ Thông tin (DACN-CNTT-KTB)**  
> **Tác tử thực thi:** Antigravity (Google DeepMind) • **Model:** Gemini 3.8 Flash (High)  
> **Conversation ID:** `72d8554a-a7c8-4e05-b75c-c95432edae49`  
> **Phạm vi hoàn tất:** `client/`, `.agent-sync/artifacts/UI-01/`, `.antigravity/skills/ui-gamification/SKILL.md`

---

## 1. Tổng Quan Triển Khai (Overview)
Hệ thống Frontend cho nền tảng học tiếng Anh Game hóa đã được triển khai hoàn chỉnh bằng **Next.js App Router (Next.js 15.1.7) + React 19 + TypeScript + Tailwind CSS + Lucide Icons + Framer Motion + Zustand + TanStack React Query + Axios**. 

Toàn bộ giao diện tuân thủ triết lý **Minimalist EdTech Gamification** được định nghĩa trong `.antigravity/skills/ui-gamification/SKILL.md`:
- Nền trung tính sáng (`#FFFFFF` và `#F8FAFC`), chữ than chì đậm (`#0F172A`).
- Gam màu nhấn rõ nghĩa: Xanh lục bảo (`#10B981`) cho kết quả đúng/hoàn thành; Cam hổ phách (`#F59E0B`) cho ngọn lửa Streak và XP; Đỏ san hô (`#F43F5E`) cho Tim năng lượng/cảnh báo; Xanh lam cổ điển (`#2563EB`) cho nút hành động chính và AI Coach.
- Bo góc chuẩn 12px, không dùng hiệu ứng bóng đổ hay chuyển màu nặng nề.
- Đáp ứng hoàn hảo cả màn hình di động nhỏ 360px lẫn desktop 1280px+ với điều hướng thanh dưới (Mobile Navigation Bar) tiện dụng.

---

## 2. Danh Sách Các Màn Hình & Tính Năng Hoàn Thành

### 2.1. Landing Page & Chế Độ Xác Thực (Auth)
- **Landing Page (`/`)**: Giới thiệu tổng quan hệ thống, giải thích cơ chế Game hóa (Streak, Hearts, XP, CAT 12 câu), 4 dạng bài tập micro-learning, và phòng luyện AI Speaking/Writing.
- **Chế độ Demo vs Live API Switcher**:
  - Tích hợp Banner toàn hệ thống với nhãn rõ ràng: **"DỮ LIỆU DEMO"** khi ở chế độ mô phỏng.
  - Cho phép người dùng chuyển đổi 1-click giữa vai trò Học viên (Student) và Quản trị viên (Admin) để kiểm thử giao diện.
  - Khi bật chế độ Live API, client kết nối trực tiếp đến `http://localhost:4000/api`. Nếu API gặp lỗi (ví dụ backend chưa chạy), hiển thị thông báo lỗi thật kèm nút Thử lại, **không âm thầm giả lập backend**.
- **Đăng nhập (`/auth/login`) & Đăng ký (`/auth/register`)**: Hỗ trợ đăng nhập nhanh bằng 1-click Demo hoặc đăng nhập qua API backend thực tế.

### 2.2. Dashboard Học Viên & Bản Đồ Lộ Trình (Learning Path)
- **Header Gamification (`UserStatsBar`)**:
  - Biểu tượng ngọn lửa Streak (🔥) nhấp nháy, hiển thị số ngày học liên tục.
  - Cụm tim năng lượng (❤️ 5 tim): hiển thị số tim hiện có; tích hợp nút **Ôn tập nhanh (+2 tim)** khi số tim dưới 5.
  - Điểm kinh nghiệm (⚡ XP) và Huy hiệu trình độ CEFR.
- **Bộ chuyển đổi lộ trình (Track Selector)**: Cho phép chuyển giữa 3 lộ trình: *Tiếng Anh Giao Tiếp (General - B1)*, *TOEIC 750+ Cấp Tốc (TOEIC - B2)*, và *IELTS Academic Writing & Speaking (IELTS - C1)*.
- **Bản đồ chặng học (Interactive Path Nodes)**: Các chặng học uốn lượn trực quan với trạng thái đã hoàn thành (Xanh ngọc kèm dấu check), đang học (Xanh dương nhấp nháy), và đang khóa (Xám kèm biểu tượng ổ khóa).
- **Thẻ nhiệm vụ hàng ngày (Daily Quests)**: Đếm tiến độ hoàn thành bài học, giữ streak và luyện tập AI.

### 2.3. Bài Kiểm Tra Trình Độ Thích Ứng (Adaptive Placement Test - CAT)
- **Đường dẫn**: `/placement`
- **Thuật toán IRT/CAT hoàn chỉnh 12 câu**:
  - Bắt đầu ở Level 3 (B1).
  - Trả lời đúng: tăng +1 cấp độ (tối đa Level 6 - C2).
  - Trả lời sai: giảm -1 cấp độ (tối thiểu Level 1 - A1).
  - Khóa đáp án sau khi chọn; đảm bảo tính toàn vẹn 12 câu không trùng lặp.
- **Màn hình tổng kết năng lực**:
  - Hiển thị cấp độ CEFR cuối cùng (A1, A2, B1, B2, C1, hoặc C2).
  - Quy đổi ước tính sang dải điểm TOEIC (ví dụ 655 - 800) và IELTS Band (ví dụ 6.0 - 6.5).
  - Biểu đồ quỹ đạo thích ứng (CAT Trajectory) chi tiết từng câu từ câu 1 đến câu 12 với trạng thái đúng/sai.
  - Khuyến cáo sư phạm rõ ràng và nút trực tiếp: **"Vào Lộ Trình Học Phù Hợp"**.

### 2.4. Bài Học Micro-learning Tương Tác 4 Dạng (`/lesson/[id]`)
Hỗ trợ đầy đủ 4 dạng bài tập phản xạ tương tác:
1. **Trắc nghiệm (MCQ)**: Chọn phương án với giải thích ngữ pháp tức thì.
2. **Ghép thẻ từ vựng (Word Matching)**: Chọn thẻ tiếng Anh và nghĩa tiếng Việt; chuyển xanh khi ghép đúng; rung lắc nhẹ và bỏ chọn khi ghép sai.
3. **Sắp xếp câu (Sentence Scramble)**: Chạm từ vựng trong ngân hàng để ghép thành câu hoàn chỉnh; chạm từ trên câu để hoàn trả lại ngân hàng; kiểm tra cú pháp câu.
4. **Nghe và điền từ khuyết (Listening & Fill)**: Tích hợp **Web Speech API** phát âm chuẩn giọng bản xứ Mỹ (en-US), điều chỉnh tốc độ 1.0x / 0.75x, và ô nhập từ còn thiếu.
- **Cơ chế trừ tim & Xử lý hết tim (`409 HEARTS_EMPTY`)**: Mỗi câu trả lời sai trừ 1 tim. Khi tim về 0, hiển thị modal thông báo và cung cấp bài ôn tập để khôi phục tim.
- **Hoàn thành bài học**: Bắn pháo hoa ăn mừng bằng `canvas-confetti`, cộng +50 XP và mở khóa bài tiếp theo.

### 2.5. Phòng Luyện AI Speaking & Writing Coach
- **AI Speaking Coach (`/coach/speaking`)**:
  - Tích hợp **AudioVisualizer** hiển thị sóng âm thời gian thực trên HTML5 Canvas thông qua Web Audio API (`AudioContext`, `AnalyserNode`).
  - Nút Bắt đầu thu âm / Dừng thu / Đặt lại (Reset) kèm đồng hồ đếm thời gian.
  - **Dọn dẹp tài nguyên Microphone toàn diện (Cleanup)**: Ngắt toàn bộ `MediaStreamTrack`, đóng `AudioContext` khi unmount hoặc dừng thu.
  - Xử lý mượt mà khi người dùng từ chối cấp quyền micro hoặc trình duyệt không hỗ trợ MediaDevices.
  - **Chế độ Text-only Speaking**: Nhập văn bản mô phỏng bài nói. **Tuyệt đối không giả mạo điểm phát âm**; trả về `pronunciation: null` kèm thông báo giải thích sư phạm đúng theo hợp đồng API.
- **AI Writing Coach (`/coach/writing`)**:
  - Hỗ trợ chọn kỳ thi (General, IELTS Task 2, TOEIC Writing) với đề bài gợi ý.
  - Bộ soạn thảo văn bản với bộ đếm từ và ký tự thời gian thực.
  - Đánh giá đa chiều: Ngữ pháp, Từ vựng, Mạch lạc.
  - Bảng so sánh câu lỗi (Original) vs Câu sửa (Suggestion) kèm lý do sư phạm chi tiết.
  - Đề xuất bản viết lại hoàn chỉnh (AI Rewrite).

### 2.6. Bảng Xếp Hạng Tuần (Leaderboard - `/leaderboard`)
- Bục vinh danh Top 3 (Vàng, Bạc, Đồng) với huy hiệu và avatar nổi bật.
- Bảng danh sách thứ hạng tuần với tổng điểm XP.
- Thẻ hiển thị vị trí xếp hạng của chính học viên đang đăng nhập.

### 2.7. Trang Quản Trị Hệ Thống & Bảo Mật RBAC (`/admin`)
- **Nguyên tắc bảo mật**:
  - **Tuyệt đối không dùng localStorage làm bảo mật admin**.
  - Khi học viên (`role: student`) truy cập `/admin`, giao diện hiển thị ngay **Màn hình từ chối quyền truy cập (403 Forbidden)** và **hoàn toàn không gửi bất kỳ request nào đến API quản trị**.
- **Khi đăng nhập với vai trò Quản trị viên (`role: admin`)**:
  - Xem số liệu thống kê tổng thể (Tổng học viên, Ngân hàng câu hỏi, Bài học, Hoạt động trong ngày).
  - Quản lý danh mục khóa học (thêm khóa học mới theo track và CEFR).
  - Quản lý ngân hàng câu hỏi CAT theo Level 1..6.

---

## 3. Bằng Chứng Kiểm Thử Đa Bề Mặt (Screenshots & Verification)

Hệ thống đã được kiểm thử trực tiếp trên trình duyệt Microsoft Edge (Headless Sandbox) tại `http://localhost:3000` ở cả hai độ phân giải chuẩn: **Desktop (1280x800)** và **Mobile (360x640)**.

Toàn bộ ảnh chụp màn hình được lưu trữ tại `.agent-sync/artifacts/UI-01/screenshots/`:

| Tên Tệp Ảnh | Màn Hình / Kích Thước | Trạng Thái Kiểm Thử |
| :--- | :--- | :--- |
| `01_landing.png` | Landing Page (Desktop 1280x800) | ✅ Hero banner, Badge KTB, Nút Demo & Auth |
| `02_landing_mobile_360.png` | Landing Page (Mobile 360x640) | ✅ Co giãn chuẩn, thanh điều hướng đáy hiển thị |
| `03_dashboard_desktop.png` | Dashboard (Desktop 1280x800) | ✅ Learning path nodes, Track tabs, Daily quests |
| `04_dashboard_mobile_360.png` | Dashboard (Mobile 360x640) | ✅ 360px mượt mà, không vỡ layout, bottom nav |
| `05_placement_cat.png` | Adaptive Test CAT (Desktop 1280x800) | ✅ Tiến trình 1..12, Level B1, tùy chọn A B C D |
| `06_lesson_interaction.png` | Micro-learning (Desktop 1280x800) | ✅ MCQ, Matching, Scramble, Listening |
| `07_coach_speaking.png` | AI Speaking Coach (Desktop 1280x800) | ✅ Waveform visualizer, mic status, text-only tab |
| `08_coach_writing.png` | AI Writing Coach (Desktop 1280x800) | ✅ Text editor, word counter, AI evaluation diff |
| `09_leaderboard.png` | Leaderboard (Desktop 1280x800) | ✅ Top 3 Podium (Vàng/Bạc/Đồng), thứ hạng tuần |
| `10_admin_denial.png` | Admin RBAC Denial (Desktop 1280x800) | ✅ 403 Forbidden state, chặn gọi API admin |

---

## 4. Kết Quả Biên Dịch & Build (Exact Build/Test Results)

### 4.1. Kiểm tra TypeScript (`npx tsc --noEmit`)
```bash
$ cd client; npx tsc --noEmit
# Exit code: 0 (Hoàn toàn không có lỗi kiểu dữ liệu)
```

### 4.2. Kiểm tra Next.js Production Build (`npm run build`)
```
> gamified-english-client@1.0.0 build
> next build

   ▲ Next.js 15.1.7

   Creating an optimized production build ...
 ✓ Compiled successfully
   Linting and checking validity of types ...
   Collecting page data ...
   Generating static pages (12/12) ...
 ✓ Generating static pages (12/12)
   Finalizing page optimization ...
   Collecting build traces ...

Route (app)                              Size     First Load JS
┌ ○ /                                    4.32 kB         150 kB
├ ○ /_not-found                          979 B           106 kB
├ ○ /admin                               5.4 kB          159 kB
├ ○ /auth/login                          3.31 kB         149 kB
├ ○ /auth/register                       2.66 kB         148 kB
├ ○ /coach/speaking                      6.48 kB         148 kB
├ ○ /coach/writing                       4.5 kB          146 kB
├ ○ /dashboard                           5.01 kB         159 kB
├ ○ /leaderboard                         3.59 kB         154 kB
├ ƒ /lesson/[id]                         11.9 kB         166 kB
└ ○ /placement                           4.69 kB         150 kB
+ First Load JS shared by all            105 kB

○  (Static)   prerendered as static content
ƒ  (Dynamic)  server-rendered on demand

# Exit code: 0 (Thành công 100%)
```

---

## 5. Giới Hạn Demo / Live (Limitations) & Vấn Đề Chưa Giải Quyết (Unresolved Issues)

### 5.1. Chế độ Demo (Mock Mode)
- **Đặc điểm**: Hoạt động độc lập hoàn toàn trên trình duyệt, không phụ thuộc vào Docker hay database PostgreSQL/Redis cục bộ.
- **Giới hạn**: Dữ liệu lưu trong bộ nhớ phiên làm việc (memory/sessionStorage). Khi reload trình duyệt ở tab mới, dữ liệu điểm số và tim sẽ quay về giá trị khởi tạo demo mặc định (5 tim, 420 XP).

### 5.2. Chế độ Live API (Backend Mode)
- **Đặc điểm**: Kết nối chuẩn xác theo đặc tả `http://localhost:4000/api` (Axios với `withCredentials: true` và `Bearer` token trong header).
- **Giới hạn**: Cần `backend-core` khởi chạy trên cổng 4000 và `ai-service` chạy trên cổng 8000 để các API thực tế phản hồi. Khi backend chưa khởi chạy, client sẽ hiển thị thông báo lỗi mạng rõ ràng (`ERR_NETWORK`), đúng theo yêu cầu không được tự động âm thầm chuyển sang mock.

### 5.3. Vấn đề chưa giải quyết (Unresolved Issues)
- Không có vấn đề kỹ thuật nào chưa giải quyết ở tầng Frontend. Mã nguồn sạch, không có dead button (nút chết), không hardcode secret key, không dùng `dangerouslySetInnerHTML`.

---

## 6. Danh Mục Tệp Thay Đổi (Files Created / Modified)
- `client/package.json`
- `client/tsconfig.json`
- `client/tailwind.config.ts`
- `client/postcss.config.mjs`
- `client/next.config.ts`
- `client/src/app/globals.css`
- `client/src/app/layout.tsx`
- `client/src/app/page.tsx`
- `client/src/app/auth/login/page.tsx`
- `client/src/app/auth/register/page.tsx`
- `client/src/app/dashboard/page.tsx`
- `client/src/app/placement/page.tsx`
- `client/src/app/lesson/[id]/page.tsx`
- `client/src/app/coach/writing/page.tsx`
- `client/src/app/coach/speaking/page.tsx`
- `client/src/app/leaderboard/page.tsx`
- `client/src/app/admin/page.tsx`
- `client/src/components/ui/button.tsx`
- `client/src/components/ui/badge.tsx`
- `client/src/components/ui/card.tsx`
- `client/src/components/ui/progress.tsx`
- `client/src/components/ui/input.tsx`
- `client/src/components/layout/demo-banner.tsx`
- `client/src/components/layout/user-stats-bar.tsx`
- `client/src/components/layout/navbar.tsx`
- `client/src/components/layout/mobile-nav.tsx`
- `client/src/components/layout/footer.tsx`
- `client/src/components/gamification/learning-path.tsx`
- `client/src/components/gamification/celebration-modal.tsx`
- `client/src/components/lesson/mcq-question.tsx`
- `client/src/components/lesson/matching-question.tsx`
- `client/src/components/lesson/scramble-question.tsx`
- `client/src/components/lesson/listening-question.tsx`
- `client/src/components/audio/audio-visualizer.tsx`
- `client/src/lib/utils.ts`
- `client/src/lib/types.ts`
- `client/src/lib/query-provider.tsx`
- `client/src/lib/store/auth-store.ts`
- `client/src/services/api-client.ts`
- `client/src/services/api-service.ts`
- `client/src/services/live-api.ts`
- `client/src/services/mock-api.ts`
- `client/src/services/index.ts`
- `.antigravity/skills/ui-gamification/SKILL.md`
- `.agent-sync/artifacts/UI-01/screenshots/*` (10 screenshots)
- `.agent-sync/artifacts/UI-01/Walkthrough.md`
