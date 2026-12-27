#!/usr/bin/env node
// PreToolUse hook ZCode для інструментів Bash і Read (підключений у .zcode/config.json).
// deny — руйнівне або секретне: агент не зробить навіть після підтвердження;
// ask — важливе рішення: ZCode запитає користувача;
// allow — звичайні перевірки (build, тести, lint) без зайвих підтверджень.
import fs from 'node:fs';

let raw = '';
try { raw = fs.readFileSync(0, 'utf8'); } catch { raw = ''; }
let input = {};
try { input = JSON.parse(raw); } catch { /* не JSON — далі працюємо з сирим текстом */ }

const tool = String(input.tool_name ?? '');
const toolInput = input.tool_input ?? {};
const emit = (permissionDecision, reason) => {
  const out = { hookSpecificOutput: { hookEventName: 'PreToolUse', permissionDecision } };
  if (reason) out.hookSpecificOutput.permissionDecisionReason = reason;
  process.stdout.write(JSON.stringify(out));
};

// Read: секретні файли в контекст не читаємо (AGENTS.md, правило 6). .env.example — не секрет.
const SECRET_FILE = /(^|[\\/])\.env(\.[^\\/]+)?$|appsettings\.Production\.json$|\.pem$|_key$|[\\/]secrets[\\/]/;
const isSecretPath = (p) => SECRET_FILE.test(p) && !/(^|[\\/])\.env\.example$/.test(p);

if (tool === 'Read') {
  if (isSecretPath(String(toolInput.file_path ?? ''))) {
    emit('deny', 'Файл із секретами. Значення потрібні застосунку, а не чату: локально — User Secrets, у контейнері — змінні середовища (AGENTS.md, правило 6).');
  }
  process.exit(0);
}
if (tool !== 'Bash' && tool !== '') process.exit(0);

const cmd = String(toolInput.command ?? input.command ?? raw);
const segments = cmd.split(/&&|\|\||;|\||\r?\n/).map((s) => s.trim()).filter(Boolean);

