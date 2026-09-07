// A vezérlőpult statisztika-blokkjának interakciói:
//  1) a bevétel-diagram hover-buborékja (dátum, bevétel, foglalásszám, változás) és
//     átkattintása a naptárra,
//  2) egy általános, adat-attribútumból élő tooltip (foglaltsági naptár napjai,
//     top szálláshelyek sávjai, mutatók).
// Külső könyvtár nélkül, hogy a vezérlőpult offline is ugyanígy működjön.
(function () {
    'use strict';

    // ---------- 1. Bevétel-diagram ----------
    document.querySelectorAll('[data-dsh-chart]').forEach(function (wrap) {
        var svg = wrap.querySelector('svg');
        var box = wrap.querySelector('[data-dsh-tip-box]');
        var cross = wrap.querySelector('[data-dsh-cross]');
        var focus = wrap.querySelector('[data-dsh-focus]');
        if (!svg || !box) return;

        var points;
        try {
            points = JSON.parse(wrap.getAttribute('data-points') || '[]');
        } catch (e) {
            return;
        }
        if (!points.length) return;

        // A viewBox mérete — ebből számoljuk a képernyős pozíciót.
        var vb = svg.viewBox.baseVal;
        var bands = wrap.querySelectorAll('rect.band');
        var bars = wrap.querySelectorAll('rect.bar');
        var dots = wrap.querySelectorAll('circle.dot');
        var active = -1;

        function highlight(i) {
            bars.forEach(function (b) { b.classList.toggle('hot', +b.getAttribute('data-i') === i); });
            dots.forEach(function (d, di) { d.classList.toggle('hot', di === i); });
        }

        function show(i) {
            var p = points[i];
            if (!p) return;
            active = i;

            var html = '<div class="t">' + esc(p.l) + '</div>' +
                '<div class="v">' + esc(p.r) + '</div>' +
                '<div class="s">' + p.b + ' foglalás</div>';
            if (p.c) {
                html += '<div class="c ' + (p.c.charAt(0) === '▲' ? 'up' : 'down') + '">' + esc(p.c) + '</div>';
            }
            if (p.u) {
                html += '<div class="go">Kattints — irány a naptár →</div>';
            }
            box.innerHTML = html;
            box.hidden = false;

            var rect = svg.getBoundingClientRect();
            var left = p.x / vb.width * rect.width;
            var top = p.y / vb.height * rect.height;
            box.style.left = left + 'px';
            box.style.top = Math.max(0, top - 14) + 'px';
            // A buborék ne lógjon ki a kártyából.
            box.classList.toggle('flip-left', left > rect.width - 120);
            box.classList.toggle('flip-right', left < 120);

            if (cross) {
                cross.setAttribute('x1', p.x);
                cross.setAttribute('x2', p.x);
                cross.style.display = '';
            }
            if (focus) {
                focus.setAttribute('cx', p.x);
                focus.setAttribute('cy', p.y);
                focus.style.display = '';
            }
            highlight(i);
        }

        function hide() {
            active = -1;
            box.hidden = true;
            if (cross) cross.style.display = 'none';
            if (focus) focus.style.display = 'none';
            highlight(-1);
        }

        bands.forEach(function (band) {
            var i = +band.getAttribute('data-i');
            band.addEventListener('mouseenter', function () { show(i); });
            band.addEventListener('focus', function () { show(i); });
            band.addEventListener('click', function () {
                var url = points[i] && points[i].u;
                if (url) window.location.href = url;
            });
        });

        wrap.addEventListener('mouseleave', hide);

        // Átméretezéskor a buborék pozíciója elcsúszna — inkább eltüntetjük.
        window.addEventListener('resize', function () { if (active >= 0) hide(); });
    });

    // ---------- 2. Általános tooltip ----------
    var tip = null;

    function ensureTip() {
        if (!tip) {
            tip = document.createElement('div');
            tip.className = 'dsh-float-tip';
            tip.hidden = true;
            document.body.appendChild(tip);
        }
        return tip;
    }

    function place(ev) {
        var t = ensureTip();
        var pad = 14;
        var x = ev.clientX;
        var y = ev.clientY;
        t.style.left = Math.min(x + pad, window.innerWidth - t.offsetWidth - 8) + 'px';
        t.style.top = Math.max(8, y - t.offsetHeight - 10) + 'px';
    }

    document.addEventListener('mouseover', function (ev) {
        var el = ev.target.closest ? ev.target.closest('[data-dsh-tip]') : null;
        if (!el) return;
        var t = ensureTip();
        t.textContent = el.getAttribute('data-dsh-tip');
        t.hidden = false;
        place(ev);
    });

    document.addEventListener('mousemove', function (ev) {
        if (tip && !tip.hidden) {
            var el = ev.target.closest ? ev.target.closest('[data-dsh-tip]') : null;
            if (el) place(ev); else tip.hidden = true;
        }
    });

    document.addEventListener('mouseout', function (ev) {
        var el = ev.target.closest ? ev.target.closest('[data-dsh-tip]') : null;
        if (el && tip) tip.hidden = true;
    });

    function esc(s) {
        return String(s == null ? '' : s)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;');
    }
})();
