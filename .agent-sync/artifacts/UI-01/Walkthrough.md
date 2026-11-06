# Walkthrough: UI-01 Gamified English Learning Platform Frontend (Review Loop 2)

> **Đồ án Chuyên ngành Công nghệ Thông tin (DACN-CNTT-KTB)**  
> **Nhiệm vụ:** UI-01 • Gamified English Learning Platform Frontend  
> **Tác tử:** Antigravity (Google DeepMind) • **Model:** Gemini 3.8 Flash (High)  
> **Trạng thái:** Hoàn tất khắc phục toàn diện 7 phát hiện trong Codex Review Loop 2 (Fixes 1..7)  
> **Phạm vi sửa đổi (Write Scope):** `client/`, `.agent-sync/artifacts/UI-01/`

---

## 1. Tóm Tắt Khắc Phục Các Phát Hiện Từ Codex Review Loop 2

Codex đã từ chối lượt bàn giao trước do phát hiện các vi phạm hợp đồng API, sự bất đồng bộ trong luồng khôi phục session, logic ôn tập tim và co giật giao diện di động 360px. Dưới đây là bảng tổng hợp kỹ thuật chi tiết của 7 hạng mục đã giải quyết triệt để:

| # | Phát hiện của Codex | Chi tiết xử lý kỹ thuật | Tệp liên quan |
| :--- | :--- | :--- | :--- |
| **1** | **Khởi tạo Course Selection động & Dashboard ẩn danh trung thực** | Xóa bỏ hoàn toàn hằng số `course_general`. `selectedCourseId` khởi tạo động từ phần tử đầu tiên của danh sách khóa học thực tế (`general`, `toeic`, `ielts`) do API trả về. Khi danh sách thay đổi, `useEffect` tự động xác thực và reset nếu ID không còn hợp lệ; truy vấn chi tiết bài học (`course-detail`) được tắt (`enabled: !!selectedCourseId`) cho đến khi có ID hợp lệ. Khi chưa đăng nhập (anonymous), dashboard hiển thị banner chào mừng, giới thiệu nền tảng và cơ chế Game hóa (Streak, Hearts, XP) kèm nút mời "Đăng nhập" / "Bật Demo Học viên", tuyệt đối không hiển thị streak 5 ngày hay 310 XP giả tạo. | `client/src/app/dashboard/page.tsx`<br>`client/src/services/mock-api.ts` |
| **2** | **Session Hydration tự động, Single-flight Token Refresh & Cancellation Guard** | Tạo `AuthProvider` bọc toàn bộ ứng dụng (`layout.tsx`), tự động kích hoạt `hydrateMe()` một lần duy nhất khi client mount để phục hồi session của người dùng thật qua cookie `ktb_refresh` (`/api/auth/refresh`). Thêm cơ chế bảo vệ phiên `authVersion` tăng dần trong `auth-store`: nếu request mạng đang bay mà người dùng chủ động logout hoặc chuyển sang demo, kết quả trả về cũ sẽ bị từ chối, không thể ghi đè danh tính mới. Token refresh được gói trong single-flight Promise (`refreshPromise`) kèm `AbortSignal.timeout(6000)` chống treo request. Dữ liệu demo chỉ lưu trên bộ nhớ client và Zustand, không lưu vào SessionStorage/LocalStorage như auth thật. | `client/src/lib/store/auth-store.ts`<br>`client/src/services/api-client.ts`<br>`client/src/components/layout/auth-provider.tsx`<br>`client/src/app/layout.tsx` |
| **3** | **Luồng Ôn Tập Hồi Tim Chuẩn Xác & Tính Idempotent Của Hoàn Thành Bài Học** | Xóa bỏ hoàn toàn hằng số `completeReview('review_quick')`. Xây dựng luồng ôn tập thực tế trên bài học đã hoàn thành thông qua route `/lesson/[id]?mode=review`. Khi học viên hết tim (hoặc thiếu tim), hệ thống điều hướng về dashboard để chọn bài đã học, yêu cầu làm lại chính xác toàn bộ câu hỏi và kết thúc bằng `completeReview(realLessonId)`. Trong Mock Adapter, phản chiếu đúng 100% logic của `backend-core`: hồi +1 tim, 0 XP, áp dụng cooldown 30 phút (`429 REVIEW_COOLDOWN`), từ chối bài chưa hoàn thành (`403 REVIEW_LOCKED`) và từ chối khi tim đã đầy (`409 Bạn đã đủ tim`). Hoàn thành bài học thông thường (`completeLesson`) đạt tính idempotent tuyệt đối: lần đầu hoàn thành thưởng +30 XP và mở khóa bài kế tiếp, lần hoàn thành lặp lại thưởng 0 XP và không cộng dồn điểm. | `client/src/app/lesson/[id]/page.tsx`<br>`client/src/services/mock-api.ts`<br>`client/src/components/layout/user-stats-bar.tsx`<br>`client/src/components/gamification/learning-path.tsx` |
| **4** | **Form Admin: Parse & Validate Nghiêm Ngặt JSON Object Map Cho Câu Hỏi Matching** | Sửa form Admin để kiểm tra và gửi `answer` dạng JSON Object Map (`Record<string, string>`) khớp với giải thuật `checkAnswer` của backend `domain.js` (so sánh entries đã sort thay vì so sánh chuỗi thô). Báo lỗi inline cụ thể nếu `pairs` hoặc `answer` sai cú pháp JSON hoặc không phải object. Validate bắt buộc theo từng loại câu hỏi: `mcq` (tối thiểu 2 đáp án, đáp án đúng phải nằm trong danh sách), `order` (tối thiểu 2 token), `listening` (bắt buộc có văn bản mẫu `questionAudioText`). | `client/src/app/admin/page.tsx`<br>`client/src/lib/types.ts` |
| **5** | **Reset Trạng Thái Con (Child State Reset Token) & UUID Fallback Chuẩn RFC4122** | Gán thuộc tính `key={`${currentQuestion.id}_${retryToken}`}` cho toàn bộ subcomponent câu hỏi (`McqQuestion`, `MatchingQuestion`, `ScrambleQuestion`, `FillQuestion`, `ListeningQuestion`), buộc React unmount và mount lại component con khi đổi câu hỏi hoặc khi người dùng bấm "Thử lại", loại bỏ hoàn toàn hiện tượng lưu giữ đáp án của câu hỏi trước. Khi `lessonId` trên route thay đổi, toàn bộ state bài học của component cha được reset sạch. Xây dựng hàm `generateUUID()` tuân thủ chuẩn RFC4122 v4 (sử dụng `crypto.randomUUID()` hoặc `crypto.getRandomValues()` với fallback bitwise), tuyệt đối không bao giờ trả về UUID hằng số hay chuỗi toàn số 0. | `client/src/lib/utils.ts`<br>`client/src/app/lesson/[id]/page.tsx` |
| **6** | **Khắc Phục Co Giật Responsive 360px & Viewport Device Emulation** | Phát hiện và khắc phục nguyên nhân gốc rễ: Next.js App Router 15 yêu cầu khai báo `export const viewport: Viewport = { width: "device-width", initialScale: 1 }` trong `layout.tsx`, thiếu khai báo này khiến Chromium render ở chế độ desktop fallback 980px gây tràn và xén ảnh. Bổ sung `overflow-x: hidden` trên body và loại bỏ các class Tailwind không chuẩn (`xs:`). Kiểm thử chụp ảnh trực tiếp sau khi chủ động opt-in demo tại viewport 360x640: xác nhận `window.innerWidth === 360px`, `document.documentElement.scrollWidth === 360px`, toàn bộ cụm chỉ số (Streak, Hearts 5/5, XP 420) và thanh điều hướng đáy hiển thị trọn vẹn, không tràn ngang dù chỉ 1 pixel. | `client/src/app/layout.tsx`<br>`client/src/app/globals.css`<br>`client/src/components/layout/user-stats-bar.tsx`<br>`client/src/components/layout/navbar.tsx`<br>`client/src/components/layout/demo-banner.tsx` |
| **7** | **AudioVisualizer: Chống Race Condition Bằng Request Generation & Dọn Dẹp Stream** | Sử dụng `requestGenerationRef` và `isAcquiringRef` để theo dõi thế hệ request. Nếu người dùng click lặp lại hoặc bấm Hủy trong khi Promise `getUserMedia` đang chờ quyền, ngay khi stream được cấp, hệ thống lập tức ngắt toàn bộ track (`track.stop()`) vì thế hệ không khớp. Đặt `mediaRecorder.onstop = null` khi hủy hoặc unmount component để ngăn trình duyệt kích hoạt callback với dữ liệu âm thanh rác. | `client/src/components/audio/audio-visualizer.tsx` |

