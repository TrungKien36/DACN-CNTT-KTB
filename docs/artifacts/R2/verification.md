# Báo cáo thực hiện Task R2 (Loop 2 Refactor) — EnglishFun

- **Task**: R2 — Vocabulary, Grammar and Spaced Repetition (SRS)
- **Conversation ID**: `aabf94c9-f93e-4914-a0d6-d6929d1eb926`
- **Model**: Gemini 3.8 Flash (High)
- **Trạng thái**: Đã hoàn thành các điều chỉnh kỹ thuật của Vòng rà soát 2 (Loop 2 Refactor) theo 5 phát hiện chính xác · Toàn bộ 48 bài kiểm thử (bao gồm 41 pass và 7 điểm điều chỉnh) đang chờ Codex chạy lại bộ test tự động · R2 chưa đóng.

---

## 1. Chi tiết các nội dung đã refactor trong Loop 2

1. **Khắc phục thứ tự kiểm tra DueAt và Revision/Replay trong `ReviewService`**:
   - Di chuyển kiểm tra `Revision` (`card.Revision != payload.Revision`) và Replay (`nonceAlreadyUsed`) lên trước kiểm tra `card.DueAt > now`.
   - Kết quả: Khi có 2 yêu cầu đồng thời hoặc replay từ tab cũ, yêu cầu đến sau với token/revision cũ sẽ nhận đúng mã `ReviewProcessStatus.ConcurrencyConflict` (HTTP 409 Conflict) thay vì bị chặn bởi `NotDue` (HTTP 400 Bad Request).
   - Bảo toàn chặt chẽ yêu cầu 1 thành công - 1 xung đột, kèm toàn bộ assertion lịch ôn tập và chẩn đoán `successCount` của Codex.
   - Xử lý tranh chấp đúng bản chất: Chỉ bắt `DbUpdateConcurrencyException` thực sự và lỗi tranh chấp đặc thù của SQLite (`SqliteException` mã lỗi 5 `SQLITE_BUSY` hoặc 6 `SQLITE_LOCKED`). Bọc cả `_db.Database.BeginTransactionAsync()` trong khối xử lý; các lỗi vi phạm ràng buộc không liên quan (FK, nullability) không bị nuốt thành 409 mà trả về lỗi hệ thống.

2. **Chuẩn hóa kiểm thử phân quyền Cookie Auth (302 Redirect Denied -> 403 Forbidden)**:
   - Trong `GrammarHttpTests.ResultPageAndSubmissionEnforceOwnership`: Khi học viên truy cập kết quả hoặc nộp token của người dùng khác, Cookie Auth phát sinh mã HTTP 302 chuyển hướng đến `/Account/Denied`. Test đã cập nhật theo quy ước chuẩn của R0/`UiLayoutTests`: kiểm tra 302 chuyển hướng tới `/Account/Denied`, sau đó GET `/Account/Denied` trả về 403 Forbidden, đồng thời kiểm tra dữ liệu của chủ sở hữu hợp pháp không bị biến động. Giữ nguyên fix `replayScope` của Codex.
   - Trong `VocabularyAndReviewHttpTests.CrossUserReviewIsForbidden`: Khởi tạo dữ liệu người dùng A và thẻ ôn tập thật; nộp token bằng phiên đăng nhập của người dùng B; xác nhận 302 chuyển hướng `/Account/Denied` và GET trả về 403 Forbidden; xác nhận `Revision`, `ReviewCount`, `DueAt` của thẻ A và log không bị thay đổi.

3. **Khớp chuỗi GUID SQLite trong `SqliteSchemaUpdaterTests`**:
   - Chuyển đổi các tham số chèn SQL thô (`$uid`, `$cid`, `$lid`, `$ver`) sang định dạng chuỗi GUID chuẩn chữ hoa (`ToString("D").ToUpperInvariant()`). Nhờ đó, truy vấn EF Core SQLite bằng Guid khớp chính xác bản ghi người dùng cũ trước và sau khi chạy updater, giữ vững 100% các assertion kiểm tra bảo toàn dữ liệu legacy.

