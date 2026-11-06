# Walkthrough: UI-01 Gamified English Learning Platform Frontend (Review Loop 1)

> **Đồ án Chuyên ngành Công nghệ Thông tin (DACN-CNTT-KTB)**  
> **Nhiệm vụ:** UI-01 • Gamified English Learning Platform Frontend  
> **Tác tử:** Antigravity (Google DeepMind) • **Model:** Gemini 3.8 Flash (High)  
> **Trạng thái:** Hoàn tất khắc phục toàn bộ 11 phát hiện trong Codex Review Loop 1 (Findings 0..10)  
> **Phạm vi sửa đổi (Write Scope):** `client/`, `.agent-sync/artifacts/UI-01/`

---

## 1. Tóm Tắt Khắc Phục Các Phát Hiện Từ Codex Review Loop 1

Codex đã từ chối lượt bàn giao đầu tiên do phát hiện vi phạm hợp đồng API và lỗi tràn giao diện di động 360px. Dưới đây là nhật ký khắc phục chi tiết và có thể kiểm chứng độc lập:

| # | Phát hiện của Codex | Chi tiết xử lý kỹ thuật | Tệp liên quan |
| :--- | :--- | :--- | :--- |
| **0** | **Lỗi tràn responsive 360px & co giật tên người dùng desktop** | Loại bỏ hoàn toàn nguy cơ tràn ngang tại 360px mà không dùng `overflow-x:hidden` trên body/html. Demo banner thu nhỏ padding và thêm `break-all` cho URL. Thu gọn kích thước UserStatsBar trên mobile. Rút gọn brand thành "KTB" trên mobile. Đặt `whitespace-nowrap truncate max-w-[130px]` cho username trên desktop header. Chuyển Duolingo path winding thành `translate-x-4` trên mobile. Kiểm tra trực tiếp bằng Chrome DevTools Protocol (CDP): `document.documentElement.scrollWidth == 360px` tại viewport 360x640. | `client/src/components/layout/demo-banner.tsx`<br>`client/src/components/layout/navbar.tsx`<br>`client/src/components/layout/user-stats-bar.tsx`<br>`client/src/components/layout/mobile-nav.tsx`<br>`client/src/app/dashboard/page.tsx`<br>`client/src/components/gamification/learning-path.tsx` |
| **1** | **Auth store: Vi phạm Opt-in Demo, thiếu `/me` hydration & refresh token** | Khởi tạo mặc định của `auth-store` là ẩn danh / live (`user: null`, `token: null`, `demoMode: false`). Người dùng phải bấm nút Demo để chủ động kích hoạt mock. Bổ sung `loginLive`, `registerLive`, `hydrateMe` (gọi `GET /auth/me`). Tích hợp Axios 401 interceptor tự động làm mới token qua `POST /auth/refresh` (cookie `ktb_refresh`) với cơ chế hàng đợi Promise. Gọi `clearAppQueryCache()` khi đổi user/demo mode. | `client/src/lib/store/auth-store.ts`<br>`client/src/services/api-client.ts`<br>`client/src/lib/query-provider.tsx`<br>`client/src/app/auth/login/page.tsx` |
| **2** | **Lesson attemptId không phải UUID & thiếu vòng lặp retry câu sai** | Thay chuỗi timestamp `att_...` bằng `crypto.randomUUID()`. Giữ nguyên `attemptId` khi retry cùng payload sau lỗi mạng để đảm bảo tính bất biến (idempotency); cấp UUID mới khi làm lại bài. Bắt buộc người dùng làm lại hoặc sửa các câu trả lời sai trước khi hoàn thành; chỉ gửi `POST /lessons/:id/complete` khi tất cả câu hỏi đều đã trả lời đúng (khớp với kiểm tra `409 INCOMPLETE` của backend). | `client/src/app/lesson/[id]/page.tsx` |
| **3** | **Kiểu câu hỏi không khớp: `fill`, `order`, và pairs dạng Record** | Chuẩn hóa `QuestionType = "mcq" \| "fill" \| "order" \| "matching" \| "listening" \| "scramble"`. Tạo component mới `FillQuestion` hỗ trợ cả nhập text lẫn chọn ô khuyết. Chuẩn hóa `MatchingQuestion` chấp nhận cả `Record<string, string>` và mảng `{ left, right }[]`, trả về payload `Record<string, string>`, bổ sung nút hủy ghép từng cặp và đặt lại toàn bộ. | `client/src/lib/types.ts`<br>`client/src/components/lesson/fill-question.tsx`<br>`client/src/components/lesson/matching-question.tsx`<br>`client/src/app/lesson/[id]/page.tsx` |
| **4** | **Admin API payload trả về object thay vì array & thiếu CRUD** | Đồng bộ adapter với endpoint backend: `GET /admin/courses` trả về `{ courses: [...] }`, `GET /admin/questions` trả về `{ questions: [...] }`, `GET /admin/stats` trả về `{ users, courses, questions, completedLessons }`. Bổ sung đầy đủ modal thêm/sửa/xóa Khóa học và Câu hỏi. Xử lý lỗi `409 QUESTION_IN_USE` rõ ràng khi xóa câu hỏi đang thuộc bài học. | `client/src/lib/types.ts`<br>`client/src/services/api-service.ts`<br>`client/src/services/live-api.ts`<br>`client/src/services/mock-api.ts`<br>`client/src/app/admin/page.tsx` |
| **5** | **Thang điểm AI 0..9, nullable fluency/pronunciation, feedback Correction[]** | Điều chỉnh kiểu `WritingEvaluation` và `SpeakingEvaluation`: các điểm thành phần theo thang `0..9` (dạng số thực, hiển thị `X.X / 9.0`), `estimatedBand` là số thực `number \| null`. Trường `fluency`, `pronunciation` cho phép `null` kèm nhãn hiển thị nhân bản ("N/A (Chỉ văn bản)"). Render `Correction[]` an toàn thành các thẻ so sánh (Original, Suggestion, Reason) thay vì truyền mảng vào JSX. Phân biệt rõ nhãn "Live Whisper + AI" (khi gửi audio) và "Live AI (Văn bản)" (khi gửi text). | `client/src/lib/types.ts`<br>`client/src/app/coach/speaking/page.tsx`<br>`client/src/app/coach/writing/page.tsx`<br>`client/src/services/mock-api.ts` |
| **6** | **Nâng cấp bảo mật Next.js (Khắc phục CVE-2025-55184, 55183, 67779)** | Nâng cấp `next` từ bản `15.1.7` dễ bị tấn công lên bản ổn định đã vá lỗi `15.5.29`. Bổ sung npm override `"postcss": "^8.5.32"`. Chạy `npm audit` xác nhận **0 vulnerabilities**. | `client/package.json`<br>`client/package-lock.json` |
| **7** | **Vòng đời Microphone & giới hạn âm thanh** | Thêm cờ `isCancelledRef` để hủy và dừng `MediaStreamTrack` nếu component bị unmount hoặc reset khi `getUserMedia` promise đang chờ xử lý. Gán `mediaRecorder.onstop = null` khi hủy để tránh kích hoạt callback với audio rác. Áp dụng giới hạn thời lượng 60 giây và kích thước 10 MB khớp với cấu hình server. Không giả mạo văn bản transcript hay điểm phát âm trong chế độ mock. | `client/src/components/audio/audio-visualizer.tsx`<br>`client/src/services/mock-api.ts` |
| **8** | **Giao diện tinh giản EdTech, hỗ trợ Reduced Motion & trợ năng** | Thay thế toàn bộ dải màu chuyển sắc (gradient) phức tạp bằng màu nền solid tinh tế (`#FFFFFF`, `#F8FAFC`, `#2563EB`). Thêm quy tắc CSS `@media (prefers-reduced-motion: reduce)` vô hiệu hóa animation/transition cho người dùng nhạy cảm chuyển động. Bổ sung `aria-label`, thẻ ngữ nghĩa `role="region"` và hỗ trợ điều hướng bàn phím đầy đủ. | `client/src/app/globals.css`<br>`client/src/app/page.tsx`<br>`client/src/app/dashboard/page.tsx`<br>`client/src/app/placement/page.tsx`<br>`client/src/app/leaderboard/page.tsx` |
| **9** | **UserStatsBar: Hồi phục tim qua bài học ôn tập thực tế** | Nút (+) tại cụm tim không còn gọi trực tiếp `completeReview` hay cộng tự do "+2 tim". Chuyển hướng học viên đến bài học ôn tập thực tế `/lesson/lesson_gen_review`. Học viên phải trả lời đúng toàn bộ câu hỏi ôn tập, sau đó mới gọi hoàn tất để phục hồi 1 tim (tối đa 5 tim) theo đúng quy tắc backend. | `client/src/components/layout/user-stats-bar.tsx`<br>`client/src/services/mock-api.ts` |
| **10** | **Viết lại báo cáo minh bạch, đúng thực tế** | Không thổi phồng thuật toán CAT thành "toàn diện IRT" (thực chất là giải thuật heuristic thích ứng theo bước độ khó 1..6). Báo cáo rõ ràng: ảnh chụp màn hình là bằng chứng về bố cục giao diện và hình học responsive, không phải bằng chứng tương tác tự động toàn bộ luồng. Liệt kê đầy đủ các giới hạn hệ thống. | `client/../.agent-sync/artifacts/UI-01/Walkthrough.md` |

