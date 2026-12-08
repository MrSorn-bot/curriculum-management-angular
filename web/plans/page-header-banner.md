# Plan: แถบหัวหน้าสีทึบตามสีประจำระบบ (page header banner)

## เป้าหมาย

ส่วนหัวของแต่ละหน้า (eyebrow + ชื่อหน้า + คำอธิบาย + ปุ่มด้านขวา) เป็นแถบสีทึบตามสีประจำระบบ
(`brand-700` ซึ่งเปลี่ยนตาม `data-section` อยู่แล้ว ดู `plans/section-colors.md`)
เพื่อเป็นจุดแรกที่สายตามอง และบอกได้ทันทีว่าอยู่ระบบไหน

## สิ่งที่ตัดสินใจ (และเหตุผล)

- **ทำสีทึบที่แถบหัวหน้า ไม่ทำที่ช่องค้นหา**: ทำแค่จุดเดียวต่อหน้า ถ้าทั้งแถบหัวและช่องค้นหาเป็นสีทึบ
  สองก้อนจะแย่งความสนใจกัน และฟอร์มค้นหาหลายช่อง (label + select) บนพื้นเข้มอ่านยากกว่าบนพื้นขาว
  ช่องค้นหาจึงยังเป็นการ์ดขาวที่อยู่ใต้แถบทันที (มีแถบสีด้านบนของการ์ดอยู่แล้ว)
- **ไม่แตะหน้าแรกฝั่งผู้ใช้ (`/browse`)**: มี hero สีทึบพร้อมช่องค้นหาอยู่แล้ว ซึ่งเป็นต้นแบบของงานนี้
- **ไม่แตะหน้า login / register**: ยังไม่ได้อยู่ในระบบใด และใช้การ์ดกลางจออยู่แล้ว
- **สีพื้น `brand-700`**: ข้อความขาวหรือ `brand-50` บนพื้นนี้ได้ contrast ≥ 4.7:1 ทุกสีระบบ
  (วัดจากค่า oklch จริงของ Tailwind 4: เขียว/ส้มต่ำสุด 4.72, คราม/เทาสูงสุด 7–10) ผ่าน WCAG AA
- **breadcrumb อยู่นอกแถบ** (เหนือแถบ) เหมือนเดิม

## วิธีทำ

1. `src/styles.css` (ทำแล้ว):
   - `.page-header`: `rounded-xl bg-brand-700 p-5 sm:p-6 text-white shadow-sm`
   - ในแถบ: `.page-title` ขาว ไม่มีเส้นซ้าย, `.page-subtitle` / `.page-eyebrow` เป็น `brand-50`
   - ปุ่มในแถบ: `btn-primary` = พื้นขาว ตัวอักษรสีระบบ, `btn-secondary` = ขอบขาว พื้นโปร่ง
     (hover เข้มขึ้นเป็น `brand-800` เพื่อไม่ให้ contrast ตก)
   - focus ring ในแถบเป็นสีขาว (ring น้ำเงินเดิมจะมองไม่เห็นบนพื้นสี)
   - `.page-eyebrow` คลาสใหม่แทน `text-sm font-semibold text-brand-700` ที่ซ้ำกันใน header ทุกหน้า
2. หน้าฟีเจอร์ (~30 ไฟล์): เพิ่ม `page-header` ที่ตัวห่อหัวหน้า (`<header>` หรือ `<div class="mb-6 flex …">`)
   และเปลี่ยน eyebrow เป็น `page-eyebrow` ไม่เปลี่ยน layout หรือโครงสร้าง
3. หน้า detail ที่หัวเป็น `card` (course-detail, browse-course-detail, browse-curriculum-detail,
   lecturer-detail): เปลี่ยน `card` → `page-header` และเปลี่ยนข้อความเทา (`text-slate-600/700`)
   ในหัวเป็น `page-subtitle` / `text-brand-50`
4. จุดที่ข้อความเข้มจะหายบนพื้นสี:
   - `dashboard.html`: `<strong class="text-slate-900">` ชื่อผู้ใช้ → ขาว
   - `component-course-list.html`: ข้อความ "เลือกกลุ่มวิชาก่อน" → `text-brand-50`
   - `shared/ui/pdf-actions.ts`: ข้อความ error สีแดงอยู่ในแถบ → ทำเป็นกล่องพื้น `red-50`
     อ่านได้ทั้งบนพื้นขาวและพื้นสี
5. ไม่แตะ: badge สถานะ / `badge-amber` / `btn-danger-soft` (เป็นชิปพื้นอ่อน อ่านได้บนพื้นสี),
   ช่องค้นหา, ตาราง, เมนู

## ไฟล์

- แก้: `src/styles.css`, `src/app/shared/ui/pdf-actions.ts`
- แก้ template ทุกหน้าที่มี `.page-title` (admin, browse ×6, component-course ×2, component-group ×4,
  course ×5, curriculum, dashboard, lecturer, major ×4, master ×3, profile, transfer ×4)

## QA Scenarios

1. เปิด `/courses` → แถบหัวสีเขียวอมฟ้าทึบ ตัวหนังสือขาว ปุ่ม PDF ขอบขาวอ่านออก; `/browse/courses` สีเดียวกัน
2. สลับ `/curriculum-transfers` (ส้ม), `/short-course-transfers` (เขียว), `/admin/users` (เทา) → แถบเปลี่ยนสีตามระบบ
3. กด Tab ไปที่ปุ่มในแถบ → เห็น focus ring สีขาวชัดเจน; ปุ่ม primary (พื้นขาว) ยังเห็น ring
4. หน้า detail (`/courses/:id`, `/lecturers/:id`) → หัวเป็นแถบสี ชื่อภาษาอังกฤษ/ข้อมูลย่อยอ่านออก, badge สถานะยังเห็นชัด
5. มือถือ 375px → ปุ่มในแถบตัดบรรทัดลงมาใต้ชื่อหน้า ไม่ล้นแถบ
6. กด PDF ตอน API ล่ม → ข้อความ error อ่านออกบนแถบสี
