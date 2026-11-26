// Előnézeti galéria: node gallery.mjs <időszak-mappa>   → <mappa>/index.html
import { readFileSync, writeFileSync, existsSync } from 'node:fs';
import { join, resolve } from 'node:path';

const dir = resolve(process.argv[2] ?? '.');
const plan = JSON.parse(readFileSync(join(dir, 'plan.json'), 'utf8'));
const esc = s => String(s ?? '').replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const days = ['vasárnap', 'hétfő', 'kedd', 'szerda', 'csütörtök', 'péntek', 'szombat'];

const cards = plan.posts.map(p => {
    const folder = p.id;
    const textFile = join(dir, folder, p.text ?? 'post.md');
    const text = existsSync(textFile) ? readFileSync(textFile, 'utf8') : '(hiányzik a post.md)';
    const d = new Date(`${p.date}T12:00:00`);
    const media = [
        p.image ? `<img src="${esc(folder)}/${esc(p.image)}" loading="lazy">` : '',
        p.video ? `<video src="${esc(folder)}/${esc(p.video)}" controls muted loop playsinline></video>` : '',
    ].join('');
    return `<article>
  <header><b>${esc(p.date)} (${days[d.getDay()]}) ${esc(p.time ?? '')}</b>
    <span class="tag">${esc(p.type ?? '')}</span><span class="st st-${esc(p.status)}">${esc(p.status ?? '')}</span></header>
  <h2>${esc(p.title ?? folder)}</h2>
  <div class="media">${media}</div>
  <pre>${esc(text)}</pre>
  ${p.error ? `<p class="err">${esc(p.error)}</p>` : ''}
</article>`;
}).join('\n');

writeFileSync(join(dir, 'index.html'), `<!DOCTYPE html><html lang="hu"><head><meta charset="utf-8">
<title>Szállástér posztok – ${esc(plan.period)}</title>
<style>
body{font-family:'Segoe UI',system-ui,sans-serif;background:#f4f6f5;color:#23312a;margin:0;padding:32px}
h1{color:#1f513f;margin:0 0 6px}.meta{color:#6d7a73;margin-bottom:28px}
main{display:grid;grid-template-columns:repeat(auto-fill,minmax(380px,1fr));gap:24px}
article{background:#fff;border-radius:16px;box-shadow:0 6px 24px rgba(22,36,30,.1);padding:20px}
header{display:flex;gap:8px;align-items:center;font-size:14px}
.tag{background:rgba(200,162,75,.18);color:#8a6d27;border-radius:99px;padding:2px 10px}
.st{margin-left:auto;border-radius:99px;padding:2px 10px;background:#eee}
.st-scheduled,.st-posted{background:#d9f0e4;color:#2f8a5a}.st-failed{background:#fbe0e3;color:#d24a5c}
h2{font-size:18px;margin:10px 0}.media{display:flex;gap:8px}
.media img,.media video{width:100%;max-height:420px;object-fit:contain;border-radius:10px;background:#16241e;min-width:0;flex:1}
pre{white-space:pre-wrap;font-family:inherit;font-size:14px;line-height:1.5;background:#f4f6f5;padding:12px;border-radius:10px}
.err{color:#d24a5c}
</style></head><body>
<h1>🏡 Szállástér – Facebook posztok</h1>
<div class="meta">${esc(plan.period)} · ${plan.posts.length} poszt · ${esc(plan.group ?? '')}</div>
<main>${cards}</main></body></html>`);
console.log(`Galéria: ${join(dir, 'index.html')}`);
