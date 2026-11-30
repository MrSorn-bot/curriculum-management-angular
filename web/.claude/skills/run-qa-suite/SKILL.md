---
name: run-qa-suite
description: รัน QA แบบ end-to-end บนเบราว์เซอร์จริงผ่าน Playwright MCP ตาม QA Scenarios ในแผนของ branch ปัจจุบัน ถ้าพังให้วิเคราะห์ แก้ แล้วรันซ้ำ (ไม่เกิน 3 ครั้งต่อปัญหา) ใช้เมื่อผู้ใช้สั่ง "run QA", "รัน qa suite", "ทดสอบแอป" Use when the user asks to run QA or test the app in the browser.
---

# Run QA Suite

## เตรียมการ

1. ต้องมี Playwright MCP: เช็กด้วยการมี tool `mcp__playwright__*` ถ้าไม่มีให้หยุดและบอกผู้ใช้ให้เปิดใน `/mcp`
2. โหลด scenarios จาก `plans/<branch>.md` (หาชื่อ branch ด้วย `git branch --show-current` แล้วเปลี่ยน `/` เป็น `-`) ถ้าไม่มี git หรือไม่มีแผน ให้ถามผู้ใช้ว่าจะใช้แผนไหน
3. เช็กว่าแอปรันอยู่ที่ `http://localhost:4200` ถ้ายังไม่รัน ให้รัน `npm start` แบบ background แล้วรอจนพร้อม
4. ถ้าแอปต่อ API ให้ยืนยันว่าชี้ไปที่ environment สำหรับทดสอบ **ห้ามรันกับ production**

## รัน

ทำทีละ scenario:
1. ทำตามขั้นตอนของผู้ใช้ผ่าน Playwright (navigate, click, type) และดึง accessibility snapshot แทน screenshot ถ้าทำได้ เพราะประหยัด token กว่า
2. เก็บ console error และ network request ที่ล้มเหลว
3. ตัดสินผล ✅/❌ เทียบกับ "ควรเกิดอะไร"
4. ถ้า ❌: หา root cause ในโค้ด แก้ แล้วรัน scenario นั้นซ้ำ
   - **แก้ปัญหาเดียวกันได้ไม่เกิน 3 ครั้ง** ถ้าเกินให้หยุดและรายงานว่าติดอะไร
5. ล้าง state ระหว่าง scenario (logout, ล้าง localStorage) เพื่อให้แต่ละข้อเป็นอิสระ

## รายงาน

```text
QA: <branch>  ผล X/Y ผ่าน
| # | Scenario | ผล | หมายเหตุ |
แก้ไขระหว่าง QA: <ไฟล์ + สรุป หรือ "ไม่มี">
Console errors: <สรุป หรือ "ไม่มี">
```

## กฎ

- ห้าม commit
- ห้ามเขียนไฟล์ `.spec.ts` แบบ e2e ลง repo เว้นแต่ผู้ใช้สั่ง
- ถ้ามีโฟลเดอร์ `.playwright-mcp/` เกิดขึ้น ต้องอยู่ใน `.gitignore`
- ปิด dev server ที่ skill นี้เปิดเองเมื่อเสร็จงาน