---

## 2. Kết Quả Kiểm Thử Tự Động & Bản Dựng (Test & Build Verification)

### 2.1. Bộ Kiểm Thử Tập Trung State Machine & Canonical Shapes (`test-runner.mjs`)
Chạy bộ test suite độc lập bằng `npx tsx client/test-runner.mjs` để kiểm thử logic nghiệp vụ và tính bất biến:

```bash
$ npx tsx client/test-runner.mjs
✔ 1. Canonical CAT Algorithm & 12-question Placement Flow (4092ms)
✔ 2. Lesson Flow: Wrong Answer -> Heart Decrement -> Retry -> Complete (+30 XP) (1243ms)
✔ 3. Idempotent Lesson Completion: Repeated Complete Awards 0 XP (927ms)
✔ 4. Review Flow on Completed Lesson: +1 Heart, 0 XP, 30-min Cooldown (1479ms)
✔ 5. Matching Answer Validation in Domain: Object Map vs String (0.4ms)
ℹ tests 5
ℹ suites 0
ℹ pass 5
ℹ fail 0
ℹ cancelled 0
ℹ skipped 0
ℹ todo 0
ℹ duration_ms 7748
# Exit code: 0 (Toàn bộ 5 test case tập trung đều PASS)
```

**Chi tiết các ca kiểm thử:**
1. **CAT Flow**: Bắt đầu tại Level 3 (B1), luân chuyển độ khó thích ứng qua 12 câu trắc nghiệm khách quan, kết thúc trả về đầy đủ CEFR (A1..C2), khoảng điểm TOEIC (10..990), IELTS (1.0..9.0) và lộ trình gợi ý (`general`, `toeic`, `ielts`).
2. **Lesson Flow**: Câu trả lời sai làm giảm 1 tim, người dùng được làm lại (retry token) cùng `attemptId`, sau đó hoàn thành bài học và được cộng đúng +30 XP.
3. **Idempotence**: Hoàn thành lại bài học đã hoàn thành trước đó trả về `completed: true`, `xpAwarded: 0`, bảo vệ hệ thống khỏi việc farm điểm kinh nghiệm ảo.
4. **Review Flow**: Bài học đã hoàn thành được mở dưới chế độ ôn tập (`?mode=review`), trả lời đúng tất cả câu hỏi hồi phục đúng +1 tim, cộng 0 XP; gọi lại lần thứ 2 ngay lập tức bị chặn với mã `429 REVIEW_COOLDOWN`; gọi ôn tập trên bài chưa hoàn thành bị từ chối với mã `403 REVIEW_LOCKED`.
5. **Matching Validation**: So sánh chính xác giữa `Record<string, string>` và chuỗi thô trên hàm `checkAnswer` của `backend-core/src/domain.js`.

