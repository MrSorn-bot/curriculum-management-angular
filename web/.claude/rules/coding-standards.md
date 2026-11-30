---
paths:
  - "src/**/*.ts"
  - "src/**/*.html"
---

# Coding Standards

## TypeScript

- `strict` เปิดอยู่: ห้ามใช้ `any` ถ้าไม่รู้ type ให้ใช้ `unknown` แล้ว narrow เอา
- ห้ามใช้ `@ts-ignore`/`@ts-expect-error` ถ้าไม่มี comment อธิบายเหตุผล
- ห้ามใช้ non-null assertion (`!`) ถ้าไม่มี comment อธิบายเหตุผล
- ใช้ `interface` สำหรับรูปร่างข้อมูล และ `type` สำหรับ union หรือ utility type
- ใช้ `readonly` กับ field ที่ไม่เปลี่ยน และ `protected` กับ member ที่ใช้แค่ใน template

## Naming

| สิ่งที่ตั้งชื่อ | รูปแบบ | ตัวอย่าง |
| --- | --- | --- |
| ไฟล์/โฟลเดอร์ | kebab-case | `course-detail.ts` |
| Class, Interface, Type | PascalCase | `CourseService`, `Course` |
| ตัวแปร, function, signal | camelCase | `selectedCourse`, `loadCourses()` |
| ค่าคงที่ระดับ module | UPPER_SNAKE_CASE | `MAX_CREDITS` |
| function ที่ทำ action | ขึ้นต้นด้วยคำกริยา | `createCourse`, `deleteLesson` |

## Imports

เรียงเป็น 3 กลุ่ม เว้นบรรทัดระหว่างกลุ่ม:
1. package ภายนอก (`@angular/*`, `rxjs`)
2. โค้ดภายในจากที่อื่นในแอป
3. relative import ในโฟลเดอร์เดียวกัน

## Async และ Error Handling

- ใช้ `async/await` กับ Promise และห้ามต่อ `.then()` เป็นสาย
- throw เป็น `Error` object เสมอ ห้าม throw string
- error ที่คาดไว้ได้ (validation, 404) ให้แสดงข้อความที่ผู้ใช้อ่านเข้าใจ ห้ามโชว์ stack trace หรือ raw error
- ห้ามกลืน error เงียบๆ (`catch {}` เปล่า) อย่างน้อยต้อง log พร้อมบริบทที่พอ debug ได้

## ทั่วไป

- ห้ามใช้ default export
- ห้ามทิ้ง `console.log` ไว้ในโค้ดที่ส่งงาน
- ห้ามทิ้งโค้ดที่ comment ไว้ ลบไปเลยเพราะ git มีประวัติอยู่แล้ว
- comment อธิบายว่า "ทำไม" ไม่ใช่ "ทำอะไร"
- ทำตาม pattern ที่มีอยู่ในโปรเจกต์ก่อน ถ้าจะสร้าง pattern ใหม่ต้องบอกเหตุผล
- format ด้วย Prettier ก่อนส่งงาน