---

## 2. Bằng Chứng Bố Cục Responsive & Ảnh Chụp Màn Hình

Hệ thống đã được kiểm thử trực tiếp trên trình duyệt Microsoft Edge Headless thông qua Chrome DevTools Protocol (CDP) tại `http://localhost:3000`. Bố cục trang được đo đạc chính xác bằng JavaScript Runtime Evaluation (`document.documentElement.scrollWidth`, `clientWidth`, `window.innerWidth`).

### 2.1. Bảng số liệu kiểm tra tràn ngang (Horizontal Overflow Verification)

| STT | Tệp Ảnh | Màn Hình / Viewport | ScrollWidth | Trạng Thái Co Giãn | Kết Quả Đánh Giá |
| :---: | :--- | :---: | :---: | :---: | :---: |
| 1 | `04_dashboard_mobile_360.png` | Dashboard (Mobile 360x640) | **360 px** | `<= 360 px` | **PASS (Không tràn ngang, thanh điều hướng đáy và các nút nằm trọn trong viewport)** |
| 2 | `03_dashboard_desktop.png` | Dashboard (Desktop 1280x800) | **1274 px** | `<= 1280 px` | **PASS (Tên người dùng "Nguyễn Văn A" hiển thị trên một dòng duy nhất, không co ngắt từ)** |
| 3 | `02_landing_mobile_360.png` | Landing Page (Mobile 360x640) | **360 px** | `<= 360 px` | **PASS (Header, CTA button, card thông tin co giãn hoàn hảo)** |
| 4 | `01_landing.png` | Landing Page (Desktop 1280x800) | **1274 px** | `<= 1280 px` | **PASS (Bố cục EdTech tối giản, thanh điều hướng cân đối)** |
| 5 | `05_placement_cat.png` | Test Thích Ứng CAT (1280x800) | **1280 px** | `<= 1280 px` | **PASS (Tiến trình 1..12 câu, Level 3 B1, 4 tùy chọn trắc nghiệm)** |
| 6 | `06_lesson_interaction.png` | Micro-learning (1280x800) | **1280 px** | `<= 1280 px` | **PASS (Hiển thị câu hỏi tương tác, tiến độ và thanh năng lượng)** |
| 7 | `07_coach_speaking.png` | AI Speaking Coach (1280x800) | **1274 px** | `<= 1280 px` | **PASS (Sóng âm Waveform, thang điểm 0..9, nhãn phân biệt Whisper vs Text)** |
| 8 | `08_coach_writing.png` | AI Writing Coach (1280x800) | **1274 px** | `<= 1280 px` | **PASS (Đếm từ, thang điểm 0..9, bảng sửa lỗi ngữ pháp đa tiêu chí)** |
| 9 | `09_leaderboard.png` | Bảng Xếp Hạng Tuần (1280x800) | **1280 px** | `<= 1280 px` | **PASS (Bục vinh danh Vàng/Bạc/Đồng, thẻ vị trí cá nhân)** |
| 10 | `10_admin_denial.png` | Từ chối truy cập RBAC (1280x800) | **1280 px** | `<= 1280 px` | **PASS (Màn hình 403 Forbidden hiển thị khi học viên vào `/admin`)** |

