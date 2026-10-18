/* ============================================================
   Súgó és bemutató — függőség nélküli túra-motor
   (az adatok: Views/Shared/_Onboarding.cshtml)
   Publikus API:
     OB.start(steps?)          – élő menü-bemutató (steps elhagyható → window.OnboardingSteps)
     OB.openHelp()             – a Súgó modal megnyitása
     OB.startImageTour(pages)  – képernyőképes bemutató
     OB.fromHelp(key)          – a Súgó modalból indít egy témát ('__menu' = menü-bemutató)
   ============================================================ */
(function () {
    'use strict';

    var steps = [];
    var idx = 0;
    var el = {};       // DOM cache
    var built = false;
    var curTarget = null;
    var STORAGE_KEY = 'szallaster_onboarding_done';

    function h(tag, cls, html) {
        var n = document.createElement(tag);
        if (cls) n.className = cls;
        if (html != null) n.innerHTML = html;
        return n;
    }

    function build() {
        if (built) return;
        built = true;

        el.backdrop = h('div', 'ob-backdrop');
        el.spot = h('div', 'ob-spotlight');
        el.spot.style.display = 'none';

        el.tip = h('div', 'ob-tooltip');
        el.tip.innerHTML =
            '<div class="ob-tooltip__bar"></div>' +
            '<button class="ob-x" type="button" aria-label="Kihagyás">&times;</button>' +
            '<div class="ob-tooltip__body">' +
                '<div class="ob-tooltip__icon"></div>' +
                '<h3 class="ob-tooltip__title"></h3>' +
                '<div class="ob-tooltip__text"></div>' +
            '</div>' +
            '<div class="ob-dots"></div>' +
            '<div class="ob-tooltip__footer">' +
                '<span class="ob-step-count"></span>' +
                '<div class="ob-actions">' +
                    '<button class="ob-btn ob-btn--ghost ob-prev" type="button">Vissza</button>' +
                    '<button class="ob-btn ob-btn--primary ob-next" type="button">Tovább</button>' +
                '</div>' +
            '</div>';

        document.body.appendChild(el.backdrop);
        document.body.appendChild(el.spot);
        document.body.appendChild(el.tip);

        el.icon = el.tip.querySelector('.ob-tooltip__icon');
        el.title = el.tip.querySelector('.ob-tooltip__title');
        el.text = el.tip.querySelector('.ob-tooltip__text');
        el.dots = el.tip.querySelector('.ob-dots');
        el.count = el.tip.querySelector('.ob-step-count');
        el.prev = el.tip.querySelector('.ob-prev');
        el.next = el.tip.querySelector('.ob-next');
        el.x = el.tip.querySelector('.ob-x');

        el.prev.addEventListener('click', function () { go(idx - 1); });
        el.next.addEventListener('click', function () {
            if (idx >= steps.length - 1) { end(true); } else { go(idx + 1); }
        });
        el.x.addEventListener('click', function () { end(true); });
        window.addEventListener('resize', reposition);
        document.addEventListener('keydown', onKey);
    }

    function onKey(e) {
        if (!document.body.classList.contains('ob-open')) return;
        if (e.key === 'Escape') end(true);
        else if (e.key === 'ArrowRight') { if (idx < steps.length - 1) go(idx + 1); else end(true); }
        else if (e.key === 'ArrowLeft') { if (idx > 0) go(idx - 1); }
    }

    function clamp(v, min, max) { return Math.max(min, Math.min(max, v)); }

    function dotsHtml(count, active) {
        var html = '';
        for (var i = 0; i < count; i++) {
            html += '<span class="ob-dot' + (i === active ? ' ob-dot--active' : (i < active ? ' ob-dot--done' : '')) + '"></span>';
        }
        return html;
    }

    // Tooltip elhelyezése egy téglalap (rect) köré: előbb mellé, aztán alá/fölé.
    function placeTooltip(rect) {
        var tip = el.tip;
        var tw = tip.offsetWidth, th = tip.offsetHeight;
        var m = 14, vw = window.innerWidth, vh = window.innerHeight;
        var p;
        var below = rect && rect.bottom + m + th <= vh;
        var above = rect && rect.top - m - th >= 0;
        var right = rect && rect.right + m + tw <= vw;
        var left = rect && rect.left - m - tw >= 0;
        var order = ['right', 'below', 'above', 'left'];
        for (var i = 0; i < order.length && !p; i++) {
            var o = order[i];
            if (o === 'right' && right) p = { left: rect.right + m, top: clamp(rect.top + rect.height / 2 - th / 2, m, vh - th - m) };
            else if (o === 'below' && below) p = { top: rect.bottom + m, left: clamp(rect.left, m, vw - tw - m) };
            else if (o === 'above' && above) p = { top: rect.top - m - th, left: clamp(rect.left, m, vw - tw - m) };
            else if (o === 'left' && left) p = { left: rect.left - m - tw, top: clamp(rect.top + rect.height / 2 - th / 2, m, vh - th - m) };
        }
        if (!p) p = { left: (vw - tw) / 2, top: (vh - th) / 2 };
        tip.style.left = Math.round(p.left) + 'px';
        tip.style.top = Math.round(p.top) + 'px';
    }

    function placeSpotlight(rect) {
        var pad = 6;
        el.spot.style.top = (rect.top - pad) + 'px';
        el.spot.style.left = (rect.left - pad) + 'px';
        el.spot.style.width = (rect.width + pad * 2) + 'px';
        el.spot.style.height = (rect.height + pad * 2) + 'px';
    }

    function reposition() {
        if (!document.body.classList.contains('ob-open')) return;
        if (curTarget && curTarget.getClientRects().length) {
            var r = curTarget.getBoundingClientRect();
            placeSpotlight(r);
            placeTooltip(r);
        } else {
            placeTooltip(null);
        }
    }

    function isVisible(t) {
        if (!t || !t.getClientRects().length) return false;
        var cs = getComputedStyle(t);
        return cs.display !== 'none' && cs.visibility !== 'hidden';
    }

    function show() {
        var s = steps[idx];
        el.icon.textContent = s.icon || '✨';
        el.title.textContent = s.title || '';
        el.text.innerHTML = s.html || '';
        el.count.textContent = (idx + 1) + ' / ' + steps.length;
        el.prev.style.visibility = idx === 0 ? 'hidden' : 'visible';
        el.next.textContent = idx === steps.length - 1 ? 'Befejezés' : 'Tovább';
        el.dots.innerHTML = dotsHtml(steps.length, idx);

        var target = s.selector ? document.querySelector(s.selector) : null;
        if (isVisible(target)) {
            curTarget = target;
            try { target.scrollIntoView({ block: 'center', behavior: 'smooth' }); } catch (e) {}
            el.backdrop.classList.remove('ob-dim');
            el.spot.style.display = 'block';
            setTimeout(function () {
                if (!curTarget) return;
                var r = curTarget.getBoundingClientRect();
                placeSpotlight(r);
                placeTooltip(r);
            }, 130);
        } else {
            curTarget = null;
            el.spot.style.display = 'none';
            el.backdrop.classList.add('ob-dim');
            requestAnimationFrame(function () { placeTooltip(null); });
        }

        el.backdrop.classList.add('ob-show');
        el.tip.classList.add('ob-show');
    }

    function go(i) {
        if (i < 0 || i >= steps.length) return;
        idx = i;
        el.tip.classList.remove('ob-show');
        setTimeout(show, 120);
    }

    function start(list) {
        steps = list || window.OnboardingSteps || [];
        if (!steps.length) return;
        build();
        idx = 0;
        document.body.classList.add('ob-open');
        show();
    }

    function end(markDone) {
        document.body.classList.remove('ob-open');
        if (el.backdrop) el.backdrop.classList.remove('ob-show', 'ob-dim');
        if (el.tip) el.tip.classList.remove('ob-show');
        if (el.spot) el.spot.style.display = 'none';
        curTarget = null;
        if (markDone) { try { localStorage.setItem(STORAGE_KEY, '1'); } catch (e) {} }
    }

    function helpModal() {
        var m = document.getElementById('helpModal');
        return m && window.bootstrap ? bootstrap.Modal.getOrCreateInstance(m) : null;
    }

    function openHelp() {
        var fab = document.querySelector('.bug-fab-wrap');
        if (fab) fab.classList.remove('open');
        var inst = helpModal();
        if (inst) inst.show();
    }

    function maybeAutoStart() {
        // Friss regisztráció után a szerver jelzi; egyébként csak az első belépéskor fut le magától.
        var forced = window.__startOnboarding === true;
        var seen = false;
        try { seen = localStorage.getItem(STORAGE_KEY) === '1'; } catch (e) {}
        if (forced || !seen) {
            // Rögtön megjelöljük, hogy ne ugorjon fel minden oldalbetöltésnél (a Súgóból bármikor újraindítható).
            try { localStorage.setItem(STORAGE_KEY, '1'); } catch (e) {}
            setTimeout(function () { start(); }, forced ? 600 : 900);
        }
    }

    // ========================================================
    // Képes (screenshot) bemutató — kiemelt régiókkal a képeken
    // ========================================================
    var iEl = {}, iSteps = [], iIdx = 0, iBuilt = false, iCurImg = null;

    function iBuild() {
        if (iBuilt) return;
        iBuilt = true;
        iEl.overlay = h('div', 'obi-overlay');
        iEl.overlay.innerHTML =
            '<button class="obi-close" type="button" aria-label="Bezárás">&times;</button>' +
            '<div class="obi-stage"><img class="obi-img" alt=""></div>' +
            '<div class="obi-spot"></div>' +
            '<svg class="obi-arrow"><defs>' +
                '<marker id="obiHead" markerWidth="11" markerHeight="11" refX="7" refY="5" orient="auto">' +
                '<path d="M0,0 L9,5 L0,10 Z" fill="#e6c878"></path></marker>' +
                '</defs><path class="obi-arrow-path" marker-end="url(#obiHead)"></path></svg>' +
            '<div class="obi-panel"><div class="obi-tip">' +
                '<div class="ob-tooltip__bar"></div>' +
                '<div class="obi-tip__body">' +
                    '<div class="obi-tip__imgtitle"></div>' +
                    '<h3 class="ob-tooltip__title"></h3>' +
                    '<div class="ob-tooltip__text"></div>' +
                '</div>' +
                '<div class="ob-dots"></div>' +
                '<div class="ob-tooltip__footer">' +
                    '<span class="ob-step-count"></span>' +
                    '<div class="ob-actions">' +
                        '<button class="ob-btn ob-btn--ghost obi-prev" type="button">Vissza</button>' +
                        '<button class="ob-btn ob-btn--primary obi-next" type="button">Tovább</button>' +
                    '</div>' +
                '</div>' +
            '</div></div>';
        document.body.appendChild(iEl.overlay);

        iEl.img = iEl.overlay.querySelector('.obi-img');
        iEl.spot = iEl.overlay.querySelector('.obi-spot');
        iEl.arrowPath = iEl.overlay.querySelector('.obi-arrow-path');
        iEl.tip = iEl.overlay.querySelector('.obi-tip');
        iEl.imgtitle = iEl.overlay.querySelector('.obi-tip__imgtitle');
        iEl.title = iEl.overlay.querySelector('.ob-tooltip__title');
        iEl.text = iEl.overlay.querySelector('.ob-tooltip__text');
        iEl.dots = iEl.overlay.querySelector('.ob-dots');
        iEl.count = iEl.overlay.querySelector('.ob-step-count');
        iEl.prev = iEl.overlay.querySelector('.obi-prev');
        iEl.next = iEl.overlay.querySelector('.obi-next');
        iEl.close = iEl.overlay.querySelector('.obi-close');

        iEl.prev.addEventListener('click', function () { iGo(iIdx - 1); });
        iEl.next.addEventListener('click', function () { if (iIdx >= iSteps.length - 1) iEnd(); else iGo(iIdx + 1); });
        iEl.close.addEventListener('click', iEnd);
        iEl.img.addEventListener('load', iPosition);
        window.addEventListener('resize', iPosition);
        document.addEventListener('keydown', function (e) {
            if (!iEl.overlay.classList.contains('ob-show')) return;
            if (e.key === 'Escape') iEnd();
            else if (e.key === 'ArrowRight') { if (iIdx < iSteps.length - 1) iGo(iIdx + 1); else iEnd(); }
            else if (e.key === 'ArrowLeft') { if (iIdx > 0) iGo(iIdx - 1); }
        });
    }

    function iFlatten(pages) {
        var arr = [];
        pages.forEach(function (pg) {
            (pg.hotspots || []).forEach(function (hs) {
                arr.push({ image: pg.image, imageTitle: pg.title, rect: hs, title: hs.title, html: hs.html });
            });
        });
        return arr;
    }

    var arrowRAF = null, arrowUntil = 0;

    function iVertical() {
        return window.matchMedia && window.matchMedia('(max-width: 900px)').matches;
    }

    // Nyíl rajzolása a fix panel (tip) felől a kiemelt régió (spot) felé
    function drawArrow(sr) {
        if (!iEl.arrowPath) return;
        var tr = iEl.tip.getBoundingClientRect();
        var sx, sy, ex, ey, cx, cy;
        if (!iVertical()) {
            sx = tr.left; sy = tr.top + tr.height / 2;
            ex = sr.left + sr.width; ey = sr.top + sr.height / 2;
            if (ex > sx - 10) ex = Math.min(sr.left + sr.width / 2, sx - 10);
            cx = (sx + ex) / 2; cy = Math.min(sy, ey) - Math.min(70, Math.abs(sx - ex) * 0.28);
        } else {
            sx = tr.left + tr.width / 2; sy = tr.top;
            ex = sr.left + sr.width / 2; ey = sr.top + sr.height;
            if (ey > sy - 10) ey = Math.min(sr.top + sr.height / 2, sy - 10);
            cx = Math.min(sx, ex) - Math.min(70, Math.abs(sy - ey) * 0.28); cy = (sy + ey) / 2;
        }
        iEl.arrowPath.setAttribute('d', 'M ' + sx + ' ' + sy + ' Q ' + cx + ' ' + cy + ' ' + ex + ' ' + ey);
    }

    function tickArrow() {
        if (!iEl.overlay.classList.contains('ob-show')) return;
        drawArrow(iEl.spot.getBoundingClientRect());
        if (performance.now() < arrowUntil) arrowRAF = requestAnimationFrame(tickArrow);
    }

    // A nyíl követi a spot CSS-animációját kb. fél másodpercig
    function startArrow() {
        arrowUntil = performance.now() + 460;
        if (arrowRAF) cancelAnimationFrame(arrowRAF);
        tickArrow();
    }

    function iPosition() {
        if (!iEl.overlay.classList.contains('ob-show')) return;
        var s = iSteps[iIdx];
        if (!s) return;
        var r = iEl.img.getBoundingClientRect();
        if (!r.width) return;
        iEl.spot.style.left = (r.left + s.rect.x / 100 * r.width) + 'px';
        iEl.spot.style.top = (r.top + s.rect.y / 100 * r.height) + 'px';
        iEl.spot.style.width = (s.rect.w / 100 * r.width) + 'px';
        iEl.spot.style.height = (s.rect.h / 100 * r.height) + 'px';
        iEl.spot.style.opacity = '1';
        startArrow();
    }

    function iShow() {
        var s = iSteps[iIdx];
        iEl.imgtitle.textContent = s.imageTitle || '';
        iEl.title.textContent = s.title || '';
        iEl.text.innerHTML = s.html || '';
        iEl.count.textContent = (iIdx + 1) + ' / ' + iSteps.length;
        iEl.prev.style.visibility = iIdx === 0 ? 'hidden' : 'visible';
        iEl.next.textContent = iIdx === iSteps.length - 1 ? 'Befejezés' : 'Tovább';
        iEl.dots.innerHTML = dotsHtml(iSteps.length, iIdx);
        iEl.spot.style.opacity = '0';
        iEl.tip.classList.add('ob-show'); // a panel fix helyen marad, csak a tartalom vált
        if (iCurImg !== s.image) {
            iCurImg = s.image;
            iEl.img.src = s.image; // a 'load' esemény hívja az iPosition-t
        } else {
            iPosition();
        }
    }

    function iGo(i) {
        if (i < 0 || i >= iSteps.length) return;
        iIdx = i;
        iEl.tip.classList.remove('ob-show');
        setTimeout(iShow, 110);
    }

    function startImageTour(pages) {
        if (!pages || !pages.length) return;
        iBuild();
        iSteps = iFlatten(pages);
        if (!iSteps.length) return;
        iIdx = 0;
        iCurImg = null;
        document.body.style.overflow = 'hidden';
        iEl.overlay.classList.add('ob-show');
        iShow();
    }

    function iEnd() {
        if (arrowRAF) { cancelAnimationFrame(arrowRAF); arrowRAF = null; }
        if (iEl.overlay) iEl.overlay.classList.remove('ob-show');
        if (iEl.tip) iEl.tip.classList.remove('ob-show');
        if (iEl.spot) iEl.spot.style.opacity = '0';
        document.body.style.overflow = '';
        iCurImg = null;
    }

    // A Súgó modalból indít egy bemutatót: bezárja a modalt, majd elindítja a
    // megfelelő képes bemutatót (vagy '__menu' esetén az élő menü-bemutatót).
    function fromHelp(key) {
        var inst = helpModal();
        if (inst) inst.hide();
        setTimeout(function () {
            if (key === '__menu') { start(); return; }
            var t = (window.OnboardingImageTours || {})[key];
            if (t) startImageTour(t);
        }, 350);
    }

    // A Súgó modal kártyáinak lépésszáma és a témakereső
    function initHelpModal() {
        var tours = window.OnboardingImageTours || {};
        document.querySelectorAll('[data-help-topic]').forEach(function (card) {
            var pages = tours[card.getAttribute('data-help-topic')] || [];
            var n = iFlatten(pages).length;
            var c = card.querySelector('.help-card__count');
            if (c) c.textContent = n ? (pages.length + ' kép · ' + n + ' lépés') : '';
        });
        var input = document.getElementById('helpSearch');
        if (!input) return;
        var fold = function (s) { return s.toLowerCase().normalize('NFD').replace(/[̀-ͯ]/g, ''); };
        input.addEventListener('input', function () {
            var q = fold(input.value.trim());
            document.querySelectorAll('[data-help-col]').forEach(function (col) {
                col.style.display = !q || fold(col.textContent).indexOf(q) >= 0 ? '' : 'none';
            });
            document.querySelectorAll('[data-help-group]').forEach(function (g) {
                var any = Array.prototype.some.call(g.querySelectorAll('[data-help-col]'), function (c) { return c.style.display !== 'none'; });
                g.style.display = any ? '' : 'none';
            });
        });
    }

    window.OB = { start: start, openHelp: openHelp, end: end, startImageTour: startImageTour, fromHelp: fromHelp };

    function init() {
        initHelpModal();
        maybeAutoStart();
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
    else init();
})();
