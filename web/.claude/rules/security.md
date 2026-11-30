# Security

## Secrets

- Secret (API key, token, password, connection string) ต้องอยู่ใน environment/ไฟล์ config ที่ git ignore เท่านั้น ห้ามใส่ในโค้ด เอกสาร ตัวอย่าง หรือ commit message
- Angular เป็น frontend: ทุกอย่างใน `src/` (รวม `environment*.ts`) จะถูก bundle ส่งไปที่ browser **ห้ามใส่ secret ฝั่ง server ในนั้น**
- ถ้าต้องมีไฟล์ตัวอย่าง ให้ใช้ `.env.example` หรือค่า placeholder เช่น `YOUR_API_KEY`
- ถ้าเจอ secret ในไฟล์ใดๆ (รวม `course-materials/`) ให้แจ้งผู้ใช้ ห้ามคัดลอกต่อ

## ไฟล์ที่ห้ามแก้โดยไม่ถาม

- `.env`, `.env.*`: ถามก่อนทุกครั้ง ส่วนนี้ **บังคับด้วย hook** (`.claude/hooks/protect-files.js`) ถ้าถูกบล็อกห้ามหาทางเลี่ยง ให้บอกผู้ใช้แก้เอง (`.env.example` แก้ได้)
- `package-lock.json`: ให้เปลี่ยนผ่าน `npm install` เท่านั้น ห้ามแก้ไฟล์เอง (บังคับด้วย hook ตัวเดียวกัน)
- `course-materials/`: เอกสารอ้างอิง ห้ามแก้ ย้าย หรือลบ
- `angular.json`, `tsconfig*.json`: แก้ได้เมื่อจำเป็น แต่ต้องบอกเหตุผล

## โค้ดฝั่ง Frontend

- ห้ามใช้ `innerHTML` กับข้อมูลจากผู้ใช้ และห้ามเรียก `bypassSecurityTrust*` ถ้ายังไม่ได้อธิบายเหตุผลและขออนุมัติ
- ลิงก์ออกนอกเว็บที่เปิดแท็บใหม่ต้องมี `rel="noopener noreferrer"`
- Validate input ฝั่ง client เพื่อ UX แต่ต้องถือว่า **ฝั่ง server ต้อง validate ซ้ำเสมอ**
- Route guard ใช้ซ่อนหน้าได้อย่างเดียว ไม่ใช่การป้องกันข้อมูล การควบคุมสิทธิ์จริงต้องอยู่ที่ API
- ห้ามเก็บ token หรือข้อมูลอ่อนไหวใน `localStorage` ถ้ายังไม่ได้คุยกันว่าจะใช้วิธีไหน

## Dependencies

- ห้ามติดตั้ง package ใหม่ถ้าไม่ได้อยู่ใน plan หรือผู้ใช้ไม่ได้อนุมัติ และต้องบอกเหตุผลที่ต้องใช้
- ห้ามรัน `npm audit fix --force` เพราะอาจอัปเกรด major version จนแอปพัง
