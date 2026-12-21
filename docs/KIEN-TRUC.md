# Kiến trúc, thực thể và luồng xử lý EnglishFun

Tài liệu này mô tả mã nguồn MVC tại bản bàn giao R5 để vẽ class, activity và sequence diagram. Solution có `EnglishFun.Web` và `EnglishFun.Tests`; dịch vụ AI tùy chọn ở `services/EnglishFun.Ai`.

## Phân lớp

| Lớp | Trách nhiệm | Vị trí |
| --- | --- | --- |
| Controllers | Nhận request, xác thực, phân quyền, chống CSRF, trả View/JSON | `EnglishFun.Web/Controllers` |
| ViewModels | Ràng buộc form và dữ liệu hiển thị | `Models/ViewModels` |
| Services | Quy tắc học, lưu tiến độ, lịch ôn, thi, tài khoản, Coach | `Services` |
| Data | `AppDbContext`, seed, migration, cập nhật SQLite Development | `Data` |
| Entities | Các bảng và quan hệ EF Core | `Models/Entities` |
| Views | Razor UI theo controller | `Views` |
| AI | FastAPI bảo vệ bằng `x-service-key`; mô hình thật là cấu hình ngoài | `services/EnglishFun.Ai` |

## Bản đồ chức năng

| Chức năng | Controller | Service | Thực thể chính |
| --- | --- | --- | --- |
| Tài khoản, reset | Account, Profile | AuthMailService, CurrentUser | AppUser, AccountSecurity, PasswordResetToken |
| Lộ trình, bài học, CAT12 | Dashboard, Lesson, Placement | LearningService, LearningRules | Course, Lesson, Question, LearningRun, LessonAttempt, UserProgress, PlacementSession, PlacementAnswer, XpEvent |
| Từ vựng, SRS | Vocabulary, Review | VocabularyService, ReviewService, SpacedRepetitionSchedule | VocabularyWord, UserVocabulary, ReviewLog |
| Ngữ pháp | Grammar | GrammarService | GrammarTopic, GrammarQuestion, GrammarAttempt |
| Luyện đề | Practice | PracticeExamService | PracticeSet, PracticeQuestion, PracticeExamAttempt, PracticeExamAnswer |
| Lịch sử | History | HistoryService | Các lượt học, thi, ôn và Coach theo UserId |
| Coach | Coach | CoachQueueService, CoachWorker, CoachService | CoachJob, CoachQuotaSlot, AiEvaluationLog |
| Quản trị | Admin, AdminVocabulary, AdminGrammar, AdminPractice | Các service tương ứng và AppDbContext | Nội dung khóa học/từ/ngữ pháp/đề |

## Thực thể và quan hệ cần vẽ

- `AppUser` có nhiều `LearningRun`, `PlacementSession`, `UserVocabulary`, `GrammarAttempt`, `PracticeExamAttempt`, `CoachJob`; có một `AccountSecurity`. Email là duy nhất.
- `Course` → nhiều `Lesson` → nhiều `Question`. `UserProgress` dùng khóa `(UserId, LessonId)`; `LearningRun` → nhiều `LessonAttempt`; `PlacementSession` → nhiều `PlacementAnswer` với `(SessionId, Index)` duy nhất.
- `VocabularyWord` ↔ `AppUser` qua `UserVocabulary` khóa `(UserId, WordId)`. `ReviewLog` ghi từng lượt tự đánh giá và lịch `DueAt` mới.
- `GrammarTopic` → nhiều `GrammarQuestion`; `GrammarAttempt` có `(UserId, TopicId, Nonce)` duy nhất.
- `PracticeSet` → nhiều `PracticeQuestion`; `PracticeExamAttempt` thuộc User và Set, có snapshot câu hỏi, deadline, trạng thái, điểm; `PracticeExamAnswer` duy nhất theo `(AttemptId, QuestionId)`.
- `CoachJob` thuộc User, duy nhất `(UserId, Nonce)`; `CoachQuotaSlot` thuộc Job/User, duy nhất `(UserId, DateUtc, SlotIndex)`. Job có trạng thái Pending → Processing → Succeeded/Failed, lease và kết quả JSON. `AiEvaluationLog` chỉ lưu metadata tối thiểu.
- Quan hệ FK mặc định `Restrict`, tránh xóa dây chuyền dữ liệu học. `AppUser`, `PracticeExamAttempt` và `CoachJob` có token version cho cập nhật đồng thời.

