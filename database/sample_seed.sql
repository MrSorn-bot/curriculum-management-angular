-- ============================================================================
-- ข้อมูลตัวอย่าง (2-4 ชุดต่อระบบ) สำหรับทดสอบระบบจัดการหลักสูตรและรายวิชา
-- รัน: sqlcmd -S "DESKTOP-DTGB06O\SQLEXPRESS" -E -d curriculum -f 65001 -i sample_seed.sql
-- สคริปต์จะไม่ทำอะไรถ้ามีข้อมูลตัวอย่างอยู่แล้ว (เช็คจาก MajorMaster รหัส CS)
-- ============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;

IF EXISTS (SELECT 1 FROM MajorMaster WHERE major_code = N'CS')
BEGIN
    PRINT N'มีข้อมูลตัวอย่างอยู่แล้ว ข้าม';
    RETURN;
END

BEGIN TRANSACTION;

-- ---------------------------------------------------------------- สาขาหลัก (MajorMaster)
INSERT INTO MajorMaster (major_code, name_th, name_en, description, status) VALUES
 (N'CS',      N'วิทยาการคอมพิวเตอร์',  N'Computer Science',        N'สาขาวิชาวิทยาการคอมพิวเตอร์', N'ACTIVE'),
 (N'IT',      N'เทคโนโลยีสารสนเทศ',    N'Information Technology',  N'สาขาวิชาเทคโนโลยีสารสนเทศ',   N'ACTIVE'),
 (N'MATH',    N'คณิตศาสตร์',           N'Mathematics',             N'สาขาวิชาคณิตศาสตร์',          N'ACTIVE'),
 (N'CENTRAL', N'ส่วนกลาง',              N'Central',                 N'รายวิชาศึกษาทั่วไป/ส่วนกลาง',  N'ACTIVE');

DECLARE @mmCS int = (SELECT major_master_id FROM MajorMaster WHERE major_code = N'CS');
DECLARE @mmIT int = (SELECT major_master_id FROM MajorMaster WHERE major_code = N'IT');
DECLARE @mmMATH int = (SELECT major_master_id FROM MajorMaster WHERE major_code = N'MATH');
DECLARE @mmCEN int = (SELECT major_master_id FROM MajorMaster WHERE major_code = N'CENTRAL');

-- ---------------------------------------------------------------- หลักสูตร (Curriculum)
INSERT INTO Curriculum (curriculum_code, curriculum_name_th, curriculum_name_en, curriculum_year, start_academic_year,
    council_approval_date, degree_level, degree_name_th, degree_name_en, degree_abbr_th, degree_abbr_en, status, description) VALUES
 (N'25650001', N'หลักสูตรวิทยาศาสตรบัณฑิต สาขาวิชาวิทยาการคอมพิวเตอร์', N'Bachelor of Science Program in Computer Science', 2565, 2565,
  '2021-12-15', 'BACHELOR', N'วิทยาศาสตรบัณฑิต (วิทยาการคอมพิวเตอร์)', N'Bachelor of Science (Computer Science)', N'วท.บ. (วิทยาการคอมพิวเตอร์)', N'B.Sc. (Computer Science)', N'INACTIVE', N'หลักสูตรเดิม พ.ศ. 2565'),
 (N'25690001', N'หลักสูตรวิทยาศาสตรบัณฑิต (หลักสูตรปรับปรุง พ.ศ. 2569)', N'Bachelor of Science Program (Revised 2026)', 2569, 2569,
  '2025-11-20', 'BACHELOR', N'วิทยาศาสตรบัณฑิต', N'Bachelor of Science', N'วท.บ.', N'B.Sc.', N'ACTIVE', N'หลักสูตรปรับปรุง พ.ศ. 2569'),
 (N'25690002', N'หลักสูตรวิทยาศาสตรมหาบัณฑิต สาขาวิชาเทคโนโลยีสารสนเทศ', N'Master of Science Program in Information Technology', 2569, 2569,
  '2025-11-20', 'MASTER', N'วิทยาศาสตรมหาบัณฑิต (เทคโนโลยีสารสนเทศ)', N'Master of Science (Information Technology)', N'วท.ม. (เทคโนโลยีสารสนเทศ)', N'M.Sc. (Information Technology)', N'ACTIVE', N'หลักสูตรปริญญาโท');

