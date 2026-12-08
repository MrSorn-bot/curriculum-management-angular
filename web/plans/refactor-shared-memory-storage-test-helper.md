# Plan: ใช้ `memoryStorage()` ร่วมกันใน unit test

Spec: — (มาจากรีวิว PR #17 ข้อ 7: ฟังก์ชันเดียวกันถูกคัดลอกไว้ใน spec หลายไฟล์)

## แนวทาง

ย้าย `memoryStorage()` (Web Storage จำลองในหน่วยความจำ เพราะ environment ของ test ไม่มี localStorage/sessionStorage)
ไปไว้ที่ไฟล์เดียว แล้วให้ spec ทุกไฟล์ import ไปใช้ ไม่เปลี่ยนพฤติกรรมของ test

## ไฟล์ที่จะสร้าง

| ไฟล์                             | หน้าที่                                                                       |
| ------------------------------- | -------------------------------------------------------------------------- |
| `src/testing/memory-storage.ts` | `memoryStorage()` ตัวเดียวที่ใช้ร่วมกัน (ไม่มีใครใน `main.ts` import จึงไม่ถูก bundle) |

## ไฟล์ที่จะแก้

ลบฟังก์ชันที่คัดลอกไว้แล้ว import จาก `src/testing/memory-storage.ts` แทน (ทั้ง 6 ไฟล์มีโค้ดเหมือนกันทุกตัวอักษร):

- `src/app/features/browse/browse-course-detail.spec.ts`
- `src/app/features/browse/browse-curriculum-detail.spec.ts`
- `src/app/features/component-course/component-course-form.spec.ts`
- `src/app/features/major/major-component-types.spec.ts`
- `src/app/features/transfer/curriculum-transfer-detail.spec.ts`
- `src/app/features/transfer/short-course-transfer-detail.spec.ts`

ไม่รวม `course-code-request-detail.spec.ts` เพราะยังอยู่ใน PR #17 ที่ยังไม่ merge ให้แก้ตามหลัง PR ใดก็ตามที่ merge ทีหลัง

## ลำดับการทำ

1. สร้าง `src/testing/memory-storage.ts`
2. แก้ spec ทั้ง 6 ไฟล์
3. `npx tsc -p tsconfig.app.json --noEmit`, `npm test`, `npm run build` ผ่าน และจำนวน test เท่าเดิม

## QA Scenarios

1. `npm test` → จำนวน test และผลเท่าเดิมทุกไฟล์ (84 ตัวบน `main`)
2. `npm run build` → ผ่าน และไม่มี `memoryStorage` ใน bundle
3. `grep "function memoryStorage" src` → เหลือแค่ `src/testing/memory-storage.ts`
