-- ============================================================================
-- ข้อมูลปลอมชุดเพิ่มเติม (ต่อจาก sample_seed.sql) สำหรับทดสอบระบบ
-- ต้องรัน sample_seed.sql ก่อน (อ้างอิงสาขา/หลักสูตร/ประเภทกลุ่มจากชุดแรก)
-- รัน: sqlcmd -S "DESKTOP-DTGB06O\SQLEXPRESS" -E -d curriculum -f 65001 -i sample_seed_more.sql
-- สคริปต์จะไม่ทำอะไรถ้ามีข้อมูลชุดนี้อยู่แล้ว (เช็คจาก MajorMaster รหัส DSAI)
-- ============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;

IF NOT EXISTS (SELECT 1 FROM MajorMaster WHERE major_code = N'CS')
BEGIN
    PRINT N'ยังไม่มีข้อมูลชุดแรก ให้รัน sample_seed.sql ก่อน';
    RETURN;
END

IF EXISTS (SELECT 1 FROM MajorMaster WHERE major_code = N'DSAI')
BEGIN
    PRINT N'มีข้อมูลชุดเพิ่มเติมอยู่แล้ว ข้าม';
    RETURN;
END

BEGIN TRANSACTION;

-- ---------------------------------------------------------------- อ้างอิงข้อมูลชุดแรก
DECLARE @mmCS int   = (SELECT major_master_id FROM MajorMaster WHERE major_code = N'CS');
DECLARE @mmIT int   = (SELECT major_master_id FROM MajorMaster WHERE major_code = N'IT');
DECLARE @mmMATH int = (SELECT major_master_id FROM MajorMaster WHERE major_code = N'MATH');
DECLARE @mmCEN int  = (SELECT major_master_id FROM MajorMaster WHERE major_code = N'CENTRAL');

DECLARE @curOld int = (SELECT curriculum_id FROM Curriculum WHERE curriculum_code = N'25650001');
DECLARE @curNew int = (SELECT curriculum_id FROM Curriculum WHERE curriculum_code = N'25690001');
DECLARE @curMsc int = (SELECT curriculum_id FROM Curriculum WHERE curriculum_code = N'25690002');

DECLARE @mjNewCS int = (SELECT major_id FROM Major WHERE curriculum_id = @curNew AND major_code = N'CS');
DECLARE @mjMath int  = (SELECT major_id FROM Major WHERE curriculum_id = @curNew AND major_code = N'MATH');
DECLARE @mjMscIT int = (SELECT major_id FROM Major WHERE curriculum_id = @curMsc AND major_code = N'IT');

DECLARE @ctGen int  = (SELECT component_type_id FROM ComponentType WHERE sort_order = 1);
DECLARE @ctSpec int = (SELECT component_type_id FROM ComponentType WHERE sort_order = 2);
DECLARE @ctFree int = (SELECT component_type_id FROM ComponentType WHERE sort_order = 3);

DECLARE @gtLang int = (SELECT group_type_id FROM GroupType WHERE component_type_id = @ctGen  AND sort_order = 1);
DECLARE @gtCore int = (SELECT group_type_id FROM GroupType WHERE component_type_id = @ctSpec AND sort_order = 1);
DECLARE @gtReq int  = (SELECT group_type_id FROM GroupType WHERE component_type_id = @ctSpec AND sort_order = 2);
DECLARE @gtElec int = (SELECT group_type_id FROM GroupType WHERE component_type_id = @ctSpec AND sort_order = 3);
DECLARE @gtFree int = (SELECT group_type_id FROM GroupType WHERE component_type_id = @ctFree AND sort_order = 1);

DECLARE @catGen int  = (SELECT course_category_id FROM CourseCategory WHERE major_master_id = @mmCEN AND sort_order = 1);
DECLARE @catCS int   = (SELECT course_category_id FROM CourseCategory WHERE major_master_id = @mmCS AND sort_order = 1);
DECLARE @catIT int   = (SELECT course_category_id FROM CourseCategory WHERE major_master_id = @mmIT AND sort_order = 1);
DECLARE @catMath int = (SELECT course_category_id FROM CourseCategory WHERE major_master_id = @mmMATH AND sort_order = 1);

-- ---------------------------------------------------------------- ประเภทกลุ่มเพิ่ม (GroupType)
INSERT INTO GroupType (group_type_name_th, component_type_id, sort_order, is_copy_allowed, is_core) VALUES
 (N'กลุ่มวิชาวิทยาศาสตร์และคณิตศาสตร์', @ctGen, 2, 1, 0),
 (N'กลุ่มวิชามนุษยศาสตร์และสังคมศาสตร์', @ctGen, 3, 1, 0),
 (N'กลุ่มวิชาฝึกประสบการณ์วิชาชีพ',      @ctSpec, 4, 0, 0);

DECLARE @gtSci int  = (SELECT group_type_id FROM GroupType WHERE component_type_id = @ctGen  AND sort_order = 2);
DECLARE @gtHum int  = (SELECT group_type_id FROM GroupType WHERE component_type_id = @ctGen  AND sort_order = 3);
DECLARE @gtPrac int = (SELECT group_type_id FROM GroupType WHERE component_type_id = @ctSpec AND sort_order = 4);

-- ---------------------------------------------------------------- สาขาหลักเพิ่ม (MajorMaster)
INSERT INTO MajorMaster (major_code, name_th, name_en, description, status) VALUES
 (N'DSAI', N'วิทยาการข้อมูลและปัญญาประดิษฐ์', N'Data Science and Artificial Intelligence', N'สาขาวิชาวิทยาการข้อมูลและปัญญาประดิษฐ์', N'ACTIVE'),
 (N'SE',   N'วิศวกรรมซอฟต์แวร์',              N'Software Engineering',                     N'สาขาวิชาวิศวกรรมซอฟต์แวร์',              N'ACTIVE'),
 (N'STAT', N'สถิติประยุกต์',                  N'Applied Statistics',                       N'สาขาวิชาสถิติประยุกต์',                  N'ACTIVE'),
 (N'DMT',  N'เทคโนโลยีสื่อดิจิทัล',             N'Digital Media Technology',                 N'สาขาวิชาเทคโนโลยีสื่อดิจิทัล (ปิดรับแล้ว)',   N'INACTIVE');

DECLARE @mmDSAI int = (SELECT major_master_id FROM MajorMaster WHERE major_code = N'DSAI');
DECLARE @mmSE int   = (SELECT major_master_id FROM MajorMaster WHERE major_code = N'SE');
DECLARE @mmSTAT int = (SELECT major_master_id FROM MajorMaster WHERE major_code = N'STAT');
DECLARE @mmDMT int  = (SELECT major_master_id FROM MajorMaster WHERE major_code = N'DMT');