DECLARE @curOld int = (SELECT curriculum_id FROM Curriculum WHERE curriculum_code = N'25650001');
DECLARE @curNew int = (SELECT curriculum_id FROM Curriculum WHERE curriculum_code = N'25690001');
DECLARE @curMsc int = (SELECT curriculum_id FROM Curriculum WHERE curriculum_code = N'25690002');

-- ---------------------------------------------------------------- สาขาในหลักสูตร (Major)
INSERT INTO Major (curriculum_id, major_master_id, major_code, major_name_th, major_name_en, description, min_total_credits, status, sort_order) VALUES
 (@curOld, @mmCS,   N'CS',   N'วิทยาการคอมพิวเตอร์', N'Computer Science',       N'วิชาเอกวิทยาการคอมพิวเตอร์ (หลักสูตรเดิม)', 125, N'ACTIVE', 1),
 (@curNew, @mmCS,   N'CS',   N'วิทยาการคอมพิวเตอร์', N'Computer Science',       N'วิชาเอกวิทยาการคอมพิวเตอร์',              120, N'ACTIVE', 1),
 (@curNew, @mmMATH, N'MATH', N'คณิตศาสตร์',          N'Mathematics',            N'วิชาเอกคณิตศาสตร์',                       120, N'ACTIVE', 2),
 (@curMsc, @mmIT,   N'IT',   N'เทคโนโลยีสารสนเทศ',   N'Information Technology', N'แผน ก แบบ ก2',                              36, N'ACTIVE', 1);

DECLARE @mjOldCS int  = (SELECT major_id FROM Major WHERE curriculum_id = @curOld AND major_code = N'CS');
DECLARE @mjNewCS int  = (SELECT major_id FROM Major WHERE curriculum_id = @curNew AND major_code = N'CS');
DECLARE @mjMath int   = (SELECT major_id FROM Major WHERE curriculum_id = @curNew AND major_code = N'MATH');
DECLARE @mjMscIT int  = (SELECT major_id FROM Major WHERE curriculum_id = @curMsc AND major_code = N'IT');

-- ---------------------------------------------------------------- ประเภทองค์ประกอบ (ComponentType)
INSERT INTO ComponentType (component_type_name_th, sort_order, is_copy_allowed, is_free_elective) VALUES
 (N'หมวดวิชาศึกษาทั่วไป', 1, 1, 0),
 (N'หมวดวิชาเฉพาะ',       2, 0, 0),
 (N'หมวดวิชาเลือกเสรี',    3, 0, 1);

DECLARE @ctGen int  = (SELECT component_type_id FROM ComponentType WHERE sort_order = 1);
DECLARE @ctSpec int = (SELECT component_type_id FROM ComponentType WHERE sort_order = 2);
DECLARE @ctFree int = (SELECT component_type_id FROM ComponentType WHERE sort_order = 3);

-- ---------------------------------------------------------------- ประเภทกลุ่ม (GroupType)
INSERT INTO GroupType (group_type_name_th, component_type_id, sort_order, is_copy_allowed, is_core) VALUES
 (N'กลุ่มวิชาภาษาและการสื่อสาร', @ctGen,  1, 1, 0),
 (N'กลุ่มวิชาแกน',              @ctSpec, 1, 0, 1),
 (N'กลุ่มวิชาเอกบังคับ',         @ctSpec, 2, 0, 0),
 (N'กลุ่มวิชาเอกเลือก',          @ctSpec, 3, 0, 0),
 (N'วิชาเลือกเสรี',              @ctFree, 1, 0, 0);

DECLARE @gtLang int  = (SELECT group_type_id FROM GroupType WHERE component_type_id = @ctGen  AND sort_order = 1);
DECLARE @gtCore int  = (SELECT group_type_id FROM GroupType WHERE component_type_id = @ctSpec AND sort_order = 1);
DECLARE @gtReq int   = (SELECT group_type_id FROM GroupType WHERE component_type_id = @ctSpec AND sort_order = 2);
DECLARE @gtElec int  = (SELECT group_type_id FROM GroupType WHERE component_type_id = @ctSpec AND sort_order = 3);
DECLARE @gtFree int  = (SELECT group_type_id FROM GroupType WHERE component_type_id = @ctFree AND sort_order = 1);

