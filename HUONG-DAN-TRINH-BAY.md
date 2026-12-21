# Cẩm nang Trình bày Mã nguồn & Demo Chức năng với Giảng viên

Tài liệu này tóm tắt **bản đồ mã nguồn (Code Map)** theo từng chức năng trên giao diện để bạn có thể mở đúng file trong Visual Studio và chỉ rõ luồng hoạt động cho giảng viên bộ môn.

---

## 1. Sơ đồ Kiến trúc Tổng thể (3 Tầng + Microservice AI Local)

```text
EnglishFun.sln
├── EnglishFun.Web/                 (Ứng dụng Web chính — ASP.NET Core 10 MVC)
│   ├── Program.cs                  (Cấu hình DI, Cookie SecurityStamp, Rate Limiter, Database)
│   ├── Controllers/                (19 Controller nhận request HTTP & kiểm tra phân quyền/CSRF)
│   ├── Services/                   (19 Service xử lý thuật toán & nghiệp vụ cốt lõi)
│   ├── Models/
│   │   ├── Entities/               (30 thực thể EF Core / 31 bảng SQL Server gồm __EFMigrationsHistory)
│   │   └── ViewModels/             (Dữ liệu truyền ra giao diện Razor & kiểm tra đầu vào)
│   ├── Data/                       (AppDbContext, 9 Migrations, through-w9-shop.sql, SeedData: 4 khóa / 12 bài / 72 câu CAT12 / 75 từ vựng / 8 chủ điểm ngữ pháp 24 câu / 12 đề Coach / 7 bộ đề luyện thi 84 câu)
│   └── Views/                      (Giao diện Razor HTML/CSS/JS responsive + Tra từ Click-to-Translate + Thu âm WAV)
├── EnglishFun.Tests/               (141 bài kiểm thử tự động xUnit + 2 bài test JS)
└── services/EnglishFun.Ai/         (Microservice AI Python FastAPI + 10 test pytest + Ollama qwen3.5:4b)
```

---

## 2. Bản đồ Trỏ nhanh Mã nguồn theo Chức năng (Khi Giảng viên hỏi)

### Chức năng 1: Kiểm tra đầu vào thích ứng 12 câu (CAT12 — Adaptive Placement Test)
- **Giao diện**: `/Placement` $\rightarrow$ `/Placement/Run/{id}` (`Views/Placement/Run.cshtml`)
- **File mở trong Visual Studio**:
  1. `EnglishFun.Web/Controllers/PlacementController.cs`:
     - `Start()` (dòng 23): Khởi tạo phiên kiểm tra mới.
     - `Answer()` (dòng 58): Nhận đáp án, kiểm tra chính chủ (`UserId`) và chống CSRF.
  2. `EnglishFun.Web/Services/LearningService.cs`:
     - `StartPlacementAsync()` (dòng 186): Kiểm tra ngân hàng phải có tối thiểu **12 câu có nội dung chuẩn hóa khác nhau**, bắt đầu ở mức độ khó `Level = 3 (B1)`.
     - `AnswerPlacementAsync()` (dòng 237): Dùng `PlacementLock` + `IsolationLevel.Serializable` chống gửi trùng đồng thời, tăng độ khó (`+1`) nếu trả lời đúng và giảm độ khó (`-1`) nếu trả lời sai.
  3. `EnglishFun.Web/Services/LearningRules.cs`:
     - `NormalizePlacementText()` & `IsDuplicatePlacementQuestion()` (dòng 25–83): Chuẩn hóa chữ thường, dấu câu, HTML entity để **chống trùng nội dung câu hỏi** trong cùng 1 phiên.
     - `PlacementLevel()` (dòng 88): Công thức tính cấp độ CEFR (`A1`–`C2`) sau 12 câu và tự động mở khóa lộ trình học tương ứng.

---

### Chức năng 2: Lộ trình Bài học 5 Dạng câu hỏi, Tim (Hearts), XP & Chuỗi ngày học (Streak)
- **Giao diện**: `/Dashboard` $\rightarrow$ `/Lesson/Run/{id}` (`Views/Lesson/Run.cshtml`)
- **File mở trong Visual Studio**:
  1. `EnglishFun.Web/Services/LearningService.cs`:
     - `AllowedLessonAsync()` (dòng 16): Kiểm tra học viên đã đủ cấp độ CEFR và đã hoàn thành bài học đứng trước chưa.
     - `AnswerAsync()` (dòng 72): Chấm 5 dạng bài (`mcq` trắc nghiệm, `matching` ghép cặp JSON, `order` sắp xếp từ, `listening` nghe điền từ, `fill` điền khuyết). Làm sai trừ 1 Tim (`Hearts--`), hoàn thành bài cộng `+30 XP` hoặc hồi `+1 Tim` khi ôn tập.
  2. `EnglishFun.Web/Services/LearningRules.cs`:
     - `Refill()` (dòng 130): Tự động hồi 1 Tim sau mỗi 30 phút.
     - `Study()` (dòng 139): Tính chuỗi ngày học liên tiếp (`Streak`).

---