-- ---------------------------------------------------------------- หลักสูตรเพิ่ม (Curriculum)
INSERT INTO Curriculum (curriculum_code, curriculum_name_th, curriculum_name_en, curriculum_year, start_academic_year,
    council_approval_date, degree_level, degree_name_th, degree_name_en, degree_abbr_th, degree_abbr_en, status, description) VALUES
 (N'25690003', N'หลักสูตรวิทยาศาสตรบัณฑิต สาขาวิชาวิทยาการข้อมูลและปัญญาประดิษฐ์', N'Bachelor of Science Program in Data Science and Artificial Intelligence', 2569, 2569,
  '2025-11-20', 'BACHELOR', N'วิทยาศาสตรบัณฑิต (วิทยาการข้อมูลและปัญญาประดิษฐ์)', N'Bachelor of Science (Data Science and Artificial Intelligence)', N'วท.บ. (วิทยาการข้อมูลและปัญญาประดิษฐ์)', N'B.Sc. (Data Science and AI)', N'ACTIVE', N'หลักสูตรใหม่ พ.ศ. 2569'),
 (N'25700001', N'หลักสูตรวิศวกรรมศาสตรบัณฑิต สาขาวิชาวิศวกรรมซอฟต์แวร์', N'Bachelor of Engineering Program in Software Engineering', 2570, 2570,
  '2026-08-18', 'BACHELOR', N'วิศวกรรมศาสตรบัณฑิต (วิศวกรรมซอฟต์แวร์)', N'Bachelor of Engineering (Software Engineering)', N'วศ.บ. (วิศวกรรมซอฟต์แวร์)', N'B.Eng. (Software Engineering)', N'ACTIVE', N'เปิดรับนักศึกษาปีการศึกษา 2570'),
 (N'25690004', N'หลักสูตรปรัชญาดุษฎีบัณฑิต สาขาวิชาวิทยาการคอมพิวเตอร์', N'Doctor of Philosophy Program in Computer Science', 2569, 2569,
  '2025-11-20', 'DOCTORATE', N'ปรัชญาดุษฎีบัณฑิต (วิทยาการคอมพิวเตอร์)', N'Doctor of Philosophy (Computer Science)', N'ปร.ด. (วิทยาการคอมพิวเตอร์)', N'Ph.D. (Computer Science)', N'ACTIVE', N'แบบ 1.1 เน้นการวิจัย'),
 (N'25650002', N'หลักสูตรวิทยาศาสตรบัณฑิต สาขาวิชาสถิติประยุกต์', N'Bachelor of Science Program in Applied Statistics', 2565, 2565,
  '2021-12-15', 'BACHELOR', N'วิทยาศาสตรบัณฑิต (สถิติประยุกต์)', N'Bachelor of Science (Applied Statistics)', N'วท.บ. (สถิติประยุกต์)', N'B.Sc. (Applied Statistics)', N'INACTIVE', N'หลักสูตรเดิม ยุติการรับนักศึกษา'),
 (N'25690005', N'หลักสูตรวิทยาศาสตรบัณฑิต สาขาวิชาสถิติประยุกต์ (หลักสูตรปรับปรุง พ.ศ. 2569)', N'Bachelor of Science Program in Applied Statistics (Revised 2026)', 2569, 2569,
  '2025-11-20', 'BACHELOR', N'วิทยาศาสตรบัณฑิต (สถิติประยุกต์)', N'Bachelor of Science (Applied Statistics)', N'วท.บ. (สถิติประยุกต์)', N'B.Sc. (Applied Statistics)', N'ACTIVE', N'หลักสูตรปรับปรุง พ.ศ. 2569');

DECLARE @curDsai int    = (SELECT curriculum_id FROM Curriculum WHERE curriculum_code = N'25690003');
DECLARE @curSe int      = (SELECT curriculum_id FROM Curriculum WHERE curriculum_code = N'25700001');
DECLARE @curPhd int     = (SELECT curriculum_id FROM Curriculum WHERE curriculum_code = N'25690004');
DECLARE @curStatOld int = (SELECT curriculum_id FROM Curriculum WHERE curriculum_code = N'25650002');
DECLARE @curStatNew int = (SELECT curriculum_id FROM Curriculum WHERE curriculum_code = N'25690005');

-- ---------------------------------------------------------------- สาขาในหลักสูตรเพิ่ม (Major)
INSERT INTO Major (curriculum_id, major_master_id, major_code, major_name_th, major_name_en, description, min_total_credits, status, sort_order) VALUES
 (@curNew,     @mmIT,   N'IT',   N'เทคโนโลยีสารสนเทศ',             N'Information Technology',                    N'วิชาเอกเทคโนโลยีสารสนเทศ',          120, N'ACTIVE', 3),
 (@curDsai,    @mmDSAI, N'DSAI', N'วิทยาการข้อมูลและปัญญาประดิษฐ์', N'Data Science and Artificial Intelligence', N'วิชาเอกวิทยาการข้อมูลและ AI',        124, N'ACTIVE', 1),
 (@curSe,      @mmSE,   N'SE',   N'วิศวกรรมซอฟต์แวร์',              N'Software Engineering',                     N'วิชาเอกวิศวกรรมซอฟต์แวร์',           138, N'ACTIVE', 1),
 (@curPhd,     @mmCS,   N'CS',   N'วิทยาการคอมพิวเตอร์',            N'Computer Science',                         N'แบบ 1.1 ทำดุษฎีนิพนธ์อย่างเดียว',      48, N'ACTIVE', 1),
 (@curStatOld, @mmSTAT, N'STAT', N'สถิติประยุกต์',                  N'Applied Statistics',                       N'วิชาเอกสถิติประยุกต์ (หลักสูตรเดิม)', 128, N'INACTIVE', 1),
 (@curStatNew, @mmSTAT, N'STAT', N'สถิติประยุกต์',                  N'Applied Statistics',                       N'วิชาเอกสถิติประยุกต์',               122, N'ACTIVE', 1);

DECLARE @mjNewIT int   = (SELECT major_id FROM Major WHERE curriculum_id = @curNew AND major_code = N'IT');
DECLARE @mjDsai int    = (SELECT major_id FROM Major WHERE curriculum_id = @curDsai AND major_code = N'DSAI');
DECLARE @mjSe int      = (SELECT major_id FROM Major WHERE curriculum_id = @curSe AND major_code = N'SE');
DECLARE @mjPhd int     = (SELECT major_id FROM Major WHERE curriculum_id = @curPhd AND major_code = N'CS');
DECLARE @mjStatOld int = (SELECT major_id FROM Major WHERE curriculum_id = @curStatOld AND major_code = N'STAT');
DECLARE @mjStatNew int = (SELECT major_id FROM Major WHERE curriculum_id = @curStatNew AND major_code = N'STAT');

-- ---------------------------------------------------------------- หมวดรายวิชาเพิ่ม (CourseCategory)
INSERT INTO CourseCategory (major_master_id, name_th, name_en, description, sort_order, status) VALUES
 (@mmCEN,  N'ศึกษาทั่วไป กลุ่มวิทยาศาสตร์และคณิตศาสตร์', N'General Education: Science and Mathematics', N'รายวิชาศึกษาทั่วไปด้านวิทยาศาสตร์', 2, N'ACTIVE'),
 (@mmCEN,  N'ศึกษาทั่วไป กลุ่มมนุษยศาสตร์',              N'General Education: Humanities',              N'รายวิชาศึกษาทั่วไปด้านมนุษยศาสตร์',  3, N'ACTIVE'),
 (@mmDSAI, N'วิชาเฉพาะวิทยาการข้อมูลและ AI',             N'Data Science and AI Courses',                N'รายวิชาของสาขา DSAI',              1, N'ACTIVE'),
 (@mmSE,   N'วิชาเฉพาะวิศวกรรมซอฟต์แวร์',                N'Software Engineering Courses',               N'รายวิชาของสาขา SE',                1, N'ACTIVE'),
 (@mmSTAT, N'วิชาเฉพาะสถิติ',                           N'Statistics Courses',                         N'รายวิชาของสาขาสถิติประยุกต์',       1, N'ACTIVE'),
 (@mmCS,   N'วิชาระดับบัณฑิตศึกษา',                      N'Graduate Courses',                           N'รายวิชาระดับปริญญาโท-เอก',          2, N'ACTIVE'),
 (@mmDMT,  N'วิชาเฉพาะสื่อดิจิทัล',                      N'Digital Media Courses',                      N'หมวดเดิม ไม่ใช้งานแล้ว',             1, N'INACTIVE');