-- ---------------------------------------------------------------- หมวดรายวิชา (CourseCategory)
INSERT INTO CourseCategory (major_master_id, name_th, name_en, description, sort_order, status) VALUES
 (@mmCEN,  N'ศึกษาทั่วไป',              N'General Education',        N'รายวิชาศึกษาทั่วไปส่วนกลาง', 1, N'ACTIVE'),
 (@mmCS,   N'วิชาเฉพาะวิทยาการคอมพิวเตอร์', N'Computer Science Courses', N'รายวิชาของสาขา CS',         1, N'ACTIVE'),
 (@mmIT,   N'วิชาเฉพาะเทคโนโลยีสารสนเทศ', N'IT Courses',               N'รายวิชาของสาขา IT',         1, N'ACTIVE'),
 (@mmMATH, N'วิชาเฉพาะคณิตศาสตร์',        N'Mathematics Courses',      N'รายวิชาของสาขาคณิตศาสตร์',  1, N'ACTIVE');

DECLARE @catGen int  = (SELECT course_category_id FROM CourseCategory WHERE major_master_id = @mmCEN);
DECLARE @catCS int   = (SELECT course_category_id FROM CourseCategory WHERE major_master_id = @mmCS);
DECLARE @catIT int   = (SELECT course_category_id FROM CourseCategory WHERE major_master_id = @mmIT);
DECLARE @catMath int = (SELECT course_category_id FROM CourseCategory WHERE major_master_id = @mmMATH);

-- ---------------------------------------------------------------- รายวิชา (Course)
-- course_type: 0 = รายวิชาปกติ, 1 = หลักสูตรระยะสั้น (หน่วยกิต 0), 2 = ฝึกประสบการณ์/สหกิจ
INSERT INTO Course (course_category_id, course_code, course_name_th, course_name_en, course_year, credit,
    lecture_hours, practice_hours, self_study_hours, description_th, description_en, status, course_type) VALUES
 (@catGen,  N'GE10001', N'ภาษาไทยเพื่อการสื่อสาร',       N'Thai for Communication',             2565, 3, 3, 0, 6, N'หลักการใช้ภาษาไทยเพื่อการสื่อสาร', N'Principles of Thai for communication', N'ACTIVE', 0),
 (@catGen,  N'GE10002', N'ภาษาอังกฤษเพื่อการสื่อสาร',     N'English for Communication',          2569, 3, 3, 0, 6, N'ทักษะภาษาอังกฤษเบื้องต้น',         N'Basic English skills',                 N'ACTIVE', 0),
 (@catCS,   N'CS20101', N'การเขียนโปรแกรมคอมพิวเตอร์',   N'Computer Programming',               2565, 3, 2, 2, 5, N'หลักการเขียนโปรแกรมเบื้องต้น',     N'Fundamentals of programming',          N'ACTIVE', 0),
 (@catCS,   N'CS20102', N'โครงสร้างข้อมูล',              N'Data Structures',                    2565, 3, 2, 2, 5, N'โครงสร้างข้อมูลและอัลกอริทึม',     N'Data structures and algorithms',       N'ACTIVE', 0),
 (@catCS,   N'CS20201', N'การเขียนโปรแกรมเชิงวัตถุ',     N'Object-Oriented Programming',        2569, 3, 2, 2, 5, N'แนวคิดเชิงวัตถุและการประยุกต์',    N'Object-oriented concepts',             N'ACTIVE', 0),
 (@catCS,   N'CS20202', N'ระบบฐานข้อมูล',               N'Database Systems',                   2569, 3, 2, 2, 5, N'การออกแบบและจัดการฐานข้อมูล',      N'Database design and management',       N'ACTIVE', 0),
 (@catCS,   N'CS30301', N'ปัญญาประดิษฐ์',                N'Artificial Intelligence',            2569, 3, 2, 2, 5, N'หลักการปัญญาประดิษฐ์เบื้องต้น',    N'Introduction to AI',                   N'ACTIVE', 0),
 (@catMath, N'MA20101', N'แคลคูลัส 1',                  N'Calculus I',                         2569, 3, 3, 0, 6, N'ลิมิต อนุพันธ์ ปริพันธ์',            N'Limits, derivatives, integrals',       N'ACTIVE', 0),
 (@catMath, N'MA20102', N'พีชคณิตเชิงเส้น',              N'Linear Algebra',                     2569, 3, 3, 0, 6, N'เมทริกซ์และปริภูมิเวกเตอร์',        N'Matrices and vector spaces',           N'ACTIVE', 0),
 (@catIT,   N'IT60101', N'ระเบียบวิธีวิจัยทางเทคโนโลยีสารสนเทศ', N'Research Methodology in IT',     2569, 3, 3, 0, 6, N'กระบวนการวิจัยทาง IT',              N'IT research process',                  N'ACTIVE', 0),
 (@catCS,   N'SC00101', N'หลักสูตรระยะสั้น: Python สำหรับวิเคราะห์ข้อมูล', N'Short Course: Python for Data Analysis', 2569, 0, 10, 20, 0, N'อบรมระยะสั้น 30 ชั่วโมง', N'30-hour short course', N'ACTIVE', 1),
 (@catCS,   N'SC00102', N'หลักสูตรระยะสั้น: พัฒนาเว็บด้วย Angular', N'Short Course: Web Development with Angular', 2569, 0, 10, 20, 0, N'อบรมระยะสั้น 30 ชั่วโมง', N'30-hour short course', N'ACTIVE', 1),
 (@catCS,   N'CS40901', N'สหกิจศึกษา',                  N'Cooperative Education',              2569, 6, 0, 0, 0, N'ปฏิบัติงานในสถานประกอบการ 16 สัปดาห์', N'16-week workplace training', N'ACTIVE', 2),
 (@catCS,   NULL,       N'การประมวลผลภาษาธรรมชาติ',     N'Natural Language Processing',        NULL, 3, 2, 2, 5, N'รายวิชาใหม่ รอขอรหัสวิชา',          N'New course awaiting code',             N'ACTIVE', 0);

