-- sql/02-seed.sql (starter)
-- TODO(bt02-1.3): at least 4 members, 3 courses, 6 registrations.
--   Cover all three statuses; keep at least one member with no registration.
-- 1. Thêm 5 thành viên
INSERT INTO members (full_name, email) VALUES
  ('Nguyễn Văn An',       'sv1@dthu.edu.vn'),
  ('Trần Thị Bích Ngọc',  'sv2@dthu.edu.vn'),
  ('Lê Minh Khoa',        'sv3@dthu.edu.vn'),
  ('Phạm Thị Thu Hà',     'sv4@dthu.edu.vn'),
  ('Huỳnh Quốc Bảo',      'sv5@dthu.edu.vn');

-- 2. Thêm 4 khóa học
INSERT INTO courses (title, capacity) VALUES
  ('Lập trình Web', 40),
  ('Cơ sở dữ liệu', 35),
  ('Lập trình Back End', 30),
  ('Phát triển phần mềm hướng đối tượng', 2);

-- 3. Thêm 7 lượt đăng ký
INSERT INTO registrations (member_id, course_id, status) VALUES
  (1, 1, 'confirmed'),
  (1, 2, 'pending'),
  (2, 1, 'confirmed'),
  (2, 3, 'cancelled'),
  (3, 2, 'confirmed'),
  (3, 3, 'pending'),
  (4, 1, 'pending');