*Ghi chú: Toàn bộ 10 tệp ảnh PNG chụp từ Edge Headless đã được cập nhật tại thư mục `.agent-sync/artifacts/UI-01/screenshots/`.*

---

## 3. Đặc Tả Chính Xác Về Thuật Toán Kiểm Tra Thích Ứng (CAT Heuristic)

Khác với báo cáo ban đầu dùng thuật ngữ "toàn diện IRT", thuật toán kiểm tra trình độ thích ứng trong phạm vi đồ án này là **giải thuật Heuristic điều chỉnh độ khó 12 câu (Difficulty-Step CAT Heuristic)**:
- **Độ dài bài test**: Cố định đúng 12 câu hỏi trắc nghiệm khách quan từ ngân hàng câu hỏi.
- **Điểm bắt đầu**: Khởi tạo ở Level 3 (tương đương CEFR B1).
- **Quy tắc chuyển mức**:
  - Trả lời đúng: Độ khó câu tiếp theo tăng lên `min(level + 1, 6)`.
  - Trả lời sai: Độ khó câu tiếp theo giảm xuống `max(level - 1, 1)`.
- **Ước tính kết quả cuối cùng**: Dựa trên cấp độ khó trung bình có trọng số của các câu hỏi cuối và tỷ lệ câu đúng/sai qua 12 câu để suy ra CEFR (A1..C2), khoảng điểm TOEIC (10..990) và IELTS Band (1.0..9.0).
- **Lưu ý**: Thuật toán không tính toán hàm thông tin câu hỏi (Item Information Function) hay tham số độ phân biệt/đoán mò của mô hình 3PL-IRT, mà hoạt động như một hệ thích ứng heuristic bậc thang đáng tin cậy cho bài test phân loại nhanh 12 câu.

---

