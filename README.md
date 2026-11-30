# ระบบจัดการหลักสูตรและรายวิชา (Angular + ASP.NET Core)

เว็บแอปสำหรับมหาวิทยาลัย ใช้จัดการหลักสูตร รายวิชา สาขา และคุณวุฒิอาจารย์ รองรับคำขอรหัสวิชา การเทียบโอนรายวิชา การตรวจความซ้ำซ้อนของรายวิชา และการออกรายงาน PDF

| โฟลเดอร์ | ส่วน | เทคโนโลยี |
|---|---|---|
| [`web/`](web) | Frontend | Angular 21 (standalone, signals) · TypeScript · Tailwind CSS 4 · Vitest |
| [`api/`](api) | Web API | ASP.NET Core 9 · EF Core · SQL Server · JWT · Identity |
| [`database/`](database) | ข้อมูลตัวอย่าง | สคริปต์ SQL สำหรับ seed หลักสูตร |

## วิธีรัน

### API (พอร์ต 5100)

```bash
cd api/CurriculumandCourse-System
# คัดลอก appsettings.Secrets.example.json เป็น appsettings.Secrets.json แล้วใส่ connection string และ JWT key
dotnet ef database update
dotnet run
```

### Web

```bash
cd web
npm install
npm start          # http://localhost:4200 (proxy /api ไปที่ localhost:5100)
```

## ที่มา

`api/` มาจาก [curriculum-management-system](https://github.com/MrSorn-bot/curriculum-management-system) พร้อมประวัติ commit เดิม repo นั้นยังมีหน้าเว็บเวอร์ชัน Vue อยู่ด้วย
