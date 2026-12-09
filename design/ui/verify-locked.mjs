import fs from 'node:fs'; import crypto from 'node:crypto';
const md = fs.existsSync('locked.md') ? fs.readFileSync('locked.md', 'utf8') : '';
let bad = 0, n = 0;
for (const m of md.matchAll(/`(locked\/[^`]+)`\s*\|\s*([0-9a-f]{64})/g)) {
  n++;
  const ok = fs.existsSync(m[1]) && crypto.createHash('sha256').update(fs.readFileSync(m[1])).digest('hex') === m[2];
  if (!ok) { console.error('FAIL locked file changed or missing: ' + m[1]); bad++; }
}
console.log(bad ? bad + ' problem(s)' : `OK (${n} locked file(s))`); process.exit(bad ? 1 : 0);
