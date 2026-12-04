# Lệnh kiểm thử API (curl)

<!-- TODO(bt02-3.1): tối thiểu 4 lệnh curl tương ứng 4 chức năng ở docs/api.md, kèm mã trạng thái dự kiến. -->

```bash
# 1. GET danh sách — 200
curl -i http://localhost:5000/api/v1/courses/2/registrations

# 2. POST tạo đăng ký — 201 Created, header Location
curl -i -X POST http://localhost:5000/api/v1/courses/3/registrations \
     -H "Content-Type: application/json" -d '{"memberId": 4}'

# 3. POST lần hai (cùng thành viên, cùng khoá) — 409 Conflict (problem+json)
curl -i -X POST http://localhost:5000/api/v1/courses/3/registrations \
     -H "Content-Type: application/json" -d '{"memberId": 4}'

# 4. PATCH xác nhận — 200
curl -i -X PATCH http://localhost:5000/api/v1/registrations/2 \
     -H "Content-Type: application/json" -d '{"status": "confirmed"}'

# 5. PATCH huỷ — 200
curl -i -X PATCH http://localhost:5000/api/v1/registrations/2 \
     -H "Content-Type: application/json" -d '{"status": "cancelled"}'

# 6. PATCH phiếu đã huỷ (phiếu 4 trong dữ liệu mẫu) — 409
curl -i -X PATCH http://localhost:5000/api/v1/registrations/4 \
     -H "Content-Type: application/json" -d '{"status": "confirmed"}'

# 8. POST memberId không hợp lệ — 400
curl -i -X POST http://localhost:5000/api/v1/courses/3/registrations \
     -H "Content-Type: application/json" -d '{"memberId": 0}'
```