DECLARE @catGenSci int = (SELECT course_category_id FROM CourseCategory WHERE major_master_id = @mmCEN AND sort_order = 2);
DECLARE @catGenHum int = (SELECT course_category_id FROM CourseCategory WHERE major_master_id = @mmCEN AND sort_order = 3);
DECLARE @catDsai int   = (SELECT course_category_id FROM CourseCategory WHERE major_master_id = @mmDSAI AND sort_order = 1);
DECLARE @catSe int     = (SELECT course_category_id FROM CourseCategory WHERE major_master_id = @mmSE AND sort_order = 1);
DECLARE @catStat int   = (SELECT course_category_id FROM CourseCategory WHERE major_master_id = @mmSTAT AND sort_order = 1);
DECLARE @catGrad int   = (SELECT course_category_id FROM CourseCategory WHERE major_master_id = @mmCS AND sort_order = 2);
DECLARE @catDmt int    = (SELECT course_category_id FROM CourseCategory WHERE major_master_id = @mmDMT AND sort_order = 1);

-- ---------------------------------------------------------------- รายวิชาเพิ่ม (Course)
-- course_type: 0 = รายวิชาปกติ, 1 = หลักสูตรระยะสั้น (หน่วยกิต 0), 2 = ฝึกประสบการณ์/สหกิจ
INSERT INTO Course (course_category_id, course_code, course_name_th, course_name_en, course_year, credit,
    lecture_hours, practice_hours, self_study_hours, description_th, description_en, status, course_type) VALUES
 -- ศึกษาทั่วไป
 (@catGen,    N'GE10003', N'ภาษาอังกฤษเชิงวิชาการ',            N'Academic English',                       2569, 3, 3, 0, 6, N'การอ่านและเขียนภาษาอังกฤษเชิงวิชาการ', N'Academic reading and writing',           N'ACTIVE', 0),
 (@catGen,    N'GE10004', N'ภาษาจีนเบื้องต้น',                 N'Basic Chinese',                          2569, 3, 3, 0, 6, N'ทักษะภาษาจีนในชีวิตประจำวัน',          N'Everyday Chinese skills',                N'ACTIVE', 0),
 (@catGenSci, N'GE20001', N'วิทยาศาสตร์ในชีวิตประจำวัน',        N'Science in Daily Life',                  2569, 3, 3, 0, 6, N'วิทยาศาสตร์กับการดำเนินชีวิต',        N'Science for everyday living',            N'ACTIVE', 0),
 (@catGenSci, N'GE20002', N'การรู้เท่าทันดิจิทัล',               N'Digital Literacy',                       2569, 3, 2, 2, 5, N'การใช้เทคโนโลยีดิจิทัลอย่างรู้เท่าทัน',  N'Responsible use of digital technology',  N'ACTIVE', 0),
 (@catGenSci, N'GE20003', N'คณิตศาสตร์ในชีวิตประจำวัน',         N'Mathematics in Daily Life',              2565, 3, 3, 0, 6, N'การประยุกต์คณิตศาสตร์ในชีวิตจริง',     N'Applied everyday mathematics',           N'INACTIVE', 0),
 (@catGenHum, N'GE30001', N'พลเมืองดิจิทัล',                    N'Digital Citizenship',                    2569, 3, 3, 0, 6, N'สิทธิ หน้าที่ และจริยธรรมในโลกดิจิทัล', N'Rights and ethics in the digital world', N'ACTIVE', 0),
 (@catGenHum, N'GE30002', N'ศาสตร์พระราชาเพื่อการพัฒนาท้องถิ่น',  N'Royal Philosophy for Local Development', 2569, 3, 3, 0, 6, N'หลักปรัชญาเศรษฐกิจพอเพียงกับท้องถิ่น', N'Sufficiency economy and local development', N'ACTIVE', 0),
 -- วิทยาการคอมพิวเตอร์ / เทคโนโลยีสารสนเทศ
 (@catCS,     N'CS20301', N'ระบบปฏิบัติการ',                   N'Operating Systems',                      2569, 3, 2, 2, 5, N'หลักการทำงานของระบบปฏิบัติการ',       N'Operating system concepts',              N'ACTIVE', 0),
 (@catCS,     N'CS20302', N'เครือข่ายคอมพิวเตอร์',               N'Computer Networks',                      2569, 3, 2, 2, 5, N'สถาปัตยกรรมและโปรโตคอลเครือข่าย',     N'Network architecture and protocols',     N'ACTIVE', 0),
 (@catCS,     N'CS30302', N'การเรียนรู้ของเครื่อง',               N'Machine Learning',                       2569, 3, 2, 2, 5, N'อัลกอริทึมการเรียนรู้ของเครื่อง',        N'Machine learning algorithms',            N'ACTIVE', 0),
 (@catCS,     N'CS30303', N'ความมั่นคงปลอดภัยไซเบอร์',           N'Cybersecurity',                          2569, 3, 2, 2, 5, N'ภัยคุกคามและการป้องกันระบบ',          N'Threats and system protection',          N'ACTIVE', 0),
 (@catCS,     N'CS30304', N'การพัฒนาโปรแกรมบนอุปกรณ์เคลื่อนที่',   N'Mobile Application Development',         2569, 3, 2, 2, 5, N'การพัฒนาแอปบน Android และ iOS',      N'Android and iOS app development',        N'ACTIVE', 0),
 (@catCS,     N'CS40101', N'โครงงานวิทยาการคอมพิวเตอร์ 1',       N'Computer Science Project I',             2569, 1, 0, 2, 1, N'การเสนอหัวข้อโครงงาน',                N'Project proposal',                       N'ACTIVE', 0),
 (@catCS,     N'CS40102', N'โครงงานวิทยาการคอมพิวเตอร์ 2',       N'Computer Science Project II',            2569, 2, 0, 4, 2, N'การพัฒนาและนำเสนอโครงงาน',            N'Project development and presentation',   N'ACTIVE', 0),
 (@catCS,     N'CS40902', N'ฝึกประสบการณ์วิชาชีพวิทยาการคอมพิวเตอร์', N'Professional Training in Computer Science', 2569, 3, 0, 0, 0, N'ฝึกงานไม่น้อยกว่า 270 ชั่วโมง', N'At least 270 hours of training',         N'ACTIVE', 2),
 (@catIT,     N'IT20101', N'การพัฒนาเว็บแอปพลิเคชัน',            N'Web Application Development',            2569, 3, 2, 2, 5, N'การพัฒนาเว็บฝั่งหน้าบ้านและหลังบ้าน',   N'Front-end and back-end web development', N'ACTIVE', 0),
 (@catIT,     N'IT20102', N'การบริหารระบบเครือข่าย',             N'Network Administration',                 2569, 3, 2, 2, 5, N'การติดตั้งและดูแลระบบเครือข่าย',       N'Network setup and administration',       N'ACTIVE', 0),
 (@catIT,     N'IT60102', N'สัมมนาเทคโนโลยีสารสนเทศ',           N'Seminar in Information Technology',      2569, 1, 0, 2, 1, N'การนำเสนองานวิจัยด้าน IT',             N'Presentation of IT research',            N'ACTIVE', 0),
 (@catIT,     N'IT60103', N'การประมวลผลแบบคลาวด์',               N'Cloud Computing',                        2569, 3, 2, 2, 5, N'สถาปัตยกรรมและบริการคลาวด์',          N'Cloud architecture and services',        N'ACTIVE', 0),
 -- คณิตศาสตร์ / สถิติ
 (@catMath,   N'MA20103', N'แคลคูลัส 2',                        N'Calculus II',                            2569, 3, 3, 0, 6, N'ปริพันธ์และอนุกรม',                    N'Integration and series',                 N'ACTIVE', 0),
 (@catMath,   N'MA20201', N'คณิตศาสตร์ไม่ต่อเนื่อง',              N'Discrete Mathematics',                   2569, 3, 3, 0, 6, N'ตรรกศาสตร์ เซต กราฟ',                  N'Logic, sets, graphs',                    N'ACTIVE', 0),
 (@catStat,   N'ST20101', N'หลักสถิติ',                         N'Principles of Statistics',               2565, 3, 3, 0, 6, N'สถิติเชิงพรรณนาและอนุมาน',            N'Descriptive and inferential statistics', N'ACTIVE', 0),
 (@catStat,   N'ST20102', N'ความน่าจะเป็น',                     N'Probability Theory',                     2565, 3, 3, 0, 6, N'ทฤษฎีความน่าจะเป็นเบื้องต้น',          N'Introduction to probability',            N'ACTIVE', 0),
 (@catStat,   N'ST20201', N'การวิเคราะห์การถดถอย',               N'Regression Analysis',                    2569, 3, 2, 2, 5, N'การถดถอยเชิงเส้นและพหุคูณ',            N'Linear and multiple regression',         N'ACTIVE', 0),
 (@catStat,   N'ST20202', N'การวางแผนการทดลอง',                 N'Design of Experiments',                  2569, 3, 3, 0, 6, N'การออกแบบและวิเคราะห์การทดลอง',        N'Experimental design and analysis',       N'ACTIVE', 0),
 (@catStat,   N'ST30101', N'การสำรวจตัวอย่าง',                   N'Sampling Techniques',                    2569, 3, 3, 0, 6, N'วิธีการสุ่มตัวอย่างแบบต่าง ๆ',            N'Sampling methods',                       N'ACTIVE', 0),
 -- วิทยาการข้อมูลและ AI
 (@catDsai,   N'DS20101', N'การเขียนโปรแกรมภาษาไพทอนสำหรับวิทยาการข้อมูล', N'Python Programming for Data Science', 2569, 3, 2, 2, 5, N'ไพทอนและไลบรารีวิเคราะห์ข้อมูล', N'Python and data analysis libraries',     N'ACTIVE', 0),
 (@catDsai,   N'DS20102', N'การแสดงผลข้อมูลด้วยภาพ',             N'Data Visualization',                     2569, 3, 2, 2, 5, N'หลักการนำเสนอข้อมูลด้วยกราฟ',          N'Principles of visual data presentation', N'ACTIVE', 0),
 (@catDsai,   N'DS30101', N'การเรียนรู้เชิงลึก',                  N'Deep Learning',                          2569, 3, 2, 2, 5, N'โครงข่ายประสาทเทียมเชิงลึก',          N'Deep neural networks',                   N'ACTIVE', 0),
 (@catDsai,   N'DS30102', N'วิศวกรรมข้อมูลขนาดใหญ่',              N'Big Data Engineering',                   2569, 3, 2, 2, 5, N'การจัดการและประมวลผลข้อมูลขนาดใหญ่',   N'Managing and processing big data',       N'ACTIVE', 0),
 (@catDsai,   N'DS30103', N'คอมพิวเตอร์วิทัศน์',                  N'Computer Vision',                        2569, 3, 2, 2, 5, N'การประมวลผลและรู้จำภาพ',               N'Image processing and recognition',       N'ACTIVE', 0),
 (@catDsai,   N'DS30104', N'จริยธรรมปัญญาประดิษฐ์',               N'AI Ethics',                              2569, 2, 2, 0, 4, N'จริยธรรมและกฎหมายด้าน AI',             N'Ethics and law in AI',                   N'ACTIVE', 0),
 (@catDsai,   N'DS40901', N'สหกิจศึกษาวิทยาการข้อมูล',            N'Cooperative Education in Data Science',  2569, 6, 0, 0, 0, N'ปฏิบัติงานด้านข้อมูล 16 สัปดาห์',        N'16-week data science placement',         N'ACTIVE', 2),
 -- วิศวกรรมซอฟต์แวร์
 (@catSe,     N'SE20101', N'กระบวนการพัฒนาซอฟต์แวร์',             N'Software Process',                       2570, 3, 3, 0, 6, N'วงจรชีวิตและกระบวนการพัฒนาซอฟต์แวร์',  N'Software life cycle and process',        N'ACTIVE', 0),
 (@catSe,     N'SE20102', N'การวิเคราะห์และออกแบบเชิงวัตถุ',       N'Object-Oriented Analysis and Design',    2570, 3, 2, 2, 5, N'UML และรูปแบบการออกแบบ',              N'UML and design patterns',                N'ACTIVE', 0),
 (@catSe,     N'SE20201', N'การทดสอบซอฟต์แวร์',                  N'Software Testing',                       2570, 3, 2, 2, 5, N'เทคนิคการทดสอบและประกันคุณภาพ',       N'Testing techniques and QA',              N'ACTIVE', 0),
 (@catSe,     N'SE30101', N'สถาปัตยกรรมซอฟต์แวร์',               N'Software Architecture',                  2570, 3, 3, 0, 6, N'สถาปัตยกรรมแบบไมโครเซอร์วิสและอื่น ๆ',   N'Microservices and other architectures',  N'ACTIVE', 0),
 (@catSe,     N'SE30102', N'DevOps และการส่งมอบต่อเนื่อง',         N'DevOps and Continuous Delivery',         2570, 3, 2, 2, 5, N'CI/CD และการจัดการโครงสร้างพื้นฐาน',     N'CI/CD and infrastructure as code',       N'ACTIVE', 0),
 (@catSe,     N'SE30103', N'การจัดการโครงการซอฟต์แวร์',            N'Software Project Management',            2570, 3, 3, 0, 6, N'การวางแผนและควบคุมโครงการ',            N'Project planning and control',           N'ACTIVE', 0),
 -- บัณฑิตศึกษา
 (@catGrad,   N'CS80101', N'ระเบียบวิธีวิจัยขั้นสูงทางคอมพิวเตอร์',   N'Advanced Research Methodology in Computing', 2569, 3, 3, 0, 6, N'การออกแบบงานวิจัยระดับดุษฎีบัณฑิต', N'Doctoral research design',               N'ACTIVE', 0),
 (@catGrad,   N'CS80102', N'สัมมนาวิทยาการคอมพิวเตอร์ขั้นสูง',      N'Advanced Seminar in Computer Science',   2569, 1, 0, 2, 1, N'การนำเสนอบทความวิจัย',                 N'Research paper presentation',            N'ACTIVE', 0),
 (@catGrad,   N'CS89901', N'ดุษฎีนิพนธ์',                         N'Dissertation',                           2569, 48, 0, 0, 0, N'งานวิจัยระดับดุษฎีบัณฑิต',              N'Doctoral research',                      N'ACTIVE', 0),
 -- สื่อดิจิทัล (เลิกใช้)
 (@catDmt,    N'DM20101', N'การออกแบบกราฟิก',                   N'Graphic Design',                         2565, 3, 2, 2, 5, N'หลักการออกแบบกราฟิก',                 N'Principles of graphic design',           N'INACTIVE', 0),
 (@catDmt,    N'DM20102', N'การผลิตวิดีโอ',                       N'Video Production',                       2565, 3, 2, 2, 5, N'การถ่ายทำและตัดต่อวิดีโอ',               N'Video shooting and editing',             N'INACTIVE', 0),
 -- หลักสูตรระยะสั้น
 (@catDsai,   N'SC00103', N'หลักสูตรระยะสั้น: Power BI สำหรับธุรกิจ', N'Short Course: Power BI for Business', 2569, 0, 6, 12, 0, N'อบรมระยะสั้น 18 ชั่วโมง', N'18-hour short course', N'ACTIVE', 1),
 (@catSe,     N'SC00104', N'หลักสูตรระยะสั้น: Docker และ Kubernetes', N'Short Course: Docker and Kubernetes', 2569, 0, 10, 20, 0, N'อบรมระยะสั้น 30 ชั่วโมง', N'30-hour short course', N'ACTIVE', 1),
 (@catCS,     N'SC00105', N'หลักสูตรระยะสั้น: ความปลอดภัยเว็บแอปพลิเคชัน', N'Short Course: Web Application Security', 2569, 0, 8, 16, 0, N'อบรมระยะสั้น 24 ชั่วโมง', N'24-hour short course', N'ACTIVE', 1),
 -- รอขอรหัสวิชา
 (@catDsai,   NULL, N'ปัญญาประดิษฐ์เชิงสร้างสรรค์',   N'Generative AI',              NULL, 3, 2, 2, 5, N'รายวิชาใหม่ รอขอรหัสวิชา', N'New course awaiting code', N'ACTIVE', 0),
 (@catSe,     NULL, N'การพัฒนาซอฟต์แวร์ด้วย AI',     N'AI-Assisted Software Development', NULL, 3, 2, 2, 5, N'รายวิชาใหม่ รอขอรหัสวิชา', N'New course awaiting code', N'ACTIVE', 0),
 (@catStat,   NULL, N'สถิติเบย์',                    N'Bayesian Statistics',        NULL, 3, 3, 0, 6, N'รายวิชาใหม่ รอขอรหัสวิชา', N'New course awaiting code', N'ACTIVE', 0);

