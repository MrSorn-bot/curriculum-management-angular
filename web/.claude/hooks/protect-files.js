#!/usr/bin/env node
// PreToolUse hook: บล็อกการแก้ไขไฟล์ environment (.env, .env.local, .env.production, ...)
// และบล็อกการแก้ package-lock.json ด้วยมือ (ต้องเปลี่ยนผ่าน npm)
// อนุญาต .env.example / .env.sample / .env.template เพราะเป็นไฟล์ template ที่ไม่มี secret
//
// วิธีบล็อก: exit code 2 = Claude Code ยกเลิก tool call นั้น และส่งข้อความใน stderr กลับไปให้ Claude อ่าน
// exit code 0 = อนุญาตให้ทำต่อ

const path = require('node:path');

const ALLOWED_PREFIXES = ['.env.example', '.env.sample', '.env.template'];
const FILE_WRITE_TOOLS = new Set(['Write', 'Edit', 'MultiEdit', 'NotebookEdit']);

function isProtectedEnvName(name) {
  const base = name.toLowerCase();
  return /^\.env(\..+)?$/.test(base) && !ALLOWED_PREFIXES.some((p) => base.startsWith(p));
}

function block(target) {
  process.stderr.write(
    `BLOCKED: ${target} เป็นไฟล์ environment ที่ถูกป้องกัน (protect-env hook)\n` +
      'ห้ามแก้ไขโดยอัตโนมัติ ให้ถามผู้ใช้ก่อน หรือบอกให้ผู้ใช้แก้ไฟล์นี้เอง\n' +
      'ถ้าต้องการไฟล์ตัวอย่าง ให้ใช้ .env.example แทน\n',
  );
  process.exit(2);
}

// ไฟล์ที่ต้องเปลี่ยนผ่านเครื่องมือเท่านั้น ห้ามแก้ด้วยมือ (shell อย่าง npm install ยังทำได้ตามปกติ)
const TOOL_MANAGED = new Set(['package-lock.json']);

function blockToolManaged(target) {
  process.stderr.write(
    `BLOCKED: ${target} ต้องเปลี่ยนผ่าน npm เท่านั้น (protect-files hook)\n` +
      'ห้ามแก้ไฟล์นี้ตรงๆ ให้ใช้ npm install / npm uninstall แทน\n',
  );
  process.exit(2);
}

// Tools ที่เขียนไฟล์โดยตรง
function checkFileTool(input) {
  const target = input.file_path ?? input.notebook_path ?? input.path;
  if (typeof target !== 'string') return;
  const base = path.basename(target);
  if (isProtectedEnvName(base)) block(target);
  if (TOOL_MANAGED.has(base.toLowerCase())) blockToolManaged(target);
}

// Shell: บล็อกคำสั่งที่อ้างถึงไฟล์ .env และมีลักษณะเป็นการเขียน/ย้าย/ลบ
// (การอ่าน เช่น cat .env ไม่บล็อก) เป็นการตรวจแบบ heuristic ไม่ครอบคลุม 100%
function checkShell(command) {
  const envRef = /(?:^|[\s'"`=\/\\(])(\.env(?:\.[\w.-]+)?)(?=$|[\s'"`;|&)>,])/gi;
  const refs = [...command.matchAll(envRef)].map((m) => m[1]).filter(isProtectedEnvName);
  if (refs.length === 0) return;

  const writeOps =
    /(>>?|\btee\b|\bsed\s+(-\w*\s+)*-i|\bcp\b|\bmv\b|\brm\b|\bdel\b|\berase\b|\bren(ame)?\b|\btruncate\b|\btouch\b|Set-Content|Add-Content|Out-File|New-Item|Remove-Item|Copy-Item|Move-Item|Rename-Item|Clear-Content|WriteAllText|AppendAllText|writeFile)/i;
  if (writeOps.test(command)) {
    block(refs[0]);
  }
}

let raw = '';
process.stdin.setEncoding('utf8');
process.stdin.on('data', (chunk) => (raw += chunk));
process.stdin.on('end', () => {
  let payload;
  try {
    payload = JSON.parse(raw.replace(/^﻿/, '')); // ตัด BOM ที่บาง shell (เช่น PowerShell 5.1) ใส่มา
  } catch {
    process.exit(0); // อ่าน input ไม่ได้ ไม่ขวางการทำงาน
  }

  const tool = payload.tool_name ?? '';
  const input = payload.tool_input ?? {};

  if (tool === 'Bash' || tool === 'PowerShell') {
    if (typeof input.command === 'string') checkShell(input.command);
  } else if (FILE_WRITE_TOOLS.has(tool)) {
    checkFileTool(input);
  }
  process.exit(0);
});
