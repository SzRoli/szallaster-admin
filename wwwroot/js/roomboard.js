// Szobatábla: két nézet (homlokzat / folyosó) ugyanarra az adatmodellre. Az adatot a szerver adja
// (CalendarController.BuildBoardAsync); a műveletek a naptár meglévő végpontjait hívják fetch-csel,
// utána a tábla újratölti az adatot. Minden nap-index a data.from-hoz képesti eltolás.
(function () {
    "use strict";
    var BOOT = window.RB_BOOT;
    if (!BOOT) return;
    var data = BOOT.data, URLS = BOOT.urls;
    var $ = function (id) { return document.getElementById(id); };
    var root = $("rb");
    var reduce = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    var WD = ["V", "H", "K", "Sze", "Cs", "P", "Szo"];
    var LABEL = { free: "szabad", busy: "foglalt", pending: "jóváhagyásra vár", clean: "takarításra vár", block: "zárolva" };
    var PILL = { free: "SZABAD", busy: "FOGLALT", pending: "JÓVÁHAGYÁSRA VÁR", clean: "TAKARÍTÁS", block: "ZÁROLVA" };
    var HANGER = { busy: "FOGLALT", pending: "JÓVÁHA-<br>GYÁSRA VÁR", clean: "TAKARÍ-<br>TÁS", block: "ZÁRVA" };

    var view = "facade", day = 0, floor = null;
    var filter = null; // státuszszűrő: null = mind, különben "free" | "busy" | "pending" | "clean" | "block"
    try { view = localStorage.getItem("rb.view") === "corridor" ? "corridor" : "facade"; } catch (e) { /* nincs localStorage */ }

    // ---------- Adat-segédek ----------
    var types = {}, rooms = [], floors = [];
    function index() {
        stateCache = {};
        types = {};
        data.types.forEach(function (t) { types[t.id] = t; });
        rooms = data.rooms;
        floors = Array.from(new Set(rooms.map(function (r) { return r.floor; }))).sort(function (a, b) { return a - b; });
        if (floor === null || floors.indexOf(floor) < 0) floor = floors.indexOf(1) >= 0 ? 1 : floors[0];
    }
    function fromDate() { var p = data.from.split("-"); return new Date(+p[0], +p[1] - 1, +p[2]); }
    function dateOf(o) { var d = fromDate(); d.setDate(d.getDate() + o); return d; }
    function iso(o) { var d = dateOf(o); return d.getFullYear() + "-" + String(d.getMonth() + 1).padStart(2, "0") + "-" + String(d.getDate()).padStart(2, "0"); }
    function md(o) { var d = dateOf(o); return String(d.getMonth() + 1).padStart(2, "0") + "." + String(d.getDate()).padStart(2, "0") + "."; }
    function longDate(o) { return dateOf(o).toLocaleDateString("hu-HU", { month: "long", day: "numeric", weekday: "long" }); }
    function floorName(f) { return f === 99 ? "Egyéb szobák" : f === 0 ? "Földszint" : f + ". emelet"; }
    function floorKey(f) { return f === 99 ? "E" : f === 0 ? "F" : String(f); }
    function money(n) { return n == null ? null : Math.round(n).toLocaleString("hu-HU") + " " + data.currency; }
    function esc(s) { return String(s == null ? "" : s).replace(/[&<>"]/g, function (c) { return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[c]; }); }
    // Szobaszámok természetes sorrendje (9 < 10 < 101; a nem szám jellegűek ábécérendben).
    function byNumber(a, b) {
        var na = parseInt(a, 10), nb = parseInt(b, 10);
        if (!isNaN(na) && !isNaN(nb) && na !== nb) return na - nb;
        return a.localeCompare(b, "hu");
    }
    function within(x, d) { return x.from <= d && d < x.from + x.nights; }

    // Szoba–nap állapot gyorsítótárral: a napsáv, statisztika, szűrő és liftpanel sokszor kérdezi
    // ugyanazt; adatfrissítéskor (index) ürül.
    var stateCache = {};
    function stateOf(room, d) {
        var key = room.id + "|" + d;
        return stateCache[key] || (stateCache[key] = computeState(room, d));
    }
    function computeState(room, d) {
        var stay = data.bookings.find(function (b) { return b.rooms.indexOf(room.id) >= 0 && within(b, d); });
        var left = data.bookings.find(function (b) { return b.rooms.indexOf(room.id) >= 0 && b.from + b.nights === d; });
        var block = data.blocks.find(function (x) { return x.typeId === room.typeId && within(x, d); });
        var s = { stay: stay, left: left, block: block, arrival: !!(stay && stay.from === d), departure: !!left };
        s.kind = stay ? (stay.status === "pending" ? "pending" : "busy") : block ? "block" : left ? "clean" : "free";
        return s;
    }
    function occ(list, d) {
        var avail = list.filter(function (r) { return stateOf(r, d).kind !== "block"; });
        var busy = avail.filter(function (r) { var k = stateOf(r, d).kind; return k === "busy" || k === "pending"; }).length;
        return { busy: busy, avail: avail.length };
    }
    function unassigned(d) {
        return data.bookings.filter(function (b) { return b.rooms.length < b.units && (d == null ? b.from + b.nights > 0 : within(b, d)); });
    }
    function matches(room, q) {
        var s = stateOf(room, day);
        return room.no.toLowerCase().indexOf(q) === 0 || (s.stay && s.stay.guest.toLowerCase().indexOf(q) >= 0);
    }
    function query() { return $("rbQ").value.trim().toLowerCase(); }
    // Látszik-e élénken a szoba: megfelel a státuszszűrőnek és (ha van) a keresésnek.
    function visible(room) {
        var q = query();
        return (!filter || stateOf(room, day).kind === filter) && (!q || matches(room, q));
    }

    // ---------- Fejléc ----------
    function renderDays() {
        var box = $("rbDays");
        box.innerHTML = "";
        for (var i = 0; i < data.days; i++) {
            var d = dateOf(i), o = occ(rooms, i), b = document.createElement("button");
            b.type = "button";
            b.className = "day" + (i === day ? " sel" : "") + (i === data.today ? " today" : "") + (d.getDay() % 6 === 0 ? " weekend" : "");
            b.setAttribute("role", "tab");
            b.setAttribute("aria-selected", i === day);
            b.setAttribute("aria-label", longDate(i) + ", " + o.busy + " foglalt szoba");
            b.innerHTML = '<div class="wd">' + WD[d.getDay()] + '</div><div class="dn">' + d.getDate() + '</div><div class="occ"><i style="width:' + Math.round(100 * o.busy / Math.max(1, o.avail)) + '%"></i></div>';
            b.onclick = (function (n) { return function () { day = n; renderAll(true); }; })(i);
            box.appendChild(b);
        }
    }
    function renderStats() {
        var o = occ(rooms, day);
        var arr = rooms.filter(function (r) { return stateOf(r, day).arrival; }).length;
        var dep = rooms.filter(function (r) { return stateOf(r, day).departure; }).length;
        var pen = data.bookings.filter(function (b) { return b.status === "pending" && b.from + b.nights > day; }).length;
        var una = unassigned(day).length;
        $("rbStats").innerHTML =
            '<div class="stat busy"><b>' + o.busy + ' / ' + o.avail + '</b><span>foglalt szoba</span></div>' +
            '<div class="stat arr"><b>' + arr + '</b><span>érkezik</span></div>' +
            '<div class="stat dep"><b>' + dep + '</b><span>távozik</span></div>' +
            '<div class="stat pen"><b>' + pen + '</b><span>jóváhagyásra vár</span></div>' +
            (una ? '<div class="stat una"><b>' + una + '</b><span>szoba nélkül</span></div>' : '');
        $("rbSub").textContent = data.propertyName + " · " + longDate(day);
    }
    function renderLegend() {
        var box = $("rbLegend");
        box.querySelectorAll(".tleg").forEach(function (x) { x.remove(); });
        data.types.forEach(function (t) {
            var s = document.createElement("span");
            s.className = "tleg";
            s.innerHTML = '<i class="sq" style="background:' + t.color + '"></i>' + esc(t.name);
            box.appendChild(s);
        });
    }
    function renderTray() {
        var tray = $("rbTray"), list = unassigned(day);
        var ext = data.external.filter(function (x) { return within(x, day); });
        if (!list.length && !ext.length) { tray.hidden = true; tray.innerHTML = ""; return; }
        tray.hidden = false;
        var html = list.length ? '<b>Szoba nélküli foglalás ezen a napon:</b>' : '';
        list.forEach(function (b) {
            html += '<span class="chip">' + esc(b.guest) + ' · ' + esc(types[b.typeId] ? types[b.typeId].name : "") + ' · ' + md(b.from) + '–' + md(b.from + b.nights) +
                (b.units > 1 ? ' · ' + b.rooms.length + '/' + b.units + ' szoba' : '') +
                '<button type="button" data-auto="' + b.id + '">Kiosztás</button></span>';
        });
        if (ext.length) {
            var byType = {};
            ext.forEach(function (x) { byType[x.typeId] = (byType[x.typeId] || 0) + x.units; });
            html += '<span class="ext">Külső naptárból (iCal) érkezett, szobához nem köthető foglalás: ' +
                Object.keys(byType).map(function (k) { return esc(types[k] ? types[k].name : "") + ' ×' + byType[k]; }).join(", ") + '</span>';
        }
        tray.innerHTML = html;
        tray.querySelectorAll("[data-auto]").forEach(function (btn) {
            btn.onclick = function () { btn.disabled = true; post(URLS.autoAssign + "/" + btn.dataset.auto, {}); };
        });
    }

    // ---------- Homlokzat nézet ----------
    var doors = {}, facadeWidth = 1120;
    function buildFacade() {
        doors = {};
        var bld = $("rbBuilding");
        var perFloor = Math.max.apply(null, floors.map(function (f) { return rooms.filter(function (r) { return r.floor === f; }).length + (f === 0 ? 1.3 : 0.5); }));
        facadeWidth = Math.max(900, Math.round(132 + 36 + perFloor * 112));
        bld.style.width = facadeWidth + "px";
        $("rbFit").style.width = facadeWidth + "px";
        $("rbFit").style.marginLeft = (-facadeWidth / 2) + "px";
        bld.innerHTML = '<div class="roof"><div class="ridge"></div><div class="sign">' + esc(data.propertyName.toUpperCase()) + '</div></div>';
        floors.slice().reverse().forEach(function (f) {
            var sec = document.createElement("section");
            sec.className = "ffloor";
            sec.setAttribute("aria-label", floorName(f));
            sec.innerHTML = '<div class="plaque"><h2>' + floorName(f) + '</h2><div class="pct" data-pct="' + f + '"></div><div class="bar"><i data-bar="' + f + '"></i></div></div>';
            var corr = document.createElement("div");
            corr.className = "corridor";
            var list = rooms.filter(function (r) { return r.floor === f; });
            if (f === 0) {
                var half = Math.ceil(list.length / 2);
                list.slice(0, half).forEach(function (r) { corr.appendChild(doorEl(r)); });
                corr.insertAdjacentHTML("beforeend", '<div class="flobby"><i></i></div>');
                list.slice(half).forEach(function (r) { corr.appendChild(doorEl(r)); });
            } else {
                corr.insertAdjacentHTML("beforeend", '<div class="plant"></div>');
                list.forEach(function (r) { corr.appendChild(doorEl(r)); });
                corr.insertAdjacentHTML("beforeend", '<div class="plant"></div>');
            }
            sec.appendChild(corr);
            bld.appendChild(sec);
            bld.insertAdjacentHTML("beforeend", '<div class="ledge"></div>');
        });
        fitFacade();
    }
    function doorEl(room) {
        var b = document.createElement("button");
        b.type = "button";
        b.className = "door st-free";
        b.style.setProperty("--c", types[room.typeId].color);
        b.innerHTML = '<span class="rb-badge"></span><span class="lamp"></span><span class="slate"></span>' +
            '<span class="frame"><span class="interior"><span class="ibed"></span><span class="ibag"></span></span>' +
            '<span class="leaf"><span class="plate">' + esc(room.no) + '</span><span class="knob"></span><span class="hanger"></span><span class="tape"></span></span></span>' +
            '<span class="who"></span>';
        b.onclick = function () { openRoom(room, b, b); };
        doors[room.id] = b;
        return b;
    }
    function renderFacade(animate) {
        rooms.forEach(function (room) {
            var el = doors[room.id];
            if (!el) return;
            var s = stateOf(room, day), prev = el.dataset.kind;
            el.className = "door st-" + s.kind + (s.arrival ? " arrival" : "") + (s.departure ? " departure" : "") + (s.stay ? " has-dates" : "");
            el.dataset.kind = s.kind;
            var badge = el.querySelector(".rb-badge");
            badge.className = "rb-badge " + (s.arrival && s.departure ? "swap" : s.arrival ? "arr" : "dep");
            badge.textContent = s.arrival && s.departure ? "VENDÉGCSERE" : s.arrival ? "ÉRKEZIK" : s.departure ? "TÁVOZIK" : "";
            el.querySelector(".slate").textContent = s.stay ? md(s.stay.from) + " → " + md(s.stay.from + s.stay.nights) : "";
            var h = el.querySelector(".hanger");
            h.innerHTML = HANGER[s.kind] || "";
            if (animate && prev !== s.kind && s.kind !== "free") { h.classList.remove("drop"); void h.offsetWidth; h.classList.add("drop"); }
            el.querySelector(".who").textContent = s.stay ? s.stay.guest.split(" ")[0] + (s.stay.children ? " +" + s.stay.children : "")
                : s.kind === "clean" ? "takarítás" : s.kind === "block" ? "zárolva" : "";
            el.setAttribute("aria-label", room.no + " szoba, " + types[room.typeId].name + ", " + LABEL[s.kind] + (s.stay ? ", " + s.stay.guest : ""));
        });
        floors.forEach(function (f) {
            var o = occ(rooms.filter(function (r) { return r.floor === f; }), day);
            var pct = root.querySelector('[data-pct="' + f + '"]'), bar = root.querySelector('[data-bar="' + f + '"]');
            if (pct) pct.textContent = o.busy + " / " + o.avail + " foglalt";
            if (bar) bar.style.width = Math.round(100 * o.busy / Math.max(1, o.avail)) + "%";
        });
    }
    function fitFacade() {
        var box = $("rbFacade"), fit = $("rbFit"), bld = $("rbBuilding");
        if (!box.offsetWidth) return;
        var s = Math.min(1, (box.clientWidth - 32) / facadeWidth);
        fit.style.transform = "scale(" + s + ")";
        fit.style.height = (bld.offsetHeight * s) + "px";
    }

    // ---------- Folyosós nézet ----------
    var plane = null, roomEls = {}, zoom = 1, fitScale = 1;
    var CORE = 110, DEPTH = 140, CORR = 84, WALL = 44, LOWWALL = 12, planeW = 760;

    function renderLift() {
        var q = query();
        var html = '<div class="disp"><small>EMELET</small>' + floorKey(floor) + '</div>';
        floors.slice().reverse().forEach(function (f) {
            var list = rooms.filter(function (r) { return r.floor === f; }), o = occ(list, day);
            var found = (q || filter) ? list.filter(visible).length : 0;
            html += '<button type="button" class="fbtn' + (f === floor ? ' on' : '') + '" data-f="' + f + '" aria-pressed="' + (f === floor) + '">' +
                '<span class="key">' + floorKey(f) + '</span><span>' + floorName(f) + (found ? '<span class="found">' + found + '</span>' : '') +
                '<small>' + o.busy + ' / ' + o.avail + ' foglalt</small></span></button>';
        });
        $("rbLift").innerHTML = html;
        $("rbLift").querySelectorAll(".fbtn").forEach(function (b) { b.onclick = function () { goFloor(+b.dataset.f); }; });
    }

    function buildPlane(f) {
        // Mint egy valódi szállodában: a páratlan szobák az egyik oldalon, a párosak szemben
        // (101 a 102-vel szemben). Nem számmal végződő szobaszám a rövidebb oldalra kerül.
        var list = rooms.filter(function (r) { return r.floor === f; }).slice().sort(function (a, b) { return byNumber(a.no, b.no); });
        var north = [], south = [], other = [];
        list.forEach(function (r) {
            var m = /(\d+)$/.exec(r.no);
            if (!m) other.push(r); else if (+m[1] % 2) north.push(r); else south.push(r);
        });
        other.forEach(function (r) { (north.length <= south.length ? north : south).push(r); });
        var lobby = f === 0 ? 1 : 0; // a recepció a folyosó végén, hogy ne tolja el a szemközti párokat
        var cols = Math.max(north.length + lobby, south.length, 1);
        planeW = CORE + cols * 150;
        var rw = 150, H = DEPTH * 2 + CORR;
        var p = document.createElement("div");
        p.className = "plane";
        p.style.width = planeW + "px";
        p.style.height = H + "px";
        var lights = "";
        for (var i = 0; i < cols; i++) lights += '<span class="light" style="left:' + ((i + 0.5) / cols * 100) + '%"></span>';
        p.innerHTML = '<div class="slab"></div>' +
            '<div class="core" style="left:0;top:0;width:' + (CORE - 10) + 'px;height:' + H + 'px"><div class="stairs"></div><div class="lift"></div><span>LIFT</span></div>' +
            '<div class="corr" style="left:' + CORE + 'px;top:' + DEPTH + 'px;width:' + (planeW - CORE) + 'px;height:' + CORR + 'px">' + lights + '</div>' +
            (lobby ? '<div class="clobby" style="left:' + (CORE + (cols - 1) * rw) + 'px;top:0;width:' + rw + 'px;height:' + DEPTH + 'px"><span class="desk"></span><b>RECEPCIÓ</b></div>' : '');
        north.forEach(function (r, i) { p.appendChild(roomEl(r, CORE + i * rw, 0, rw, "S", i)); });
        south.forEach(function (r, i) { p.appendChild(roomEl(r, CORE + i * rw, DEPTH + CORR, rw, "N", i)); });
        return p;
    }

    function roomEl(room, x, y, w, doorSide, i) {
        var t = types[room.typeId], d = DEPTH;
        var el = document.createElement("button");
        el.type = "button";
        el.className = "room st-free";
        el.style.cssText = "left:" + x + "px;top:" + y + "px;width:" + w + "px;height:" + d + "px;--c:" + t.color;
        var hN = doorSide === "N" ? WALL - 6 : WALL, hS = doorSide === "S" ? WALL - 6 : LOWWALL, dx = (w - 26) / 2;
        var door = '<span class="dhole" style="left:' + dx + 'px"></span><span class="dleaf" style="left:' + dx + 'px"></span>';
        var big = (t.cap || 2) > 2;
        el.innerHTML = '<span class="rfloor"></span><span class="glow"></span>' +
            '<span class="wall ns" style="left:0;top:' + (-hN) + 'px;width:' + w + 'px;height:' + hN + 'px"><span class="stripe"></span>' + (doorSide === "N" ? door : '') + '</span>' +
            '<span class="wall ns" style="left:0;top:' + (d - hS) + 'px;width:' + w + 'px;height:' + hS + 'px">' + (doorSide === "S" ? '<span class="stripe"></span>' + door : '') + '</span>' +
            '<span class="wall ew side" style="left:' + (-WALL) + 'px;top:0;width:' + WALL + 'px;height:' + d + 'px"></span>' +
            '<span class="wall ew side" style="left:' + (w - WALL) + 'px;top:0;width:' + WALL + 'px;height:' + d + 'px"></span>' +
            '<span class="bed" style="left:' + (w * 0.18) + 'px;top:' + (doorSide === "S" ? 14 : d - 74) + 'px;width:' + (w * 0.42) + 'px;height:60px"></span>' +
            (big ? '<span class="bed" style="left:' + (w * 0.66) + 'px;top:' + (doorSide === "S" ? 14 : d - 64) + 'px;width:' + (w * 0.2) + 'px;height:50px"></span>' : '') +
            '<span class="bag" style="left:' + (w * 0.7) + 'px;top:' + (d * 0.55) + 'px"></span>' +
            '<span class="bucket" style="left:' + (w * 0.72) + 'px;top:' + (d * 0.45) + 'px"></span>' +
            '<span class="tape"></span>' +
            '<span class="tag" style="--lift:' + (i % 2 ? 84 : 58) + 'px"><span class="mini"></span></span>';
        el.onclick = function () { openRoom(room, el, el.querySelector(".mini")); };
        roomEls[room.id] = el;
        return el;
    }

    function renderCorridor() {
        rooms.filter(function (r) { return r.floor === floor; }).forEach(function (room) {
            var el = roomEls[room.id];
            if (!el) return;
            var s = stateOf(room, day), t = types[room.typeId];
            el.className = "room st-" + s.kind;
            var flag = s.arrival && s.departure ? '<span class="mini-flag swap">VENDÉGCSERE</span>' : s.arrival ? '<span class="mini-flag arr">ÉRKEZIK</span>' : s.departure ? '<span class="mini-flag dep">TÁVOZIK</span>' : "";
            var name = s.stay ? esc(s.stay.guest) : s.kind === "clean" ? "Távozott: " + esc(s.left.guest.split(" ")[0]) : s.kind === "block" ? "Nem kiadható" : esc(t.name);
            var price = t.prices[day];
            var dates = s.stay ? md(s.stay.from) + " → " + md(s.stay.from + s.stay.nights) : s.kind === "block" ? "–" + md(s.block.from + s.block.nights) : (price != null ? money(price) + " / éj-től" : "nincs ár");
            el.querySelector(".mini").innerHTML = '<div class="mini-top"><span class="plate">' + esc(room.no) + '</span><span class="pill">' + PILL[s.kind] + '</span></div>' +
                '<div class="mini-name">' + name + '</div><div class="mini-dates">' + dates + '</div>' + flag;
            el.setAttribute("aria-label", room.no + " szoba, " + t.name + ", " + LABEL[s.kind] + (s.stay ? ", " + s.stay.guest : ""));
        });
        var o = occ(rooms.filter(function (r) { return r.floor === floor; }), day);
        $("rbFloorName").innerHTML = floorName(floor) + '<small>' + o.busy + ' / ' + o.avail + ' szoba foglalt · ' + longDate(day) + '</small>';
        renderLift();
    }

    function goFloor(f, then) {
        if (f === floor && plane) { if (then) then(); return; }
        var up = plane ? f > floor : true, old = plane;
        floor = f;
        roomEls = {};
        plane = buildPlane(f);
        plane.classList.add(up ? "leave-down" : "leave-up");
        $("rbAnchor").appendChild(plane);
        fitCorridor();
        renderCorridor();
        applySearch();
        requestAnimationFrame(function () { requestAnimationFrame(function () { plane.classList.remove("leave-down", "leave-up"); }); });
        if (old) { old.classList.add(up ? "leave-up" : "leave-down"); setTimeout(function () { old.remove(); }, 400); }
        if (then) setTimeout(then, reduce ? 0 : 400);
    }
    function fitCorridor() {
        var st = $("rbCStage");
        if (!st.offsetWidth || !plane) return;
        fitScale = Math.min(0.98, (st.clientWidth - 40) / (planeW * 1.18), (st.clientHeight - 40) / ((DEPTH * 2 + CORR) * 1.35)) * zoom;
        plane.style.setProperty("--fit", fitScale.toFixed(3));
    }

    // ---------- Keresés ----------
    function applySearch() {
        var q = query(), active = !!q || !!filter;
        rooms.forEach(function (room) {
            var vis = visible(room);
            [doors[room.id], roomEls[room.id]].forEach(function (el) {
                if (!el) return;
                el.classList.toggle("hit", !!q && vis);
                el.classList.toggle("dim", active && !vis);
            });
        });
    }

    // ---------- Státuszszűrő (jelmagyarázat-gombok) ----------
    function renderFilters() {
        var counts = { free: 0, busy: 0, pending: 0, clean: 0, block: 0 };
        rooms.forEach(function (r) { counts[stateOf(r, day).kind]++; });
        root.querySelectorAll("[data-count]").forEach(function (b) { b.textContent = counts[b.dataset.count]; });
        root.querySelectorAll(".lg").forEach(function (btn) {
            var on = btn.dataset.k === filter;
            btn.classList.toggle("on", on);
            btn.setAttribute("aria-pressed", on);
        });
        root.querySelector(".filters").classList.toggle("active", !!filter);
    }
    root.querySelectorAll(".lg").forEach(function (btn) {
        btn.onclick = function () {
            filter = filter === btn.dataset.k ? null : btn.dataset.k; // újabb kattintás ugyanarra: összes
            renderFilters();
            applySearch();
            if (view === "corridor") {
                renderLift();
                // Ha az aktuális emeleten nincs ilyen szoba, de máshol van, odaugrunk.
                if (filter && !rooms.some(function (r) { return r.floor === floor && visible(r); })) {
                    var other = rooms.find(visible);
                    if (other) goFloor(other.floor);
                }
            }
        };
    });
    $("rbQ").addEventListener("input", function () {
        var q = query();
        applySearch();
        if (view === "corridor") {
            renderLift();
            if (q && !rooms.some(function (r) { return r.floor === floor && visible(r); })) {
                var other = rooms.find(visible);
                if (other) goFloor(other.floor);
            }
        }
    });

    // ---------- Közös renderelés és nézetváltás ----------
    function renderAll(animate) {
        renderDays();
        renderStats();
        renderFilters();
        renderTray();
        renderFacade(animate);
        if (plane) renderCorridor();
        applySearch();
    }
    function setView(v) {
        view = v;
        try { localStorage.setItem("rb.view", v); } catch (e) { /* nincs localStorage */ }
        root.querySelectorAll(".switch button").forEach(function (b) {
            var on = b.dataset.view === v;
            b.classList.toggle("on", on);
            b.setAttribute("aria-pressed", on);
        });
        $("rbFacade").classList.toggle("on", v === "facade");
        $("rbCorridor").classList.toggle("on", v === "corridor");
        if (v === "facade") fitFacade();
        else if (!plane) goFloor(floor); else { fitCorridor(); renderCorridor(); }
    }
    root.querySelectorAll(".switch button").forEach(function (b) { b.onclick = function () { setView(b.dataset.view); }; });

    // ---------- Részletkártya ----------
    var card = $("rbCard"), backdrop = $("rbBackdrop"), openEl = null;
    function flip(src, reverse) {
        var r = src.getBoundingClientRect(), c = card.getBoundingClientRect();
        var dx = (r.left + r.width / 2) - (c.left + c.width / 2), dy = (r.top + r.height / 2) - (c.top + c.height / 2);
        var from = { transform: "translate(-50%, -50%) translate(" + dx + "px," + dy + "px) scale(.15)", opacity: 0 };
        var to = { transform: "translate(-50%, -50%)", opacity: 1 };
        return card.animate(reverse ? [to, from] : [from, to], { duration: reduce ? 1 : 260, easing: "cubic-bezier(.2,.8,.2,1)", fill: "both" });
    }
    function calendarUrl(typeId, o, extra) {
        var d = dateOf(o);
        return URLS.calendar + "?apartmentId=" + typeId + "&year=" + d.getFullYear() + "&month=" + (d.getMonth() + 1) + (extra || "");
    }

    function openRoom(room, el, src) {
        if (openEl) return;
        openEl = { el: el, src: src };
        el.classList.add("open", "sel");
        var s = stateOf(room, day), t = types[room.typeId];
        card.className = "rb-card st-" + s.kind;
        var html = '<header><div class="no" id="rbCardNo">' + esc(room.no) + '</div><div class="type">' + esc(t.name) + ' · ' + floorName(room.floor) + (t.cap ? ' · max. ' + t.cap + ' fő' : '') + '</div>' +
            '<span class="hpill">' + LABEL[s.kind] + '</span><button type="button" class="x" aria-label="Bezárás">✕</button></header><div class="body">';
        if (s.stay) {
            var b = s.stay;
            // Áthelyezés: csak azonos típusú szobába (a foglalás a szobatípushoz és annak árához kötött),
            // amely a foglalás teljes (betöltött) időszakában szabad.
            var free = rooms.filter(function (r) {
                if (r.id === room.id || r.typeId !== room.typeId) return false;
                for (var d = Math.max(0, b.from); d < Math.min(data.days, b.from + b.nights); d++) {
                    var k = stateOf(r, d).kind;
                    if (k !== "free" && k !== "clean") return false;
                }
                return true;
            });
            html += '<h3 class="guest">' + esc(b.guest) + '</h3>' +
                '<div class="period"><div>Érkezés<b>' + md(b.from) + '</b>' + esc(b.arrival || "") + '</div><div class="n">' + b.nights + ' éj</div><div>Távozás<b>' + md(b.from + b.nights) + '</b></div></div>' +
                '<div class="kv"><div>Létszám<b>' + b.adults + ' felnőtt' + (b.children ? ' + ' + b.children + ' gyerek' : '') + '</b></div>' +
                '<div>Fizetendő<b>' + esc(b.price) + '</b></div><div>Forrás<b>' + esc(b.source) + '</b></div><div>Foglalási azonosító<b>' + esc(b.number || ("#" + b.id)) + '</b></div>' +
                (b.phone ? '<div>Telefon<b>' + esc(b.phone) + '</b></div>' : '') + (b.units > 1 ? '<div>Szobák<b>' + b.units + ' db</b></div>' : '') + '</div>' +
                (b.note ? '<div class="note">' + esc(b.note) + '</div>' : '') +
                (free.length
                    ? '<div class="move"><select id="rbMoveTo" aria-label="Áthelyezés másik szobába"><option value="">Áthelyezés másik szobába…</option>' +
                      free.map(function (r) { return '<option value="' + r.id + '">' + esc(r.no) + ' · ' + floorName(r.floor) + '</option>'; }).join("") +
                      '</select><button type="button" class="rb-btn ghost" id="rbMoveBtn">Áthelyez</button></div>'
                    : '<p class="muted">Nincs másik szabad ' + esc(t.name.toLowerCase()) + ' erre az időszakra.</p>') +
                '<div class="actions">' + (b.status === "pending" ? '<button type="button" class="rb-btn ok" id="rbApprove">Jóváhagyás</button>' : '') +
                '<a class="rb-btn" href="' + calendarUrl(room.typeId, Math.max(0, b.from), "&day=" + iso(Math.max(0, b.from))) + '">Foglalás megnyitása</a></div>';
        } else if (s.kind === "block") {
            html += '<h3 class="guest">Zárolva</h3><p class="muted">' + esc(s.block.note || "Kézi zárolás") + ' · ' + md(s.block.from) + ' – ' + md(s.block.from + s.block.nights) +
                '<br>A zárolás a teljes szobatípusra vonatkozik.</p>' +
                '<div class="actions"><a class="rb-btn ghost" href="' + calendarUrl(room.typeId, day, "&day=" + iso(day)) + '">Megnyitás a naptárban</a></div>';
        } else {
            var price = t.prices[day];
            var next = data.bookings.filter(function (x) { return x.rooms.indexOf(room.id) >= 0 && x.from > day; }).sort(function (a, c) { return a.from - c.from; })[0];
            html += '<h3 class="guest">' + (s.kind === "clean" ? "Takarításra vár" : "Szabad szoba") + '</h3><p class="muted">' +
                (s.kind === "clean" ? esc(s.left.guest) + ' ma távozik (' + md(s.left.from) + ' – ' + md(s.left.from + s.left.nights) + ').<br>' : '') +
                longDate(day) + (price != null ? ' · ' + money(price) + ' / éj-től' : ' · erre a napra nincs ár') +
                (next ? '<br>Következő vendég: ' + esc(next.guest) + ', ' + md(next.from) : '') + '</p>' +
                '<div class="actions"><a class="rb-btn ok" href="' + calendarUrl(room.typeId, day, "&newBooking=" + iso(day) + "&roomUnitId=" + room.id) + '">Foglalás rögzítése erre a napra</a></div>';
        }
        card.innerHTML = html + '</div>';
        backdrop.classList.add("on");
        setTimeout(function () { card.classList.add("on"); flip(src, false); card.querySelector(".x").focus(); }, reduce ? 0 : 140);

        card.querySelector(".x").onclick = function () { closeRoom(); };
        var ap = $("rbApprove");
        if (ap) ap.onclick = function () { ap.disabled = true; closeRoom(function () { post(URLS.approve + "/" + s.stay.id, {}); }); };
        var mv = $("rbMoveBtn");
        if (mv) mv.onclick = function () {
            var to = +$("rbMoveTo").value;
            if (!to) { toast("Előbb válassz szobát a listából.", true); return; }
            var bk = s.stay;
            var ids = bk.rooms.map(function (id) { return id === room.id ? to : id; });
            mv.disabled = true;
            closeRoom(function () {
                post(URLS.assign + "/" + bk.id, { roomUnitIds: ids }, function () {
                    var target = rooms.find(function (r) { return r.id === to; });
                    var highlight = function () {
                        var d = view === "facade" ? doors[to] : roomEls[to];
                        if (!d) return;
                        d.classList.add(view === "facade" ? "pulse" : "sel");
                        if (view === "facade") d.scrollIntoView({ block: "center", behavior: reduce ? "auto" : "smooth" });
                        setTimeout(function () { d.classList.remove("pulse", "sel"); }, 1800);
                    };
                    if (view === "corridor" && target && target.floor !== floor) goFloor(target.floor, highlight); else highlight();
                });
            });
        };
    }
    function closeRoom(after) {
        if (!openEl) return;
        var o = openEl;
        var finish = function () {
            card.classList.remove("on");
            card.getAnimations().forEach(function (a) { a.cancel(); });
            backdrop.classList.remove("on");
            o.el.classList.remove("open", "sel");
            setTimeout(function () { openEl = null; o.el.focus({ preventScroll: true }); if (typeof after === "function") after(); }, reduce ? 0 : 220);
        };
        if (card.classList.contains("on")) flip(o.src, true).onfinish = finish; else finish();
    }
    backdrop.addEventListener("click", function () { closeRoom(); });
    document.addEventListener("keydown", function (e) { if (e.key === "Escape") closeRoom(); });

    var toastTimer;
    function toast(msg, isErr) {
        var t = $("rbToast");
        t.textContent = msg;
        t.classList.toggle("err", !!isErr);
        t.classList.add("on");
        clearTimeout(toastTimer);
        toastTimer = setTimeout(function () { t.classList.remove("on"); }, isErr ? 5000 : 3000);
    }

    // ---------- Szerverhívások ----------
    function post(url, fields, after) {
        var fd = new FormData();
        fd.append("__RequestVerificationToken", document.querySelector("#rbToken input").value);
        Object.keys(fields).forEach(function (k) {
            [].concat(fields[k]).forEach(function (v) { fd.append(k, v); });
        });
        fetch(url, { method: "POST", body: fd, credentials: "same-origin", headers: { "X-Requested-With": "fetch" } })
            .then(function (r) { if (!r.ok) throw new Error(r.status === 404 ? "A foglalás már nem található (lehet, hogy közben módosult)." : "A szerver hibát jelzett (" + r.status + ")."); return r.json(); })
            .then(function (j) {
                if (j.error) toast(j.error, true);
                else if (j.message) toast(j.message);
                return reload().then(function () { if (!j.error && after) after(); });
            })
            .catch(function (e) { toast(e.message || "A művelet nem sikerült — próbáld újra.", true); reload(); });
    }
    function reload(newFrom) {
        var from = newFrom || data.from;
        return fetch(URLS.data + "?propertyId=" + data.propertyId + "&from=" + from, { credentials: "same-origin" })
            .then(function (r) { if (!r.ok) throw new Error(); return r.json(); })
            .then(function (d) {
                var structural = d.rooms.length !== data.rooms.length;
                data = d;
                index();
                if (structural) { buildFacade(); plane = null; $("rbAnchor").innerHTML = ""; if (view === "corridor") goFloor(floor); }
                renderAll(true);
            })
            .catch(function () { toast("Az adatok frissítése nem sikerült.", true); });
    }
    // Lapozás egy héttel: a kijelölt nap (ha még látszik) ugyanaz a dátum marad.
    function shift(daysBy) {
        var keep = day - daysBy;
        reload(iso(daysBy)).then(function () {
            day = Math.min(Math.max(0, keep), data.days - 1);
            renderAll(true);
        });
    }
    $("rbPrev").onclick = function () { shift(-7); };
    $("rbNext").onclick = function () { shift(7); };

    // ---------- Méretezés, nagyítás, forgatás ----------
    if (window.ResizeObserver) new ResizeObserver(function () { fitFacade(); fitCorridor(); }).observe(root);
    else window.addEventListener("resize", function () { fitFacade(); fitCorridor(); });
    var cst = $("rbCStage");
    cst.addEventListener("wheel", function (e) {
        e.preventDefault();
        zoom = Math.min(1.7, Math.max(0.6, zoom * (e.deltaY < 0 ? 1.08 : 0.92)));
        fitCorridor();
    }, { passive: false });
    var drag = null;
    cst.addEventListener("pointerdown", function (e) {
        if (e.target.closest(".room")) return;
        drag = { x: e.clientX, spin: parseFloat(getComputedStyle(root).getPropertyValue("--spin")) || -24 };
        cst.setPointerCapture(e.pointerId);
    });
    cst.addEventListener("pointermove", function (e) {
        if (!drag) return;
        root.style.setProperty("--spin", Math.max(-45, Math.min(0, drag.spin + (e.clientX - drag.x) * 0.15)).toFixed(1) + "deg");
    });
    cst.addEventListener("pointerup", function () { drag = null; });

    // ---------- Indulás ----------
    index();
    day = Math.min(Math.max(0, data.today), data.days - 1);
    renderLegend();
    buildFacade();
    renderAll(false);
    setView(view);
})();
