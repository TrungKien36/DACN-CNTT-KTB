# EnglishFun — kế hoạch phát triển sản phẩm (đợt mới)

Mục tiêu: sản phẩm tự học tiếng Anh bằng ASP.NET Core MVC, bố cục rõ để kiểm tra bằng Visual Studio. Tham khảo cách tổ chức lộ trình, thẻ khóa, từ vựng, ngữ pháp, ôn tập, luyện đề trên [Nhai TOPIK](https://nhaitopik.com/), không sao chép thương hiệu hay nội dung.

Người dùng đã cho phép Gemini 3.8 Flash (High) thay model 3.6 không khả dụng. Một task Antigravity tại một thời điểm, Codex rà soát diff/test và đóng task. Chạy chế độ accept-edits có chặn terminal; Codex tự chạy lệnh cần thiết. Không dùng chế độ bỏ qua toàn bộ quyền đã bị từ chối ở lượt trước.

Baseline: HEAD f31397f; chỉ README.md có thay đổi trước đợt này và cần giữ bản đầy đủ. Đợt trước đã được hoàn tác. Cấu hình riêng trên máy trỏ SQL Server, Demo=false: mọi HTTP test mới bắt buộc override provider/demo/data-directory/AI để không chạm SQL hoặc dịch vụ cá nhân.

| Task | Executor / Model | Write Scope | Depends On | Status |
| --- | --- | --- | --- | --- |
| R0 Cô lập kiểm thử và baseline | Antigravity / Gemini 3.8 Flash (High) | mvc/EnglishFun.Tests/HttpTests.cs và fixture/test mới; docs/artifacts/R0 | Không | reviewed |
| R1 MVC dễ đọc, dọn root, giao diện cổng học tập | Antigravity / Gemini 3.8 Flash (High) | Solution/project, Controllers/Models/Views/wwwroot, docs, công cụ phụ trợ; khóa cụ thể trong prompt | R0 reviewed | active_next |
| R2 Từ vựng, ngữ pháp, ôn tập cách quãng | Antigravity / Gemini 3.8 Flash (High) | Modules/nội dung mới, Data/migrations/test/admin | R1 reviewed | queued |
| R3 Luyện đề, lịch sử, hồ sơ/tài khoản | Antigravity / Gemini 3.8 Flash (High) | Modules Practice/Profile, bảo vệ phiên/reset password và mail adapter, test | R2 reviewed | queued |
| R4 Coach có hàng đợi/hạn mức và cấu hình triển khai | Antigravity / Gemini 3.8 Flash (High) | Coach/jobs/worker/history/config/test, hướng dẫn vận hành | R3 reviewed | queued |
| R5 Nghiệm thu, tài liệu UML, source ZIP | Codex | Tests, browser QA, README, tài liệu và artifact | R4 reviewed | queued |
| LIVE Kết nối và ra mắt công khai | Chưa chạy | Hosting, domain, email, AI API, SQL triển khai | Cấu hình và ngân sách của người dùng | needs input; không chặn phát triển cục bộ |

## Điều kiện nghiệm thu

- Project Web và Tests hiện trực tiếp dưới solution; MVC chia file theo tính năng, Razor dễ đọc.
- Không rải CMD/PowerShell ở root, chạy chính bằng profile Visual Studio.
- Luồng tự học và quản trị có dữ liệu lưu thật, kiểm tra quyền/ownership/CSRF/idempotency.
- Demo được gắn nhãn, không giả đánh giá AI hoặc chứng chỉ. Nội dung mẫu không gọi là đề thi thật.
- Migrations có trong source; không tự áp dụng vào SQL cá nhân hoặc xóa dữ liệu cũ.
- Test dùng database riêng, kiểm tra âm tính cho auth/rate/score; browser 360px và desktop.
- Không push/deploy/thu phí, không dùng credential ngoài cấu hình được yêu cầu, không tuyên bố tải 1 triệu nếu chưa đo.

## Audit

R0 reviewed: conversation cc9d48b7-275b-48b1-a3ab-fbec834b7d1a, Gemini 3.8 Flash (High), 1 vòng refactor. Codex kiểm tra toàn bộ diff trong scope và tự chạy Release: 18/18 test đạt; không thay code Web, không gọi SQL hoặc AI cá nhân. R1 được mở.

