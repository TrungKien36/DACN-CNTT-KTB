# R0 — Cô lập kiểm thử và baseline (Verification Artifact)

- **Task**: R0 — Cô lập kiểm thử và baseline
- **Conversation ID**: `cc9d48b7-275b-48b1-a3ab-fbec834b7d1a`
- **Baseline Git**: HEAD `f31397f` (bảo toàn README.md dirty)
- **Status**: Đã sửa theo review Codex (compile fix + fail-closed + boundary guard) · **Chưa kiểm chứng (Pending Codex re-run)**

---

## 1. Tóm tắt nguyên nhân gốc rễ (Root Cause)
- Cấu hình cục bộ `Database.Provider=SqlServer` và `Demo=false` trong `appsettings.Local.json` không được override bởi `HttpTests` cũ.
- Khiến `Program.cs` kết nối vào SQL Server cá nhân và view `_Layout.cshtml` không render form demo trên `/`, làm `TokenAsync("/")` ném ngoại lệ `InvalidOperationException`.

---

## 2. Refactor theo Codex Review (4 findings đã xử lý)
1. **Lỗi biên dịch CS1929 (`IWebHostEnvironment.IsDevelopment`)**:
   - Thêm `using Microsoft.Extensions.Hosting;` vào `HttpTests.cs`.
   - Giữ nguyên toàn bộ assert `Assert.True(env.IsDevelopment())`.
2. **Loại bỏ catch nuốt lỗi — cơ chế Fail-Closed cho biến môi trường**:
   - Xóa `SafeSetEnv`/`SafeGetEnv` nuốt lỗi.
   - `ApplyOverrides()` áp dụng trực tiếp và kiểm tra lại từng biến môi trường đã ghi; ném `InvalidOperationException` nếu không khớp.
   - Nếu `TestEnvironmentScope` gặp lỗi khởi tạo, tự động hoàn tác biến môi trường đã đổi (`RestoreEnvironment`) và dọn thư mục tạm trước khi rethrow, tuyệt đối không khởi động factory khi chưa cô lập.
3. **An toàn xóa thư mục & kiểm tra boundary directory separator**:
   - Xác thực `DataDirectory` phải nằm dưới `AppContext.BaseDirectory/test-data/` với directory separator boundary trước khi xóa.
   - Thu hẹp ngoại lệ dọn dẹp chỉ bắt `IOException` và `UnauthorizedAccessException` (phục vụ file-lock SQLite giải phóng trễ).
   - `Assert.StartsWith` đường dẫn DB yêu cầu prefix thư mục kết thúc bằng ký tự phân cách thư mục (`Path.DirectorySeparatorChar`) để không khớp nhầm sibling path.
4. **Exception Safety khi tạo và hủy Factory / Client**:
   - Trong constructor `HttpTests`: nếu `CreateClient()` thất bại, `localFactory?.Dispose()` được gọi dọn dẹp trước khi `envScope.Dispose()` khôi phục biến môi trường.
   - Trong `Dispose()`: `envScope.Dispose()` luôn được gọi trong khối `finally` ngoài cùng ngay cả khi `client.Dispose()` hoặc `factory.Dispose()` phát sinh ngoại lệ.

---

## 3. Trạng thái kiểm chứng (Evidence Pending)
- **Safe Execution**: Không tự chạy terminal commands.
- **Tình trạng**: Đã cập nhật xong `mvc/EnglishFun.Tests/HttpTests.cs`. Sẵn sàng để Codex chạy `dotnet test mvc/EnglishFun.Tests/EnglishFun.Tests.csproj`.

## Codex review — 06/11/2026
Release test: 18 passed, 0 failed. Command: dotnet test EnglishFun.sln -c Release --no-restore -m:1 -nr:false. Compile và kiểm thử thành công. Đã kiểm tra diff, phạm vi file, phục hồi env, giới hạn cleanup path và handler chặn network. Reviewed sau 1 vòng refactor; mở R1.