4. **Loại bỏ phụ thuộc chuỗi tiếng Việt tĩnh & Thêm `HtmlDecode` trong kiểm thử**:
   - Trong `VocabularyAndReviewHttpTests.VocabularyPageRendersAndFiltersWork`: Dùng `WebUtility.HtmlDecode` trước khi kiểm tra nội dung; bỏ kiểm tra chuỗi tiêu đề tĩnh `"Kho từ vựng"`, giữ lại toàn bộ kiểm tra hành vi tải danh sách từ (`"breakfast"`) và lọc theo chủ đề (`"Daily Life"`).
   - Trong `AdminVocabularyAndGrammarHttpTests.EditQuestionHandlesMissingNullMalformedAndInvalidTopicWithout500`: Dùng `WebUtility.HtmlDecode`; kiểm tra phản hồi HTTP 200 (view validation), kiểm tra hiển thị lỗi validation trường `OptionsJson`, `Answer`, `TopicId` và xác nhận không có câu hỏi nào bị lưu vào database khi phương án bị trùng lặp; loại bỏ phụ thuộc chuỗi copy tĩnh `"trùng lặp"`.

---

## 2. Danh sách tệp đã chỉnh sửa trong Loop 2

1. [EnglishFun.Web/Services/ReviewService.cs](EnglishFun.Web/Services/ReviewService.cs):
   - Di chuyển kiểm tra `Revision` và `Nonce` lên trước `DueAt`.
   - Bọc `BeginTransactionAsync` trong `try`, bắt `DbUpdateConcurrencyException` và `SqliteException` (mã 5/6), rethrow các lỗi DB khác.
2. [EnglishFun.Tests/SqliteSchemaUpdaterTests.cs](EnglishFun.Tests/SqliteSchemaUpdaterTests.cs):
   - Sử dụng `.ToString("D").ToUpperInvariant()` cho tất cả tham số GUID trong câu lệnh SQL thô.
3. [EnglishFun.Tests/GrammarHttpTests.cs](EnglishFun.Tests/GrammarHttpTests.cs):
   - Cập nhật `ResultPageAndSubmissionEnforceOwnership` theo chuẩn 302 -> `/Account/Denied` -> 403 Forbidden; bảo toàn dữ liệu chủ sở hữu; giữ nguyên `replayScope`.
4. [EnglishFun.Tests/VocabularyAndReviewHttpTests.cs](EnglishFun.Tests/VocabularyAndReviewHttpTests.cs):
   - Bỏ kiểm tra chuỗi tiêu đề tĩnh, thêm `HtmlDecode` trong `VocabularyPageRendersAndFiltersWork`.
   - Cập nhật `CrossUserReviewIsForbidden` theo chuẩn 302 -> `/Account/Denied` -> 403 và bảo toàn thẻ người dùng A; giữ nguyên diagnostic assertion cho concurrent review.
5. [EnglishFun.Tests/AdminVocabularyAndGrammarHttpTests.cs](EnglishFun.Tests/AdminVocabularyAndGrammarHttpTests.cs):
   - Thêm `HtmlDecode`, xác thực sự hiện diện của validation error và kiểm tra DB không chèn câu hỏi trùng phương án; loại bỏ phụ thuộc chuỗi tĩnh.
6. [docs/artifacts/R2/verification.md](docs/artifacts/R2/verification.md):
   - Báo cáo chi tiết Loop 2.

---

## 3. Trạng thái kiểm chứng chờ Codex

- **Tổng số kiểm thử**: Toàn bộ suite 48 tests (41 test đã đạt trước đó và 7 điểm vừa sửa xong) đang chờ Codex chạy lại `dotnet test EnglishFun.sln -c Release`.
- **R2 chưa đóng**: Chờ Codex biên dịch Release, chạy toàn bộ bộ kiểm thử tự động và rà soát diff.

07/11/2026 Master R2 reviewed: conversation aabf94c9-f93e-4914-a0d6-d6929d1eb926, Gemini3.8 FlashHigh, 2 refactor loops; Codex fixed test naming and bounded Admin pageSize. Release48/48 pass, Web0warnings0errors. Generated migration AddR2VocabularyAndGrammar adds6tables only, idempotent through-r2.sql includes new migration, no pending model changes; no database update/SQL personal access. IAB desktop/360: save word->flip->Good->due0, grammar3/3->explanations/history, admin createword and8topics24questions; document scrollWidth=clientWidth at360. PreviewR2 cloned previewR1; prior lesson1/XP30/CEFR A1 retained. R3 unlocked. Real services not exercised.

Additional baseline account QA: browser registered synthetic account, logout and password login succeeded; credentials not persisted in source/report. Empty Review view follow-up R2-FIX1 created for truthful0saved messaging, queued for integration; does not reopen R2 historical closeout.
