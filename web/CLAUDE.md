# CLAUDE.md

คู่มือโปรเจกต์สำหรับ Claude Code โหลดทุก session ไฟล์นี้จึงเก็บเฉพาะเรื่องที่ต้องรู้ทุกงาน
กฎรายเรื่องแยกไว้ใน `.claude/rules/` (บางไฟล์โหลดเฉพาะตอนแตะไฟล์ที่เกี่ยวข้อง)

## Project

CurriculumandCourse-ng: เว็บแอป Angular สำหรับจัดการหลักสูตรและรายวิชา (เริ่มโปรเจกต์ ยังไม่มีฟีเจอร์)

- Angular 21 (standalone components, signals, zoneless), TypeScript 5.9 strict
- Tailwind CSS 4 ผ่าน PostCSS (`@import 'tailwindcss'` ใน `src/styles.css`)
- Unit test: Vitest ผ่าน `@angular/build:unit-test`
- Format: Prettier (`printWidth: 100`, single quote, parser `angular` สำหรับ `.html`), indent 2 spaces

## Commands

```bash
npm install          # ติดตั้ง dependencies (ต้องทำก่อน ไม่งั้น VS Code จะแดงทั้งโปรเจกต์)
npm start            # ng serve -> http://localhost:4200
npm run build        # ng build (production) -> dist/CurriculumandCourse-ng
npm test             # ng test (Vitest)
npx tsc -p tsconfig.app.json --noEmit   # type-check อย่างเดียว
npx prettier --write <files>            # format
npx ng generate component <path/name>   # สร้าง component ใหม่
```

## Repository Structure

```text
src/
  main.ts              bootstrap แอป
  styles.css           global styles + Tailwind
  app/
    app.ts|html|css    root component
    app.config.ts      providers ระดับแอป
    app.routes.ts      routes หลัก
public/                static assets (favicon ฯลฯ)
specs/                 สเปกฟีเจอร์ (What) — สร้างเมื่อเริ่มฟีเจอร์แรก
plans/                 แผนเทคนิค (How) — ชื่อไฟล์ตาม branch หรือชื่อฟีเจอร์
docs/                  เอกสารโปรเจกต์ (ดู Project Docs)
course-materials/      เอกสารคอร์ส Claude Code ใช้อ้างอิงเท่านั้น ไม่ใช่โค้ดของแอป
```

## Golden Rules (ทุกงาน)

1. **คิดก่อนทำ**: ฟีเจอร์ใหม่หรืองานที่แตะหลายไฟล์ต้องทำตามลำดับ Spec → Plan → รออนุมัติ → Implement (ดู `.claude/rules/workflow.md`)
2. **ทำเฉพาะที่สั่ง**: ไม่ขยายขอบเขต ไม่ refactor ส่วนที่ไม่เกี่ยว ถ้าเจอปัญหาอื่นให้แจ้งไว้ ไม่ต้องแก้
3. **ใช้เอกสารเวอร์ชันปัจจุบัน**: ก่อนเขียนโค้ดที่ผูกกับ API ของ Angular, Tailwind 4, Vitest หรือ library อื่น ให้เช็กเอกสารล่าสุดก่อน (Context7 MCP ถ้ามี ไม่งั้นดูจาก type ใน `node_modules` หรือ angular.dev) และห้ามเดาจาก training data ถ้าเช็กไม่ได้ต้องบอก
4. **ตรวจก่อนบอกว่าเสร็จ**: อย่างน้อยต้อง type-check หรือ build ผ่าน ถ้ายังไม่ได้รันอะไรต้องบอกตรงๆ
5. **Git**: ห้าม commit, push, merge หรือเปิด PR จนกว่าผู้ใช้จะสั่ง
6. **Secrets**: ห้ามเขียน key, token หรือ password ลงโค้ด เอกสาร หรือ commit
7. **รายงานสั้น**: จบงานด้วยสรุป 2–3 บรรทัดว่าทำอะไร แก้ไฟล์ไหน และตรวจด้วยวิธีไหน

## Rules Index

| ไฟล์ | เรื่อง | โหลดเมื่อ |
| --- | --- | --- |
| `.claude/rules/workflow.md` | Spec → Plan → Implement → Test → Review | ทุก session |
| `.claude/rules/git.md` | Branch, Conventional Commits, PR | ทุก session |
| `.claude/rules/security.md` | Secrets, input, ไฟล์ที่ห้ามแตะ | ทุก session |
| `.claude/rules/angular.md` | แนวทาง Angular 21 | แตะไฟล์ใน `src/` |
| `.claude/rules/coding-standards.md` | TypeScript, การตั้งชื่อ, error handling | แตะไฟล์ `.ts`/`.html` |
| `.claude/rules/testing.md` | Vitest และ QA | แตะไฟล์ `.ts` |

## Skills (`.claude/skills/`)

ลำดับการทำงานของฟีเจอร์: `spec-feature` → `plan-feature` → (อนุมัติ) → `create-feature` → `write-tests` → `run-qa-suite` → `review-changes` → commit

| Skill | ใช้ทำอะไร |
| --- | --- |
| `spec-feature` | เขียนสเปก (What) ลง `specs/` พร้อม Open Questions |
| `plan-feature` | วางแผน (How) + QA Scenarios แล้วรออนุมัติ บันทึกลง `plans/` |
| `create-feature` | เขียนโค้ดตามแผน (ไม่เขียน test ไม่ commit) |
| `write-tests` | เขียนและรัน Vitest unit test |
| `run-qa-suite` | QA ผ่าน Playwright MCP ที่ `localhost:4200` |
| `review-changes` | ให้ subagent ตรวจหลายด้านพร้อมกัน แล้วขออนุมัติก่อนแก้ |

## Subagents (`.claude/agents/`)

| Agent | หน้าที่ | สิทธิ์ |
| --- | --- | --- |
| `code-quality-reviewer` | readability, naming, Angular patterns, type safety | อ่านอย่างเดียว |
| `security-auditor` | secrets, XSS, auth, input, dependencies | อ่านอย่างเดียว |
| `performance-reviewer` | change detection, signals, bundle, RxJS | อ่านอย่างเดียว |
| `accessibility-specialist` | WCAG 2.2 AA | อ่านอย่างเดียว |
| `bug-investigator` | หา root cause ของ bug ที่ซับซ้อน | แก้ได้เมื่ออนุมัติ |

## MCP (`.mcp.json`) และ Hooks (`.claude/settings.json`)

- **context7**: เอกสาร library เวอร์ชันล่าสุด ใช้ก่อนเขียนโค้ดที่ผูกกับ API ของ Angular/Tailwind/Vitest
- **playwright**: ควบคุมเบราว์เซอร์สำหรับ QA (ปิดใน `/mcp` เมื่อไม่ใช้ เพื่อประหยัด context)
- **protect-files hook**: บล็อกการแก้ `.env*` (ยกเว้น `.env.example`) และการแก้ `package-lock.json` ด้วยมือ ถ้าถูกบล็อกห้ามหาทางเลี่ยง

## Project Docs

เมื่อสร้างไฟล์ใหม่ใน `docs/` ให้เพิ่มลงตารางนี้ 1 บรรทัด: ไฟล์นั้นเรื่องอะไร และควรอ่านเมื่อไร

| ไฟล์ | เนื้อหา / ควรอ่านเมื่อ |
| --- | --- |
| `docs/ai-workflow-guide.md` | คู่มือสำหรับคน: วิธีสั่งงาน AI และ prompt template (Claude ไม่ต้องอ่านถ้าไม่ได้ถูกถาม) |
