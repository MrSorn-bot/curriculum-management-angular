# Plan: พอร์ต CurriculumandCourse-Vue → Angular 21

ที่มา: `E:\Project-Code\Flutter_Vue\CurriculumandCourse-Vue` (Vue 3 + Pinia + axios)
Backend: `E:\Project-Code\Flutter_Vue\CurriculumandCourse-System` (ASP.NET Core, `http://localhost:5100`, API ใต้ `/api`, ไฟล์ใต้ `/uploads`)

## การตัดสินใจ (ผู้ใช้อนุมัติแล้ว)

- พอร์ตครบทุกหน้า/route ของแอปเดิม UI ออกแบบใหม่ด้วย Tailwind (ไม่ต้องเหมือนเดิม)
- เรียก backend ผ่าน path เดียวกัน (`/api`, `/uploads`) และ dev server proxy ไป `http://localhost:5100` (`proxy.conf.json`)
- Token: "จดจำฉัน" → `localStorage`, ไม่ติ๊ก → `sessionStorage` (เหมือนเดิม, ผู้ใช้เลือกข้อ 1)
- ไอคอน: SVG inline ใน `shared/ui/icon.ts` ไม่เพิ่ม package
- ไม่เพิ่ม dependency ใหม่ (ใช้ `HttpClient` แทน axios, signals แทน Pinia)

## โครงสร้าง

```text
src/app/
  core/
    models/        interface ของ API (พอร์ตจาก models/*.ts)
    services/      HTTP service ต่อ resource (พอร์ตจาก services/*.ts) + api-client, auth-storage
    auth/          AuthStore (signals), interceptor, guards (function)
    ui/            ToastService, ConfirmService
    utils/         api-error, document-files, course-display, constants
  shared/ui/       icon, modal, pagination, breadcrumb, avatar, document-viewer, pdf-actions, pie-chart, status-badge
  layouts/         main-layout (เจ้าหน้าที่/แอดมิน, sidebar), user-layout (browse)
  features/
    auth/ dashboard/ curriculum/ major/ component-group/ component-course/ course/
    course-code-request/ similarity/ transfer/ master/ lecturer/ admin/ browse/ profile/
```

## ไฟล์ config ที่แก้

- `angular.json`: เพิ่ม `proxyConfig` ให้ `serve` และขยาย budget `anyComponentStyle` (เหตุผล: proxy ไป backend)
- `src/styles.css`: font Sarabun, `@theme`, คลาสพื้นฐาน (`btn`, `input`, `card`, `table`)
- `public/fonts/`: คัดลอก Sarabun จากโปรเจกต์ Vue

## QA Scenarios

1. Login ด้วยบัญชี Staff → ไปหน้า `/dashboard` และเห็นเมนู sidebar
2. Login ด้วยบัญชี User → ไป `/browse` และเปิด `/curriculums` ไม่ได้ (ถูก redirect)
3. หน้าหลักสูตร: ค้นหา/กรอง/แบ่งหน้า เพิ่ม-แก้-ลบ หลักสูตร และอัปโหลด มคอ.2 ได้
4. ฟอร์มที่กรอกไม่ครบ → แสดง error ข้างช่อง และไม่ส่ง request
5. Token หมดอายุ (API ตอบ 401) → ถูกพาไปหน้า login
6. Backend ไม่ได้รัน → แสดงข้อความ error ที่อ่านเข้าใจได้ ไม่ค้าง
