
# Phần 1.1 — Redis bằng Docker và redis-cli

## Dựng Redis

Em sử dụng Docker Compose để khởi động Redis.

Lệnh đã chạy:

```powershell
docker compose up -d redis
```

Kiểm tra container:

```powershell
docker compose ps
```

Kết quả: Container `eduhub-bt03-redis-1` sử dụng image `redis:7`, trạng thái `Up (healthy)`, cổng `6379`.

Kết nối Redis CLI:

```powershell
docker compose exec redis redis-cli
```

## Lệnh đã chạy và kết quả

| Lệnh | Kết quả | Ý nghĩa |
|---|---|---|
| `PING` | `PONG` | Kiểm tra Redis hoạt động. |
| `SET course:1 "Lap trinh Back End"` | `OK` | Tạo key và lưu dữ liệu. |
| `GET course:1` | `"Lap trinh Back End"` | Lấy giá trị đã lưu. |
| `EXPIRE course:1 60` | `(integer) 1` | Đặt thời gian hết hạn 60 giây. |
| `TTL course:1` lần đầu | `(integer) 41` | Kiểm tra thời gian còn lại. |
| `TTL course:1` sau khi tạo lại key, lần 1 | `(integer) 34` | Kiểm tra TTL còn lại. |
| `TTL course:1` sau đó, lần 2 | `(integer) 23` | Thời gian còn lại giảm xuống. |
| `SET otp:42 "123456" EX 5` | `OK` | Tạo key có thời hạn 5 giây. |
| `GET otp:42` sau hơn 5 giây | `(nil)` | Key tự động hết hạn. |
| `INCR views:course:1` lần 1 | `(integer) 1` | Tăng bộ đếm lên 1. |
| `INCR views:course:1` lần 2 | `(integer) 2` | Tăng bộ đếm lên 2. |
| `DEL course:1` | `(integer) 1` | Xóa thành công key. |
| `GET course:1` | `(nil)` | Key đã bị xóa. |
| `TTL course:1` | `(integer) -2` | Key không còn tồn tại. |

## Phần 1.2 — Key của API trong Redis

API sử dụng Redis để lưu danh sách khóa học với key:

`eduhub:courses:list`

Thời gian lưu cache là 60 giây.

### Kiểm tra Cache MISS và HIT

Lần gọi GET đầu tiên:

`GET /api/v1/courses`

Kết quả:
- HTTP 200 OK.
- Header `X-Cache: MISS`.
- API lấy dữ liệu từ PostgreSQL và lưu vào Redis.

Lần gọi GET thứ hai:

`GET /api/v1/courses`

Kết quả:
- HTTP 200 OK.
- Header `X-Cache: HIT`.
- API lấy dữ liệu từ Redis.

### Kiểm tra key và TTL

Lệnh Redis:

`SCAN 0 MATCH eduhub:* COUNT 100`

Kết quả tìm thấy:

`eduhub:courses:list`

Kiểm tra thời gian tồn tại:

`TTL eduhub:courses:list`

Kết quả thực tế:

`(integer) 27`

### Kiểm tra xóa cache sau POST

Gọi API:

`POST /api/v1/courses/4/registrations`

Request body:

`{"memberId": 5}`

Kết quả:
- HTTP 201 Created.
- Tạo đăng ký có ID 8.
- Member ID 5 đăng ký khóa học ID 4.

Kiểm tra Redis:

`EXISTS eduhub:courses:list`

Kết quả:

`(integer) 0`

Key cache đã bị xóa sau khi đăng ký thành công.

Gọi GET `/api/v1/courses` lần tiếp theo nhận:

`X-Cache: MISS`

Dữ liệu số lượt đăng ký của khóa học số 4 được cập nhật từ 0 lên 1.

### Ảnh minh chứng

- `docs/images/redis-cli.png`: thao tác Redis CLI.
- `docs/images/x-cache.png`: kết quả Cache MISS, HIT và xóa cache sau POST.