DECLARE @cThai int  = (SELECT course_id FROM Course WHERE course_code = N'GE10001');
DECLARE @cEng int   = (SELECT course_id FROM Course WHERE course_code = N'GE10002');
DECLARE @cProg int  = (SELECT course_id FROM Course WHERE course_code = N'CS20101');
DECLARE @cDs int    = (SELECT course_id FROM Course WHERE course_code = N'CS20102');
DECLARE @cOop int   = (SELECT course_id FROM Course WHERE course_code = N'CS20201');
DECLARE @cDb int    = (SELECT course_id FROM Course WHERE course_code = N'CS20202');
DECLARE @cAi int    = (SELECT course_id FROM Course WHERE course_code = N'CS30301');
DECLARE @cCal int   = (SELECT course_id FROM Course WHERE course_code = N'MA20101');
DECLARE @cLin int   = (SELECT course_id FROM Course WHERE course_code = N'MA20102');
DECLARE @cRes int   = (SELECT course_id FROM Course WHERE course_code = N'IT60101');
DECLARE @cScPy int  = (SELECT course_id FROM Course WHERE course_code = N'SC00101');
DECLARE @cScNg int  = (SELECT course_id FROM Course WHERE course_code = N'SC00102');
DECLARE @cCoop int  = (SELECT course_id FROM Course WHERE course_code = N'CS40901');
DECLARE @cNlp int   = (SELECT course_id FROM Course WHERE course_code IS NULL AND course_name_en = N'Natural Language Processing');

