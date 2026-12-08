# Plan: หน้ารายละเอียดการเทียบหลักสูตรเก่า–ใหม่ (แทน modal)

## เป้าหมาย

หน้า `/curriculum-transfers` เดิมกด "เทียบรายวิชา" แล้วเปิด modal ให้เปลี่ยนเป็นกดแล้วไปหน้ารายละเอียด
`/curriculum-transfers/:transferId` ที่รวมข้อมูลหลักสูตรเก่า/ใหม่ เอกสารแนบ และการจับคู่รายวิชาไว้ในหน้าเดียว

## ขอบเขต

- ทำ: หน้าจัดการ (`/curriculum-transfers`) และหน้า browse (`/browse/course-comparisons`, ส่วน "เอกสารเทียบหลักสูตรที่เกี่ยวข้อง" ใน `/browse/curriculums/:id`) ผู้ใช้อนุมัติให้ทำทั้งสองฝั่ง
- ไม่เหลือ modal เทียบรายวิชา (`course-pair-dialog.ts` ลบทิ้ง)
- ไม่แตะ API/backend

## ไฟล์

| ไฟล์                                                     | สถานะ     | เหตุผล                                                                                                                                                                                                                                                  |
| ------------------------------------------------------- | --------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `features/transfer/course-pair-panel.ts/.html`          | **ทำแล้ว** | แยกเนื้อหาจับคู่รายวิชาออกจาก modal ให้ใช้ซ้ำได้ทั้งหน้า detail และ modal ของ browse โหลดใหม่เฉพาะเมื่อ id ของการเทียบเปลี่ยน                                                                                                                                             |
| `features/transfer/course-pair-dialog.ts(.html)`        | ลบ        | ไม่มีที่ใช้แล้ว                                                                                                                                                                                                                                              |
| `features/transfer/curriculum-transfer-detail.ts/.html` | ใหม่       | หน้า detail: หัวหน้า + ปุ่มกลับ, การ์ดหลักสูตรเก่า/ใหม่/สถานะ/จำนวนคู่, เอกสารแนบ (เปิดดู/ดาวน์โหลด/ลบ), ปุ่มแก้ไข/แนบไฟล์ และลบ (Staff), แล้วตาม `app-course-pair-panel` มี input `browse` (แบบเดียวกับ `BrowseCourseDetail [shortCourse]`) สำหรับโหมดอ่านอย่างเดียว + breadcrumb |
| `features/browse/browse-course-comparison-detail.ts`    | ใหม่       | ห่อ `app-curriculum-transfer-detail [browse]="true"`                                                                                                                                                                                                    |
| `features/browse/browse.routes.ts`                      | แก้        | เพิ่ม `course-comparisons/:id`                                                                                                                                                                                                                           |
| `features/browse/browse-course-comparisons.ts`          | แก้        | ปุ่ม "ดูคู่รายวิชา" เป็นลิงก์ไปหน้า detail, เอา modal ออก                                                                                                                                                                                                        |
| `features/browse/browse-curriculum-detail.ts/.html`     | แก้        | ปุ่ม "ดูคู่รายวิชา" เป็นลิงก์ไปหน้า detail, เอา modal ออก                                                                                                                                                                                                        |
| `features/transfer/transfer.routes.ts`                  | แก้        | เพิ่ม route `curriculum-transfers/:transferId` (lazy load)                                                                                                                                                                                               |
| `features/transfer/curriculum-transfer-list.ts/.html`   | แก้        | แถวกดได้ / ปุ่ม "ดูรายละเอียด" เป็น `routerLink`, เอา `CoursePairDialog` ออก, หลังสร้างใหม่ navigate ไปหน้า detail พร้อม `?autoPair=1`, คอลัมน์เอกสารแสดงจำนวนไฟล์                                                                                                   |

## รายละเอียดสำคัญ

- `?autoPair=1`: หน้า detail อ่านค่าครั้งเดียวแล้วลบ query ออกจาก URL (`replaceUrl`) เพื่อไม่ให้ refresh แล้วจับคู่ซ้ำ
- ลบการเทียบจากหน้า detail แล้วกลับไปหน้า list
- id ไม่ถูกต้อง/ไม่พบ แสดงข้อความ error พร้อมปุ่มกลับ

## QA Scenarios

1. Staff กดแถวในหน้า list → ไปหน้า detail เห็นหลักสูตรเก่า/ใหม่ เอกสาร และคู่รายวิชา
2. Staff สร้างการเทียบใหม่ (ติ๊กจับคู่อัตโนมัติ) → ไปหน้า detail และจับคู่ให้อัตโนมัติ, refresh แล้วไม่จับคู่ซ้ำ
3. User (อ่านอย่างเดียว) เปิดหน้า detail → เห็นคู่รายวิชา แต่ไม่มีปุ่มแก้ไข/ลบ/จับคู่
4. เปิด `/curriculum-transfers/99999` → ข้อความ "ไม่พบ" และปุ่มกลับ
5. Staff ลบการเทียบจากหน้า detail → กลับไปหน้า list และรายการหายไป
6. หน้า browse กด "ดูรายละเอียด" → ไปหน้า `/browse/course-comparisons/:id` แบบอ่านอย่างเดียว มี breadcrumb กลับได้; เปิด id ที่สถานะ INACTIVE ในโหมด browse → แสดงว่าไม่พบ
