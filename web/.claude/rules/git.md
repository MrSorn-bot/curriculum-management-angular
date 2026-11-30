# Git Conventions

> ตอนนี้โปรเจกต์ยังไม่ได้ `git init` กฎนี้ใช้เมื่อเริ่มใช้ git แล้ว

## Branch

- ห้าม commit ตรงเข้า `main` ทุกฟีเจอร์ต้องมี branch ของตัวเองและ merge ผ่าน Pull Request
- ตั้งชื่อเป็น `<type>/<short-kebab-description>` เช่น `feat/course-list`, `fix/login-redirect`, `chore/claude-code-setup`
- ก่อนเริ่มฟีเจอร์ใหม่ให้ pull `main` ล่าสุดก่อน แล้วค่อยแตก branch
- ถ้าต้องทำหลายงานพร้อมกัน ให้ใช้ git worktree แยกกัน (`claude --worktree <branch>`)

## Commit

- ใช้ Conventional Commits: `feat`, `fix`, `docs`, `refactor`, `test`, `chore`, `style`, `perf`
- Subject สั้น ใช้ประโยคคำสั่ง และไม่มีจุดท้าย เช่น `feat: add course list page`
- 1 commit ต่อ 1 เรื่อง ไม่รวมงานที่ไม่เกี่ยวกัน
- ห้าม commit ไฟล์ secrets (`.env*` ยกเว้น `.env.example`), `node_modules/`, `dist/`, `.angular/`, `.claude/settings.local.json`

## Pull Request

- PR body ต้องมี: สรุปการเปลี่ยนแปลง, root cause (ถ้าเป็น fix), วิธีแก้, วิธีทดสอบ, ผลกระทบ/ความเสี่ยง
- ต้องมีคนรีวิวก่อน merge และ **Claude ห้าม merge เอง**
- หลัง merge ให้ลบ branch ทั้ง remote และ local แล้ว `git pull --prune`

## สิ่งที่ต้องรอผู้ใช้สั่งเท่านั้น

commit, push, เปิด PR, merge, ลบ branch, `reset --hard`, `push --force` และการเขียนทับ history ทุกแบบ
