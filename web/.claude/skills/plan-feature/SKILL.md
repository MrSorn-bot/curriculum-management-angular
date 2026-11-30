---
name: plan-feature
description: วางแผนเทคนิค (How) ของฟีเจอร์ก่อนเขียนโค้ด ระบุไฟล์ที่จะสร้าง/แก้ อ้างอิงกฎโปรเจกต์ และปิดท้ายด้วย QA Scenarios แล้วรออนุมัติ ใช้เมื่อผู้ใช้สั่ง "plan", "วางแผน", "plan this spec" หรือเริ่ม scope ฟีเจอร์ใหม่ Use whenever the user starts planning or scoping a new feature.
argument-hint: "[@specs/<feature>.md]"
---

# Plan Feature

ใช้ **Plan Mode** วางแผนเท่านั้น **ห้ามเขียนโค้ดจนกว่าผู้ใช้จะอนุมัติ**

## ขั้นตอน

1. อ่านสเปก: ใช้ไฟล์ที่ผู้ใช้ระบุ ถ้าไม่ระบุให้หาใน `specs/` ถ้าไม่มีสเปกเลย ให้ถามว่าจะเขียนสเปกก่อน (skill `spec-feature`) หรือจะวางแผนจาก requirement ในแชต
2. อ่านกฎที่เกี่ยวข้อง: `.claude/rules/angular.md`, `coding-standards.md`, `testing.md`, `security.md` และไฟล์ใน `docs/` ที่เกี่ยวกับฟีเจอร์
3. สำรวจโค้ดที่มีอยู่เพื่อใช้ pattern เดิม ถ้าต้องค้นหลายไฟล์ให้ใช้ subagent Explore
4. ถ้าจะใช้ API ของ Angular/library ที่ไม่แน่ใจ ให้เช็กเอกสารล่าสุดก่อน (Context7 MCP)
5. เขียนแผนตาม template ด้านล่าง แล้วนำเสนอเพื่อขออนุมัติ
6. **เมื่ออนุมัติแล้ว** ให้บันทึกแผนลง `plans/<branch>.md`
   - หาชื่อ branch ด้วย `git branch --show-current` แล้วเปลี่ยน `/` เป็น `-`
   - ถ้าโปรเจกต์ยังไม่มี git ให้ใช้ชื่อเดียวกับไฟล์สเปก
7. ส่งต่อ: บอกผู้ใช้ว่าพร้อมให้สั่ง build (skill `create-feature`)

## Template

```markdown
# Plan: <Feature Name>
Spec: specs/<feature>.md

## แนวทาง
<2–5 บรรทัด: ออกแบบอย่างไร ทำไมเลือกทางนี้>

## ไฟล์ที่จะสร้าง
| ไฟล์ | หน้าที่ |
| --- | --- |

## ไฟล์ที่จะแก้
| ไฟล์ | เปลี่ยนอะไร |
| --- | --- |

## Dependencies ใหม่
<ไม่มี หรือ ชื่อ package + เหตุผล>

## ลำดับการทำ
1. ...

## ความเสี่ยง / สิ่งที่ต้องตัดสินใจ
- ...

## QA Scenarios
1. Happy path: <ผู้ใช้ทำอะไร> → <ควรเกิดอะไร>
2. Validation: ...
3. Auth/Route guard: ...
4. Edge case: ...
```

## กฎ

- QA Scenarios ต้องมี 3–6 ข้อ ข้อละ 1 บรรทัด
- ถ้าผู้ใช้บอกว่า "just save the plan" หรือ "บันทึกแผนอย่างเดียว" ให้บันทึกไฟล์แล้วหยุดทันที