## 4. Kết Quả Kiểm Tra Mã Nguồn & Bản Dựng (Verification Commands & Results)

### 4.1. Kiểm tra lỗ hổng bảo mật (`npm audit`)
```bash
$ npm audit --prefix client
found 0 vulnerabilities
```
Xác nhận gói `next` đạt phiên bản `15.5.29`, giải quyết toàn bộ các lỗ hổng bảo mật nghiêm trọng trong thông báo an ninh của Vercel (CVE-2025-55184, CVE-2025-55183, CVE-2025-67779).

### 4.2. Kiểm tra kiểu dữ liệu TypeScript tĩnh (`tsc --noEmit`)
```bash
$ node client/node_modules/typescript/bin/tsc --project client/tsconfig.json --noEmit
# Exit code: 0 (Không phát hiện bất kỳ lỗi TypeScript nào)
```

### 4.3. Kiểm tra bản dựng Production (`next build`)
```
> gamified-english-client@1.0.0 build
> next build

   ▲ Next.js 15.5.29

   Creating an optimized production build ...
 ✓ Compiled successfully in 6.0s
   Linting and checking validity of types ...
   Collecting page data ...
   Generating static pages (12/12) ...
 ✓ Generating static pages (12/12)
   Finalizing page optimization ...
   Collecting build traces ...

Route (app)                                 Size  First Load JS
┌ ○ /                                    4.29 kB         157 kB
├ ○ /_not-found                            993 B         104 kB
├ ○ /admin                               7.47 kB         163 kB
├ ○ /auth/login                          3.31 kB         156 kB
├ ○ /auth/register                       2.61 kB         155 kB
├ ○ /coach/speaking                      6.95 kB         156 kB
├ ○ /coach/writing                       4.54 kB         154 kB
├ ○ /dashboard                           5.04 kB         160 kB
├ ○ /leaderboard                         3.51 kB         155 kB
├ ƒ /lesson/[id]                         12.9 kB         168 kB
└ ○ /placement                           4.67 kB         157 kB
+ First Load JS shared by all             103 kB

○  (Static)   prerendered as static content
ƒ  (Dynamic)  server-rendered on demand

# Exit code: 0 (Bản dựng hoàn tất thành công)
```

---

## 5. Giới Hạn Đã Biết (Known Limitations) & Lưu Ý Tích Hợp

1. **Phạm vi bằng chứng giao diện**: Ảnh chụp màn hình là bằng chứng xác thực về việc các trang được render thành công, đúng tỷ lệ, tuân thủ bảng màu tối giản EdTech và không có phần tử tử thần (dead components) hay tràn màn hình tại độ phân giải 360px và 1280px. Các luồng nghiệp vụ tương tác phức tạp (chấm điểm âm thanh trực tiếp từ microphone, lưu vết học tập vào PostgreSQL) phụ thuộc vào sự sẵn sàng của `backend-core` và `ai-service`.
2. **Chế độ Demo (Mock Mode)**: Dữ liệu mô phỏng được lưu trong bộ nhớ client (`mockStats`). Khi người dùng đóng hẳn trình duyệt và xóa localStorage, trạng thái sẽ quay về giá trị khởi tạo mặc định (5 tim, Level B1). Đây là hành vi có chủ đích nhằm giúp người chấm/đánh giá có thể thử nghiệm lại từ đầu bất cứ lúc nào.
3. **Chế độ Live API**: Khi kết nối với `http://localhost:4000/api`, nếu máy chủ backend chưa bật, giao diện sẽ xuất hiện thông báo lỗi mạng thật kèm nút "Thử lại", tuyệt đối không tự động chuyển ngầm về Mock Adapter.
4. **Đánh giá AI Speaking ở chế độ Text**: Nếu người dùng chọn tab nhập văn bản mô phỏng bài nói, hệ thống đánh giá theo tiêu chí Ngữ pháp, Từ vựng, Mạch lạc. Điểm phát âm (`pronunciation`) và độ trôi chảy (`fluency`) sẽ trả về `null` và hiển thị nhãn "N/A (Chỉ văn bản)", không tạo điểm ảo khi không có dữ liệu âm thanh thực.
5. **Quy tắc hoàn thành bài học**: Bắt buộc học viên phải trả lời đúng tất cả câu hỏi trong bài trước khi hệ thống gửi yêu cầu hoàn thành (`POST /lessons/:id/complete`), đảm bảo không vi phạm điều kiện ràng buộc toàn vẹn của backend.

---

## 6. Kết Luận
Toàn bộ 11 phát hiện kỹ thuật (0 đến 10) từ Codex Review Loop 1 đã được giải quyết trọn vẹn tại tầng `client/`, đảm bảo tính trung thực sư phạm, chuẩn mực thiết kế EdTech tối giản và tuân thủ tuyệt đối phạm vi tệp được phép can thiệp.
