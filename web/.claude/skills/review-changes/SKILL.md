---
name: review-changes
description: Review โค้ดที่เปลี่ยน (uncommitted หรือ diff เทียบ main) โดยให้ subagent ผู้เชี่ยวชาญหลายด้านตรวจพร้อมกัน รวมเป็นรายงานเดียวพร้อม Action Plan แล้วขออนุมัติก่อนแก้ ใช้เมื่อผู้ใช้สั่ง "review", "รีวิวโค้ด", "ตรวจโค้ดก่อน commit" Use when the user asks to review changes before committing or opening a PR.
argument-hint: "[main | <branch> | @path]"
---

# Review Changes (Parallel Subagents)

ทำหน้าที่ coordinator เท่านั้น **ห้ามแก้โค้ดจนกว่าผู้ใช้จะอนุมัติ**

## 1. เก็บขอบเขต

- ไม่มี argument: ใช้ `git diff` + `git diff --staged` (โค้ดที่ยังไม่ commit)
- ถ้าเป็น `main` หรือชื่อ branch: ใช้ `git diff <branch>...HEAD`
- ถ้าเป็น `@path`: review ไฟล์หรือโฟลเดอร์นั้น
- ถ้า diff ว่าง ให้บอกผู้ใช้และเสนอให้ review เทียบ `main` แทน
- ถ้ายังไม่มี git ให้ถามผู้ใช้ว่าจะ review ไฟล์ไหน

## 2. ส่งงานให้ subagent พร้อมกัน (ใน message เดียว)

| Subagent | ส่งเมื่อ |
| --- | --- |
| `code-quality-reviewer` | ทุกครั้ง |
| `security-auditor` | ทุกครั้ง |
| `performance-reviewer` | diff แตะ `.ts` |
| `accessibility-specialist` | diff แตะ `.html`, `.css` หรือ template |

แต่ละตัวต้องได้รับ: รายชื่อไฟล์ที่เปลี่ยน คำสั่ง diff ที่ใช้ และคำสั่งว่า "ตรวจเฉพาะสิ่งที่เปลี่ยน"

## 3. รวมผล

- รวมข้อที่ซ้ำกัน แล้วจัดระดับเป็น 🔴 Critical / 🟠 Important / 🟡 Minor
- ทุกข้อต้องมี `file:line` ปัญหา ผลกระทบ และวิธีแก้
- ปิดท้ายด้วย **Action Plan**: รายการที่เสนอให้แก้ เรียงตามลำดับความสำคัญ

## 4. ขออนุมัติ

ถามผู้ใช้ว่าจะให้แก้ข้อไหน (ทั้งหมด / เฉพาะ Critical / เลือกเอง) แล้ว**หยุดรอ**