-- ตัวแปรรายวิชา (เดิม)
DECLARE @cEng int  = (SELECT course_id FROM Course WHERE course_code = N'GE10002');
DECLARE @cProg int = (SELECT course_id FROM Course WHERE course_code = N'CS20101');
DECLARE @cDs int   = (SELECT course_id FROM Course WHERE course_code = N'CS20102');
DECLARE @cOop int  = (SELECT course_id FROM Course WHERE course_code = N'CS20201');
DECLARE @cDb int   = (SELECT course_id FROM Course WHERE course_code = N'CS20202');
DECLARE @cAi int   = (SELECT course_id FROM Course WHERE course_code = N'CS30301');
DECLARE @cCal int  = (SELECT course_id FROM Course WHERE course_code = N'MA20101');
DECLARE @cLin int  = (SELECT course_id FROM Course WHERE course_code = N'MA20102');
DECLARE @cRes int  = (SELECT course_id FROM Course WHERE course_code = N'IT60101');
DECLARE @cThai int = (SELECT course_id FROM Course WHERE course_code = N'GE10001');
DECLARE @cScPy int = (SELECT course_id FROM Course WHERE course_code = N'SC00101');

-- ตัวแปรรายวิชา (ใหม่)
DECLARE @cAcEng int  = (SELECT course_id FROM Course WHERE course_code = N'GE10003');
DECLARE @cChi int    = (SELECT course_id FROM Course WHERE course_code = N'GE10004');
DECLARE @cSci int    = (SELECT course_id FROM Course WHERE course_code = N'GE20001');
DECLARE @cDigi int   = (SELECT course_id FROM Course WHERE course_code = N'GE20002');
DECLARE @cMathLife int = (SELECT course_id FROM Course WHERE course_code = N'GE20003');
DECLARE @cCitizen int = (SELECT course_id FROM Course WHERE course_code = N'GE30001');
DECLARE @cRoyal int  = (SELECT course_id FROM Course WHERE course_code = N'GE30002');
DECLARE @cOs int     = (SELECT course_id FROM Course WHERE course_code = N'CS20301');
DECLARE @cNet int    = (SELECT course_id FROM Course WHERE course_code = N'CS20302');
DECLARE @cMl int     = (SELECT course_id FROM Course WHERE course_code = N'CS30302');
DECLARE @cSec int    = (SELECT course_id FROM Course WHERE course_code = N'CS30303');
DECLARE @cMob int    = (SELECT course_id FROM Course WHERE course_code = N'CS30304');
DECLARE @cProj1 int  = (SELECT course_id FROM Course WHERE course_code = N'CS40101');
DECLARE @cProj2 int  = (SELECT course_id FROM Course WHERE course_code = N'CS40102');
DECLARE @cTrain int  = (SELECT course_id FROM Course WHERE course_code = N'CS40902');
DECLARE @cWeb int    = (SELECT course_id FROM Course WHERE course_code = N'IT20101');
DECLARE @cNetAdm int = (SELECT course_id FROM Course WHERE course_code = N'IT20102');
DECLARE @cItSem int  = (SELECT course_id FROM Course WHERE course_code = N'IT60102');
DECLARE @cCloud int  = (SELECT course_id FROM Course WHERE course_code = N'IT60103');
DECLARE @cCal2 int   = (SELECT course_id FROM Course WHERE course_code = N'MA20103');
DECLARE @cDisc int   = (SELECT course_id FROM Course WHERE course_code = N'MA20201');
DECLARE @cStat int   = (SELECT course_id FROM Course WHERE course_code = N'ST20101');
DECLARE @cProb int   = (SELECT course_id FROM Course WHERE course_code = N'ST20102');
DECLARE @cReg int    = (SELECT course_id FROM Course WHERE course_code = N'ST20201');
DECLARE @cDoe int    = (SELECT course_id FROM Course WHERE course_code = N'ST20202');
DECLARE @cSamp int   = (SELECT course_id FROM Course WHERE course_code = N'ST30101');
DECLARE @cPyDs int   = (SELECT course_id FROM Course WHERE course_code = N'DS20101');
DECLARE @cViz int    = (SELECT course_id FROM Course WHERE course_code = N'DS20102');
DECLARE @cDl int     = (SELECT course_id FROM Course WHERE course_code = N'DS30101');
DECLARE @cBig int    = (SELECT course_id FROM Course WHERE course_code = N'DS30102');
DECLARE @cCv int     = (SELECT course_id FROM Course WHERE course_code = N'DS30103');
DECLARE @cAiEth int  = (SELECT course_id FROM Course WHERE course_code = N'DS30104');
DECLARE @cDsCoop int = (SELECT course_id FROM Course WHERE course_code = N'DS40901');
DECLARE @cSwProc int = (SELECT course_id FROM Course WHERE course_code = N'SE20101');
DECLARE @cOoad int   = (SELECT course_id FROM Course WHERE course_code = N'SE20102');
DECLARE @cTest int   = (SELECT course_id FROM Course WHERE course_code = N'SE20201');
DECLARE @cArch int   = (SELECT course_id FROM Course WHERE course_code = N'SE30101');
DECLARE @cDevOps int = (SELECT course_id FROM Course WHERE course_code = N'SE30102');
DECLARE @cPm int     = (SELECT course_id FROM Course WHERE course_code = N'SE30103');
DECLARE @cAdvRes int = (SELECT course_id FROM Course WHERE course_code = N'CS80101');
DECLARE @cAdvSem int = (SELECT course_id FROM Course WHERE course_code = N'CS80102');
DECLARE @cDiss int   = (SELECT course_id FROM Course WHERE course_code = N'CS89901');
DECLARE @cScBi int   = (SELECT course_id FROM Course WHERE course_code = N'SC00103');
DECLARE @cScK8s int  = (SELECT course_id FROM Course WHERE course_code = N'SC00104');
DECLARE @cScSec int  = (SELECT course_id FROM Course WHERE course_code = N'SC00105');
DECLARE @cGenAi int  = (SELECT course_id FROM Course WHERE course_code IS NULL AND course_name_en = N'Generative AI');
DECLARE @cAiDev int  = (SELECT course_id FROM Course WHERE course_code IS NULL AND course_name_en = N'AI-Assisted Software Development');
DECLARE @cBayes int  = (SELECT course_id FROM Course WHERE course_code IS NULL AND course_name_en = N'Bayesian Statistics');