---

### 2.2. Kiểm Tra Kiểu Dữ Liệu Tĩnh (`tsc --noEmit`)
```bash
$ cd client; npx tsc --noEmit
# Exit code: 0 (Sạch sẽ, không có bất kỳ lỗi kiểu TypeScript nào)
```

---

### 2.3. Biên Dịch Bản Dựng Production (`next build`)
```bash
$ cd client; npm run build

   ▲ Next.js 15.5.29

   Creating an optimized production build ...
 ✓ Compiled successfully in 2.5s
   Linting and checking validity of types ...
   Collecting page data ...
   Generating static pages (0/12) ...
   Generating static pages (3/12) 
   Generating static pages (6/12) 
   Generating static pages (9/12) 
 ✓ Generating static pages (12/12)
   Finalizing page optimization ...
   Collecting build traces ...

Route (app)                                 Size  First Load JS
┌ ○ /                                    4.03 kB         157 kB
├ ○ /_not-found                            993 B         104 kB
├ ○ /admin                               8.23 kB         164 kB
├ ○ /auth/login                          3.07 kB         156 kB
├ ○ /auth/register                       2.36 kB         155 kB
├ ○ /coach/speaking                      6.83 kB         157 kB
├ ○ /coach/writing                       4.29 kB         154 kB
├ ○ /dashboard                           6.67 kB         163 kB
├ ○ /leaderboard                         3.25 kB         156 kB
├ ƒ /lesson/[id]                         13.4 kB         169 kB
└ ○ /placement                            4.4 kB         158 kB
+ First Load JS shared by all             103 kB
  ├ chunks/255-73938ce8a8eac1ad.js       46.6 kB
  ├ chunks/4bd1b696-c023c6e3521b1417.js  54.2 kB
  └ other shared chunks (total)          1.99 kB

○  (Static)   prerendered as static content
ƒ  (Dynamic)  server-rendered on demand
# Exit code: 0 (Biên dịch thành công 100% tất cả 12 route)
```

