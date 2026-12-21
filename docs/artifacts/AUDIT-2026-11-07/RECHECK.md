# Kiểm tra lại sau đợt sửa — 07/11/2026

## Follow-up chống trùng nội dung Placement CAT12 — 14/11/2026

- **Nguyên nhân gốc**: `SeedData.cs` trước đó chỉ khai báo 4 mẫu câu mỗi cấp độ rồi nhân bản 3 lần với hậu tố `(Tình huống 1..12)`. Khi sắp xếp theo `Prompt` ở cùng cấp độ (như L1), 3 biến thể `"I have ___ apple. (Tình huống 10/2/6)"` có `QuestionId` khác nhau nhưng cùng nội dung đứng liền nhau và được chọn liên tiếp.
- **Bản sửa**:
  - `LearningRules`: bổ sung chuẩn hóa văn bản (`NormalizePlacementText`, `PlacementPromptKey`, `PlacementContentKey`, `IsDuplicatePlacementQuestion`) giải mã HTML entity, xóa hậu tố `(Tình huống ...)`, chuẩn hóa chữ thường/dấu câu/khoảng trắng và kiểm tra trùng theo cả `QuestionId`, `Prompt` chuẩn hóa lẫn tổ hợp `Type + Prompt + Options`.
  - `LearningService`: kiểm tra ngân hàng có tối thiểu 12 câu có nội dung chuẩn hóa khác nhau trước khi tạo `PlacementSession`, và lọc bỏ mọi câu trùng nội dung trong suốt 12 bước của phiên.
  - `SeedData`: thay bằng 72 câu độc lập (12 câu/cấp độ × 6 cấp độ A1–C2), tự động ngừng kích hoạt (`Placement = false`) các câu mẫu cũ có hậu tố `(Tình huống ...)` mà không xóa lịch sử làm bài hiện có.
- **Kiểm thử tự động**: `dotnet test EnglishFun.sln -c Release` đạt **123/123** (gồm unit test chuẩn hóa 3 biến thể `"I have ___ apple"`, kiểm tra ngân hàng 11 nội dung khác nhau, và HTTP test đọc HTML thực tế `<h1 class="exercise-prompt">` qua đủ 12 câu).
- **Kiểm chứng trình duyệt tích hợp (`http://127.0.0.1:5088`)**: Phiên mới `/Placement/Run/9097c8b3-1e61-4fa0-b42b-2dfcd6076937` (quỹ đạo `✗ L3 → ✗ L2 → ✗ L1 → ✓ L1 → ✗ L2 → ✗ L1 → ✗ L1 → ✗ L1 → ✓ L1 → ✗ L2 → ✓ L1 → ✓ L2`) hiển thị đủ 12 câu hoàn toàn khác nhau, không còn hậu tố `(Tình huống ...)`, kết thúc ở màn hình `KẾT QUẢ ĐÁNH GIÁ ƯỚC LƯỢNG · Cấp độ CEFR A1`.

## Follow-up sửa mã và nghiệm thu cục bộ — 08/11/2026

Giữ nguyên nội dung recheck độc lập bên dưới như bằng chứng **trước** đợt sửa này. Hiện R4-FIX2–FIX6 đã được sửa và kiểm tra trên bản chạy cục bộ; chưa kiểm thử AI/SMTP/SQL Server thật hoặc vận hành công khai.

| ID | Kết quả mới | Bằng chứng |
| --- | --- | --- |
| R4-FIX2 | Đạt | `SubmitTextJobAsync` xác thực `writing/speaking`, queue và worker giữ kind. Audit speaking 1/1; 4 regression chính kiểm tra form → job → demo result/history và endpoint live giả lập. IAB ghi hai bài Speaking, lịch sử hiển thị hai dòng Speaking. |
| R4-FIX3 | Đạt trong giả lập | JS lấy nonce mới từ biên nhận máy chủ ngay khi nhận job; mất kết nối trước biên nhận giữ nonce cũ để gửi lại. Audit JS đạt; JS chính thử hai lượt, job đầu thất bại, gửi lại cùng yêu cầu và reset lúc phản hồi đến. HTTP test xác nhận token mới tạo job thứ hai sau khi job audio demo thất bại, token cũ trả cùng job. Chưa dùng microphone thật. |
| R4-FIX4 | Đạt trong ma trận giả lập | `Database:Demo=true` ngăn gọi adapter cho văn bản/audio dù đã cấu hình URL/khóa, ở Development và Production; worker dùng cùng quyết định service. Live có cấu hình đi đúng endpoint fake, thiếu cấu hình dừng an toàn. Không gọi AI trả phí. |
| R4-FIX5 | Đạt trong test stream | Writing/audio dùng `ResponseHeadersRead`, đọc nhiều nhất 100 KB + 1 byte rồi từ chối; 6 regression cho thiếu, khai thiếu và khai quá `Content-Length`. Không kiểm thử cạn bộ nhớ ngoài thực tế. |
| R4-FIX6 | Đạt với adapter giả lập | Validator xóa điểm pronunciation/fluency khi hiện chỉ có text/transcript; audit 1/1 và 2 regression live giả lập cho speaking-text và audio-transcript. Điểm ngữ pháp hợp lệ vẫn giữ. |

Kiểm thử sau sửa: build Release **0 warning, 0 error**; suite chính **110/110 .NET**, audit riêng **4/4**, Python **6/6**, audit JS nonce và hai JS regression duy trì đều đạt. `coach-polling.test.cjs` mô phỏng job 60 giây, 429 có Retry-After, 503, đứt mạng và dừng khi hoàn tất. Trình duyệt tích hợp cục bộ mở đúng `http://127.0.0.1:5080` với SQLite riêng: desktop và 360px, hai lần gửi Speaking bằng văn bản, tự cập nhật kết quả, lịch sử có hai bài Speaking, hạn mức 2/5, không tràn ngang ở 360px. Ảnh trong [`evidence/`](evidence/). Không kiểm tra microphone thật, dịch vụ AI thật hoặc browser với job chậm/lỗi; các trường hợp này được kiểm chứng bằng HTTP/JS giả lập và phải được thử lại khi tích hợp dịch vụ thật.

