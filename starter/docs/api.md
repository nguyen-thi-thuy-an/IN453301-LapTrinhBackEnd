# Thiết kế REST API — registrations

<!-- TODO(bt02-2.1): hoàn thiện bảng. URI dùng danh từ số nhiều, không chứa động từ. -->

| Chức năng | Method | URI | Mã thành công | Mã lỗi có thể gặp |
|---|---|---|---|---|
| Xem danh sách đăng ký của một khoá học | `GET` | `/api/v1/courses/{courseId}/registrations` | 200 | 404 (khoá học không tồn tại) |
| Tạo đăng ký | `POST` | `/api/v1/courses/{courseId}/registrations` | 201 (kèm `Location`) | 400 (thiếu hoặc sai `memberId`), 404 (khoá học hoặc thành viên không tồn tại), 409 (trùng đăng ký hoặc khoá học đã đủ chỗ) |
| Xác nhận đăng ký | `PATCH` | `/api/v1/registrations/{id}` với body `{"status":"confirmed"}` | 200 | 400 (status không hợp lệ), 404 (không có phiếu), 409 (phiếu đã bị huỷ) |
| Huỷ đăng ký | `PATCH` | `/api/v1/registrations/{id}` với body `{"status":"cancelled"}` | 200 | 400, 404, 409 (phiếu đã bị huỷ) |

Ghi chú thiết kế:

- URI dùng danh từ số nhiều (`courses`, `registrations`), không có động từ. Hành động "xác nhận" và "huỷ" được thể hiện bằng việc đổi trường `status` của tài nguyên.
- Đăng ký là tài nguyên con của khoá học khi tạo hoặc liệt kê (`/courses/{courseId}/registrations`); khi thao tác trên một phiếu cụ thể thì dùng URI phẳng `/registrations/{id}`.
- Huỷ là xoá mềm: phiếu giữ nguyên trong CSDL với `status = cancelled` nên vẫn truy vết được. Vì vậy không dùng `DELETE` (204).
- `PATCH` chỉ gửi phần thay đổi (`status`), khác `PUT` phải gửi cả tài nguyên.
- Một phiếu đã `cancelled` thì không đổi trạng thái được nữa (409). Thành viên đã huỷ không đăng ký lại cùng khoá được do ràng buộc `UNIQUE (member_id, course_id)` (409); đây là giới hạn đã chấp nhận của bài tập.

## JSON mẫu cho chức năng tạo đăng ký

<!-- TODO(bt02-2.2): request, response thành công (201) và response lỗi trùng đăng ký (409, Problem Details RFC 9457). -->
### Request

```http
POST /api/v1/courses/2/registrations
Content-Type: application/json

{ "memberId": 3 }
```

### Response thành công — 201 Created

```http
HTTP/1.1 201 Created
Location: /api/v1/registrations/8
Content-Type: application/json

{ "id": 8, "memberId": 3, "courseId": 2, "status": "pending" }
```

### Response lỗi trùng đăng ký — 409 Conflict

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Duplicate registration",
  "status": 409,
  "detail": "Member 3 has already registered for course 2."
}
```

### Response lỗi dữ liệu sai — 400 Bad Request

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "memberId": ["memberId must be a positive integer."] }
}
```