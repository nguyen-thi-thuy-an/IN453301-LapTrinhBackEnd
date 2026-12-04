-- sql/01-schema.sql (starter)
CREATE TABLE members (
  id        INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  full_name VARCHAR(100) NOT NULL,
  email     VARCHAR(150) NOT NULL UNIQUE
);

-- TODO(bt02-1.2): courses (id, title, capacity)
CREATE TABLE courses (
    id       INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    title    VARCHAR(200) NOT NULL,
    capacity INT NOT NULL CHECK (capacity > 0)
);

-- TODO(bt02-1.2): registrations (id, member_id FK, course_id FK,
--                 status DEFAULT 'pending' + CHECK 3 values, UNIQUE (member_id, course_id))
CREATE TABLE registrations (
    id        INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    member_id INT NOT NULL,
    course_id INT NOT NULL,
    status    VARCHAR(20) NOT NULL DEFAULT 'pending',

    -- Khóa ngoại liên kết với bảng members
    CONSTRAINT fk_registrations_members
        FOREIGN KEY (member_id) REFERENCES members(id),

    -- Khóa ngoại liên kết với bảng courses
    CONSTRAINT fk_registrations_courses
        FOREIGN KEY (course_id) REFERENCES courses(id),

    -- Chỉ cho phép 3 trạng thái
    CONSTRAINT chk_registrations_status
        CHECK (status IN ('pending', 'confirmed', 'cancelled')),

    -- Một thành viên không được đăng ký trùng một khóa học
    CONSTRAINT uq_member_course
        UNIQUE (member_id, course_id)
);