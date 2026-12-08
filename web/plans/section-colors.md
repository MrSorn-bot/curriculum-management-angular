# Plan: สีประจำแต่ละระบบ (ทั้งฝั่ง user และเจ้าหน้าที่)

## เป้าหมาย

ตอนนี้ทุกหน้าใช้สีน้ำเงิน (brand) สีเดียว ให้แต่ละระบบมีสีประจำ เพื่อให้รู้ทันทีว่าอยู่หน้าไหน
ระบบเดียวกันใช้สีเดียวกันทั้งหน้า browse (user) และหน้าจัดการ (เจ้าหน้าที่) ผู้ใช้เลือกแบบนี้แล้ว

## ตารางสี

| ระบบ                     | URL (จัดการ / browse)                                                                         | สี               |
| ------------------------ | -------------------------------------------------------------------------------------------- | --------------- |
| ภาพรวม                   | `/dashboard`, `/browse` (หน้าแรก), `/profile`                                                 | indigo (คราม)   |
| หลักสูตร                   | `/curriculums`, `/majors`, `/component-groups`, `/component-courses` / `/browse/curriculums` | blue (น้ำเงิน)    |
| รายวิชา                   | `/courses`, `/course-code-requests`, `/similarity-check` / `/browse/courses`                 | teal (เขียวอมฟ้า) |
| หลักสูตรระยะสั้น / คลังหน่วยกิต | `/short-course-transfers` / `/browse/short-courses`                                          | green (เขียว)    |
| เทียบหลักสูตร               | `/curriculum-transfers` / `/browse/course-comparisons`                                       | amber (ส้ม)      |
| อาจารย์                   | `/lecturers/...` / `/browse/lecturers`                                                       | purple (ม่วง)    |
| ข้อมูลตั้งต้น                 | `/major-masters`, `/component-types`, `/group-types`                                         | rose (ชมพูแดง)   |
| ผู้ดูแลระบบ                 | `/admin/...`                                                                                 | slate (เทา)     |

## วิธีทำ (กลไกจุดเดียว ไม่ไล่แก้ทีละหน้า)

1. `core/utils/sections.ts` (ใหม่): ตาราง prefix ของ URL → ชื่อระบบ + `sectionForUrl(url)`
2. `layouts/main-layout.*` และ `layouts/user-layout.*`: ใส่ `[attr.data-section]` บน `<main>` จาก URL ปัจจุบัน
   และเมนูที่ active ใช้สีของระบบนั้น
3. `src/styles.css`:
   - เพิ่ม token `--color-section-50 … -900` ใน `@theme` (ค่า default = brand) แล้ว override ด้วย
     `[data-section='course'] { … }` ตามตาราง
   - ปรับ class กลางให้ใช้สี section: `.page-title` (แถบสีด้านซ้าย), `.table thead th` (หัวตาราง),
     `.card` (ขอบบนสี), `.btn-primary` / `.btn-secondary` / `.btn-ghost`, ลิงก์/ตัวเลขที่ใช้ `text-brand-*`
   - ปุ่มทึบใช้เฉด 700 (ข้อความขาว) เพื่อให้ contrast ผ่าน WCAG AA ทุกสี รวมถึงส้ม
4. ไม่แตะสีที่มีความหมาย: badge สถานะ (เขียว/เทา/แดง), ปุ่มลบ (แดง), ข้อความ error, สีกราฟ/องค์ประกอบหลักสูตร (accent-1..5)

## ไฟล์

- ใหม่: `src/app/core/utils/sections.ts`
- แก้: `src/styles.css`, `src/app/layouts/main-layout.ts/.html`, `src/app/layouts/user-layout.ts/.html`
- หน้าฟีเจอร์ไม่ต้องแก้ ถ้าเจอหน้าที่ hard-code `brand-*` จนสีไม่เปลี่ยน จะแก้เป็น `section-*` เฉพาะจุดนั้น

## QA Scenarios

1. เปิด `/courses` → หัวข้อ หัวตาราง ปุ่มหลัก เป็นสีเขียวอมฟ้า; เปิด `/browse/courses` → สีเดียวกัน
2. เปิด `/curriculum-transfers/1` (หน้า detail) → สีส้ม เหมือนหน้า list
3. เปลี่ยนเมนูไปมา → สีเปลี่ยนตามทันทีโดยไม่ต้อง refresh, เมนูที่ active ใน sidebar เป็นสีของระบบนั้น
4. ปุ่ม primary ทุกสีอ่านออก (contrast ≥ 4.5:1), badge สถานะและปุ่มลบยังเป็นสีเดิม
5. หน้าที่ไม่อยู่ในตาราง (เช่น `/login`) → ใช้สีน้ำเงินเดิม
6. มือถือ: เมนู browse แบบ mobile ใช้สี active ตามระบบเหมือน desktop
