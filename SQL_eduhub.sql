CREATE TABLE members (
 id INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
 full_name VARCHAR(100) NOT NULL,
 email VARCHAR(150) NOT NULL UNIQUE,
 joined_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
CREATE TABLE courses (
 id INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
 title VARCHAR(200) NOT NULL,
 capacity INT NOT NULL CHECK (capacity > 0)
);
CREATE TABLE registrations (
 id INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
 member_id INT NOT NULL REFERENCES members(id),
 course_id INT NOT NULL REFERENCES courses(id),
 status VARCHAR(20) NOT NULL DEFAULT 'pending',
 registered_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
 UNIQUE (member_id, course_id)
);
CREATE INDEX ix_reg_course ON registrations (course_id);
---Tên các khóa học mà Nguyễn An đã đăng ký
SELECT c.title
FROM courses c
JOIN registrations r ON c.id = r.course_id
JOIN members m ON r.member_id = m.id
WHERE m.full_name = 'Nguyễn An';

---Đếm số thành viên của mỗi khóa, khóa nhiều người đứng đầu nhất
SELECT c.id, c.title, COUNT(r.member_id) AS total_members
FROM courses c
LEFT JOIN registrations r ON c.id = r.course_id
GROUP BY c.id, c.title
ORDER BY total_members DESC;
---Chuyển Lê Chi vào khóa "Cơ sở dữ liệu" 
BEGIN;

INSERT INTO registrations (member_id, course_id)
SELECT m.id, c.id
FROM members m, courses c
WHERE m.full_name = 'Lê Chi' AND c.title = 'Cơ sở dữ liệu'
ON CONFLICT (member_id, course_id) DO NOTHING; 

COMMIT;

SELECT m.full_name, c.title, r.status, r.registered_at
FROM registrations r
JOIN members m ON r.member_id = m.id
JOIN courses c ON r.course_id = c.id
WHERE m.full_name = 'Lê Chi';