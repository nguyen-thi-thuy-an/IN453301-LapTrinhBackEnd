
# Phần 2 — Web server

## 2.1 Reverse Proxy

Nginx được sử dụng làm Reverse Proxy đứng trước hai API instance là `api1` và `api2`.

Client gửi request đến Nginx tại địa chỉ `http://localhost:8080`. Nginx chuyển tiếp request có đường dẫn `/api/` đến một API instance thông qua upstream `eduhub_api`.

Nginx sử dụng các header:

- `Host`: giữ thông tin host ban đầu.
- `X-Real-IP`: chuyển tiếp địa chỉ IP phía client mà Nginx nhìn thấy.
- `X-Forwarded-For`: cung cấp thông tin IP client cho API.
- `X-Forwarded-Proto`: cung cấp giao thức ban đầu.

Trong ASP.NET Core, `app.UseForwardedHeaders()` được đặt đầu pipeline để đọc các forwarded headers trước khi xử lý request.

### Kết quả kiểm tra

Lệnh:

```bash
curl -i http://localhost:8080/api/v1/whoami
```

Kết quả quan sát:

```text
HTTP/1.1 200 OK
X-Instance: api2
Content-Type: application/json

{"instance":"api2","remoteIp":"172.19.0.1","scheme":"http"}
```

Địa chỉ IP của container Nginx trong lần kiểm tra là `172.19.0.3`, trong khi API nhận được `remoteIp` là `172.19.0.1`.

Điều này cho thấy API sử dụng thông tin IP được chuyển tiếp qua `X-Forwarded-For`, thay vì sử dụng địa chỉ IP của container Nginx.

Địa chỉ `172.19.0.1` là địa chỉ Docker gateway mà Nginx nhìn thấy trong môi trường Docker Desktop đang chạy bài tập này.

Smoke Test cũng xác nhận rằng khi client tự gửi một giá trị `X-Forwarded-For` giả mạo thì API không sử dụng giá trị giả đó.

## 2.2 Load Balancing

Nginx sử dụng thuật toán Round Robin để phân phối request giữa hai API instance.

Cấu hình upstream:

```nginx
upstream eduhub_api {
    zone eduhub_api 64k;
    server api1:8080 resolve;
    server api2:8080 resolve;
}
```

Middleware trong ASP.NET Core thêm response header `X-Instance` để nhận biết API instance nào đã xử lý request.

Lệnh kiểm tra:

```powershell
1..8 | ForEach-Object {
    $response = Invoke-WebRequest http://localhost:8080/api/v1/whoami -UseBasicParsing
    "$($response.Headers["X-Instance"]) - $($response.Content)"
}
```

Kết quả thực tế:

```text
api2 - {"instance":"api2","remoteIp":"172.19.0.1","scheme":"http"}
api1 - {"instance":"api1","remoteIp":"172.19.0.1","scheme":"http"}
api2 - {"instance":"api2","remoteIp":"172.19.0.1","scheme":"http"}
api1 - {"instance":"api1","remoteIp":"172.19.0.1","scheme":"http"}
api2 - {"instance":"api2","remoteIp":"172.19.0.1","scheme":"http"}
api1 - {"instance":"api1","remoteIp":"172.19.0.1","scheme":"http"}
api2 - {"instance":"api2","remoteIp":"172.19.0.1","scheme":"http"}
api1 - {"instance":"api1","remoteIp":"172.19.0.1","scheme":"http"}
```

Kết quả cho thấy request được phân phối luân phiên giữa `api1` và `api2`.

### Vì sao API cần Stateless?

API cần Stateless để mỗi request có thể được xử lý độc lập bởi bất kỳ instance nào. Trạng thái dùng chung như dữ liệu đăng ký được lưu trong PostgreSQL thay vì chỉ lưu trong bộ nhớ của một API instance. Vì vậy, khi Nginx chuyển request từ `api1` sang `api2`, API thứ hai vẫn có thể truy cập dữ liệu cần thiết. Nếu lưu trạng thái phiên hoặc dữ liệu quan trọng chỉ trong bộ nhớ của một instance thì request tiếp theo có thể không tìm thấy dữ liệu đó. Thiết kế Stateless giúp dễ dàng mở rộng số lượng API instance và cân bằng tải.

## 2.3 File tĩnh và IIS

Nginx cũng được cấu hình phục vụ file tĩnh từ thư mục `public`, với file mặc định là `index.html`. Kết quả kiểm thử `GET /` trả về HTTP 200 và xác nhận nội dung được lấy từ `public/index.html`.

### IIS là gì?

IIS (Internet Information Services) là web server của Microsoft, được sử dụng để lưu trữ và quản lý website, ứng dụng web trên hệ điều hành Windows Server. Có thể chọn IIS thay vì Nginx khi hệ thống triển khai chủ yếu trên Windows Server và cần tích hợp với hệ sinh thái Windows hoặc các tính năng quản trị của IIS. ASP.NET Core Module (ANCM) là module tích hợp vào IIS, có nhiệm vụ khởi chạy ứng dụng ASP.NET Core hoặc chuyển tiếp request đến ứng dụng chạy bằng Kestrel. .NET Hosting Bundle cài đặt .NET Runtime và ANCM để máy chủ IIS có thể chạy ứng dụng ASP.NET Core. Với mô hình In-Process, ứng dụng chạy cùng tiến trình worker của IIS (`w3wp.exe`) và sử dụng IIS HTTP Server. Với mô hình Out-of-Process, ứng dụng chạy trong tiến trình riêng bằng Kestrel và ANCM chuyển tiếp request từ IIS đến ứng dụng đó. In-Process thường có hiệu năng tốt hơn do không cần chuyển tiếp request qua một tiến trình Kestrel riêng, trong khi Out-of-Process tách riêng tiến trình ứng dụng.

Trong bài tập này, nhóm sử dụng Nginx chạy trong Docker để phục vụ file tĩnh, Reverse Proxy và Load Balancing thay vì IIS.

Tài liệu tham khảo:
- https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/aspnet-core-module?view=aspnetcore-10.0
- https://learn.microsoft.com/en-us/aspnet/core/tutorials/publish-to-iis