```mermaid
classDiagram
  AppUser "1" --> "*" LearningRun
  Course "1" --> "*" Lesson
  Lesson "1" --> "*" Question
  AppUser "1" --> "*" UserProgress
  Lesson "1" --> "*" UserProgress
  LearningRun "1" --> "*" LessonAttempt
  AppUser "1" --> "*" PlacementSession
  PlacementSession "1" --> "*" PlacementAnswer
  AppUser "1" --> "*" UserVocabulary
  VocabularyWord "1" --> "*" UserVocabulary
  AppUser "1" --> "*" ReviewLog
  GrammarTopic "1" --> "*" GrammarQuestion
  GrammarTopic "1" --> "*" GrammarAttempt
  PracticeSet "1" --> "*" PracticeQuestion
  PracticeSet "1" --> "*" PracticeExamAttempt
  PracticeExamAttempt "1" --> "*" PracticeExamAnswer
  AppUser "1" --> "*" CoachJob
  CoachJob "1" --> "*" CoachQuotaSlot
```

## Hoạt động: học và lưu tiến độ

1. Học viên đăng nhập, Dashboard lấy cấp độ và `UserProgress` để mở khóa.
2. `LessonController` gọi `LearningService` tạo hoặc đọc `LearningRun`.
3. Câu trả lời được đối chiếu trên server với `Question`; mỗi `LessonAttempt` gắn lượt và mã gửi. Sai có thể trừ tim, đúng chuyển câu.
4. Hoàn thành đủ câu tạo `UserProgress` và `XpEvent` một lần. Gửi lặp/học lại không cộng XP lần nữa.
5. CAT12 dùng `PlacementSession/PlacementAnswer`; mức câu tiếp theo theo kết quả trước, sau 12 câu mới lưu mức CEFR ước lượng.

## Hoạt động: ôn tập và luyện đề

- Lưu từ tạo `UserVocabulary`. `ReviewService` chỉ đưa thẻ `DueAt <= now`; lật, tự đánh giá và ghi `ReviewLog`, cập nhật `Interval/Ease/DueAt` sau kiểm tra token và chủ sở hữu.
- `PracticeExamService` tạo `PracticeExamAttempt` cùng snapshot đề và deadline phía server. Lưu đáp án từng câu; nộp/hết giờ chấm một lần, khóa sửa; kết quả và lời giải đọc từ snapshot đã nộp. `HistoryService` tổng hợp lịch sử thuộc user.

## Sequence: Coach

```mermaid
sequenceDiagram
  actor Student
  participant Controller as CoachController
  participant Queue as CoachQueueService
  participant DB as AppDbContext
  participant Worker as CoachWorker
  participant AI as CoachService/FastAPI
  Student->>Controller: POST bài + CSRF + nonce bảo vệ
  Controller->>Queue: xác thực nonce theo user
  Queue->>DB: transaction giữ quota + tạo CoachJob
  DB-->>Student: JobId, trạng thái Pending
  Worker->>DB: claim job bằng lease/version
  Worker->>AI: đánh giá, timeout/retry
  AI-->>Worker: kết quả có mode hoặc lỗi
  Worker->>DB: lưu Succeeded/Failed + snapshot
  Worker->>Worker: dọn tệp audio sau khi lưu
  Student->>Controller: GET Job/Status/History
  Controller->>DB: chỉ đọc job của user
  DB-->>Student: trạng thái/kết quả đã lưu
```

Demo Development + SQLite + `Database:Demo=true` chỉ sinh gợi ý quy tắc có nhãn, mọi điểm và CEFR Coach đều null. Production thiếu dịch vụ AI/SMTP thì thất bại rõ; không âm thầm giả kết quả. Web không tự áp dụng migration trên SQL Server mặc định. Xem `README.md`, `SQLSERVER.md`, `docs/AI.md` và `docs/artifacts/R4/operator-guide.md`.