// Рекурсивне видалення з примусом: цілі, втрата яких неприйнятна.
const CRITICAL_TARGET = /^(\/|~|\$HOME|%USERPROFILE%|\.{1,2}|[A-Za-z]:[\\/]?)$|^(\/|~|\$HOME|%USERPROFILE%|[A-Za-z]:[\\/])\*$/;
const stripFlags = (args) => args.replace(/(?:^|\s)-{1,2}[A-Za-z-]+/g, ' ').match(/[^\s"']+/g) ?? [];
const rmCritical = (segment) => {
  const unix = segment.match(/(?:^|[\s;&|(])rm\s+(.+)$/i);
  if (unix) {
    const flags = (unix[1].match(/(?:^|\s)-[A-Za-z]+/g) ?? []).join('').toLowerCase();
    return flags.includes('r') && flags.includes('f') && stripFlags(unix[1]).some((t) => CRITICAL_TARGET.test(t));
  }
  const ps = segment.match(/Remove-Item\b(.+)$/i);
  if (ps && /-recurse/i.test(ps[1]) && /-force/i.test(ps[1])) {
    return stripFlags(ps[1]).some((t) => CRITICAL_TARGET.test(t.replace(/^["']|["']$/g, '')));
  }
  return false;
};

const DENY = [
  [rmCritical, 'рекурсивне видалення кореня, домашньої чи поточної папки'],
  [/\bgit\s+push\b[^|&;]*(\s-f\b|\s--force\b|\s--force-with-lease\b)/i, 'force push: main і develop захищені (docs/delivery.md §1)'],
  [/(curl|wget)[^|]*\|\s*(ba|z)?sh/, 'завантаження одразу в shell'],
  [/^(cat|less|more|head|tail|type|bat|gc|Get-Content)\b.*(\.env\b|\.env\.|appsettings\.Production)/i, 'читання секретів у контекст'],
  [/dotnet\s+ef\s+database\s+drop/i, 'видалення бази даних'],
  [/(dotnet\s+nuget\s+push|npm\s+publish)\b/i, 'публікація пакета'],
  [/chmod\s+-R\s+777|mkfs|\bdd\s+if=/i, 'небезпечна робота з диском або правами'],
];

const ASK = [
  [/\bgit\s+(commit|push|merge|rebase|tag|clean|restore|reset\s+--hard|branch\s+-D|checkout\s+--|switch\s+-[dD]|stash\s+(drop|clear))\b/i, 'git-операція — лише за явним рішенням користувача'],
  [/dotnet\s+ef\s+(migrations|database)\b/, 'зміна схеми БД — міграції лише свідомо (контракт §6)'],
  [/dotnet\s+(add|remove)\s+package|dotnet\s+tool\s+(update|add|install)|dotnet\s+nuget|dotnet\s+restore\b.*--force-evaluate/, 'зміна пакетів — лише окремим PR (ADR-0017)'],
  [/\b(npm\s+(install|i|add|update|up|uninstall)|npx|pnpm|yarn|bun)\b(?!.*tsc\s+--noEmit)/, 'новий або змінений пакет — лише окремим PR (ADR-0017)'],
  [/dotnet\s+user-secrets\s+list/, 'команда виводить секрети в чат'],
  [/\brm\s+-[A-Za-z]*[rR]|Remove-Item\b.*-Recurse|\b(rmdir|rd)\s+.*\/s/i, 'рекурсивне видалення — переконайся, що цяль правильна'],
];

// Дозволяється без питань: лише читання, збірка й перевірки. Усе інше йде звичайним шляхом ZCode.
const ALLOW = [
  /^cd(\s|$)/,
  /^git\s+(status|diff|log|show|rev-parse)\b/,
  /^git\s+branch\b(?!\s\S*\s-[dDmM]\b)/,
  /^dotnet\s+(build|test|restore)\b/,
  /^dotnet\s+format\b.*--verify-no-changes/,
  /^dotnet\s+(tool\s+(restore|list)|--version|--info|ef\s+--version|ef\s+migrations\s+list)\b/,
  /^node\s+--check\s+\S+$/,
  /^node\s+ZCode\/(smoke\/smoke-all\.js|plugins\/tools\/contrast-audit\.mjs)$/,
  /^npx\s+tsc\s+--noEmit\b/,
  /^npm\s+(ci|run\s+lint|run\s+build|run\s+test|test)\b/,
];
const ENV_PREFIX = /^(?:[A-Za-z_][A-Za-z0-9_]*=(?:"[^"]*"|'[^']*'|\S*)\s+)+/;

for (const [test, why] of DENY) {
  if (segments.some((s) => (typeof test === 'function' ? test(s) : test.test(s)) || (typeof test !== 'function' && test.test(cmd)))) {
    emit('deny', `Заблоковано hook validate-tool: ${why}. Якщо це справді треба — виконай сам у терміналі.`);
    process.exit(0);
  }
}
for (const [re, why] of ASK) {
  if (segments.some((s) => re.test(s))) {
    emit('ask', `Підтверди в сеансі: ${why}.`);
    process.exit(0);
  }
}

// Автодозвіл: кожна частина команди — з дозволеного списку, без підстановок, редиректів і не в plan-режимі.
const UNSAFE = /\$\(|`|>|>>|\beval\b|\bxargs\b|\b(bash|sh|cmd|powershell|pwsh|python\d?|node)\s+-[ce]\b|sudo/;
const planMode = /plan/i.test(String(input.permission_mode ?? ''));
const bare = segments.map((s) => s.replace(ENV_PREFIX, ''));
if (segments.length > 0 && !planMode && !UNSAFE.test(cmd) && bare.every((s) => ALLOW.some((re) => re.test(s)))) {
  emit('allow');
}
process.exit(0);
