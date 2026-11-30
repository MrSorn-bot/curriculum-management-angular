---
paths:
  - "src/**/*.ts"
---

# Testing

## Unit Test (Vitest)

- รันด้วย `npm test` (`ng test` ใช้ builder `@angular/build:unit-test` ซึ่งรัน Vitest) ห้ามติดตั้ง Jest หรือ Karma เพิ่ม
- ไฟล์ test อยู่ข้างไฟล์ที่ทดสอบ ตั้งชื่อ `<name>.spec.ts`
- มี globals ของ Vitest (`describe`, `it`, `expect`, `vi`) ให้ใช้ได้เลยตาม `tsconfig.spec.json`
- ทดสอบ logic ที่ไม่ผูกกับ UI ก่อน: service, pipe, guard, validator, function คำนวณ
- Component test ให้เน้นพฤติกรรมที่ผู้ใช้เห็น (render, คลิก, ข้อความ error) ไม่ใช่รายละเอียดภายใน
- แต่ละ test ต้องเป็นอิสระ: ไม่มี shared state และไม่ขึ้นกับลำดับการรัน
- mock เฉพาะสิ่งที่อยู่นอกแอป (HTTP ด้วย `provideHttpClientTesting`, เวลา, storage)
- ครอบคลุม happy path, validation, edge case (ค่าว่าง, ยาวเกิน, unicode)

## ขอบเขตของ Skill/งานเขียน Test

- เมื่อถูกสั่งให้ "เขียน test" ให้เขียน test อย่างเดียว ไม่แก้โค้ดของแอปเพื่อให้ test ผ่าน ถ้าเจอ bug ให้รายงาน
- ถ้า test เดิมพัง ให้ตรวจก่อนว่าโค้ดผิดหรือ test ผิด แล้วแก้ฝั่งที่ผิดจริง ห้ามลบหรือ skip test เพื่อให้ผ่าน

## E2E / QA (เมื่อมี Playwright MCP)

- ใช้ QA Scenarios จาก `plans/<branch-or-feature>.md` และรันกับ `http://localhost:4200`
- ถ้า scenario พัง: วิเคราะห์ → แก้ → รันซ้ำ ไม่เกิน 3 ครั้งต่อปัญหาเดียว แล้วหยุดและรายงาน
- ห้ามรันกับ database หรือ API ของ production
- เพิ่มโฟลเดอร์ output ของ MCP (เช่น `.playwright-mcp/`) ลง `.gitignore`