### Chức năng 3: Kho Từ vựng, Sổ từ Cá nhân, Tra từ nhanh (Click-to-Translate) & Ôn tập SRS
- **Giao diện**: `/Vocabulary` và `/Review`
- **File mở trong Visual Studio**:
  1. `EnglishFun.Web/Services/SpacedRepetitionSchedule.cs`:
     - `CalculateNext()` (dòng 15): Thuật toán lặp lại cách quãng **SM-2 (Spaced Repetition)** tính thời điểm ôn tập tiếp theo (`DueAt`, `Interval`, `Ease`) theo 4 mức đánh giá của học viên:
       - `Again (Quên)`: Ôn lại sau **10 phút**, giảm hệ số `Ease`.
       - `Hard (Khó)`: Ôn lại sau **1 ngày** (`Interval * 1.2`).
       - `Good (Nhớ)`: Tăng chu kỳ **1 ngày $\rightarrow$ 3 ngày $\rightarrow$ `Interval * Ease`**.
       - `Easy (Rất dễ)`: Tăng nhanh **4 ngày $\rightarrow$ 7 ngày $\rightarrow$ `Interval * Ease * 1.35`**.
  2. `EnglishFun.Web/Services/VocabularyService.cs`:
     - `LookupWordAsync()` (dòng 176): API tra từ nhanh khi học viên đúp chuột vào từ tiếng Anh bất kỳ trên web (`Views/Shared/_Layout.cshtml` dòng 336).
     - `CreatePersonalWordAsync()` (dòng 225): Cho phép học viên tự thêm Flashcard từ vựng cá nhân và tự động đưa vào lịch ôn tập SRS (`UserVocabularies`).

---

### Chức năng 4: Phòng luyện thi AI Coach (Writing & Speaking) + Kết nối Local AI Ollama (`qwen3.5:4b`)
- **Giao diện**: `/Coach` $\rightarrow$ `/Coach/Job/{id}` $\rightarrow$ `/Coach/History`
- **File mở trong Visual Studio**:
  1. `EnglishFun.Web/Controllers/CoachController.cs`:
     - `Index()` (dòng 37 & 63): Hiển thị ngân hàng 12 đề thi chuẩn hóa (`CoachTopics`), kiểm tra token `Nonce` chống bấm gửi đúp và đẩy bài vào hàng đợi.
     - `ResetQuota()` (dòng 219): Làm mới hạn mức 5 lượt/ngày trong môi trường Development/Demo.
  2. `EnglishFun.Web/Services/CoachQueueService.cs`:
     - `ValidateEnglishLearningText()` (dòng 165): **Chốt chặn đầu vào** — từ chối ngay nếu học viên nộp bài văn bằng **tiếng Việt**, chuỗi số vô nghĩa hoặc câu lệnh **Prompt Injection**, không làm mất lượt hạn mức của học viên.
     - `ReserveQuotaAndCreateJobAsync()` (dòng 320): Giữ chỗ hạn mức ngày (`CoachQuotaSlots`) trong Transaction chống race condition.
  3. `EnglishFun.Web/Services/CoachWorker.cs`:
     - `ExecuteClaimedJobAsync()` (dòng 205): Tiến trình nền (`BackgroundService`) tự động lấy bài từ hàng đợi `CoachJobs`, đính kèm đề bài (`TopicTitle`, `TopicPrompt`) và gọi sang `CoachService`.
  4. `EnglishFun.Web/Services/CoachService.cs`:
     - `TryEvaluateWithLocalOllamaAsync()` (dòng 505): Gọi trực tiếp **`http://127.0.0.1:11434/api/chat`** của **Ollama (`qwen3.5:4b`, `think: false`)** để chấm điểm trực tiếp (`mode = "live"`, cấp độ `CEFR`, điểm `Ngữ pháp / Từ vựng / Mạch lạc` trên thang 9).
     - `BuildTopicAwareEvaluation()` (dòng 600): **Kiểm tra độ bám sát đề bài (Phát hiện Lạc đề)** — nếu học viên chọn đề *"Mục tiêu nghề nghiệp"* nhưng lại nộp bài *"Đi du lịch Đà Lạt"*, hệ thống tự động cảnh báo **`⚠️ Cảnh báo lạc đề (Off-topic)`**, hạ điểm Mạch lạc xuống tối đa `3.5 / 9` và đưa ra **Bài viết mẫu đúng với đề bài đã chọn**.

---

### Chức năng 5: Hội thoại AI Roleplay 2 chiều theo tình huống (`/Roleplay`)
- **Giao diện**: `/Roleplay` (`Views/Roleplay/Index.cshtml`)
- **File mở trong Visual Studio**:
  1. `EnglishFun.Web/Controllers/RoleplayController.cs` & `CoachService.RoleplayAsync()` (dòng 72):
     - Hỗ trợ 4 kịch bản thực tế (*Phỏng vấn xin việc*, *Giám khảo IELTS Speaking*, *Lễ tân Khách sạn*, *Họp Daily Standup*).
     - Trả về câu đối thoại tiếp theo của AI kèm khung **Gợi ý sửa lỗi ngữ pháp** cho câu học viên vừa nhập.

---