-- ---------------------------------------------------------------- กลุ่มองค์ประกอบเพิ่ม (ComponentGroup)
-- เติมกลุ่มให้สาขา CS ปี 69 / MATH / ป.โท IT (ต่อจาก sort_order เดิม)
INSERT INTO ComponentGroup (major_id, group_type_id, min_credits, sort_order) VALUES
 (@mjNewCS,   @gtSci,  6, 5),
 (@mjNewCS,   @gtPrac, 3, 6),
 (@mjMath,    @gtReq,  6, 2),
 (@mjMath,    @gtLang, 3, 3),
 (@mjMscIT,   @gtElec, 3, 2),
 -- IT ปี 69
 (@mjNewIT,   @gtLang, 6, 1),
 (@mjNewIT,   @gtCore, 6, 2),
 (@mjNewIT,   @gtReq,  9, 3),
 (@mjNewIT,   @gtFree, 6, 4),
 -- DSAI
 (@mjDsai,    @gtLang, 6, 1),
 (@mjDsai,    @gtSci,  6, 2),
 (@mjDsai,    @gtCore, 6, 3),
 (@mjDsai,    @gtReq,  12, 4),
 (@mjDsai,    @gtElec, 6, 5),
 (@mjDsai,    @gtPrac, 6, 6),
 (@mjDsai,    @gtFree, 6, 7),
 -- SE
 (@mjSe,      @gtLang, 6, 1),
 (@mjSe,      @gtHum,  3, 2),
 (@mjSe,      @gtCore, 9, 3),
 (@mjSe,      @gtReq,  12, 4),
 (@mjSe,      @gtElec, 3, 5),
 (@mjSe,      @gtFree, 6, 6),
 -- ป.เอก CS
 (@mjPhd,     @gtReq,  4, 1),
 (@mjPhd,     @gtCore, 48, 2),
 -- STAT เดิม / ใหม่
 (@mjStatOld, @gtLang, 3, 1),
 (@mjStatOld, @gtReq,  6, 2),
 (@mjStatNew, @gtLang, 3, 1),
 (@mjStatNew, @gtCore, 6, 2),
 (@mjStatNew, @gtReq,  9, 3),
 (@mjStatNew, @gtElec, 3, 4);