-- ---------------------------------------------------------------- กลุ่มองค์ประกอบ (ComponentGroup) + รายวิชาในกลุ่ม (ComponentCourse)
INSERT INTO ComponentGroup (major_id, group_type_id, min_credits, sort_order) VALUES
 (@mjOldCS, @gtLang, 3, 1),
 (@mjOldCS, @gtReq,  6, 2),
 (@mjNewCS, @gtLang, 3, 1),
 (@mjNewCS, @gtReq,  9, 2),
 (@mjNewCS, @gtElec, 3, 3),
 (@mjNewCS, @gtFree, 6, 4),
 (@mjMath,  @gtCore, 6, 1),
 (@mjMscIT, @gtReq,  3, 1);

DECLARE @gOldLang int = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjOldCS AND sort_order = 1);
DECLARE @gOldReq int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjOldCS AND sort_order = 2);
DECLARE @gNewLang int = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjNewCS AND sort_order = 1);
DECLARE @gNewReq int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjNewCS AND sort_order = 2);
DECLARE @gNewElec int = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjNewCS AND sort_order = 3);
DECLARE @gMathCore int = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjMath AND sort_order = 1);
DECLARE @gMscReq int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjMscIT AND sort_order = 1);

INSERT INTO ComponentCourse (component_group_id, course_id) VALUES
 (@gOldLang, @cThai),
 (@gOldReq,  @cProg), (@gOldReq, @cDs),
 (@gNewLang, @cEng),
 (@gNewReq,  @cOop), (@gNewReq, @cDb), (@gNewReq, @cCoop),
 (@gNewElec, @cAi),
 (@gMathCore, @cCal), (@gMathCore, @cLin),
 (@gMscReq,  @cRes);

-- ---------------------------------------------------------------- คำขอรหัสวิชา (CourseCodeRequests)
INSERT INTO CourseCodeRequests (course_id, requester_unit, request_date, source_detail, status, remark) VALUES
 (@cNlp, N'สาขาวิชาวิทยาการคอมพิวเตอร์', '2026-10-05', N'มติที่ประชุมกรรมการหลักสูตร ครั้งที่ 5/2569', N'ACTIVE',   N'รอสำนักส่งเสริมวิชาการออกรหัส'),
 (@cAi,  N'สาขาวิชาวิทยาการคอมพิวเตอร์', '2025-09-12', N'หลักสูตรปรับปรุง พ.ศ. 2569',                N'ACTIVE',   N'ได้รับรหัสแล้ว'),
 (@cScPy, N'ศูนย์บริการวิชาการ',          '2026-06-01', N'โครงการอบรมระยะสั้น ปี 2569',               N'INACTIVE', N'ยกเลิกคำขอเดิม ยื่นใหม่แล้ว');

-- ---------------------------------------------------------------- เทียบโอนหลักสูตร (CurriculumTransfer + CurriculumTransferCourse)
INSERT INTO CurriculumTransfer (old_curriculum_id, new_curriculum_id, status) VALUES
 (@curOld, @curNew, N'ACTIVE');
DECLARE @tr int = SCOPE_IDENTITY();

INSERT INTO CurriculumTransferCourse (curriculum_transfer_id, old_course_id, new_course_id, note) VALUES
 (@tr, @cThai, @cEng, N'เทียบรายวิชาภาษาในหมวดศึกษาทั่วไป'),
 (@tr, @cProg, @cOop, N'เนื้อหาครอบคลุมกันมากกว่า 75%'),
 (@tr, @cDs,   @cDb,  N'เทียบแทนกันได้ตามมติกรรมการ');

-- ---------------------------------------------------------------- เทียบโอนหลักสูตรระยะสั้น (ShortCourseTransfer)
INSERT INTO ShortCourseTransfer (source_course_id, component_group_id, target_course_id, transfer_credits, status) VALUES
 (@cScPy, @gNewElec, @cAi, 3, N'ACTIVE'),
 (@cScNg, @gNewReq,  @cOop, 3, N'ACTIVE');

