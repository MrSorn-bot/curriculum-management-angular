# คู่มือใช้ Claude Code ให้มีประสิทธิภาพ (สำหรับผู้พัฒนา)

สรุปจากเอกสารคอร์สใน `course-materials/` (Bootcamp, Masterclass, Linkbase) และปรับให้ใช้กับโปรเจกต์ Angular นี้

## 1. ข้อควรทำ / ข้อควรหลีกเลี่ยง

| ✅ ควรทำ | ❌ ควรหลีกเลี่ยง |
| --- | --- |
| แบ่งงานเป็นชิ้นเล็ก ทำทีละฟีเจอร์ | สั่ง "สร้างระบบทั้งหมด" ในครั้งเดียว |
| ทำ Spec → Plan → Implement แล้วตรวจ plan ก่อนให้ลงมือ | ให้เขียนโค้ดทันทีทั้งที่ requirement ยังไม่ชัด |
| ตอบ Open Questions ใน spec ให้ครบ | ปล่อยให้ AI เดาเอง |
| ระบุไฟล์ด้วย `@path/file` หรือเปิดไฟล์ใน VS Code | ให้ AI ไล่หาเองทั้งโปรเจกต์ |
| บอกขอบเขตชัดๆ เช่น "ยังไม่ต้องแก้ไฟล์", "ไม่ต้อง commit" | ปล่อยให้ AI ตัดสินใจเองว่าจะทำถึงไหน |
| บอก "ไม่ทำอะไร" ด้วย เช่น "ยังไม่ต้องทำ redirect", "ไม่ต้อง mock" | พูดแค่สิ่งที่อยากได้ |
| ทดสอบในเบราว์เซอร์เองก่อนสั่ง commit | เชื่อว่าเสร็จเพราะ AI บอกว่าเสร็จ |
| ใช้ `/clear` เมื่อเริ่มงานใหม่ที่ไม่เกี่ยวกับงานเดิม | คุยยาวใน session เดียวหลายเรื่อง |
| ใช้ `/compact` เมื่อ context เริ่มเต็ม และดูด้วย `/context` | ปล่อยจน auto-compact ตัดข้อมูลสำคัญ |
| ปิด MCP ที่ไม่ได้ใช้ (`/mcp` → Disable) | เปิด MCP ทุกตัวไว้ตลอด เพราะเปลือง token |
| ใช้ Plan Mode (Shift+Tab) กับงานใหญ่ | ใช้ auto-accept กับงานที่ยังไม่มีแผน |
| ใช้ `/rewind` ย้อนกลับเมื่อ AI ไปผิดทาง | สั่งแก้ทับซ้ำไปเรื่อยๆ |
| เก็บความรู้ถาวรใน CLAUDE.md/rules และกฎที่ "ต้องเกิดแน่ๆ" ใน Hooks | พิมพ์กฎเดิมซ้ำทุก session |
| เลือกโมเดลตามงาน: Haiku งานง่าย, Sonnet งานประจำวัน, Opus งานออกแบบหรืองานซับซ้อน | ใช้โมเดลใหญ่สุดกับทุกงาน |

## 2. เลือกเครื่องมือให้ถูก

| ต้องการ | ใช้ | ที่อยู่ |
| --- | --- | --- |
| กฎที่ใช้ทุกงาน | `CLAUDE.md` | root |
| กฎรายเรื่อง/รายประเภทไฟล์ | Rules (ใช้ `paths:` ให้โหลดเฉพาะเมื่อจำเป็น) | `.claude/rules/` |
| Workflow ที่ทำซ้ำ (plan, test, review) | Skills | `.claude/skills/<name>/SKILL.md` |
| ผู้เชี่ยวชาญที่ทำงานใน context แยก | Subagents | `.claude/agents/<name>.md` |
| สิ่งที่ "ต้องเกิด" 100% เช่น บล็อกการแก้ `.env` | Hooks | `.claude/settings.json` |
| ข้อมูล/เครื่องมือภายนอก (docs, browser) | MCP | `.mcp.json` (project scope) |

> หลักจำ: **CLAUDE.md = ขอให้ทำ**, **Hook = บังคับให้เกิด**

## 3. Prompt Templates

### วิเคราะห์ bug (ยังไม่ให้แก้)
```text
Investigate <อาการ> in @src/app/<file>. Tell me the root cause — which file, which method,
and why it fails. Check whether the same pattern exists elsewhere, but do not propose fixes
for those. Do not edit any files yet.
```

### ให้ลงมือหลังอนุมัติ plan
```text
Plan looks good. Implement it following CLAUDE.md and .claude/rules.
Do not start the app or run tests. Do not commit until I say so.
```

### เขียน Spec
```text
Spec the <feature> in @src/app/features/<feature>/. Requirements: <...>.
Out of scope: <...>. List open questions instead of guessing.
Save to specs/<feature>.md only.
```

### วางแผน
```text
Plan the feature described in @specs/<feature>.md. End with 3–6 QA scenarios.
Just save the plan to plans/<feature>.md for now — no code.
```

### ใช้เอกสารล่าสุด
```text
Using Context7, look up the Angular 21 docs for <API>. Then <task>.
Use the exact API from the fetched docs — don't rely on older patterns.
```

### Review ก่อน commit
```text
Review the uncommitted changes (git diff + git diff --staged) for correctness, readability,
security, performance and accessibility. Give file:line references, ranked by severity.
Do not change any files until I approve.
```

### Commit / PR (หลังทดสอบเองแล้ว)
```text
The fix is validated. Commit with a Conventional Commits message, push the branch and open a PR.
The PR body should cover root cause, the fix and how it was tested. Do not merge it.
```

## 4. สิ่งที่ตั้งค่าไว้แล้ว

| ประเภท | รายการ | ไฟล์ |
| --- | --- | --- |
| Skills | `spec-feature`, `plan-feature`, `create-feature`, `write-tests`, `run-qa-suite`, `review-changes` | `.claude/skills/` |
| Subagents | `code-quality-reviewer`, `security-auditor`, `performance-reviewer`, `accessibility-specialist`, `bug-investigator` | `.claude/agents/` |
| MCP | `context7`, `playwright` | `.mcp.json` |
| Hook | `protect-files` บล็อก `.env*` และ `package-lock.json` | `.claude/settings.json`, `.claude/hooks/` |

ยังเหลือ: `git init` และเชื่อม GitHub repo เพื่อใช้กฎใน `.claude/rules/git.md` และ plugin `commit-commands`

## 5. ตัวอย่างการใช้ทั้ง Feature Loop

```text
/spec-feature หน้ารายการหลักสูตร แสดงชื่อ รหัส หน่วยกิต ค้นหาตามชื่อได้ ยังไม่ต้องต่อ API ใช้ mock data
   → ตอบ Open Questions
/plan-feature @specs/course-list.md
   → ตรวจแผน แล้วตอบ "อนุมัติ"
/create-feature
   → เปิด npm start แล้วลองดูหน้าเว็บเอง
/write-tests
/run-qa-suite
/review-changes
   → เลือกข้อที่จะให้แก้
```

แก้ bug: `ใช้ bug-investigator หาสาเหตุที่ <อาการ> ทำงานใน background แล้วรายงานกลับมา`

> ถ้าพิมพ์เป็นภาษาธรรมดาแทน `/ชื่อ-skill` Claude ก็จะเลือก skill ให้เองจาก description
