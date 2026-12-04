-- sql/03-queries.sql (starter)

-- (a) TODO(bt02-1.4): full name + course title of every 'confirmed' registration, sorted by name.
SELECT m.full_name, c.title
FROM registrations r
JOIN members m ON m.id = r.member_id
JOIN courses c ON c.id = r.course_id
WHERE r.status = 'confirmed'
ORDER BY m.full_name;
-- (b) Number of registrations per course, including courses with none.
SELECT c.title, COUNT(r.id) AS so_dang_ky
FROM courses c
LEFT JOIN registrations r ON r.course_id = c.id
GROUP BY c.id, c.title
ORDER BY c.id;
-- (c) TODO(bt02-1.4): members who have not registered for any course.
SELECT m.id, m.full_name
FROM members m
WHERE NOT EXISTS (
    SELECT 1
    FROM registrations r
    WHERE r.member_id = m.id
);