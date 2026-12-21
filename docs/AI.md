# AI Coach tùy chọn

Bản Demo C# chạy được hoàn toàn khi bỏ qua tài liệu này. Coach mặc định trả gợi ý theo quy tắc có nhãn minh họa. Không có transcript âm thanh giả. Khi `Database:Demo=true`, Coach không gọi adapter AI dù `Ai:BaseUrl` và `Ai:ServiceKey` đã được đặt; audio báo lỗi rõ và không được gửi ra ngoài. Để thử chế độ live, đặt `Database:Demo=false` trên database thử riêng và cấu hình đầy đủ dịch vụ.

Dịch vụ FastAPI được lưu trong thư mục `services/EnglishFun.Ai`. Khi cấu hình, web C# gửi nội dung người học đến dịch vụ này; dịch vụ tiếp tục gửi sang nhà cung cấp AI bạn chọn.

1. Dùng Python, tạo môi trường ảo riêng trong `services/EnglishFun.Ai` và cài đặt `requirements.txt`:
   ```powershell
   cd services/EnglishFun.Ai
   py -3.12 -m venv .venv
   .\.venv\Scripts\python.exe -m pip install -r requirements.txt
   ```
2. Tạo một khóa ngẫu nhiên riêng, đặt **AI_SERVICE_KEY** cho tiến trình Python.
3. Đặt cùng khóa đó vào User Secrets **Ai:ServiceKey** của project EnglishFun.Web. Đặt **Ai:BaseUrl** là **http://127.0.0.1:8000**.
4. Khởi động dịch vụ FastAPI:
   ```powershell
   .\.venv\Scripts\python.exe -m uvicorn main:app --host 127.0.0.1 --port 8000
   ```
5. Để chấm bằng mô hình thật, đặt **LLM_API_KEY**, **LLM_MODEL** và khi cần **LLM_BASE_URL** cho Python. Không có LLM_API_KEY, dịch vụ Python chỉ trả gợi ý `mode=mock` không có điểm/CEFR; web ở chế độ không demo từ chối kết quả mock và báo lỗi, không coi là AI thật.
   Khi thử AI thật trên máy, đặt `Database:Demo=false` và dùng tài khoản đăng ký trong database thử riêng; chế độ Demo Development chủ ý chỉ chấp nhận phản hồi minh họa.
6. Chuyển giọng nói dùng **OPENAI_API_KEY** cho dịch vụ OpenAI audio/transcriptions với whisper-1. Khi thiếu khóa này, âm thanh báo lỗi rõ. Khóa chấm bài LLM_API_KEY và khóa chuyển giọng nói được cấu hình riêng.

Ví dụ đặt cấu hình web tại thư mục solution (thay giá trị khóa bằng khóa riêng):

```powershell
dotnet user-secrets set "Ai:BaseUrl" "http://127.0.0.1:8000" --project EnglishFun.Web
dotnet user-secrets set "Ai:ServiceKey" "khoa-rieng-trung-voi-AI_SERVICE_KEY" --project EnglishFun.Web
```

User Secrets chỉ được tải trong môi trường Development, không đưa vào Git. Khi triển khai, dùng biến môi trường **Ai__BaseUrl**, **Ai__ServiceKey** và kho bí mật của máy chủ. Không đặt khóa vào Views hoặc wwwroot.

Mức điểm/CEFR là ước lượng học tập, không phải chứng nhận. Adapter hiện chỉ có văn bản/transcript; Web luôn xóa điểm `pronunciation` và `fluency` do adapter trả về vì chưa có bằng chứng đo âm học. Lỗi dịch vụ thật hiển thị lỗi, không âm thầm đổi sang kết quả demo. Phản hồi adapter được đọc qua stream với giới hạn 100 KB trước khi buffer, kể cả khi thiếu hoặc sai `Content-Length`.
