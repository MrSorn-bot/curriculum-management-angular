---
name: spec-feature
description: เขียน High-level Spec (What) ของฟีเจอร์ใหม่ลง specs/<feature>.md ก่อนวางแผนหรือเขียนโค้ด ใช้เมื่อผู้ใช้สั่ง "spec", "เขียนสเปก", "/spec-feature", หรือเริ่มเล่า requirement ของฟีเจอร์ใหม่ Use when the user asks to spec out a new feature or describes requirements for one.
argument-hint: <คำอธิบายฟีเจอร์>
---

# Spec Feature

เขียนสเปกระดับ "ต้องการอะไร" เท่านั้น **ห้ามเขียนโค้ด ห้ามวางแผนเทคนิค** ในขั้นนี้

## ขั้นตอน

1. อ่าน requirement จาก `$ARGUMENTS` หรือจากบทสนทนา และอ่านไฟล์ที่ผู้ใช้อ้างด้วย `@`
2. สำรวจโค้ดที่เกี่ยวข้องพอให้รู้ว่าฟีเจอร์นี้แตะส่วนไหน (route, component, service ที่มีอยู่)
3. ตั้งชื่อไฟล์เป็น kebab-case แล้วเขียนลง `specs/<feature-name>.md` ตาม template ด้านล่าง
4. แสดงหัวข้อ **Open Questions** ให้ผู้ใช้เห็น แล้ว **หยุดรอคำตอบ**
5. เมื่อผู้ใช้ตอบแล้ว ให้อัปเดตสเปก ย้ายคำตอบไปไว้ในหัวข้อที่เกี่ยวข้อง แล้วแนะนำให้ไปขั้นต่อไปด้วย skill `plan-feature`

## Template

```markdown
# <Feature Name>

## เป้าหมาย
<1–3 บรรทัด: ทำไปเพื่ออะไร ใครได้ประโยชน์>

## ผู้ใช้ / บทบาท
- <role>: <ทำอะไรได้บ้าง>

## ขอบเขต (In scope)
- ...

## ไม่ทำในรอบนี้ (Out of scope)
- ...

## ข้อกำหนด (Requirements)
1. ...

## UI / หน้าจอ
- route: `/...`
- องค์ประกอบหลัก: ...
- อ้างอิงดีไซน์: <ลิงก์ Figma/ภาพ ถ้ามี หรือ "ไม่มี">

## ข้อมูล
- ฟิลด์ที่ใช้ / ที่มาของข้อมูล (API, mock, local)

## เกณฑ์ว่างานเสร็จ (Acceptance Criteria)
- [ ] ...

## Open Questions
1. ...
```

## กฎ

- อะไรที่ไม่ชัดให้ใส่ใน Open Questions ห้ามเดาเอง
- ถ้าผู้ใช้บอกว่า "ไม่ต้อง X" ให้ใส่ X ไว้ใน Out of scope
- ห้ามสร้างไฟล์อื่นนอกจากไฟล์สเปก
