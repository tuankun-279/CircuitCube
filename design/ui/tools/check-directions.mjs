// Usage: node design/ui/tools/check-directions.mjs round-NN   (run from design/ui)
import fs from 'node:fs'; import path from 'node:path'; import crypto from 'node:crypto';
const root = process.cwd(), round = process.argv[2];
if (!round) { console.error('usage: check-directions.mjs round-NN'); process.exit(2); }
const ART = /\.(png|jpe?g|webp|gif|svg|ttf|otf|woff2?|mp3|ogg|wav)$/i;
const walk = d => !fs.existsSync(d) ? [] : fs.readdirSync(d, { withFileTypes: true })
  .flatMap(e => e.isDirectory() ? walk(path.join(d, e.name)) : [path.join(d, e.name)]);
const hash = f => crypto.createHash('sha256').update(fs.readFileSync(f)).digest('hex');
const locked = new Set(walk(path.join(root, 'locked')).filter(f => ART.test(f)).map(hash));
const seen = new Map(); let bad = 0;                       // hash -> "round/direction/file"
const dirs = r => fs.readdirSync(path.join(root, r), { withFileTypes: true })
  .filter(e => e.isDirectory() && /^[A-E]-/.test(e.name)).map(e => e.name);
const rounds = fs.readdirSync(root).filter(n => /^round-\d+$/.test(n)).sort();
for (const r of rounds) {
  if (r > round) continue;
  const ds = dirs(r);
  if (r === round && ds.length !== 5) { console.error(`FAIL ${r}: ${ds.length} directions, need 5`); bad++; }
  for (const d of ds) for (const f of walk(path.join(root, r, d)).filter(f => ART.test(f))) {
    const h = hash(f), where = `${r}/${d}/${path.relative(path.join(root, r, d), f)}`;
    if (locked.has(h)) continue;                            // exact copy of a locked file is allowed
    if (seen.has(h)) { const o = seen.get(h);
      if (r === round || o.split('/')[0] === round) { console.error(`FAIL duplicate art: ${where} == ${o}`); bad++; } }
    else seen.set(h, where);
  }
}
const lockedMd = path.join(root, 'locked.md');
if (fs.existsSync(lockedMd)) for (const m of fs.readFileSync(lockedMd, 'utf8').matchAll(/`(locked\/[^`]+)`\s*\|\s*([0-9a-f]{64})/g)) {
  const f = path.join(root, m[1]);
  if (!fs.existsSync(f) || hash(f) !== m[2]) { console.error(`FAIL locked file changed or missing: ${m[1]}`); bad++; }
}
console.log(bad ? `${bad} problem(s)` : 'OK'); process.exit(bad ? 1 : 0);
