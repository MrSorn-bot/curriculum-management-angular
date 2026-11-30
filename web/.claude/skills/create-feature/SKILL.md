---
name: create-feature
description: ลงมือเขียนโค้ดฟีเจอร์ตามแผนที่อนุมัติแล้วใน plans/ โดยทำตามกฎโปรเจกต์ เขียนโค้ดอย่างเดียว ไม่เขียน test ไม่รัน QA ไม่ commit ใช้เมื่อผู้ใช้สั่ง "build it", "implement this plan", "ลงมือทำ" หลังอนุมัติแผน Use when the user starts building or implementing an approved feature plan.
argument-hint: "[@plans/<plan>.md]"
---

# Create Feature

## ขั้นตอน

1. หาแผนที่อนุมัติแล้ว: ใช้ไฟล์ที่ผู้ใช้ระบุ ถ้าไม่ระบุให้ใช้ `plans/<branch>.md` ถ้าไม่มีแผนให้หยุดและเสนอให้ใช้ `plan-feature` ก่อน
2. อ่านกฎ: `.claude/rules/angular.md`, `coding-standards.md`, `security.md`
3. เช็กเอกสาร API ปัจจุบันผ่าน Context7 ก่อนใช้ API ที่ไม่แน่ใจ ถ้า Context7 ไม่มีข้อมูลให้ดูจาก type ใน `node_modules` และบอกผู้ใช้
4. ทำตาม "ลำดับการทำ" ในแผน
   - สร้าง component/service ด้วย `npx ng generate ...` เมื่อเหมาะ แล้วปรับให้ตรงกฎ (OnPush, signals, `inject()`)
   - ถ้าต้องเบี่ยงจากแผน เช่น เพิ่มไฟล์หรือ dependency ที่ไม่ได้อยู่ในแผน ให้หยุดและถามก่อน
5. ตรวจผลงาน:
   - `npx tsc -p tsconfig.app.json --noEmit`
   - `npm run build`
   - `npx prettier --write <ไฟล์ที่แตะ>`
   - ถ้า build พัง ให้แก้จนผ่าน
6. รายงาน 2–3 บรรทัด: สร้าง/แก้อะไร ผลการตรวจ และสิ่งที่ผู้ใช้ควรทดสอบเองในเบราว์เซอร์

## ห้ามทำในขั้นนี้

- ห้ามเขียน test (ผู้ใช้จะสั่ง `write-tests` เอง)
- ห้ามรัน QA หรือ `ng serve` ค้างไว้ (ผู้ใช้จะสั่ง `run-qa-suite` เอง)
- ห้าม commit, push หรือเปิด PR
