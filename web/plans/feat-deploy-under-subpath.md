# Plan: Deploy เว็บใต้ sub-path `/cs67/angular/s16/angular-curriculum-management/`

Spec: — (requirement จากแชต: ให้เข้าผ่าน `csprojects.kru.ac.th/cs67/angular/s16/angular-curriculum-management/` แทน `10.103.0.17:<port>`)

## แนวทาง

ทุก URL ที่ขึ้นต้นด้วย `/` (`/api`, `/uploads`, `/fonts`) ให้อิงจาก `<base href>` ของหน้า
อ่าน base path จาก `document.baseURI` ครั้งเดียวตอนโหลดแอป ตอน dev/test ค่าเป็น `''`
จึงทำให้ `API_BASE_URL` ยังเป็น `/api` เหมือนเดิม (spec เดิมไม่ต้องแก้, `localhost:4200` + proxy ใช้ได้เหมือนเดิม)
production build ตั้ง `baseHref` และ backend เปลี่ยน `App:PathBase` ให้ตรงกัน

## ไฟล์ที่จะสร้าง

| ไฟล์                               | หน้าที่                                                                                                                   |
| --------------------------------- | ---------------------------------------------------------------------------------------------------------------------- |
| `src/app/core/utils/base-path.ts` | `BASE_PATH`: path ของ `<base href>` ไม่มี `/` ท้าย (dev = `''`, prod = `/cs67/angular/s16/angular-curriculum-management`) |

## ไฟล์ที่จะแก้

| ไฟล์                                                  | เปลี่ยนอะไร                                                                                    |
| ---------------------------------------------------- | -------------------------------------------------------------------------------------------- |
| `src/app/core/services/api-client.ts`                | `API_BASE_URL = \`${BASE_PATH}/api\``(interceptor ใช้`startsWith(API_BASE_URL)` ทำงานต่อได้)    |
| `src/app/core/utils/files.ts`                        | `resolveBackendUrl` เติม `BASE_PATH` หน้า `/uploads/...`                                       |
| `src/styles.css`                                     | font `url('/fonts/...')` → relative                                                          |
| `public/fonts/*` → `src/fonts/*`                     | ให้ build bundle font เป็นไฟล์มี hash (ถ้าไม่เวิร์กใช้ทางสำรอง: คงไว้ใน `public/` แล้วใช้ path relative) |
| `angular.json`                                       | `configurations.production.baseHref: "/cs67/angular/s16/angular-curriculum-management/"`     |
| `../api/CurriculumandCourse-System/appsettings.json` | `App:PathBase` → `/cs67/angular/s16/angular-curriculum-management`                           |

## Dependencies ใหม่

ไม่มี

## ลำดับการทำ

1. สร้าง `base-path.ts`, แก้ `api-client.ts` และ `files.ts`
2. แก้ font ใน `styles.css` และย้ายไฟล์ font
3. ตั้ง `baseHref` และ `App:PathBase`
4. type-check + production build แล้วตรวจ `index.html` และไฟล์ที่ build ว่าไม่มี `/fonts`, `/api` แบบ absolute
5. `npm test` ผ่านครบ

## ความเสี่ยง / สิ่งที่ต้องตัดสินใจ

- การจัดการ `url()` relative ใน global CSS ของ builder Angular 21: ต้องยืนยันจากผล build
- path ต้องตรงกัน 2 ที่ (`baseHref` + `App:PathBase`); ถ้า server ตั้ง env var `App__PathBase` ไว้ ค่านั้นทับ appsettings
- Reverse proxy ของ `csprojects.kru.ac.th` → `10.103.0.17:5100` เป็นงานผู้ดูแลระบบ (นอกขอบเขต)

## QA Scenarios

1. Happy path: เปิด `localhost:5100/cs67/angular/s16/angular-curriculum-management/` (prod build ใน wwwroot) แล้ว login → dashboard ขึ้นข้อมูล, API เรียกไปที่ path นี้
2. Deep link: refresh ที่ `.../angular-curriculum-management/browse/course-comparisons` → โหลดได้ไม่ 404 และลิงก์ในหน้าอยู่ใต้ path เดิม
3. Auth/Route guard: ยังไม่ login เข้า `.../dashboard` → ไป `.../angular-curriculum-management/login` ไม่หลุดไป `/login` ที่ root
4. ไฟล์: เปิด/ดาวน์โหลด PDF และรูปโปรไฟล์ → โหลดจาก `.../uploads/...` ได้ 200, font Sarabun โหลดได้ ไม่มี 404
5. Dev ไม่พัง: `npm start` แล้วเปิด `localhost:4200` → login และใช้งานได้เหมือนเดิม
