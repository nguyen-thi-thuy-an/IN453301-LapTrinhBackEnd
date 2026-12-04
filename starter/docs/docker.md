
# Phần 1 — Docker

## 1.1 Dockerfile API

Dockerfile sử dụng Multi-stage Build gồm hai giai đoạn:

- Build: sử dụng `mcr.microsoft.com/dotnet/sdk:10.0` để restore thư viện, biên dịch và publish ứng dụng.
- Runtime: sử dụng `mcr.microsoft.com/dotnet/aspnet:10.0` để chạy ứng dụng sau khi publish.

Ứng dụng API chạy tại cổng 8080 trong container.

## 1.2 Docker Compose

Hệ thống sử dụng Docker Compose để quản lý các service:

| Service | Chức năng |
|---|---|
| postgres | Cơ sở dữ liệu PostgreSQL |
| api1 | API instance thứ nhất |
| api2 | API instance thứ hai |
| nginx | Reverse Proxy và Load Balancer |
| kafka | Kafka Broker chạy chế độ KRaft |
| worker | Email Worker tiêu thụ sự kiện từ Kafka |

Hai API cùng sử dụng PostgreSQL và kết nối Kafka thông qua tên service nội bộ `kafka:9092`.

Các dữ liệu được lưu bằng named volumes:

- `pgdata`: lưu dữ liệu PostgreSQL.
- `kafka-data`: lưu dữ liệu Kafka.

## 1.3 Các lệnh Docker đã sử dụng

| Việc | Lệnh |
|---|---|
| Build image API | `docker build -t eduhub-bt04-api .` |
| Kiểm tra cấu hình Compose | `docker compose config -q` |
| Dựng và chạy cả hệ thống | `docker compose up -d --build` |
| Xem trạng thái các service | `docker compose ps -a` |
| Xem log một service | `docker compose logs --tail=50 api1` |
| Xem log Worker | `docker compose logs --tail=50 worker` |
| Dừng hệ thống, giữ dữ liệu | `docker compose down` |
| Dừng và xóa cả named volumes | `docker compose down -v` |


## Chứng minh dữ liệu còn sau `down` / `up`

Sử dụng bản ghi đăng ký có ID = 24 để kiểm chứng dữ liệu PostgreSQL.

### 1. Truy vấn trước khi dừng hệ thống

Lệnh:

```bash
docker compose exec postgres psql -U eduhub -d eduhub -c "SELECT id, member_id, course_id, status FROM registrations WHERE id = 24;"
```

Kết quả:

```text
 id | member_id | course_id | status
----+-----------+-----------+---------
 24 |         5 |         2 | pending
(1 row)
```

### 2. Dừng các container

```bash
docker compose down
```

Kết quả: Các container và network được xóa, named volumes vẫn được giữ lại.

### 3. Khởi động lại hệ thống

```bash
docker compose up -d --build
```

Kết quả: Các image được build và các service được tạo lại. PostgreSQL khởi động thành công và đạt trạng thái Healthy.

### 4. Truy vấn dữ liệu sau khi khởi động lại

```bash
docker compose exec postgres psql -U eduhub -d eduhub -c "SELECT id, member_id, course_id, status FROM registrations WHERE id = 24;"
```

Kết quả:

```text
 id | member_id | course_id | status
----+-----------+-----------+---------
 24 |         5 |         2 | pending
(1 row)
```

### 5. Kết luận

Kết quả trước và sau khi chạy `docker compose down` và `docker compose up -d --build` giống nhau. Bản ghi đăng ký ID 24 vẫn tồn tại.

Nguyên nhân là PostgreSQL sử dụng named volume `pgdata` để lưu trữ dữ liệu độc lập với vòng đời container. Lệnh `docker compose down` chỉ xóa container và network, không xóa named volumes.

Dữ liệu sẽ bị xóa khi sử dụng `docker compose down -v` hoặc chủ động xóa volume tương ứng.



```

### Giải thích

Dữ liệu PostgreSQL vẫn còn vì service `postgres` sử dụng named volume `pgdata` để lưu dữ liệu bên ngoài vòng đời container. Khi chạy `docker compose down`, Docker xóa container và network nhưng mặc định giữ lại named volumes.

Khi chạy `docker compose up` lại, container PostgreSQL mới tiếp tục sử dụng volume cũ nên dữ liệu vẫn tồn tại.

Ngược lại, khi sử dụng `docker compose down -v`, Docker xóa cả named volumes được khai báo trong Compose, vì vậy dữ liệu PostgreSQL và dữ liệu Kafka trong các volume tương ứng sẽ bị mất.
