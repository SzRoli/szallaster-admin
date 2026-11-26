// Szállástér reklámvideó: node make.js [tts|record|build|all]
//  tts    – magyar gépi hang jelenetenként (hu-HU-TamasNeural, Microsoft Edge online hang)
//  record – a felület végigkattintása Playwright-tal, 1080x1920-as képkockák
//  build  – képkockák + hang -> out/szallaster-reklam.mp4
// Előfeltétel: fut az app (http://localhost:5187) és van auth.json (bejelentkezett munkamenet).
const fs = require('fs');
const path = require('path');
const { execFileSync } = require('child_process');
const FFMPEG = require('ffmpeg-static');
const SCENES = require('./scenes');

const BASE = 'http://localhost:5187';
const W = 600, H = 1067, DSF = 1.8;            // 600x1067 CSS px -> 1080x1920 kép
const DIR = __dirname;
const AUDIO = path.join(DIR, 'audio'), FRAMES = path.join(DIR, 'frames'), OUT = path.join(DIR, 'out');
const sleep = ms => new Promise(r => setTimeout(r, ms));

function durOf(file) {
  let txt = '';
  try { execFileSync(FFMPEG, ['-hide_banner', '-i', file], { stdio: 'pipe' }); } catch (e) { txt = String(e.stderr); }
  const m = txt.match(/Duration: (\d+):(\d+):([\d.]+)/);
  return m ? (+m[1] * 3600 + +m[2] * 60 + +m[3]) : 0;
}

async function tts() {
  const { MsEdgeTTS, OUTPUT_FORMAT } = require('msedge-tts');
  const meta = {};
  for (const s of SCENES) {
    const d = path.join(AUDIO, s.id); fs.mkdirSync(d, { recursive: true });
    const t = new MsEdgeTTS();
    await t.setMetadata('hu-HU-TamasNeural', OUTPUT_FORMAT.AUDIO_24KHZ_96KBITRATE_MONO_MP3);
    await t.toFile(d, s.say, { rate: '+20%' });
    t.close?.();
    meta[s.id] = durOf(path.join(d, 'audio.mp3'));
    console.log(s.id, meta[s.id].toFixed(2) + 's');
  }
  fs.writeFileSync(path.join(AUDIO, 'durations.json'), JSON.stringify(meta, null, 2));
}

// A felirat 2-4 szavas darabokra bontva, a darabok ideje a karakterszámmal arányos.
function chunksOf(text, durMs) {
  const words = text.split(/\s+/); const out = []; let cur = [];
  words.forEach(w => {
    cur.push(w); const len = cur.join(' ').length;
    if (len > 22 || (/[.?!,]$/.test(w) && len > 10)) { out.push(cur.join(' ')); cur = []; }
  });
  if (cur.length) out.push(cur.join(' '));
  const total = out.reduce((a, c) => a + c.length, 0); let t = 0;
  return out.map(c => { const at = t; t += durMs * c.length / total; return { c, at }; });
}

