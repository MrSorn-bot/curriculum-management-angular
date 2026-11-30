---
name: write-tests
description: เขียน unit test ด้วย Vitest ให้ฟีเจอร์หรือไฟล์ที่ระบุตาม .claude/rules/testing.md แล้วรันเพื่อยืนยัน เขียน test อย่างเดียว ไม่แก้โค้ดแอป ไม่ commit ใช้เมื่อผู้ใช้สั่ง "write tests", "เขียน test", "เพิ่ม unit test" Use when the user asks to write or add tests for a feature or file.
argument-hint: "[@path/to/file.ts หรือชื่อฟีเจอร์]"
---

# Write Tests

## ขั้นตอน

1. อ่าน `.claude/rules/testing.md` ก่อนทุกครั้ง
2. หาเป้าหมาย: ไฟล์ที่ระบุ หรือไฟล์ในแผน `plans/<branch>.md` หรือไฟล์ที่เปลี่ยนใน `git diff`
3. ดู test เดิมที่มีอยู่ (`src/**/*.spec.ts`) เพื่อใช้ style เดียวกัน
4. เขียน `<name>.spec.ts` ไว้ข้างไฟล์ที่ทดสอบ โดยครอบคลุม
   - happy path
   - validation / input ผิดรูปแบบ
   - edge case (ค่าว่าง, null, ยาวเกิน, unicode)
   - กรณี error (HTTP error, ไม่พบข้อมูล)
   - และใช้ QA Scenarios ในแผนเป็นแนวทางด้วย
5. รัน `npm test -- --watch=false` เพื่อยืนยันว่า test ใหม่ผ่าน
6. รายงาน 2–3 บรรทัด: เพิ่ม test กี่ตัว ไฟล์ไหน และผลการรัน

## กฎ

- ถ้า test พังเพราะโค้ดแอปมี bug **ห้ามแก้โค้ดแอป** ให้รายงานว่า bug อยู่ที่ไหน (`file:line`)
- ห้ามใช้ `it.skip` หรือลบ assertion เพื่อให้ผ่าน
- ห้ามติดตั้ง test framework เพิ่ม
- ห้าม commit
