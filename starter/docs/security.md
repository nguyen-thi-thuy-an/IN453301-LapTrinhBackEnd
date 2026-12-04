# Phần 2 — Bảo mật


## 2.1 CORS

Em cấu hình CORS với policy `EduHubWeb`, chỉ cho phép origin `http://localhost:5173`.

Các phương thức được phép: GET, POST, PATCH.
Header được phép: Content-Type.
Header cho phép JavaScript đọc: X-Cache.
Thời gian cache preflight: 600 giây.

### Kiểm tra origin được phép

Lệnh:
```powershell
curl.exe -i -X OPTIONS "http://localhost:5003/api/v1/courses/1/registrations" -H "Origin: http://localhost:5173" -H "Access-Control-Request-Method: POST" -H "Access-Control-Request-Headers: content-type"
```

Kết quả thực tế:
```text
HTTP/1.1 204 No Content
Access-Control-Allow-Headers: Content-Type
Access-Control-Allow-Methods: GET,POST,PATCH
Access-Control-Allow-Origin: http://localhost:5173
Access-Control-Max-Age: 600
```

### Kiểm tra origin không được phép

Lệnh:
```powershell
curl.exe -i -X OPTIONS "http://localhost:5003/api/v1/courses/1/registrations" -H "Origin: http://evil.example" -H "Access-Control-Request-Method: POST" -H "Access-Control-Request-Headers: content-type"
```

Kết quả:
```text
HTTP/1.1 204 No Content
```

Không có header `Access-Control-Allow-Origin`, do đó trình duyệt không cho phép origin này truy cập phản hồi của API.


## 2.2 Rate limiting


## 2.2 Rate Limiting

Em sử dụng Fixed Window Rate Limiting để giới hạn các yêu cầu ghi dữ liệu.

Cấu hình:
- Policy: writes.
- PermitLimit: 5 requests.
- Window: 60 giây.
- RejectionStatusCode: 429.
- OnRejected: trả về Problem Details.
- Áp dụng cho POST và PATCH.

### Kết quả kiểm thử

Em gửi 6 yêu cầu POST liên tiếp trong cùng một khoảng thời gian 60 giây.

Kết quả thực tế:
- 5 yêu cầu đầu được xử lý bởi API.
- Yêu cầu thứ 6 nhận HTTP 429 Too Many Requests.
- Header Retry-After có giá trị 60.
- Nội dung lỗi trả về theo định dạng application/problem+json.

Điều này chứng minh Rate Limiting hoạt động đúng giới hạn đã cấu hình.


## 2.3 Secret và HTTPS

### Bảo vệ Connection String

Em đã loại bỏ mật khẩu PostgreSQL khỏi file appsettings.json.

Trong quá trình phát triển, em sử dụng biến môi trường PowerShell:

```powershell
$env:ConnectionStrings__Default = "Host=localhost;Port=5432;Database=eduhub_bt03;Username=postgres;Password=<mật khẩu>"
```

Biến môi trường `ConnectionStrings__Default` được ASP.NET Core sử dụng để ghi đè cấu hình ConnectionStrings:Default.

Đối với Docker Compose, em sử dụng file `.env` để lưu POSTGRES_PASSWORD. File `.env` được thêm vào `.gitignore` để tránh đưa mật khẩu lên GitHub.

File `.env.example` chỉ chứa giá trị mẫu để hướng dẫn cấu hình.

### HTTPS và HSTS

Trong Program.cs, em sử dụng:

```csharp
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
```

Hai middleware được bật khi môi trường không phải Development.

- UseHsts(): yêu cầu trình duyệt ưu tiên sử dụng HTTPS.
- UseHttpsRedirection(): chuyển hướng HTTP sang HTTPS khi đã cấu hình endpoint HTTPS.

## Vì sao truy vấn tham số chống được SQL injection?

Truy vấn tham số giúp tách câu lệnh SQL và dữ liệu người dùng nhập vào thành hai phần riêng biệt.

Ví dụ, khi sử dụng `WHERE id = @id`, giá trị của id được truyền qua tham số chứ không nối trực tiếp vào câu SQL.

Nếu người dùng nhập giá trị độc hại như `1 OR 1=1`, nó vẫn được xử lý như dữ liệu chứ không trở thành một phần của câu lệnh SQL.

Ngược lại, nếu nối chuỗi trực tiếp vào câu SQL, kẻ tấn công có thể thay đổi cấu trúc truy vấn và truy cập dữ liệu trái phép.


