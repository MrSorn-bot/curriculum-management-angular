# การปรับระบบเอกสารแนบ

ปรับ Backend และ Vue ตามขอบเขตใหม่ของระบบ ดังนี้

## 1. วิชาเอก / สาขา (Major)

- เปลี่ยน **แนวทางอาชีพ** จากข้อความเป็นไฟล์ PDF แนบ
- เพิ่มไฟล์ **มคอ.2** สำหรับแต่ละวิชาเอก / สาขา
- รองรับมากกว่า 1 ไฟล์ต่อประเภท
- เก็บ path หลายไฟล์ใน field เดียวโดยคั่นด้วย `|`
- field ในตาราง `Major`
  - `career_file_paths` (`nvarchar(max)`)
  - `tqf2_file_paths` (`nvarchar(max)`)
- ไฟล์จริงเก็บใน
  - `wwwroot/uploads/majors/career`
  - `wwwroot/uploads/majors/tqf2`

## 2. การเทียบหลักสูตรเก่า-ใหม่

- เปลี่ยนจากการจับคู่รายวิชาเก่า/ใหม่ เป็นการเลือก **หลักสูตรเก่า + หลักสูตรใหม่ + แนบเอกสาร PDF**
- ยกเลิก `CourseTransfer` และหน้า/API จับคู่รายวิชาเดิม
- `CurriculumTransfer` ใช้ field
  - `old_curriculum_id`
  - `new_curriculum_id`
  - `comparison_file_paths` (`nvarchar(max)`)
  - `status`
- รองรับหลาย PDF โดยคั่น path ด้วย `|`
- ไฟล์จริงเก็บใน `wwwroot/uploads/curriculum-comparisons`

## 3. File upload

เพิ่ม service กลางสำหรับ Upload/Delete ไฟล์ โดยเก็บไฟล์จริงใน `wwwroot` และเก็บเฉพาะ path ในฐานข้อมูล

- รองรับเฉพาะ `.pdf`
- จำกัดขนาดไม่เกิน 50 MB ต่อไฟล์
- ชื่อไฟล์จริงใช้ GUID นำหน้าเพื่อป้องกันชื่อซ้ำ
- มีการตรวจ path เพื่อป้องกัน path traversal

## 4. Free Elective และ minCredits

คง logic เดิมที่ตกลงไว้

- `IsFreeElective = true` ยังจัดการกลุ่มวิชาและกำหนด `minCredits` ได้
- ห้ามกำหนดรายวิชาล่วงหน้าในหมวดวิชาเลือกเสรีทั้ง Frontend และ Backend
- `minCredits` คือ **หน่วยกิตขั้นต่ำที่ต้องเรียนจากกลุ่ม** ไม่ใช่เพดานรวมของหน่วยกิตรายวิชา

## 5. Database ใหม่

เนื่องจากฐานข้อมูลเดิมถูกลบแล้ว จึงปรับ `inits` migration และ ModelSnapshot ให้เป็น schema ใหม่โดยตรง

จากโฟลเดอร์ Backend ให้รัน:

```bash
dotnet ef database update
```

จากนั้นจึงรัน Backend ตามปกติ

## 6. Frontend

หลังแตกไฟล์ หากไม่มี `node_modules` ให้รัน:

```bash
npm install
npm run dev
```

Vite proxy รองรับทั้ง `/api` และ `/uploads` จึงสามารถเปิดไฟล์ที่ Backend เก็บใน `wwwroot/uploads` ได้ระหว่างพัฒนา

## 7. PDF report

- แก้ Preview/Print ให้เปิดหน้าต่างก่อนรอ API เพื่อลดปัญหา browser block pop-up
- Download จะดาวน์โหลดตรงโดยไม่เปิดแท็บว่าง
- Backend เดิมมี fallback หา Sarabun font จาก `wwwroot/fonts` ทั้งตอน run และ publish อยู่แล้ว

## 8. Seed ข้อมูลหลักสูตร

แนบ `KRU_BSc_2569_full_seed.sql` รุ่นที่ปรับให้เข้ากับ schema ใหม่แล้ว

ลำดับสำหรับฐานข้อมูลใหม่:

```bash
dotnet ef database update
```

จากนั้นเปิด SSMS และรัน `KRU_BSc_2569_full_seed.sql`