DECLARE @gCsSci int   = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjNewCS AND sort_order = 5);
DECLARE @gCsPrac int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjNewCS AND sort_order = 6);
DECLARE @gCsElec int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjNewCS AND sort_order = 3);
DECLARE @gMathReq int = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjMath AND sort_order = 2);
DECLARE @gMathLang int = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjMath AND sort_order = 3);
DECLARE @gMscElec int = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjMscIT AND sort_order = 2);
DECLARE @gMscReq int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjMscIT AND sort_order = 1);
DECLARE @gItLang int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjNewIT AND sort_order = 1);
DECLARE @gItCore int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjNewIT AND sort_order = 2);
DECLARE @gItReq int   = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjNewIT AND sort_order = 3);
DECLARE @gDsLang int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjDsai AND sort_order = 1);
DECLARE @gDsSci int   = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjDsai AND sort_order = 2);
DECLARE @gDsCore int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjDsai AND sort_order = 3);
DECLARE @gDsReq int   = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjDsai AND sort_order = 4);
DECLARE @gDsElec int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjDsai AND sort_order = 5);
DECLARE @gDsPrac int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjDsai AND sort_order = 6);
DECLARE @gSeLang int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjSe AND sort_order = 1);
DECLARE @gSeHum int   = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjSe AND sort_order = 2);
DECLARE @gSeCore int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjSe AND sort_order = 3);
DECLARE @gSeReq int   = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjSe AND sort_order = 4);
DECLARE @gSeElec int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjSe AND sort_order = 5);
DECLARE @gPhdReq int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjPhd AND sort_order = 1);
DECLARE @gPhdDiss int = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjPhd AND sort_order = 2);
DECLARE @gStOldLang int = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjStatOld AND sort_order = 1);
DECLARE @gStOldReq int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjStatOld AND sort_order = 2);
DECLARE @gStLang int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjStatNew AND sort_order = 1);
DECLARE @gStCore int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjStatNew AND sort_order = 2);
DECLARE @gStReq int   = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjStatNew AND sort_order = 3);
DECLARE @gStElec int  = (SELECT component_group_id FROM ComponentGroup WHERE major_id = @mjStatNew AND sort_order = 4);

-- ---------------------------------------------------------------- รายวิชาในกลุ่ม (ComponentCourse)
INSERT INTO ComponentCourse (component_group_id, course_id) VALUES
 (@gCsSci, @cSci), (@gCsSci, @cDigi),
 (@gCsPrac, @cTrain),
 (@gCsElec, @cMl), (@gCsElec, @cSec), (@gCsElec, @cMob),
 (@gMathReq, @cCal2), (@gMathReq, @cDisc),
 (@gMathLang, @cEng),
 (@gMscReq, @cItSem),
 (@gMscElec, @cCloud),
 (@gItLang, @cEng), (@gItLang, @cAcEng),
 (@gItCore, @cProg), (@gItCore, @cDisc),
 (@gItReq, @cWeb), (@gItReq, @cNetAdm), (@gItReq, @cDb),
 (@gDsLang, @cEng), (@gDsLang, @cAcEng),
 (@gDsSci, @cDigi), (@gDsSci, @cStat),
 (@gDsCore, @cPyDs), (@gDsCore, @cLin),
 (@gDsReq, @cViz), (@gDsReq, @cMl), (@gDsReq, @cDl), (@gDsReq, @cBig),
 (@gDsElec, @cCv), (@gDsElec, @cAiEth),
 (@gDsPrac, @cDsCoop),
 (@gSeLang, @cEng), (@gSeLang, @cChi),
 (@gSeHum, @cCitizen),
 (@gSeCore, @cProg), (@gSeCore, @cDs), (@gSeCore, @cDisc),
 (@gSeReq, @cSwProc), (@gSeReq, @cOoad), (@gSeReq, @cTest), (@gSeReq, @cArch),
 (@gSeElec, @cDevOps), (@gSeElec, @cPm),
 (@gPhdReq, @cAdvRes), (@gPhdReq, @cAdvSem),
 (@gPhdDiss, @cDiss),
 (@gStOldLang, @cThai),
 (@gStOldReq, @cStat), (@gStOldReq, @cProb),
 (@gStLang, @cEng),
 (@gStCore, @cStat), (@gStCore, @cProb),
 (@gStReq, @cReg), (@gStReq, @cDoe), (@gStReq, @cSamp),
 (@gStElec, @cViz);