Bàn giao nguồn mới: `EnglishFun-MVC-AUDIT-FIXES-2026-11-08-source.zip` và manifest cùng tên trong thư mục `outputs` của lượt làm việc. Gói loại `.git`, `bin/obj`, SQLite, `App_Data`, khóa bảo vệ, cấu hình Local, log/cache, `audit.trx` và dữ liệu sinh tự động; giữ source MVC, công cụ Windows, test và ảnh chứng cứ. Bản giải nén trong thư mục thử độc lập đã restore/build Release sạch, đạt 110/110 .NET, 4/4 audit, 6/6 Python và ba bài JS. Không chạy migration lên SQL Server cá nhân.

---

Kết luận: **chưa hoàn tất**, xác nhận 2/7 mục đã có sửa đạt kiểm thử mã. R4-FIX2–FIX6 vẫn còn. Không có bằng chứng đủ để ghi nhận cả đợt sửa đã hoàn thành hoặc cập nhật gói ZIP.

| Mục | Kết quả kiểm tra lại | Bằng chứng hiện tại |
| --- | --- | --- |
| R3-FIX1 — link reset cũ | Đã sửa ở mức mã/HTTP test | Token gắn SecurityStampAtIssue; đổi/reset xoay stamp và thu hồi outstanding token trong transaction. Regression độc lập đạt với token hợp lệ trước đổi mật khẩu. |
| R4-FIX1 — hạn mức polling | Đã sửa ở mức mã/HTTP test | Policy coach chuyển sang POST Index/Audio, GET không tiêu hạn mức gửi. Regression 9 lần đọc Status đạt; có Retry-After và polling tuần tự/backoff. Chưa kiểm tra browser mới. |
| R4-FIX2 — speaking-text | **Còn lỗi** | HTTP gửi Kind=speaking, DB vẫn Kind=writing. CoachController.cs:90 gọi SubmitWritingJobAsync; CoachQueueService.cs:139 hardcode writing. |
| R4-FIX3 — nonce audio | **Còn lỗi** | site.js:497 vẫn gán nonce tự tạo, bỏ token server cấp. Mô phỏng callback JS thật vẫn thất bại. |
| R4-FIX4 — demo/live | **Chưa sửa** | CoachService.cs:135–161 có thể trả live khi đủ cấu hình; CoachWorker.cs:282–283 vẫn ép mock theo Database:Demo. Đối chiếu mã, chưa gọi AI thật. |
| R4-FIX5 — giới hạn body AI | **Chưa sửa** | CoachService.cs:146–150 và 226–229 vẫn SendAsync mặc định rồi ReadAsByteArrayAsync, sau đó mới kiểm 100 KB. Không kiểm thử gây cạn bộ nhớ. |
| R4-FIX6 — điểm âm học | **Còn khoảng trống validation** | Unit regression vẫn thất bại: validator giữ pronunciation/fluency=9 khi chỉ có văn bản. Python adapter hiện xóa điểm này; không khẳng định luồng mặc định đã hiển thị điểm giả. |

## Kiểm thử độc lập đã chạy

- `dotnet test EnglishFun.sln -c Release --no-restore -m:1 -nr:false --verbosity minimal`: **92/92 đạt**, 0 bỏ qua; cả Web và Tests biên dịch thành công.
- `dotnet test docs/artifacts/AUDIT-2026-11-07/EnglishFun.Audit.csproj -c Release --no-restore -m:1 -nr:false --verbosity minimal`: **2 đạt / 2 thất bại / tổng 4**. Đạt: reset, polling. Thất bại: speaking-text, acoustic scores.
- `node docs/artifacts/AUDIT-2026-11-07/audio-nonce-repro.cjs`: thất bại ở assertion mã mới do máy chủ cấp; thực tế là chuỗi nonce tự tạo. Đây là kiểm thử giả lập mạng/audio, không phải microphone thật.
- Python AI tests: **6/6 đạt**, còn 1 cảnh báo deprecation Starlette/httpx.

Audit reset được tăng độ chặt: fixture lưu SecurityStampAtIssue hiện hành và xác nhận form mật khẩu xuất hiện trước khi đổi mật khẩu. Nếu không có hai điều kiện này, token không hợp lệ ngay từ đầu cũng có thể khiến test đạt mà chưa chứng minh việc thu hồi. Không làm yếu assertion, không sửa runtime.

## Phạm vi và phần còn thiếu

Giữ nguyên trạng thái lịch sử R1–R5. Chỉ R3-FIX1 và phần mã R4-FIX1 được kiểm chứng lại; không đóng FIX2–FIX6. Toàn bộ test dùng SQLite riêng, không SQL cá nhân/SMTP/AI trả phí. Không chạy Antigravity, không thử vượt các lỗi quyền đã được báo, không khởi động server hay kiểm tra UI mới trong lượt này. Không tạo ZIP, push hoặc deploy. Đây là review tập trung các lỗi audit và bản sửa, không phải rà soát bảo mật đầy đủ toàn dự án.

Ưu tiên tiếp theo: sửa và nghiệm thu R4-FIX2–FIX6, kiểm tra browser cho bản sửa, chạy lại regression và bộ chính, sau đó mới đóng gói lại. Hạn chế quyền của lượt chạy trước không phải bằng chứng các lỗi còn lại đã được sửa.