### Chức năng 6: Phân tích Năng lực 5 Kỹ năng, Heatmap, Chứng nhận PDF & Quản trị Import/Export
- **Hồ sơ & Chứng nhận (`/Profile` & `/Profile/Certificate`)**:
  - `EnglishFun.Web/Controllers/ProfileController.cs` (`BuildProfileViewModelAsync` dòng 49): Tổng hợp điểm 5 kỹ năng (*Grammar, Vocabulary, Reading, Writing, Speaking*), tần suất học 14 ngày gần nhất (Activity Heatmap), thanh mục tiêu XP hàng ngày và xuất trang **Certificate of Achievement** (`Views/Profile/Certificate.cshtml`).
- **Quản trị & Nhập/Xuất JSON hàng loạt (`/Admin` & `/AdminPractice`)**:
  - `EnglishFun.Web/Controllers/AdminController.cs` (`ExportVocabularyJson`, `ExportQuestionsJson`, `ImportJson`): Cho phép Admin xuất/nhập hàng loạt từ vựng và câu hỏi CAT12 bằng JSON (tự động bỏ qua từ đã tồn tại).
  - `EnglishFun.Web/Controllers/AdminPracticeController.cs`: Quản lý bộ đề luyện thi và câu hỏi.
  - `EnglishFun.Web/Controllers/AccountController.cs` & `EnglishFun.Web/Services/AuthMailService.cs`: Khôi phục mật khẩu bằng Token băm `SHA-256` dùng 1 lần, có hạn 30 phút, gửi email HTML thật qua **Gmail SMTP** (`user-secrets`), gắn với `SecurityStamp` (đổi mật khẩu sẽ tự động hủy mọi link reset cũ và đăng xuất các phiên cũ).

---

### Chức năng 7 (Tuần 8–9): Kiểm tra nâng cao B2–C2, Nhiệm vụ ngày, Đua từ 60s, Ví Xu & Cửa hàng
- **Kiểm tra đầu vào nâng cao (`B2–C2`) & Khóa học `C1`**:
  - `EnglishFun.Web/Services/LearningService.cs` & `LearningRules.AdvancedPlacementLevel()`: Cho phép học viên đã có nền tảng thi thẳng nhanh 12 câu mức 4–6 (`20 giây/câu`), tự động hạ về `A1` nếu đoán mò (`<= 3/12`). Bổ sung khóa học `C1` (tổng 4 khóa / 12 bài học).
- **Nhiệm vụ hằng ngày, 5 bậc Rank & 8 Huy hiệu**:
  - `EnglishFun.Web/Services/GamificationService.cs` (bảng `DailyQuestClaims`): Theo dõi tiến độ 3 nhiệm vụ ngày, nhận thưởng XP + Xu, tính bậc Rank và danh sách 8 huy hiệu trên `/Dashboard`.
- **Mini-game Đua từ 60 giây (`/Game`)**:
  - `EnglishFun.Web/Controllers/GameController.cs` & `EnglishFun.Web/Services/WordSprintService.cs` (bảng `WordSprintScores`): Chơi đoán từ 60 giây, combo x2/x3, phạt `-2s` khi sai, token `IDataProtector` chống gian lận, **Bảng xếp hạng riêng độc lập với XP** (có liên kết chéo từ `/Dashboard/Leaderboard`).
- **Ví Xu & Cửa hàng vật phẩm (`/Shop`)**:
  - `EnglishFun.Web/Controllers/ShopController.cs` & `EnglishFun.Web/Services/ShopService.cs`: Tách bảng `UserWallets` (1-1 với `Users`) và `ShopPurchaseLogs` để không làm vỡ schema cũ. Bán 4 vật phẩm (`heart_refill`, `streak_freeze`, `coach_extra_quota`, `mystery_xp_boost`); `LearningRules.Study(..., wallet)` tự động tiêu thụ `StreakFreezes` khi người học bị lỡ 1 ngày.
- **Speaking Coach thu âm trực tiếp & Windows Offline STT**:
  - `EnglishFun.Web/wwwroot/js/site.js` (`convertBlobToMonoWav16k`): Ghi âm micro trên trình duyệt, xuất WAV mono 16 kHz và phát lại qua `<audio controls>`.
  - `EnglishFun.Web/Services/CoachService.cs` (`TranscribeWindowsOfflineWavAsync`): Nhận dạng offline bằng `System.Speech` (`en-US`), lọc bỏ đoạn có `Confidence < 0.45` để tránh bắt nhầm tạp âm/tiếng Việt.
- **Ngân hàng 7 bộ đề luyện thi (gồm 4 đề mô phỏng TOEIC/IELTS)**:
  - `EnglishFun.Web/Data/PracticeContentSeeder.cs`: Seed idempotent theo `Title` gồm 3 đề nền tảng (`A1`, `B1`, `B2`) và 4 đề tự biên soạn **mô phỏng cấu trúc ETS 2024/2025 (B1, B2) & Cambridge 18/19 (B2, C1)** — tổng cộng **7 bộ đề / 84 câu trắc nghiệm** có giải thích tiếng Việt (không sao chép đề thi có bản quyền).