async function record() {
  const { chromium } = require('playwright');
  const durs = JSON.parse(fs.readFileSync(path.join(AUDIO, 'durations.json'), 'utf8'));
  const sc = Object.fromEntries(SCENES.map(s => [s.id, s]));
  fs.rmSync(FRAMES, { recursive: true, force: true }); fs.mkdirSync(FRAMES, { recursive: true });
  const logo = 'data:image/svg+xml;base64,' + fs.readFileSync(path.join(DIR, '..', 'forras', 'logo.svg')).toString('base64');

  const browser = await chromium.launch();
  const ctx = await browser.newContext({ viewport: { width: W, height: H }, deviceScaleFactor: DSF, storageState: path.join(DIR, 'auth.json'), locale: 'hu-HU' });
  await ctx.addInitScript({ path: path.join(DIR, 'overlay.js') });
  // Biztonság: felvétel közben semmi nem írhat az adatbázisba (csak az előnézet-renderelés mehet át).
  await ctx.route('**/*', r => {
    const req = r.request();
    if (req.method() === 'GET' || /\/Editor\/Render\//.test(req.url())) return r.continue();
    return r.fulfill({ status: 200, contentType: 'application/json', body: '{"ok":true,"success":true}' });
  });
  const page = await ctx.newPage();
  page.on('dialog', d => d.dismiss());
  await page.goto(BASE + '/Dashboard', { waitUntil: 'networkidle' });
  await sleep(500);

  // ---- videós réteg vezérlése (navigáció után újra felrakja az állapotot) ----
  const state = { label: '', chunk: '', card: null, hideCap: false };
  const vo = (fn, ...a) => page.evaluate(([fn, a]) => window.__vo && window.__vo[fn](...a), [fn, a]).catch(() => {});
  const restore = async () => {
    await page.waitForFunction(() => !!window.__vo && !!document.getElementById('vo-root'), null, { timeout: 5000 }).catch(() => {});
    await vo('hideCaptions', state.hideCap); await vo('label', state.label); await vo('chunk', state.chunk);
    if (state.card) await vo('card', state.card);
  };
  page.on('load', () => restore());
  const setLabel = l => { state.label = l; return vo('label', l); };
  const setChunk = c => { state.chunk = c; return vo('chunk', c); };
  const setCard = h => { state.card = h; return vo('card', h); };
  const hideCap = h => { state.hideCap = h; return vo('hideCaptions', h); };
  const ready = async () => { await page.waitForLoadState('load').catch(() => {}); await restore(); await sleep(200); };

  // ---- képkocka-rögzítés: képernyőkép-hurok (a screencast csak CSS-pixelben adna képet) ----
  let cdp = await ctx.newCDPSession(page);
  const frames = []; let fi = 0, recording = true;
  const withTimeout = (p, ms) => Promise.race([p, new Promise((_, rej) => setTimeout(() => rej(new Error('timeout')), ms))]);
  const loop = (async () => {
    while (recording) {
      const t = Date.now() / 1000;
      try {
        // A Playwright screenshot megvárja a kirajzolást (a nyers CDP-kép görgetés közben fehér lenne).
        const buf = await withTimeout(page.screenshot({ type: 'jpeg', quality: 90, timeout: 2000 }), 2500);
        const name = `f${String(fi++).padStart(6, '0')}.jpg`;
        fs.writeFileSync(path.join(FRAMES, name), buf);
        frames.push({ name, t: (t + Date.now() / 1000) / 2 });
      } catch (e) {

        await sleep(15);
      }
    }
  })();

  const cues = [];
  async function tap(locator, { click = true, scroll = true } = {}) {
    const el = locator.first();
    if (scroll) {
      const b0 = await el.boundingBox();
      if (b0 && (b0.y < 70 || b0.y + b0.height > H * 0.6)) {
        await page.evaluate(([y]) => window.__vo.scrollTo(Math.max(0, scrollY + y - 220), 600), [b0.y]); await sleep(630);
      }
    }
    const b = await el.boundingBox(); if (!b) return;
    await vo('tapAt', b.x + b.width / 2, b.y + b.height / 2); await sleep(560);
    await vo('tapPress'); await sleep(150);
    if (click) await el.click({ force: true, noWaitAfter: true }).catch(() => {});
  }
  // Egy jelenet: a hang és a felirat azonnal indul, a mozgás párhuzamosan fut; a jelenet
  // addig tart, amíg a hang és a mozgás is véget ér.
  let pendingLabel = null;
  // lateLabel: a jelenetcímke csak a menüváltás után jelenik meg
  async function scene(id, body, tail = 250, lateLabel = false) {
    const s = sc[id], dur = durs[id] * 1000;
    if (lateLabel) { pendingLabel = s.label; await setLabel(''); } else if (s.label) await setLabel(s.label);
    cues.push({ id, t: Date.now() / 1000 });
    const t0 = Date.now();
    const timers = chunksOf(s.cap, dur).map(({ c, at }) => setTimeout(() => setChunk(c), at));
    const endCap = setTimeout(() => setChunk(''), dur + 150);
    await body?.();
    const left = dur + tail - (Date.now() - t0); if (left > 0) await sleep(left);
    timers.forEach(clearTimeout); clearTimeout(endCap); await setChunk('');
  }
  async function navTo(sel, url) {
    await page.evaluate(() => window.__vo.scrollTo(0, 420)); await sleep(440);
    const href = await page.locator(sel).first().getAttribute('href');
    await tap(page.locator(sel), { scroll: false, click: false });
    await page.goto(BASE + (url || href), { waitUntil: 'load' }).catch(() => {}); await ready();
    if (pendingLabel) { await setLabel(pendingLabel); pendingLabel = null; }
  }
  const scrollToSel = (sel, off = 60, ms = 1100) => page.evaluate(([sel, off, ms]) => window.__vo.scrollToEl(sel, off, ms), [sel, off, ms]);
  const scrollBy = (dy, ms) => page.evaluate(([dy, ms]) => window.__vo.scrollTo(scrollY + dy, ms), [dy, ms]);
  const scrollToText = (txt, off = 80, ms = 1100) => page.evaluate(([txt, off, ms]) => {
    const x = document.evaluate(`//*[not(self::script)][contains(normalize-space(text()), "${txt}")]`, document, null, 9, null).singleNodeValue;
    if (!x) return; const y = x.getBoundingClientRect().top + scrollY - off; return window.__vo.scrollTo(Math.max(0, y), ms);
  }, [txt, off, ms]);

  // ===== 0. Intro =====
  await hideCap(true);
  await setCard(`<img class="in" src="${logo}"><h1 class="in" style="animation-delay:.1s">Szállásadó <em>vagy?</em></h1>
     <p class="in" style="animation-delay:.25s">Foglalások, árak, takarítás és saját weboldal – egyetlen felületen.</p>`);
  await sleep(300);
  await scene('intro', null, 0);
  await setCard(null); await hideCap(false);

  // ===== 1. Statisztika =====
  await scene('stats', async () => {
    await sleep(300);
    await scrollToSel('.dsh-kpi', 150, 1200); await sleep(1500);
    await scrollBy(420, 1300);
  });

  // ===== 2. Naptár =====
  await scene('calendar', async () => {
    await navTo('a[data-tour="calendar"]');
    await scrollToText('Kattints bármelyik napra', 20, 900); await sleep(200);
    await tap(page.locator('text=/^12$/'), { click: false, scroll: false }); await sleep(300);
    await vo('tapHide');
  }, 150, true);

  // ===== 3. Szezonális árazás (tömeges árszerkesztés) =====
  await scene('pricing', async () => {
    await scrollToText('Kattints bármelyik napra', 20, 500); await sleep(450);
    await tap(page.locator('button[data-bs-target="#bulkPricingModal"]'), { scroll: false });
    await sleep(600); await vo('tapHide');
  }, 100);
  await page.keyboard.press('Escape'); await sleep(250);

  // ===== 4. Szállás és szobák (varázsló) =====
  await scene('rooms', async () => {
    await navTo('a[data-tour="properties"]', '/Properties/Wizard/8');
    await tap(page.locator('#wizProgress button[data-i="6"]'), { scroll: false });
    await sleep(500); await vo('tapHide');
    await scrollToText('Ágyak', 120, 1000); await sleep(200);
    await scrollBy(380, 900);
  }, 100, true);

  // ===== 5. Szobatábla =====
  await scene('board', async () => {
    await page.goto(BASE + '/Calendar/RoomBoard', { waitUntil: 'load' }); await ready();
    await setLabel(sc.board.label); pendingLabel = null;
    await scrollToText('Szobatábla', 20, 900); await sleep(500);
    await scrollBy(520, 1300);
  }, 100, true);

  // ===== 6. Csatorna-szinkron =====
  await scene('ical', async () => {
    await navTo('a[data-tour="ical"]');
    await scrollToText('A te iCal linked', 140, 1100); await sleep(300);
    await tap(page.locator('select').filter({ hasText: 'Booking.com' }).first(), { click: false });
    await sleep(400); await vo('tapHide');
  }, 100, true);

  // ===== 7. Takarítás =====
  await scene('cleaning', async () => {
    await navTo('a[data-tour="cleaning"]');
    await scrollToText('A takarító linkje', 120, 1100); await sleep(300);
    await tap(page.locator('text=/Következő:/'), { click: false, scroll: false }); await sleep(400); await vo('tapHide');
  }, 100, true);

  // ===== 8. Saját weboldal =====
  await scene('website', async () => {
    await navTo('a[data-tour="pages"]', '/Editor/Index/7');
    await page.addStyleTag({ content: `.ed-main{flex-direction:column!important;height:calc(100vh - 56px)!important}
      .ed-panel{width:100%!important;max-width:none!important;height:30%!important;flex:none!important}
      .ed-preview{width:100%!important;flex:1!important;min-height:0!important}
      .ed-topbar-right .btn:not(#btnSave){display:none!important}` });
    await sleep(600);
    const sel = page.locator('.ed-panel select').first();
    const opts = await sel.evaluate(s => [...s.options].map(o => o.value)).catch(() => []);
    for (const v of opts.slice(1, 2)) {
      await tap(sel, { click: false, scroll: false });
      await sel.selectOption(v).catch(() => {}); await sleep(900);
    }
    await vo('tapHide');
  }, 200, true);

  // ===== 9. Outro =====
  await hideCap(true);
  await setCard(`<img class="in" src="${logo}"><h1 class="in" style="animation-delay:.1s">Szállás<em>tér</em></h1>
     <div class="chips in" style="animation-delay:.25s"><span>Booking & Szallas.hu</span><span>Szezonális árak</span><span>Takarítás</span><span>Saját weboldal</span><span>Statisztikák</span></div>
     <div class="pill in" style="animation-delay:.4s">szallaster.hu</div>
     <p class="in" style="animation-delay:.55s">Próbáld ki ingyen · nincs hűségidő</p>`);
  await sleep(250);
  await scene('outro', null, 0);
  await sleep(1500);
  const tEnd = Date.now() / 1000;
  recording = false; await loop;
  await browser.close();
  fs.writeFileSync(path.join(FRAMES, 'timeline.json'), JSON.stringify({ frames, cues, tEnd }, null, 1));
  console.log('frames:', frames.length, 'length:', (tEnd - frames[0].t).toFixed(1) + 's', 'fps:', (frames.length / (tEnd - frames[0].t)).toFixed(1));
}

function build() {
  let { frames, cues, tEnd } = JSON.parse(fs.readFileSync(path.join(FRAMES, 'timeline.json'), 'utf8'));
  fs.mkdirSync(OUT, { recursive: true });
  const t0 = frames[0].t, total = tEnd - t0;
  // oldalváltáskor felvillanó üres (fehér) képkockák kihagyása: az előző kocka marad állva
  const sizes = frames.map(f => fs.statSync(path.join(FRAMES, f.name)).size);
  const med = [...sizes].sort((a, b) => a - b)[sizes.length >> 1];
  frames = frames.filter((f, i) => i === 0 || sizes[i] > med * 0.3);
  let list = '';
  frames.forEach((f, i) => {
    const next = i + 1 < frames.length ? frames[i + 1].t : tEnd;
    list += `file '${f.name}'\nduration ${Math.max(0.001, next - f.t).toFixed(4)}\n`;
  });
  list += `file '${frames[frames.length - 1].name}'\n`;
  fs.writeFileSync(path.join(FRAMES, 'list.txt'), list);

  const args = ['-y', '-hide_banner', '-loglevel', 'error', '-f', 'concat', '-safe', '0', '-i', path.join(FRAMES, 'list.txt')];
  const filt = [];
  cues.forEach((c, i) => {
    args.push('-i', path.join(AUDIO, c.id, 'audio.mp3'));
    const ms = Math.max(0, Math.round((c.t - t0) * 1000) + 80);
    filt.push(`[${i + 1}:a]aresample=48000,adelay=${ms}|${ms}[a${i}]`);
  });
  filt.push(`${cues.map((_, i) => `[a${i}]`).join('')}amix=inputs=${cues.length}:normalize=0:dropout_transition=0[mix]`);
  filt.push(`[mix]loudnorm=I=-14:TP=-1.5:LRA=11,aresample=48000,apad=whole_dur=${total.toFixed(2)}[aout]`);
  filt.push(`[0:v]scale=1080:1920:flags=lanczos,fps=30,setsar=1,format=yuv420p[vout]`);
  args.push('-filter_complex', filt.join(';'), '-map', '[vout]', '-map', '[aout]', '-t', total.toFixed(2),
    '-c:v', 'libx264', '-preset', 'slow', '-crf', '18', '-profile:v', 'high', '-movflags', '+faststart',
    '-c:a', 'aac', '-b:a', '192k', '-ar', '48000', path.join(OUT, 'szallaster-reklam.mp4'));
  execFileSync(FFMPEG, args, { stdio: 'inherit' });
  console.log('kész:', path.join(OUT, 'szallaster-reklam.mp4'), durOf(path.join(OUT, 'szallaster-reklam.mp4')).toFixed(1) + 's');
}

(async () => {
  const step = process.argv[2] || 'all';
  if (step === 'tts' || step === 'all') await tts();
  if (step === 'record' || step === 'all') await record();
  if (step === 'build' || step === 'all') build();
})().then(() => process.exit(0)).catch(e => { console.error(e); process.exit(1); });
