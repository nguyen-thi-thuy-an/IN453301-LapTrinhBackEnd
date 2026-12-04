
# Phần 4 — Kiến trúc

## 4.1 Sơ đồ kiến trúc

EduHub mini sử dụng mô hình kiến trúc 3 lớp theo hướng phân tách trách nhiệm giữa giao diện/API, xử lý nghiệp vụ và hạ tầng dữ liệu.

### Sơ đồ tổng quan hệ thống

```mermaid
flowchart TB
    Client[Client / Browser]
    Nginx[Nginx Reverse Proxy]

    subgraph API[ASP.NET Core API]
        API1[API 1]
        API2[API 2]
        Middleware[Middleware]
        Endpoints[REST API Endpoints]
        Publisher[Kafka Publisher]
    end

    DB[(PostgreSQL)]
    Kafka[(Kafka Topic<br/>registration-created)]
    Worker[Email Worker]
    Email[Log mô phỏng gửi email]

    Client --> Nginx
    Nginx --> API1
    Nginx --> API2

    API1 --> Middleware
    API2 --> Middleware
    Middleware --> Endpoints

    Endpoints <--> DB
    Endpoints --> Publisher
    Publisher --> Kafka
    Kafka --> Worker
    Worker --> Email
```

### Các lớp trong chương trình

**1. Presentation Layer – Lớp trình bày**

Chịu trách nhiệm tiếp nhận HTTP request và trả HTTP response.

Trong `src/Program.cs`, phần này gồm:

- `WebApplication.CreateBuilder(args)`.
- Middleware `UseForwardedHeaders()`.
- Middleware thêm response header `X-Instance`.
- `MapGet("/health", ...)`.
- `MapGet("/whoami", ...)`.
- Các endpoint GET, POST và PATCH trong nhóm `/api/v1`.

**2. Application Layer – Lớp xử lý nghiệp vụ**

Chịu trách nhiệm thực hiện các use case của hệ thống.

Trong bài tập hiện tại, logic nghiệp vụ được viết trực tiếp trong các endpoint handler của `src/Program.cs`, gồm:

- Kiểm tra Member có tồn tại hay không.
- Kiểm tra Course có tồn tại hay không.
- Kiểm tra số lượng đăng ký và sức chứa khóa học.
- Tạo đăng ký mới.
- Xử lý đăng ký trùng.
- Cập nhật trạng thái đăng ký.
- Gửi sự kiện `RegistrationCreated` sau khi lưu đăng ký.

Bài tập đang sử dụng Minimal API nên các use case chưa được tách thành các lớp Application riêng biệt.

**3. Infrastructure Layer – Lớp hạ tầng**

Chịu trách nhiệm giao tiếp với các công nghệ và dịch vụ bên ngoài.

Các thành phần gồm:

- `NpgsqlDataSource`: quản lý kết nối PostgreSQL.
- `NpgsqlCommand`: thực hiện các câu truy vấn SQL.
- `RegistrationEventPublisher.cs`: tạo Kafka Producer và gửi sự kiện.
- `Kafka`: lưu trữ và phân phối sự kiện.
- `worker/EmailWorker.cs`: tạo Kafka Consumer và xử lý sự kiện đăng ký.

Email Worker hiện mô phỏng gửi email bằng cách ghi thông tin xác nhận vào log.

Lưu ý: Đây là cách phân chia trách nhiệm về mặt logic để mô tả chương trình. Các lớp chưa được tách thành ba project độc lập.

## 4.2 Command và Query

Theo nguyên tắc CQRS, Query dùng để đọc dữ liệu và không làm thay đổi trạng thái hệ thống; Command dùng để thực hiện thao tác làm thay đổi trạng thái dữ liệu.

| Endpoint | Command hay Query | Tên |
|---|---|---|
| `GET /api/v1/courses/{courseId}/registrations` | Query | GetCourseRegistrations |
| `POST /api/v1/courses/{courseId}/registrations` | Command | CreateRegistration |
| `PATCH /api/v1/registrations/{id}` | Command | UpdateRegistrationStatus |

Các tên trên mô tả mục đích nghiệp vụ của từng endpoint, chưa phải các class Command/Query riêng trong source code.

## 4.3 Aggregate

### Aggregate được chọn: Course

Trong nghiệp vụ đăng ký khóa học, có thể mô hình hóa `Course` là Aggregate Root.

- Aggregate Root: `Course`.
- Entity con: `Registration`, thuộc về một khóa học.
- Aggregate khác: `Member`, được tham chiếu thông qua `MemberId`, không quản lý trực tiếp vòng đời của Member bên trong Course Aggregate.

Trong cơ sở dữ liệu, mối quan hệ được biểu diễn qua các bảng `courses`, `registrations` và `members`. Bảng `registrations` có `course_id` và `member_id` để liên kết với khóa học và sinh viên.

### Các luật nhất quán

**Luật 1: Không được vượt quá sức chứa khóa học.**

Số lượng đăng ký chưa bị hủy của một khóa học không được vượt quá `capacity`. API kiểm tra số lượng đăng ký hiện tại trước khi thêm đăng ký mới.

**Luật 2: Một sinh viên không được đăng ký trùng một khóa học.**

Một cặp `MemberId` và `CourseId` chỉ được có một bản ghi đăng ký. Ràng buộc UNIQUE trong cơ sở dữ liệu bảo vệ quy tắc này; API bắt lỗi `UniqueViolation` và trả về HTTP 409 Conflict.

**Luật 3: Trạng thái đăng ký phải hợp lệ.**

Trạng thái đăng ký được sử dụng gồm `pending`, `confirmed` và `cancelled`. API chỉ cho phép cập nhật sang `confirmed` hoặc `cancelled`; đăng ký đã bị hủy không được tiếp tục thay đổi trạng thái.

Lưu ý: Kiểm tra sức chứa hiện được thực hiện bằng truy vấn trước khi INSERT. Để bảo đảm tuyệt đối khi có nhiều request đồng thời, cần bổ sung transaction/locking hoặc cơ chế ràng buộc dữ liệu phù hợp.