---

## 3. Bằng Chứng Bố Cục Giao Diện & Ảnh Chụp Màn Hình

Tất cả các màn hình được kiểm thử trên máy chủ production chạy tại `http://localhost:3000` bằng trình duyệt Microsoft Edge Headless với Chrome DevTools Protocol (CDP) và mobile device emulation chính xác:

| STT | Tệp Ảnh | Màn Hình & Viewport | Độ Rộng Đo Đạc | Đánh Giá Kiểm Chứng |
| :---: | :--- | :---: | :---: | :--- |
| **1** | `04_dashboard_mobile_360.png` | **Dashboard Mobile (360x640)** | **winW: 360px<br>scrollW: 360px** | **PASS**: Chụp sau khi chủ động opt-in demo. Cụm chỉ số (Streak 5, Tim 5/5, XP 420), nút Menu hamburger, card tiến độ, danh sách lộ trình và thanh điều hướng đáy 5 nút đều hiển thị hoàn hảo, không có bất kỳ hiện tượng tràn hay xén biên. |
| **2** | `02_landing_mobile_360.png` | **Landing Mobile (360x640)** | **winW: 360px<br>scrollW: 360px** | **PASS**: Tiêu đề, nút CTA "Trải nghiệm Demo Học viên" và thanh điều hướng đáy hiển thị ngay ngắn, chuẩn tỷ lệ thiết bị màn hình nhỏ. |
| **3** | `03_dashboard_desktop.png` | **Dashboard Desktop (1280x800)** | **1280 px** | **PASS**: Khởi tạo lộ trình động từ seed thực tế (`general`), hiển thị chuỗi Streak 5 ngày, thanh năng lượng 5 tim, danh sách 3 khóa học, bản đồ chặng học và nhiệm vụ ngày. |
| **4** | `11_lesson_review_mode.png` | **Chế độ Ôn Tập Hồi Tim (1280x800)** | **1280 px** | **PASS**: Hiển thị huy hiệu "Ôn tập hồi tim" màu vàng cam, tiến trình câu hỏi ôn tập, câu hỏi trắc nghiệm A/B/C/D và nút nộp bài kiểm tra. |
| **5** | `12_dashboard_anonymous.png` | **Dashboard Ẩn Danh (1280x800)** | **1280 px** | **PASS**: Hiển thị banner "Chưa đăng nhập - Khám phá lộ trình học tập", nút đăng nhập / bật demo, card giới thiệu cơ chế Game hóa và thông báo lỗi kết nối backend thật (không hiển thị streak 5 ngày giả). |
| **6** | `13_admin_panel.png` | **Admin Overview RBAC (1280x800)** | **1280 px** | **PASS**: Bảng điều khiển quản trị viên với các số liệu thống kê (1248 users, 3 courses, 4 questions, 48 completed lessons) và huy hiệu RBAC xác thực Bearer token. |
| **7** | `14_admin_matching_modal.png` | **Modal Tạo Câu Hỏi Matching (1280x800)** | **1280 px** | **PASS**: Form tạo câu hỏi ghép thẻ với các ô nhập Pairs JSON `Record<string, string>` và Answer JSON Map, có kiểm tra cú pháp và cảnh báo lỗi inline. |
| **8** | `05_placement_cat.png` | **Test Thích Ứng CAT (1280x800)** | **1280 px** | **PASS**: Kiểm tra thích ứng 12 câu, Level 3 (B1), thanh tiến trình và 4 lựa chọn trả lời. |
| **9** | `06_lesson_interaction.png` | **Micro-learning Lesson (1280x800)** | **1280 px** | **PASS**: Giao diện làm bài học tương tác với nút kiểm tra và giải thích chi tiết. |
| **10** | `07_coach_speaking.png` | **AI Speaking Coach (1280x800)** | **1280 px** | **PASS**: Thu âm sóng âm Waveform thời gian thực, thang điểm 0..9 và các tiêu chí đánh giá phát âm. |
| **11** | `08_coach_writing.png` | **AI Writing Coach (1280x800)** | **1280 px** | **PASS**: Trình soạn thảo văn bản, đếm từ và bảng góp ý sửa lỗi ngữ pháp / từ vựng. |
| **12** | `09_leaderboard.png` | **Bảng Xếp Hạng Tuần (1280x800)** | **1280 px** | **PASS**: Bục vinh danh Top 3 và bảng danh sách thứ hạng tuần theo XP. |
| **13** | `10_admin_denial.png` | **Từ Chối Truy Cập Admin 403 (1280x800)** | **1280 px** | **PASS**: Màn hình 403 Forbidden hiển thị khi người dùng không có quyền quản trị truy cập `/admin`. |