-- ---------------------------------------------------------------- คำขอรหัสวิชาเพิ่ม (CourseCodeRequests)
INSERT INTO CourseCodeRequests (course_id, requester_unit, request_date, source_detail, status, remark) VALUES
 (@cGenAi, N'สาขาวิชาวิทยาการข้อมูลและปัญญาประดิษฐ์', '2026-11-02', N'มติที่ประชุมกรรมการหลักสูตร ครั้งที่ 7/2569', N'ACTIVE', N'รอสำนักส่งเสริมวิชาการออกรหัส'),
 (@cAiDev, N'สาขาวิชาวิศวกรรมซอฟต์แวร์',              '2026-11-20', N'ร่างหลักสูตร พ.ศ. 2570',                   N'ACTIVE', N'อยู่ระหว่างพิจารณา'),
 (@cBayes, N'สาขาวิชาสถิติประยุกต์',                  '2026-09-14', N'ข้อเสนอแนะจากผู้ทรงคุณวุฒิภายนอก',          N'ACTIVE', NULL),
 (@cDevOps, N'สาขาวิชาวิศวกรรมซอฟต์แวร์',             '2026-03-10', N'หลักสูตรใหม่ พ.ศ. 2570',                   N'ACTIVE', N'ได้รับรหัสแล้ว'),
 (@cDl,    N'สาขาวิชาวิทยาการข้อมูลและปัญญาประดิษฐ์', '2025-10-01', N'หลักสูตรใหม่ พ.ศ. 2569',                   N'ACTIVE', N'ได้รับรหัสแล้ว'),
 (@cScBi,  N'ศูนย์บริการวิชาการ',                     '2026-05-15', N'โครงการอบรมระยะสั้น ปี 2569',              N'ACTIVE', N'ได้รับรหัสแล้ว');

-- ---------------------------------------------------------------- เทียบโอนหลักสูตรเพิ่ม (CurriculumTransfer + CurriculumTransferCourse)
INSERT INTO CurriculumTransfer (old_curriculum_id, new_curriculum_id, status) VALUES
 (@curStatOld, @curStatNew, N'ACTIVE');
DECLARE @trStat int = SCOPE_IDENTITY();
DECLARE @trCs int = (SELECT curriculum_transfer_id FROM CurriculumTransfer WHERE old_curriculum_id = @curOld AND new_curriculum_id = @curNew);

INSERT INTO CurriculumTransferCourse (curriculum_transfer_id, old_course_id, new_course_id, note) VALUES
 (@trStat, @cThai, @cEng, N'เทียบรายวิชาภาษาในหมวดศึกษาทั่วไป'),
 (@trStat, @cStat, @cReg, N'เนื้อหาต่อเนื่องกัน เทียบได้ตามมติกรรมการ'),
 (@trStat, @cProb, @cDoe, N'เทียบแทนกันได้');
IF @trCs IS NOT NULL
    INSERT INTO CurriculumTransferCourse (curriculum_transfer_id, old_course_id, new_course_id, note)
    SELECT v.t, v.o, v.n, v.note FROM (VALUES
        (@trCs, @cThai, @cEng, N'เทียบรายวิชาภาษาในหมวดศึกษาทั่วไป'),
        (@trCs, @cProg, @cOop, N'เนื้อหาครอบคลุมกันมากกว่า 75%'),
        (@trCs, @cDs,   @cDb,  N'เทียบแทนกันได้ตามมติกรรมการ'),
        (@trCs, @cMathLife, @cDigi, N'เทียบรายวิชาศึกษาทั่วไปกลุ่มวิทยาศาสตร์')
    ) v(t, o, n, note)
    WHERE NOT EXISTS (SELECT 1 FROM CurriculumTransferCourse x
                      WHERE x.curriculum_transfer_id = v.t AND x.old_course_id = v.o AND x.new_course_id = v.n);

-- ---------------------------------------------------------------- เทียบโอนหลักสูตรระยะสั้นเพิ่ม (ShortCourseTransfer)
INSERT INTO ShortCourseTransfer (source_course_id, component_group_id, target_course_id, transfer_credits, status) VALUES
 (@cScBi,  @gDsReq,  @cViz,    3, N'ACTIVE'),
 (@cScK8s, @gSeElec, @cDevOps, 3, N'ACTIVE'),
 (@cScSec, @gCsElec, @cSec,    3, N'ACTIVE'),
 (@cScPy,  @gDsCore, @cPyDs,   3, N'INACTIVE');

-- ---------------------------------------------------------------- อาจารย์เพิ่ม (Lecturer)
INSERT INTO Lecturer (prefix_th, lecturer_name_th, lecturer_name_en, position, academic_rank, email, phone, status) VALUES
 (N'ดร.',    N'กมลวรรณ ศรีสุข',     N'Kamonwan Srisuk',      N'ประธานหลักสูตร', N'ผู้ช่วยศาสตราจารย์', N'kamonwan.s@example.ac.th',  N'081-000-0005', N'ACTIVE'),
 (N'ดร.',    N'ธนพล วงศ์ใหญ่',       N'Thanaphon Wongyai',    N'อาจารย์',       N'อาจารย์',            N'thanaphon.w@example.ac.th', N'081-000-0006', N'ACTIVE'),
 (N'นาง',    N'พิมพ์ชนก แสงทอง',      N'Pimchanok Saengthong', N'อาจารย์',       N'ผู้ช่วยศาสตราจารย์', N'pimchanok.s@example.ac.th', N'081-000-0007', N'ACTIVE'),
 (N'ดร.',    N'อนุชา มั่นคง',         N'Anucha Mankong',       N'ประธานหลักสูตร', N'รองศาสตราจารย์',     N'anucha.m@example.ac.th',    N'081-000-0008', N'ACTIVE'),
 (N'นาย',    N'ณัฐวุฒิ ทองคำ',        N'Nattawut Thongkham',   N'อาจารย์',       N'อาจารย์',            N'nattawut.t@example.ac.th',  N'081-000-0009', N'ACTIVE'),
 (N'ศ.ดร.',  N'วรรณา พัฒนกุล',       N'Wanna Phattanakul',    N'ประธานหลักสูตร', N'ศาสตราจารย์',        N'wanna.p@example.ac.th',     N'081-000-0010', N'ACTIVE'),
 (N'ดร.',    N'สุรเชษฐ์ เพชรรัตน์',    N'Surachet Phetrat',     N'อาจารย์',       N'ผู้ช่วยศาสตราจารย์', N'surachet.p@example.ac.th',  N'081-000-0011', N'ACTIVE'),
 (N'นางสาว', N'ชนิดา บุญมา',          N'Chanida Boonma',       N'อาจารย์',       N'อาจารย์',            N'chanida.b@example.ac.th',   N'081-000-0012', N'ACTIVE'),
 (N'ดร.',    N'ปิยะพงษ์ ศรีวงศ์',      N'Piyapong Sriwong',     N'ประธานหลักสูตร', N'ผู้ช่วยศาสตราจารย์', N'piyapong.s@example.ac.th',  N'081-000-0013', N'ACTIVE'),
 (N'นาย',    N'เกียรติศักดิ์ ใจงาม',    N'Kiattisak Jaingam',    N'อาจารย์',       N'อาจารย์',            N'kiattisak.j@example.ac.th', N'081-000-0014', N'INACTIVE');

