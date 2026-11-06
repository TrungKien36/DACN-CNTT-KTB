# Hợp đồng API dự kiến v1

Backend: http://localhost:4000/api. Client: http://localhost:3000. AI: http://localhost:8000.
JSON lỗi: {"error":{"code":"CODE","message":"Nội dung dễ hiểu"}}. Thời gian ISO UTC; hiển thị giờ theo người học. Các endpoint ngoài đăng ký/đăng nhập/health yêu cầu Bearer access JWT; tuyệt đối không tin userId/role/XP do client gửi.

## Auth

- POST /auth/register {name,email,password} -> 201 {user:{id,name,email,role},accessToken}; role luôn student. Refresh token opaque được hash trong DB và đặt trong cookie HttpOnly, SameSite Lax; Secure ở production.
- POST /auth/login {email,password} -> 200 cùng cấu trúc. Rate-limit login, mật khẩu được hash; không trả hash/token refresh trong JSON.
- POST /auth/refresh -> quay vòng refresh token, vô hiệu hóa token cũ.
- POST /auth/logout -> thu hồi refresh token và xóa cookie.
- GET /me -> {id,name,email,role,cefr,stats:{streak,hearts,maxHearts:5,xp,weeklyXp,nextHeartAt}}.

## Courses và bài học

- GET /courses -> {courses:[{id,title,track:"general|toeic|ielts",cefr,description,lessonCount,completedCount}]}.
- GET /courses/:id -> {course,lessons:[{id,title,order,type,locked,completed}]}.
- GET /lessons/:id -> {id,title,questions:[{id,type,prompt,options?,tokens?,pairs?,audioText?}]}. Không lộ đáp án; khóa theo tiến độ phía server.
- POST /lessons/:id/answers {questionId,answer,attemptId} -> {correct,explanation,stats}. attemptId idempotent; không cộng XP nhiều lần khi gửi lại. Sai trừ tim một lần, không âm; nếu hết tim trả 409 HEARTS_EMPTY. Bài ôn tập có thể hồi tim; mức thưởng do server quyết định.
- POST /lessons/:id/complete -> {completed,xpAwarded,unlockedLessonId,stats}. Kiểm tra đủ đáp án đúng/đã hoàn tất, không tin cờ completed phía client; completion idempotent.

## Adaptive Placement Test

- POST /placement -> 201 {sessionId,total:12,index:1,question:{id,prompt,options},level:3}.
- POST /placement/:id/answers {questionId,answer} -> {correct,index,total,level,nextQuestion?,result?}.
Mỗi phiên thuộc user đăng nhập. Bắt đầu B1=3; đúng tăng 1, sai giảm 1; clamp 1..6. 12 câu không trùng; kiểm tra questionId chính xác, cấm gửi lại hoặc đổi đáp án để thao túng độ khó. Lưu answeredLevel, correctness và thời điểm. Kết quả dựa trên các mức đã kiểm tra; ghi rõ cách tính và chỉ là ước lượng giáo dục, không phải quy đổi chứng chỉ chính thức.
result: {cefr,level,toeicEstimate:{min,max},ieltsEstimate:{min,max},recommendedTrack,history:[{level,correct}]}.

## Gamification

- GET /leaderboard?period=week -> {weekStart,entries:[{rank,userId,name,xp}],currentUserRank}.
- POST /review/complete {lessonId} -> {heartsRestored,stats}; chỉ thưởng khi kiểm tra được kết quả ôn tập, không cho gọi tự do để farm.
PostgreSQL là nguồn dữ liệu chính. Redis cache bảng xếp hạng/giới hạn tốc độ, có cập nhật và rebuild. Dùng transaction cho answer/XP/hearts/completion; timezone và ranh giới tuần nhất quán. Streak tăng tối đa một lần/ngày.

## AI

- POST /coach/writing {text,exam:"general|ielts|toeic"} -> {mode:"mock|live",cefr,estimatedBand,scores:{grammar,vocabulary,coherence},feedback:[{original,suggestion,reason}],rewrite,disclaimer}.
- POST /coach/speaking multipart audio + exam hoặc JSON {text,exam} -> {mode,transcript,cefr,scores:{fluency,grammar,vocabulary,pronunciation:null},feedback,disclaimer}.
Giới hạn kích thước/loại audio, độ dài văn bản, timeout và rate-limit. Không tự tạo transcript khi STT thất bại. Text-only không thể đo pronunciation; trả null và giải thích. Không giả điểm mock là kết quả AI thực. Không gửi dữ liệu riêng tư khác cho nhà cung cấp LLM. API key chỉ ở server.

## Admin

GET/POST/PATCH/DELETE /admin/courses và /admin/questions; GET /admin/stats.
Mọi endpoint yêu cầu RBAC admin ở server; không có đường tắt đổi role. Seed admin lấy password từ biến môi trường, không hardcode mật khẩu production. Validate payload và khóa ngoại; câu hỏi đang được dùng không xóa phá dữ liệu lịch sử.

## Client demo và kiểm thử

Demo dùng mock adapter tách biệt, luôn có nhãn Dữ liệu demo. Production mặc định gọi API; khi lỗi hiển thị lỗi và nút thử lại, không âm thầm chuyển mock. Kiểm thử các luồng: register/login/logout, CAT đủ 12 câu, idempotency, tim về 0, hồi tim, lesson unlock, ranking, mock/live AI, student bị từ chối admin, expired/revoked refresh, ownership của placement.