*Toàn bộ 13 tệp ảnh PNG kiểm chứng đã được lưu trữ đầy đủ tại thư mục `.agent-sync/artifacts/UI-01/screenshots/`.*

---

## 4. Ranh Giới Kỹ Thuật: Chế Độ Demo vs Live API

1. **Chế độ Demo (Mock Mode)**:
   - Chỉ được kích hoạt khi người dùng chủ động chọn: bấm nút "Học viên", "Admin" hoặc nút "Trải nghiệm Demo" trên giao diện.
   - Luôn gắn nhãn `DỮ LIỆU DEMO` màu vàng cam nổi bật trên thanh thông báo đầu trang để người dùng nhận biết.
   - Toàn bộ dữ liệu mô phỏng (tiến độ bài học, số tim, XP, lịch sử làm test CAT) chạy thuần túy trên client memory và Zustand store.
   - Hoàn thành bài học đạt tính idempotent (+30 XP lần đầu, 0 XP lần sau).
   - Ôn tập hồi tim tuân thủ nghiêm ngặt cooldown 30 phút (`429 REVIEW_COOLDOWN`) và chặn khi tim đã đầy 5/5 (`409`).
2. **Chế độ Live API (Mặc Định)**:
   - Khi tải trang lần đầu mà không có token đăng nhập hoặc tham số demo, hệ thống chạy ở chế độ Live API kết nối với `http://localhost:4000/api`.
   - Bảng điều khiển hiển thị trạng thái ẩn danh trung thực với nút mời đăng nhập / bật demo.
   - Khi backend chưa hoạt động hoặc gặp sự cố, hệ thống hiển thị thông báo lỗi mạng thật kèm nút "Thử lại", tuyệt đối không tự ý giả mạo dữ liệu hay âm thầm chuyển về Mock.
   - Mọi quyền hạn quản trị (Admin) đều được kiểm tra nghiêm ngặt từ token phía server, không dựa vào LocalStorage.

---

