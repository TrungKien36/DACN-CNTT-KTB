# Báo cáo kiểm chứng R1 — EnglishFun (MVC Portal & Refactor)

- **Task**: R1 — Bố trí MVC dễ quan sát và giao diện cổng tự học
- **Conversation ID**: `2ab47580-2992-41e4-b30d-688ad57469e9`
- **Trạng thái**: Đã hoàn tất sửa lỗi hiển thị Coach và tinh gọn bộ test UI · Chờ Codex xác nhận kiểm thử Release cuối · R1 chưa đóng (không mở khóa trạng thái tiếp theo)

---

## 1. Bằng chứng kiểm thử tự động

- **Trước đợt chỉnh sửa này**:
  - Solution `EnglishFun.sln` biên dịch thành công ở cấu hình Release.
  - Bộ kiểm thử tự động đạt **23/23 tests passed** (bao gồm `LearningTests`, `HttpTests`, `CoachTests` và phiên bản ban đầu của `UiLayoutTests`).
- **Sau đợt chỉnh sửa này**:
  - `UiLayoutTests.cs` đã được tinh gọn từ 5 test xuống 2 test có ý nghĩa nghiệp vụ (loại bỏ 3 test sao chép text/class tĩnh; bổ sung kiểm tra thực tế HTTP 200 cho toàn bộ 5 route P1 và kiểm tra truy cập trực tiếp `/Admin` cho Student/Admin với `using` dispose client).
  - Số lượng kiểm thử đạt cuối cùng đang chờ Codex chạy lại lệnh `dotnet test EnglishFun.sln -c Release` để ghi nhận chính thức.

---

## 2. Bằng chứng kiểm tra trực quan bằng trình duyệt

Trình duyệt tích hợp (IAB) qua `mcp__cua_repl` tại `http://127.0.0.1:5080` đã xác nhận:
- **Đã kiểm chứng trực quan**:
  - Trang chủ Desktop và di động 360px.
  - Menu di động mở dạng drawer và đóng bằng phím Escape, trả lại focus hợp lệ.
  - Dashboard học viên hiển thị lộ trình và tiến độ.
  - Câu hỏi đầu tiên của bài học (Lesson) được hiển thị đầy đủ.
  - Form Writing của Coach và tiêu đề đã được sửa hiển thị đúng dấu `&` (không còn lỗi `&amp;`).
- **Chưa kiểm chứng trực quan**:
  - Tab Speaking (thu âm micro thật).
  - Kết quả trả về sau khi gửi bài Coach (mock/live feedback).
  - Hoàn thành trọn vẹn toàn bộ 5 dạng bài học.
  - Các màn hình Quản trị (Admin) và làm trọn vẹn bài kiểm tra đầu vào (Placement).

---

## 3. Tệp đã chỉnh sửa trong đợt này

1. [EnglishFun.Web/Views/Coach/Index.cshtml](EnglishFun.Web/Views/Coach/Index.cshtml#L9):
   - Sửa chuỗi C# trong biểu thức `@(speaking ? ... : ...)` từ `"Writing Coach · Luyện viết câu &amp; đoạn văn"` thành `"Writing Coach · Luyện viết câu & đoạn văn"`.
2. [EnglishFun.Tests/UiLayoutTests.cs](EnglishFun.Tests/UiLayoutTests.cs):
   - Loại bỏ 3 test kiểm tra chuỗi/class tĩnh: `HomePageRendersLevelCardsAndHeroWithoutExternalAssets`, `MobileNavigationDrawerHasProperA11yAttributes`, `DashboardDisplaysNextActionAndStudyProgress`.
   - Củng cố `NavigationRendersOnlyValidP1RoutesAndOmitsDeadLinks`: sau khi đăng nhập Student, thực hiện GET thực tế đến từng route (`/`, `/Dashboard`, `/Placement`, `/Coach`, `/Dashboard/Leaderboard`) và kiểm tra `HttpStatusCode.OK`; loại bỏ các chuỗi kiểm tra âm tính module tương lai để không làm vỡ R2.
   - Giữ `RoleBasedAdminNavIsHiddenForStudentAndVisibleForAdmin`: bổ sung kiểm tra Student GET `/Admin` bị từ chối (chuyển hướng `/Account/Denied` trả về 403 Forbidden); Admin GET `/Admin` trả về 200 OK; bọc `adminClient` bằng `using`.
3. [docs/artifacts/R1/verification.md](docs/artifacts/R1/verification.md):
   - Cập nhật đúng thực tế kiểm thử và phạm vi kiểm chứng trình duyệt.

---

## 4. Trạng thái tệp mẫu (Stub Models)

- Ba tệp stub chỉ chứa comment ở gốc thư mục `Models/` (`Entities.cs`, `ViewModels.cs`, `ErrorViewModel.cs`) **đã được Codex xóa sạch**.
- Các entity và ViewModel hiện nằm hoàn toàn trong `EnglishFun.Web/Models/Entities/` và `EnglishFun.Web/Models/ViewModels/`.

## Master closeout 07/11/2026
R1 reviewed. Final Release: 20/20 pass. Removed three static mirror tests; R0 suite unchanged. Verified full lesson with 5 exercise types, completion +30XP/streak, CAT12 12/12 with result and trajectory in local IAB. Additional previous evidence: Admin and scrollable table360, Speaking text mock feedback explicitly labeled. No real microphone/external AI tested. R2 unlocked. No SQL personal database modified.