DECLARE @l5 int  = (SELECT lecturer_id FROM Lecturer WHERE lecturer_name_en = N'Kamonwan Srisuk');
DECLARE @l6 int  = (SELECT lecturer_id FROM Lecturer WHERE lecturer_name_en = N'Thanaphon Wongyai');
DECLARE @l7 int  = (SELECT lecturer_id FROM Lecturer WHERE lecturer_name_en = N'Pimchanok Saengthong');
DECLARE @l8 int  = (SELECT lecturer_id FROM Lecturer WHERE lecturer_name_en = N'Anucha Mankong');
DECLARE @l9 int  = (SELECT lecturer_id FROM Lecturer WHERE lecturer_name_en = N'Nattawut Thongkham');
DECLARE @l10 int = (SELECT lecturer_id FROM Lecturer WHERE lecturer_name_en = N'Wanna Phattanakul');
DECLARE @l11 int = (SELECT lecturer_id FROM Lecturer WHERE lecturer_name_en = N'Surachet Phetrat');
DECLARE @l12 int = (SELECT lecturer_id FROM Lecturer WHERE lecturer_name_en = N'Chanida Boonma');
DECLARE @l13 int = (SELECT lecturer_id FROM Lecturer WHERE lecturer_name_en = N'Piyapong Sriwong');
DECLARE @l14 int = (SELECT lecturer_id FROM Lecturer WHERE lecturer_name_en = N'Kiattisak Jaingam');
DECLARE @l1 int  = (SELECT lecturer_id FROM Lecturer WHERE lecturer_name_en = N'Somchai Jaidee');
DECLARE @l3 int  = (SELECT lecturer_id FROM Lecturer WHERE lecturer_name_en = N'Wichai Kamnuan');

-- ---------------------------------------------------------------- คุณวุฒิอาจารย์เพิ่ม (LecturerQualification)
INSERT INTO LecturerQualification (lecturer_id, degree_level, degree_name_th, degree_name_en, major_field_th, major_field_en,
    university_name_th, university_name_en, graduation_year, remark) VALUES
 (@l5,  'DOCTORATE', N'ปรัชญาดุษฎีบัณฑิต',   N'Doctor of Philosophy', N'วิทยาการข้อมูล',        N'Data Science',           N'สถาบันเทคโนโลยีพระจอมเกล้าเจ้าคุณทหารลาดกระบัง', N'King Mongkut''s Institute of Technology Ladkrabang', 2561, NULL),
 (@l5,  'MASTER',    N'วิทยาศาสตรมหาบัณฑิต', N'Master of Science',    N'วิทยาการคอมพิวเตอร์',   N'Computer Science',       N'มหาวิทยาลัยเชียงใหม่',      N'Chiang Mai University',          2555, NULL),
 (@l6,  'DOCTORATE', N'ปรัชญาดุษฎีบัณฑิต',   N'Doctor of Philosophy', N'ปัญญาประดิษฐ์',          N'Artificial Intelligence', N'มหาวิทยาลัยเทคโนโลยีพระจอมเกล้าธนบุรี', N'King Mongkut''s University of Technology Thonburi', 2564, NULL),
 (@l7,  'MASTER',    N'วิทยาศาสตรมหาบัณฑิต', N'Master of Science',    N'สถิติ',                 N'Statistics',             N'มหาวิทยาลัยธรรมศาสตร์',     N'Thammasat University',           2553, NULL),
 (@l8,  'DOCTORATE', N'ปรัชญาดุษฎีบัณฑิต',   N'Doctor of Philosophy', N'วิศวกรรมซอฟต์แวร์',     N'Software Engineering',   N'มหาวิทยาลัยขอนแก่น',        N'Khon Kaen University',           2557, NULL),
 (@l8,  'MASTER',    N'วิศวกรรมศาสตรมหาบัณฑิต', N'Master of Engineering', N'วิศวกรรมคอมพิวเตอร์', N'Computer Engineering',  N'มหาวิทยาลัยเกษตรศาสตร์',    N'Kasetsart University',           2551, NULL),
 (@l9,  'MASTER',    N'วิทยาศาสตรมหาบัณฑิต', N'Master of Science',    N'เทคโนโลยีสารสนเทศ',     N'Information Technology', N'มหาวิทยาลัยมหิดล',          N'Mahidol University',             2563, NULL),
 (@l10, 'DOCTORATE', N'ปรัชญาดุษฎีบัณฑิต',   N'Doctor of Philosophy', N'วิทยาการคอมพิวเตอร์',   N'Computer Science',       N'มหาวิทยาลัยเทคโนโลยีแห่งเอเชีย (สมมติ)', N'Asian Institute of Technology', 2545, NULL),
 (@l11, 'DOCTORATE', N'ปรัชญาดุษฎีบัณฑิต',   N'Doctor of Philosophy', N'สถิติประยุกต์',          N'Applied Statistics',     N'สถาบันบัณฑิตพัฒนบริหารศาสตร์', N'National Institute of Development Administration', 2559, NULL),
 (@l12, 'MASTER',    N'วิทยาศาสตรมหาบัณฑิต', N'Master of Science',    N'วิทยาการคอมพิวเตอร์',   N'Computer Science',       N'มหาวิทยาลัยศิลปากร',        N'Silpakorn University',           2565, NULL),
 (@l13, 'DOCTORATE', N'ปรัชญาดุษฎีบัณฑิต',   N'Doctor of Philosophy', N'คณิตศาสตร์',            N'Mathematics',            N'มหาวิทยาลัยนเรศวร',         N'Naresuan University',            2560, NULL),
 (@l14, 'BACHELOR',  N'วิทยาศาสตรบัณฑิต',    N'Bachelor of Science',  N'เทคโนโลยีสื่อดิจิทัล',    N'Digital Media Technology', N'มหาวิทยาลัยราชภัฏกาญจนบุรี', N'Kanchanaburi Rajabhat University', 2560, N'ลาศึกษาต่อ');

-- ---------------------------------------------------------------- บทบาทอาจารย์ในสาขาเพิ่ม (LecturerMajorRole)
INSERT INTO LecturerMajorRole (lecturer_id, major_id, role_type, start_date, remark, sort_order) VALUES
 (@l5,  @mjDsai,    N'อาจารย์ผู้รับผิดชอบหลักสูตร', '2026-06-01', N'ประธานหลักสูตร', 1),
 (@l6,  @mjDsai,    N'อาจารย์ผู้รับผิดชอบหลักสูตร', '2026-06-01', NULL,             2),
 (@l12, @mjDsai,    N'อาจารย์ประจำหลักสูตร',      '2026-06-01', NULL,             3),
 (@l8,  @mjSe,      N'อาจารย์ผู้รับผิดชอบหลักสูตร', '2027-06-01', N'ประธานหลักสูตร', 1),
 (@l9,  @mjSe,      N'อาจารย์ประจำหลักสูตร',      '2027-06-01', NULL,             2),
 (@l10, @mjPhd,     N'อาจารย์ผู้รับผิดชอบหลักสูตร', '2026-06-01', N'ประธานหลักสูตร', 1),
 (@l1,  @mjPhd,     N'อาจารย์ผู้รับผิดชอบหลักสูตร', '2026-06-01', NULL,             2),
 (@l11, @mjStatNew, N'อาจารย์ผู้รับผิดชอบหลักสูตร', '2026-06-01', N'ประธานหลักสูตร', 1),
 (@l7,  @mjStatNew, N'อาจารย์ประจำหลักสูตร',      '2026-06-01', NULL,             2),
 (@l7,  @mjStatOld, N'อาจารย์ผู้รับผิดชอบหลักสูตร', '2022-06-01', N'หลักสูตรเดิม',   1),
 (@l13, @mjMath,    N'อาจารย์ประจำหลักสูตร',      '2026-06-01', NULL,             2),
 (@l9,  @mjNewIT,   N'อาจารย์ผู้รับผิดชอบหลักสูตร', '2026-06-01', NULL,             1),
 (@l12, @mjNewCS,   N'อาจารย์ผู้สอน',             '2026-06-01', NULL,             4),
 (@l3,  @mjStatNew, N'อาจารย์ผู้สอน',             '2026-06-01', NULL,             3);

COMMIT TRANSACTION;
PRINT N'เพิ่มข้อมูลชุดเพิ่มเติมเรียบร้อย';