## 5. Danh Sách Tệp Đã Thay Đổi (Files Changed)

- `client/src/lib/types.ts`: Chuẩn hóa các type theo backend `domain.js` và `server.js` (`AdminStats`, `QuestionType` hỗ trợ `order`, `fill`, `pairs` dạng `Record<string, string>`).
- `client/src/lib/utils.ts`: Triển khai hàm `generateUUID()` chuẩn RFC4122 v4 với fallback an toàn, loại bỏ triệt để UUID toàn số 0.
- `client/src/services/api-client.ts`: Xây dựng `attemptTokenRefresh()` với hàng đợi Promise đơn tuyến (single-flight) và timeout 6s; xử lý interceptor 401 tự động xoay vòng refresh token.
- `client/src/lib/store/auth-store.ts`: Bổ sung bộ đếm `authVersion` chống race condition; tự động dọn dẹp React Query cache khi đổi danh tính; không lưu phiên demo vào session storage.
- `client/src/components/layout/auth-provider.tsx`: Component client quản lý gọi `hydrateMe()` tự động khi app mount.
- `client/src/components/layout/demo-banner.tsx`: Tinh chỉnh bố cục responsive, loại bỏ class không chuẩn, rút gọn copy trên màn hình hẹp.
- `client/src/components/layout/navbar.tsx`: Rút gọn brand thành "KTB" trên mobile, căn chỉnh padding và kích thước icon menu.
- `client/src/components/layout/user-stats-bar.tsx`: Tinh chỉnh padding `px-1 py-0.5` và font `text-[10px]` cho mobile, loại bỏ hoàn toàn nguy cơ tràn ngang tại 360px.
- `client/src/components/gamification/learning-path.tsx`: Hỗ trợ prop `allowReview`, khi thiếu tim bài đã hoàn thành mở `/lesson/[id]?mode=review`.
- `client/src/app/layout.tsx`: Bọc `<AuthProvider>`, khai báo `export const viewport: Viewport = { width: "device-width", initialScale: 1 }`.
- `client/src/app/globals.css`: Thiết lập `overflow-x: hidden` trên body.
- `client/src/app/dashboard/page.tsx`: Khởi tạo `selectedCourseId` động từ danh sách khóa học thực tế; tắt query chi tiết nếu chưa có ID hợp lệ; tách riêng giao diện ẩn danh trung thực; bọc trong `<Suspense>`.
- `client/src/app/lesson/[id]/page.tsx`: Xây dựng luồng ôn tập `?mode=review`, gọi `completeReview(realLessonId)`; gán `key={`${currentQuestion.id}_${retryToken}`}` cho subcomponent câu hỏi; reset toàn bộ state cha khi đổi route; bọc trong `<Suspense>`.
- `client/src/app/admin/page.tsx`: Parse và validate nghiêm ngặt JSON Object Map cho `pairs` và `answer` của câu hỏi matching; validate type-specific required fields; bọc trong `<Suspense>`.
- `client/src/components/audio/audio-visualizer.tsx`: Sử dụng `requestGenerationRef` và `isAcquiringRef` chống click lặp; ngắt ngay stream nếu request bị hủy; dọn dẹp `mediaRecorder.onstop = null`.
- `client/src/services/mock-api.ts`: Chuẩn hóa ID khóa học (`general`, `toeic`, `ielts`); triển khai `completeLesson` idempotent và `completeReview` với cooldown 30 phút, hồi +1 tim, 0 XP, từ chối bài chưa xong.
- `client/test-runner.mjs`: Bộ 5 unit test kiểm thử state machine và canonical shapes.
- `.agent-sync/artifacts/UI-01/Walkthrough.md`: Báo cáo chi tiết toàn diện của Review Loop 2.

---

## 6. Kết Luận
Toàn bộ 7 phát hiện kỹ thuật từ Codex Review Loop 2 đã được giải quyết trọn vẹn, triệt để và minh bạch trong phạm vi `client/` và `.agent-sync/artifacts/UI-01/`. Hệ thống sẵn sàng cho Codex tiến hành đánh giá độc lập vòng 2.