-- ---------------------------------------------------------------- อาจารย์ (Lecturer)
INSERT INTO Lecturer (prefix_th, lecturer_name_th, lecturer_name_en, position, academic_rank, email, phone, status) VALUES
 (N'ดร.', N'สมชาย ใจดี',     N'Somchai Jaidee',     N'ประธานหลักสูตร', N'ผู้ช่วยศาสตราจารย์', N'somchai.j@example.ac.th', N'081-000-0001', N'ACTIVE'),
 (N'นางสาว', N'สุดา รักเรียน', N'Suda Rakrian',      N'อาจารย์',       N'อาจารย์',            N'suda.r@example.ac.th',    N'081-000-0002', N'ACTIVE'),
 (N'ดร.', N'วิชัย คำนวณ',    N'Wichai Kamnuan',     N'อาจารย์',       N'รองศาสตราจารย์',     N'wichai.k@example.ac.th',  N'081-000-0003', N'ACTIVE'),
 (N'นาย', N'ประเสริฐ ข้อมูลดี', N'Prasert Khomundee', N'อาจารย์',       N'อาจารย์',            N'prasert.k@example.ac.th', N'081-000-0004', N'INACTIVE');

DECLARE @l1 int = (SELECT lecturer_id FROM Lecturer WHERE lecturer_name_en = N'Somchai Jaidee');
DECLARE @l2 int = (SELECT lecturer_id FROM Lecturer WHERE lecturer_name_en = N'Suda Rakrian');
DECLARE @l3 int = (SELECT lecturer_id FROM Lecturer WHERE lecturer_name_en = N'Wichai Kamnuan');
DECLARE @l4 int = (SELECT lecturer_id FROM Lecturer WHERE lecturer_name_en = N'Prasert Khomundee');

-- ---------------------------------------------------------------- คุณวุฒิอาจารย์ (LecturerQualification)
INSERT INTO LecturerQualification (lecturer_id, degree_level, degree_name_th, degree_name_en, major_field_th, major_field_en,
    university_name_th, university_name_en, graduation_year, remark) VALUES
 (@l1, 'DOCTORATE', N'ปรัชญาดุษฎีบัณฑิต',   N'Doctor of Philosophy', N'วิทยาการคอมพิวเตอร์', N'Computer Science', N'จุฬาลงกรณ์มหาวิทยาลัย', N'Chulalongkorn University', 2558, NULL),
 (@l1, 'MASTER',    N'วิทยาศาสตรมหาบัณฑิต', N'Master of Science',    N'วิทยาการคอมพิวเตอร์', N'Computer Science', N'มหาวิทยาลัยมหิดล',      N'Mahidol University',       2552, NULL),
 (@l2, 'MASTER',    N'วิทยาศาสตรมหาบัณฑิต', N'Master of Science',    N'เทคโนโลยีสารสนเทศ',   N'Information Technology', N'มหาวิทยาลัยศิลปากร', N'Silpakorn University',   2560, NULL),
 (@l3, 'DOCTORATE', N'ปรัชญาดุษฎีบัณฑิต',   N'Doctor of Philosophy', N'คณิตศาสตร์ประยุกต์',   N'Applied Mathematics', N'มหาวิทยาลัยเกษตรศาสตร์', N'Kasetsart University', 2550, NULL),
 (@l4, 'BACHELOR',  N'วิทยาศาสตรบัณฑิต',    N'Bachelor of Science',  N'วิทยาการคอมพิวเตอร์', N'Computer Science', N'มหาวิทยาลัยราชภัฏกาญจนบุรี', N'Kanchanaburi Rajabhat University', 2562, N'กำลังศึกษาต่อปริญญาโท');

-- ---------------------------------------------------------------- บทบาทอาจารย์ในสาขา (LecturerMajorRole)
INSERT INTO LecturerMajorRole (lecturer_id, major_id, role_type, start_date, remark, sort_order) VALUES
 (@l1, @mjNewCS, N'อาจารย์ผู้รับผิดชอบหลักสูตร', '2026-06-01', N'ประธานหลักสูตร', 1),
 (@l2, @mjNewCS, N'อาจารย์ประจำหลักสูตร',      '2026-06-01', NULL,             2),
 (@l3, @mjMath,  N'อาจารย์ผู้รับผิดชอบหลักสูตร', '2026-06-01', NULL,             1),
 (@l2, @mjMscIT, N'อาจารย์ผู้สอน',             '2026-06-01', NULL,             1);

COMMIT TRANSACTION;
PRINT N'เพิ่มข้อมูลตัวอย่างเรียบร้อย';
