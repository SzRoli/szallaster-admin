// Minden oldalbetöltéskor befecskendezve (addInitScript). Három dolgot csinál:
//  1) demó-maszkolás: valódi/teszt nevek, e-mailek, iCal címek cseréje kitaláltra,
//  2) a vezérlőpult statisztikájának mintaadatai,
//  3) videós réteg: felirat, jelenetcímke, érintésjelző, intro/outro kártya.
(() => {
  try { localStorage.setItem('szallaster_onboarding_done', '1'); } catch (e) {}

  const REPL = [
    [/Szepesi Roland|Roland Szepesi/g, 'Kovács Anna'],
    [/Teszt Telefonos Vendég/g, 'Nagy Péter'],
    [/Teszt Második Vendég/g, 'Tóth Eszter'],
    [/Apartman Teszt/g, 'Balaton Apartman'],
    [/TESZT SZÁLLODA/g, 'TÓPART HOTEL'],
    [/Teszt Szálloda/g, 'Tópart Hotel'],
    [/teszt panzió/gi, 'Napfény Panzió'],
    [/(^|[^\d ])100 Ft/g, '$132 000 Ft'],
    [/^\s*Teszt\s*$/g, 'Tópart Szállások'],
    [/[\w.+-]+@[\w-]+\.[\w.]+/g, 'info@toparthotel.hu'],
    [/\bLejárt\b/g, 'Aktív'],
    [/Inaktív/g, 'Aktív'],
    [/Nincs érvényes árszabály — a szállás nem foglalható\./g, 'Foglalható – minden beállítás kész.'],
    [/(\d+) érvényes árszabály|0 érvényes árszabály/g, '3 érvényes árszabály'],
    [/^\s*Foglalás\s*$/g, 'Szállástér'],
  ];
  const fix = s => { let o = s; for (const [re, to] of REPL) o = o.replace(re, to); return o; };

  function maskNode(root) {
    const w = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
    let n; while ((n = w.nextNode())) { const v = fix(n.nodeValue); if (v !== n.nodeValue) n.nodeValue = v; }
    root.querySelectorAll && root.querySelectorAll('input, option').forEach(el => {
      if (el.tagName === 'INPUT' && el.value) {
        if (/calendar\.google\.com/.test(el.value)) el.value = /holiday/.test(el.value)
          ? 'https://www.szallas.hu/ical/export/8f3a21c9.ics' : 'https://admin.booking.com/hotel/ical/export?t=5c1e9b0d';
        else { const v = fix(el.value); if (v !== el.value) el.value = v; }
      }
      if (el.tagName === 'OPTION') { const v = fix(el.textContent); if (v !== el.textContent) el.textContent = v; }
    });
    // iCal csatornák: "Egyéb" helyett Booking.com / Szállás.hu
    let k = 0;
    document.querySelectorAll('select').forEach(sel => {
      const opts = [...sel.options].map(o => o.text);
      if (opts.includes('Booking.com') && sel.selectedOptions[0] && /Egyéb/.test(sel.selectedOptions[0].text)) {
        const want = (k++ % 2 === 0) ? 'Booking.com' : opts.find(t => /Száll/.test(t));
        const o = [...sel.options].find(o => o.text === want); if (o) sel.value = o.value;
        const name = sel.closest('.row, form, div')?.parentElement?.querySelector('input[placeholder*="Név"], input[value="Egyéb"], input[value="Ünnepnapok"]');
        if (name) name.value = '';
      }
    });
    document.querySelectorAll('input').forEach(i => { if (i.value === 'Egyéb' || i.value === 'Ünnepnapok') i.value = ''; });
  }

  function demoStats() {
    const kpis = document.querySelectorAll('.dsh-kpi');
    const set = (lbl, val, delta) => kpis.forEach(k => {
      if (k.querySelector('.lbl')?.textContent.trim() === lbl) {
        const v = k.querySelector('.val'); if (v) v.innerHTML = val;
        const d = k.querySelector('.delta'); if (d && delta) { d.textContent = delta; d.className = 'delta up'; }
      }
    });
    set('Bevétel', '2 486 000 Ft', '▲ 18% az előző hónaphoz');
    set('Foglalások száma', '64', '▲ 9 foglalással több');
    set('Kihasználtság', '78%', '▲ 6 százalékpont');
    set('Átlagos értékelés', '9,4 <span style="font-size:.75rem;color:#9aa39b;">/ 10</span>', null);
    set('Vélemények száma', '37', '▲ 5 új vélemény');
    kpis.forEach(k => { if (k.querySelector('.lbl')?.textContent.trim() === 'Kihasználtság') {
      const c = k.querySelectorAll('svg circle')[1]; if (c) { const C = 2 * Math.PI * 26; c.setAttribute('stroke-dasharray', (0.78 * C).toFixed(2) + ' ' + C.toFixed(2)); }
    }});
    // Bevétel-diagram: egyenletes, növekvő mintasor
    const svg = document.querySelector('[data-dsh-chart] svg');
    if (svg) {
      const dots = [...svg.querySelectorAll('circle.dot')]; if (dots.length > 2) {
        const ys = [...svg.querySelectorAll('line.grid')].map(l => +l.getAttribute('y1'));
        const top = Math.min(...ys), bot = Math.max(...ys);
        const n = dots.length, pts = dots.map((d, i) => {
          const t = i / (n - 1), v = 0.28 + 0.5 * t + 0.13 * Math.sin(i * 0.9) + 0.07 * Math.sin(i * 2.3);
          return [+d.getAttribute('cx'), bot - (bot - top) * Math.min(0.95, Math.max(0.08, v))];
        });
        dots.forEach((d, i) => d.setAttribute('cy', pts[i][1].toFixed(1)));
        const line = pts.map((p, i) => (i ? 'L' : 'M') + p[0].toFixed(1) + ',' + p[1].toFixed(1)).join(' ');
        svg.querySelector('path.line')?.setAttribute('d', line);
        const area = svg.querySelector('path[fill^="url"]');
        area?.setAttribute('d', `${line} L${pts[n - 1][0]},${bot} L${pts[0][0]},${bot} Z`);
        const bw = Math.max(4, (pts[1][0] - pts[0][0]) * 0.55);
        svg.querySelectorAll('rect.bar').forEach(r => r.remove());
        const ns = 'http://www.w3.org/2000/svg';
        pts.forEach((p, i) => { const h = (bot - top) * (0.12 + 0.3 * Math.abs(Math.sin(i * 1.7)));
          const r = document.createElementNS(ns, 'rect'); r.setAttribute('class', 'bar'); r.setAttribute('rx', 3);
          r.setAttribute('x', p[0] - bw / 2); r.setAttribute('y', bot - h); r.setAttribute('width', bw); r.setAttribute('height', h);
          svg.insertBefore(r, area); });
      }
    }
  }

  const CSS = `
  #vo-root{position:fixed;inset:0;pointer-events:none;z-index:2147483000;font-family:'Segoe UI',system-ui,sans-serif}
  #vo-cap{position:absolute;left:5%;right:5%;bottom:20%;display:flex;flex-direction:column;align-items:center;gap:10px}
  #vo-label{background:#c8a24b;color:#16241e;font-weight:800;font-size:19px;letter-spacing:.3px;padding:7px 16px;border-radius:999px;
    box-shadow:0 6px 18px rgba(0,0,0,.25);opacity:0;transform:translateY(10px);transition:all .35s cubic-bezier(.2,.8,.2,1)}
  #vo-label.on{opacity:1;transform:none}
  #vo-text{background:rgba(22,36,30,.92);color:#fff;font-weight:800;font-size:30px;line-height:1.22;text-align:center;
    padding:12px 20px;border-radius:18px;box-shadow:0 10px 30px rgba(0,0,0,.35);max-width:100%;opacity:0;transition:opacity .15s}
  #vo-text.on{opacity:1}
  #vo-text b{color:#e6c97f}
  #vo-text span{display:inline-block;animation:vo-pop .22s cubic-bezier(.2,1.4,.4,1)}
  @keyframes vo-pop{from{transform:scale(.6);opacity:0}to{transform:none;opacity:1}}
  #vo-demo{position:absolute;top:8px;right:8px;font-size:11px;color:rgba(255,255,255,.8);background:rgba(0,0,0,.35);padding:2px 8px;border-radius:6px}
  #vo-tap{position:absolute;width:44px;height:44px;margin:-22px 0 0 -22px;border-radius:50%;background:rgba(200,162,75,.35);
    border:3px solid #fff;box-shadow:0 4px 14px rgba(0,0,0,.35);left:300px;top:1200px;opacity:0;
    transition:left .7s cubic-bezier(.45,0,.2,1),top .7s cubic-bezier(.45,0,.2,1),opacity .3s,transform .15s}
  #vo-tap.on{opacity:1} #vo-tap.down{transform:scale(.7)}
  .vo-ring{position:absolute;width:44px;height:44px;margin:-22px 0 0 -22px;border-radius:50%;border:3px solid #e6c97f;animation:vo-ring .55s ease-out forwards}
  @keyframes vo-ring{from{transform:scale(.6);opacity:1}to{transform:scale(2.4);opacity:0}}
  #vo-card{position:absolute;inset:0;background:radial-gradient(120% 80% at 50% 30%,#1f513f 0%,#16241e 70%);display:flex;flex-direction:column;
    align-items:center;justify-content:center;gap:18px;color:#fff;text-align:center;opacity:0;transition:opacity .5s;padding:0 30px}
  #vo-card.on{opacity:1}
  #vo-card img{width:120px;height:120px;animation:vo-float 2.4s ease-in-out infinite}
  @keyframes vo-float{50%{transform:translateY(-8px)}}
  #vo-card h1{font-size:50px;font-weight:900;margin:0;letter-spacing:-.5px;color:#fff!important}
  #vo-card h1 em{font-style:normal;color:#e6c97f}
  #vo-card p{font-size:23px;margin:0;color:#dfe8e3;font-weight:600}
  #vo-card .pill{background:#c8a24b;color:#16241e;font-weight:900;font-size:30px;padding:14px 28px;border-radius:999px;margin-top:10px}
  #vo-card .chips{display:flex;flex-wrap:wrap;gap:8px;justify-content:center;max-width:520px}
  #vo-card .chips span{border:1.5px solid rgba(230,201,127,.6);color:#e6c97f;border-radius:999px;padding:6px 12px;font-size:17px;font-weight:700}
  #vo-card .in{animation:vo-up .6s cubic-bezier(.2,.8,.2,1) both}
  @keyframes vo-up{from{transform:translateY(24px);opacity:0}to{transform:none;opacity:1}}
  /* takarítás a felvételhez */
  .bug-fab-main,[class*="bug-fab"],.ai-panel{display:none!important}
  html{scroll-behavior:auto!important}
  /* szerkesztő: álló elrendezés (panel felül, élő előnézet alul), már betöltéskor */
  .ed-main{flex-direction:column!important;height:calc(100vh - 56px)!important}
  .ed-panel{width:100%!important;max-width:none!important;height:30%!important;flex:none!important}
  .ed-preview{width:100%!important;flex:1!important;min-height:0!important}
  .ed-topbar-right .btn:not(#btnSave){display:none!important}
  `;

  function build() {
    if (document.getElementById('vo-root')) return;
    const st = document.createElement('style'); st.textContent = CSS; document.head.appendChild(st);
    const r = document.createElement('div'); r.id = 'vo-root';
    r.innerHTML = `<div id="vo-demo">Demó adatok</div><div id="vo-cap"><div id="vo-label"></div><div id="vo-text"></div></div><div id="vo-tap"></div><div id="vo-card"></div>`;
    document.body.appendChild(r);
    // lebegő "+" (AI súgó) gomb elrejtése
    document.querySelectorAll('button, a').forEach(el => {
      const cs = getComputedStyle(el);
      if (cs.position === 'fixed' && el.textContent.trim().length <= 2) el.style.display = 'none';
    });
  }

  const ease = t => t < .5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2;
  let capTimers = [];
  window.__vo = {
    scrollTo(y, ms = 1200, el) {
      const sc = el || document.scrollingElement; const y0 = sc.scrollTop, t0 = performance.now();
      return new Promise(res => { const step = now => { const t = Math.min(1, (now - t0) / ms); sc.scrollTop = y0 + (y - y0) * ease(t); t < 1 ? requestAnimationFrame(step) : res(); }; requestAnimationFrame(step); });
    },
    scrollToEl(sel, offset = 90, ms = 1200) {
      const el = document.querySelector(sel); if (!el) return Promise.resolve();
      const y = el.getBoundingClientRect().top + scrollY - offset; return this.scrollTo(Math.max(0, y), ms);
    },
    label(txt) { const l = document.getElementById('vo-label'); if (!l) return; if (!txt) { l.classList.remove('on'); return; } l.textContent = txt; l.classList.add('on'); },
    captions(text, durMs) {
      capTimers.forEach(clearTimeout); capTimers = [];
      const box = document.getElementById('vo-text'); if (!box) return;
      const words = text.split(/\s+/); const chunks = []; let cur = [];
      words.forEach(w => { cur.push(w); if (cur.join(' ').length > 22 || /[.?!,]$/.test(w) && cur.join(' ').length > 10) { chunks.push(cur.join(' ')); cur = []; } });
      if (cur.length) chunks.push(cur.join(' '));
      const total = chunks.reduce((a, c) => a + c.length, 0); let t = 0;
      chunks.forEach(c => {
        capTimers.push(setTimeout(() => {
          box.innerHTML = c.split(' ').map((w, i) => `<span style="animation-delay:${i * 60}ms">${/^(Booking|Szallas|Szállástér|ingyen|automatikus|egyedi|szezonális|statisztik)/i.test(w) ? '<b>' + w + '</b>' : w}</span>`).join(' ');
          box.classList.add('on');
        }, t));
        t += durMs * c.length / total;
      });
      capTimers.push(setTimeout(() => box.classList.remove('on'), durMs + 250));
    },
    chunk(c) {
      const box = document.getElementById('vo-text'); if (!box) return;
      if (!c) { box.classList.remove('on'); return; }
      box.innerHTML = c.split(' ').map((w, i) => `<span style="animation-delay:${i * 60}ms">${/^(Booking|Szallas|Szállástér|ingyen|automatikus|egyedi|szezonális|statisztik|naptár|szobatábl|weboldal)/i.test(w) ? '<b>' + w + '</b>' : w}</span>`).join(' ');
      box.classList.add('on');
    },
    restoreCaption(html, on) { const b = document.getElementById('vo-text'); if (b) { b.innerHTML = html; b.classList.toggle('on', !!on); } },
    tapAt(x, y) { const t = document.getElementById('vo-tap'); t.classList.add('on'); t.style.left = x + 'px'; t.style.top = y + 'px'; },
    tapPress() {
      const t = document.getElementById('vo-tap'); t.classList.add('down'); setTimeout(() => t.classList.remove('down'), 160);
      const ring = document.createElement('div'); ring.className = 'vo-ring'; ring.style.left = t.style.left; ring.style.top = t.style.top;
      document.getElementById('vo-root').appendChild(ring); setTimeout(() => ring.remove(), 600);
    },
    tapHide() { document.getElementById('vo-tap')?.classList.remove('on'); },
    card(html) { const c = document.getElementById('vo-card'); if (!html) { c.classList.remove('on'); return; } c.innerHTML = html; c.classList.add('on'); },
    hideCaptions(h) { document.getElementById('vo-cap').style.display = h ? 'none' : ''; },
    mask() { maskNode(document.body); },
    demoStats,
  };

  const start = () => {
    build(); maskNode(document.body); demoStats();
    new MutationObserver(ms => ms.forEach(m => m.addedNodes.forEach(n => {
      if (n.nodeType === 1 && !n.closest?.('#vo-root')) maskNode(n);
      else if (n.nodeType === 3) { const v = fix(n.nodeValue); if (v !== n.nodeValue) n.nodeValue = v; }
    }))).observe(document.body, { childList: true, subtree: true });
  };
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start); else start();
})();
