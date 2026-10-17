/* ============================================================
   Szálláshely-varázsló — 15 lépéses, automatikusan mentő,
   élő előnézetes admin folyamat (Booking-logika szerint).
   ============================================================ */
(() => {
    'use strict';

    const B = window.WIZ_BOOT || {};
    const U = window.WIZ_URLS;
    const CAT = B.catalogs || { bedTypes: [], amenities: [], spaceTypes: [], holidays: [] };
    const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
    const app = document.getElementById('wizardApp');

    // ---------- Típus-katalógus (ApartmentType enum értékekkel) ----------
    const TYPES = [
        { v: 0, name: 'Apartman', ico: '🏢', mode: 'single', desc: 'Egyetlen foglalható egység, külön szobák nélkül. Férőhely, ágyak, felszereltség, árak.' },
        { v: 5, name: 'Apartmanház', ico: '🏠', mode: 'spaces', desc: 'Egyetlen foglalható egység, a belső helyiségek (háló, nappali, konyha...) részletes bemutatásával.' },
        { v: 4, name: 'Vendégház', ico: '🏡', mode: 'multi', desc: 'Több külön foglalható szoba, mindegyik saját adatokkal és árakkal.' },
        { v: 3, name: 'Panzió', ico: '🏨', mode: 'multi', desc: 'Külön foglalható szobák, szobánként önálló naptárral — mint a vendégház.' },
        { v: 1, name: 'Faház', ico: '🌲', mode: 'single', desc: 'Egyetlen foglalható egységként kiadott faház.' },
        { v: 2, name: 'Nyaraló', ico: '🏖️', mode: 'single', desc: 'Egyetlen foglalható egységként kiadott nyaraló.' }
    ];
    const typeMeta = t => TYPES.find(x => x.v === t) || TYPES[0];
    const isMulti = () => S.type !== null && typeMeta(S.type).mode === 'multi';
    const hasSpaces = () => S.type !== null && typeMeta(S.type).mode === 'spaces';

    const MEALS = [
        { v: 0, name: 'Nincs ellátás' },
        { v: 1, name: 'Reggeli' },
        { v: 2, name: 'Félpanzió' },
        { v: 4, name: 'Teljes ellátás' }
    ];
    const CONDS = [
        { v: 2, name: 'Teljes visszatérítés' },
        { v: 4, name: 'Részleges visszatérítés' },
        { v: 8, name: 'Nem visszatéríthető' },
        { v: 16, name: 'Rugalmas átfoglalás (átfoglalás esetén egyeztessen a szállásfoglalóval)' }
    ];
    // Kivezetett feltételek (ingyenes lemondás, azonnali / helyszíni fizetés) — a régi adatból is kiszűrjük.
    const RETIRED_CONDS = 1 | 32 | 64;
    // Feltétel-felár módja: a szállásár %-a vagy Ft/fő/éj (a szerver ConditionPriceMode enumja).
    const COND_PRICE_PCT = 1, COND_PRICE_PPN = 0;
    const CURRENCIES = [{ v: 0, name: 'Forint', suf: 'Ft' }, { v: 1, name: 'Euró', suf: '€' }];

    // ---------- Állapot ----------
    const P = B.property;
    const S = {
        id: P ? P.id : 0,
        type: P ? P.type : null,
        name: P ? (P.name || '') : '',
        shortDescription: P ? (P.shortDescription || '') : '',
        description: P ? (P.description || '') : '',
        country: P ? (P.country || 'Magyarország') : 'Magyarország',
        zip: P ? (P.zip || '') : '', city: P ? (P.city || '') : '',
        street: P ? (P.street || '') : '', houseNumber: P ? (P.houseNumber || '') : '',
        latitude: P && typeof P.latitude === 'number' ? P.latitude : null,
        longitude: P && typeof P.longitude === 'number' ? P.longitude : null,
        contactName: P ? (P.contactName || '') : '', contactEmail: P ? (P.contactEmail || '') : '',
        contactPhone: P ? (P.contactPhone || '') : '',
        host: P && P.host ? { ...P.host } : { id: 0, officialName: '', taxNumber: '', ntakRegNumber: '', ntakAccommodationType: '', ntakCategory: '', operatorName: '', contactName: '', email: '', phone: '', bankAccount: '' },
        photos: P ? (P.photos || []).map(x => ({ ...x })) : [],
        amenityIds: P ? (P.amenityIds || []).slice() : [],
        evChargingPricePerKwh: P && P.evChargingPricePerKwh != null ? P.evChargingPricePerKwh : null,
        houseRules: P ? (P.houseRules || '') : '',
        checkInFrom: P ? (P.checkInFrom || '14:00') : '14:00',
        checkInTo: P ? (P.checkInTo || '20:00') : '20:00',
        checkOutFrom: P ? (P.checkOutFrom || '08:00') : '08:00',
        checkOutTo: P ? (P.checkOutTo || '10:00') : '10:00',
        cleaningMinutes: P ? P.cleaningMinutes : 120,
        cleaningTiming: P ? (P.cleaningTiming || 0) : 0,
        cleaningOffsetMinutes: P ? (P.cleaningOffsetMinutes || 0) : 0,
        cleanerNotifyMinutesBefore: P && P.cleanerNotifyMinutesBefore !== undefined && P.cleanerNotifyMinutesBefore !== null ? P.cleanerNotifyMinutesBefore : 120,
        cleanerName: P ? (P.cleanerName || '') : '',
        cleanerPhone: P ? (P.cleanerPhone || '') : '',
        cleanerEmail: P ? (P.cleanerEmail || '') : '',
        wizardStep: P ? (P.wizardStep || 1) : 1,
        wizardCompleted: P ? !!P.wizardCompleted : false,
        units: P ? (P.units || []).map(u => ({
            id: u.id, name: u.name || '', shortDescription: u.shortDescription || '',
            description: u.description || '', sizeSqm: u.sizeSqm, unitCount: u.unitCount || 1,
            hasPrivateBathroom: !!u.hasPrivateBathroom, hasPrivateWc: !!u.hasPrivateWc, hasBalcony: !!u.hasBalcony,
            extraCotCount: u.extraCotCount || 0, extraBedAllowed: !!u.extraBedAllowed, isActive: u.isActive !== false,
            meals: u.meals || 0, conditions: (u.conditions || 0) & ~RETIRED_CONDS,
            beds: (u.beds || []).map(b => ({ ...b })),
            amenityIds: (u.amenityIds || []).slice(),
            photos: (u.photos || []).map(x => ({ ...x })),
            spaces: (u.spaces || []).map(s => ({ ...s, beds: (s.beds || []).map(b => ({ ...b })), photos: (s.photos || []).map(x => ({ ...x })) }))
        })) : [],
        plans: P ? (P.ratePlans || []).map(r => ({ ...r, prices: (r.prices || []).map(x => ({ ...x })) })) : [],
        currency: P ? (P.currency || 0) : 0,
        mealPrices: P && P.mealPrices ? { ...P.mealPrices } : {},
        conditionPrices: Object.fromEntries(CONDS.map(c => {
            const p = P && P.conditionPrices ? P.conditionPrices[c.v] : null;
            return [c.v, { mode: p ? +p.mode : COND_PRICE_PCT, amount: p ? p.amount : null }];
        })),
        tax: P && P.touristTax ? { ...P.touristTax } : { enabled: false, mode: 0, amount: 500, exemptionAgeLimit: 18, exemptionReasons: '' },
        freeChildAgeLimit: P && P.freeChildAgeLimit != null ? P.freeChildAgeLimit : ''
    };

    // ---------- Általános segédek ----------
    const esc = s => (s ?? '').toString()
        .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;').replace(/'/g, '&#39;');
    const currSuffix = () => (CURRENCIES.find(c => c.v === +S.currency) || CURRENCIES[0]).suf;
    const ft = n => (Math.round(+n || 0)).toLocaleString('hu-HU') + ' ' + currSuffix();
    const debounce = (fn, ms) => { let t; return (...a) => { clearTimeout(t); t = setTimeout(() => fn(...a), ms); }; };
    const huDate = iso => {
        if (!iso) return '?';
        const d = new Date(iso + 'T00:00:00');
        return isNaN(d) ? '?' : d.toLocaleDateString('hu-HU', { year: 'numeric', month: 'long', day: 'numeric' });
    };
    const bedType = id => CAT.bedTypes.find(b => b.id === +id);
    const capOf = beds => (beds || []).reduce((sum, b) => sum + ((bedType(b.bedTypeId)?.capacity || 0) * (+b.count || 0)), 0);
    const unitCap = u => hasSpaces() ? u.spaces.reduce((s, sp) => s + (sp.beds.length ? capOf(sp.beds) : (+sp.capacity || 0)) * (+sp.count || 1), 0) || capOf(u.beds) : capOf(u.beds);
    const totalCap = () => S.units.filter(u => u.isActive).reduce((s, u) => s + unitCap(u), 0);

    async function api(url, body) {
        setSave('saving');
        try {
            const res = await fetch(url, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                body: JSON.stringify(body)
            });
            if (!res.ok) throw new Error(res.status);
            const json = await res.json();
            setSave(json.ok ? 'saved' : 'error');
            return json;
        } catch (e) {
            setSave('error');
            return { ok: false, failed: true };
        }
    }

    let saveTimer;
    function setSave(state) {
        const el = document.getElementById('wizSaveState');
        if (!el) return;
        clearTimeout(saveTimer);
        el.className = 'wiz-save-state ' + state;
        el.textContent = state === 'saving' ? '⏳ Mentés...'
            : state === 'saved' ? '✓ Minden változás mentve'
            : state === 'error' ? '⚠ A mentés nem sikerült'
            : '';
        if (state === 'saved') saveTimer = setTimeout(() => { el.className = 'wiz-save-state'; el.textContent = '💾 Automatikus mentés bekapcsolva'; }, 2500);
    }

    function showErrors(errors) {
        document.querySelectorAll('.wiz-field.invalid').forEach(f => f.classList.remove('invalid'));
        if (!errors) return;
        Object.entries(errors).forEach(([key, msg]) => {
            const f = document.querySelector(`.wiz-field[data-f="${key}"]`);
            if (!f) return;
            f.classList.add('invalid');
            f.querySelector('.err').textContent = msg;
        });
    }

    // Adat-kötés: data-model="path" elemek írják az állapotot.
    function setPath(path, value) {
        const parts = path.split('.');
        let obj = S;
        for (let i = 0; i < parts.length - 1; i++) obj = obj[isNaN(+parts[i]) ? parts[i] : +parts[i]];
        obj[parts[parts.length - 1]] = value;
    }
    function readInput(el) {
        if (el.type === 'checkbox') return el.checked;
        if (el.dataset.fmt === 'money') { const d = el.value.replace(/\D/g, ''); return d === '' ? null : +d; }
        if (el.type === 'number') return el.value === '' ? null : +el.value;
        return el.value;
    }

    // Élő ezres tagolás pénzösszeg-mezőkön: gépelés közben azonnal "14 000" formában
    // jelenik meg, a kurzor pozíciója a beírt számjegyekhez igazodva marad.
    function reformatMoneyInput(el) {
        const before = el.value;
        const caret = el.selectionStart ?? before.length;
        const digitsBeforeCaret = before.slice(0, caret).replace(/\D/g, '').length;
        const digits = before.replace(/\D/g, '');
        const formatted = digits ? Number(digits).toLocaleString('hu-HU') : '';
        el.value = formatted;
        let pos = formatted.length;
        if (digitsBeforeCaret === 0) pos = 0;
        else {
            let seen = 0;
            for (let i = 0; i < formatted.length; i++) {
                if (/\d/.test(formatted[i])) seen++;
                if (seen === digitsBeforeCaret) { pos = i + 1; break; }
            }
        }
        el.setSelectionRange(pos, pos);
    }

    // ---------- Lépések ----------
    const STEPS = [
        { key: 'type', label: 'Típus', ico: '🏷️', title: 'Milyen szállást adsz ki?', sub: 'A kiválasztott típus határozza meg a teljes további kitöltési folyamatot.' },
        { key: 'basics', label: 'Alapadatok', ico: '📝', title: 'Alapadatok', sub: 'A szállás neve és rövid bemutatása — ez jelenik meg a kereső kártyáin.' },
        { key: 'address', label: 'Cím', ico: '📍', title: 'Hol található a szállás?', sub: 'Keresd ki a címet a Google-lel — a mezőket automatikusan kitöltjük, a térképen pedig a tűvel pontosíthatod a helyet.' },
        { key: 'host', label: 'Vendéglátó', ico: '🏛️', title: 'Vendéglátó egység', sub: 'Hivatalos adatok: adószám, NTAK regisztráció, bankszámla, üzemeltető. Előre felveheted a Vendéglátó egységek oldalon, itt már csak kiválasztod.' },
        { key: 'desc', label: 'Leírás', ico: '📖', title: 'Mutasd be a szállást', sub: 'Részletes leírás és kapcsolattartási adatok a vendégek számára.' },
        { key: 'photos', label: 'Képek', ico: '📸', title: 'Képek és galéria', sub: 'Tölts fel képeket, rendezd sorrendbe húzással, és jelöld ki a borítóképet.' },
        { key: 'rooms', label: 'Szobák', ico: '🚪', title: 'Szobák / helyiségek', sub: '' },
        { key: 'meals', label: 'Étkezés', ico: '🍳', title: 'Étkezési lehetőségek', sub: 'Több lehetőség is választható — az árazott étkezés Ft/fő/éj felárként adódik a szoba árához.' },
        { key: 'amenities', label: 'Szolgáltatás', ico: '✨', title: 'A szálláshely szolgáltatásai', sub: 'Ami a teljes szálláshelyhez tartozik (parkoló, lift, kert, akadálymentesítés...) — a szoba-szintű felszereltséget a Szobák lépésben adhatod meg.' },
        { key: 'conditions', label: 'Feltételek', ico: '📋', title: 'Foglalási feltételek', sub: 'Lemondás, visszatérítés, fizetés — és a házirend. Az árazott feltétel felárként jelenik meg a vendégnek, az ár nélküli minden foglalásban benne van.' },
        { key: 'times', label: 'Check-in', ico: '🕑', title: 'Check-in / Check-out', sub: 'Mikor érkezhetnek és meddig maradhatnak a vendégek?' },
        { key: 'cleaning', label: 'Takarítás', ico: '🧹', title: 'Takarítás', sub: 'Mennyi ideig tart, mikorra essen, és ki takarít. A takarító külön, titkos linken látja a beosztását — azt a Takarítás oldalon találod.' },
        { key: 'rates', label: 'Árak', ico: '💰', title: 'Árszabályok és idegenforgalmi adó', sub: 'Az alap szabály egész évben él, a szezonális szabályok hónap-tartományra szólnak. Mindig a legszűkebb (legszigorúbb) szabály ára érvényesül.' },
        { key: 'summary', label: 'Összegzés', ico: '🎉', title: 'Összegzés és élesítés', sub: 'Nézd át a beállításokat, majd tedd közzé a szállást.' }
    ];
    let current = 0;

    // ---------- Váz ----------
    function renderShell() {
        app.innerHTML = `
            <div class="wiz-head">
                <div>
                    <h1>${S.id ? 'Szálláshely szerkesztése' : 'Új szálláshely rögzítése'}</h1>
                    <div class="sub">Lépésről lépésre, automatikus mentéssel — bármikor visszaléphetsz vagy folytathatod később.</div>
                </div>
                <span id="wizSaveState" class="wiz-save-state">💾 Automatikus mentés bekapcsolva</span>
            </div>
            <div class="wiz-progress-wrap"><div class="wiz-progress" id="wizProgress"></div></div>
            <div class="wiz-progressbar"><div id="wizBar" style="width:0"></div></div>
            <div class="wiz-body">
                <div class="wiz-main">
                    <div id="wizStep"></div>
                    <div class="wiz-nav">
                        <button type="button" class="btn btn-outline-secondary" id="wizPrev">← Vissza</button>
                        <div class="flex-grow-1"></div>
                        <a class="btn btn-link text-secondary" href="${U.index}" id="wizExit">Mentés és kilépés</a>
                        <button type="button" class="btn btn-primary" id="wizNext">Tovább →</button>
                    </div>
                </div>
                <aside class="wiz-preview" id="wizPreview"></aside>
            </div>`;
        document.getElementById('wizPrev').onclick = () => goTo(current - 1);
        document.getElementById('wizNext').onclick = () => nextStep();
        // A link maga csak navigálna — a friss (esetleg még be nem fékezett, debounce alatt álló)
        // adatokat kilépés előtt itt mentjük el explicit, várakozva a mentés végére.
        document.getElementById('wizExit').onclick = async e => {
            e.preventDefault();
            if (S.id) await saveStep(current);
            window.location.href = U.index;
        };

        const main = document.getElementById('wizStep');
        // Adat-kötés + automatikus mentés (gépelésre késleltetve, választásra azonnal).
        const debouncedSave = debounce(() => saveStep(current), 900);
        main.addEventListener('input', e => {
            const el = e.target.closest('[data-model]');
            if (el) {
                if (el.dataset.fmt === 'money') reformatMoneyInput(el);
                setPath(el.dataset.model, readInput(el)); renderPreview(); debouncedSave();
            }
        });
        main.addEventListener('change', e => {
            const el = e.target.closest('[data-model]');
            if (el && (el.tagName === 'SELECT' || el.type === 'checkbox' || el.type === 'date' || el.type === 'time')) {
                setPath(el.dataset.model, readInput(el));
                renderPreview();
                saveStep(current);
            }
        });
    }

    function renderProgress() {
        const wrap = document.getElementById('wizProgress');
        wrap.innerHTML = STEPS.map((st, i) => {
            const reachable = S.id > 0 ? i <= Math.max(S.wizardStep - 1, current) : i === 0;
            const cls = i === current ? 'current' : (i < Math.max(S.wizardStep - 1, current) ? 'done' : '');
            return `<button type="button" data-i="${i}" class="${cls}" ${reachable ? '' : 'disabled'} title="${esc(st.label)}">
                        <span class="num"><span>${i + 1}</span></span><span class="lbl"><span class="ico">${st.ico} </span>${esc(st.label)}</span>
                    </button>`;
        }).join('');
        wrap.querySelectorAll('button:not(:disabled)').forEach(b => b.onclick = () => goTo(+b.dataset.i));
        document.getElementById('wizBar').style.width = `${Math.round((current + 1) / STEPS.length * 100)}%`;
        document.getElementById('wizPrev').style.visibility = current === 0 ? 'hidden' : 'visible';
        const next = document.getElementById('wizNext');
        next.style.display = current === STEPS.length - 1 ? 'none' : '';
    }

    async function goTo(i) {
        if (i < 0 || i >= STEPS.length) return;
        if (i > current) {
            const ok = await saveStep(current, true);
            if (!ok) return;
        } else if (S.id) {
            saveStep(current); // visszalépésnél is mentünk, de nem blokkolunk
        }
        current = i;
        if (S.id) api(U.saveStepReached, { id: S.id, step: i + 1 });
        renderStep();
    }
    const nextStep = () => goTo(current + 1);

    function renderStep() {
        renderProgress();
        // A cím-lépés térképe eldobásra kerül a DOM-mal együtt — a hozzá tartozó,
        // még függőben lévő Google-válaszok ne írjanak bele a friss lépésbe.
        if (geoPicker) { geoPicker.destroy(); geoPicker = null; }
        const st = STEPS[current];
        const box = document.getElementById('wizStep');
        const sub = st.key === 'rooms' ? roomsSub() : st.sub;
        box.innerHTML = `<div class="wiz-card">
            <h2><span class="ico">${st.ico}</span> ${esc(roomsTitle(st))}</h2>
            <div class="lead-sub">${esc(sub)}</div>
            <div id="stepBody"></div>
        </div>`;
        RENDER[st.key](document.getElementById('stepBody'));
        renderPreview();
        box.scrollTo({ top: 0 });
        window.scrollTo({ top: 0, behavior: 'smooth' });
    }
    const roomsTitle = st => st.key !== 'rooms' ? st.title
        : hasSpaces() ? 'Az apartmanház helyiségei'
        : isMulti() ? 'Külön foglalható szobák'
        : 'A foglalható egység részletei';
    const roomsSub = () => hasSpaces()
        ? 'A helyiségek nem külön foglalhatók — a teljes apartmanház bemutatására szolgálnak.'
        : isMulti() ? 'Minden szoba önálló egység: saját leírással, képekkel, ágyakkal és felszereltséggel.'
        : 'Ez a szállás egyetlen foglalható egység.';

    // ---------- Mentés lépésenként ----------
    async function saveStep(i, block) {
        const key = STEPS[i].key;
        if (key === 'type') return S.id > 0 || (block ? (showTypeError(), false) : false);
        if (!S.id) return false;
        const fn = SAVE[key];
        if (!fn) return true;
        const json = await fn();
        if (json && !json.ok && !json.failed) {
            showErrors(json.errors);
            return !block;
            }
        if (json && json.ok) showErrors(null);
        return true;
    }
    function showTypeError() {
        const el = document.getElementById('typeErr');
        if (el) el.style.display = 'block';
    }

    const SAVE = {
        basics: () => {
            if (!S.name.trim()) { showErrors({ name: 'A szállás neve kötelező.' }); return Promise.resolve({ ok: false }); }
            return api(U.saveBasics, { id: S.id, name: S.name, shortDescription: S.shortDescription });
        },
        address: () => api(U.saveAddress, {
            id: S.id, country: S.country, zip: S.zip, city: S.city, street: S.street,
            houseNumber: S.houseNumber, latitude: S.latitude, longitude: S.longitude
        }),
        host: () => api(U.saveHost, { ...S.host, id: S.id }).then(j => { if (j.ok) { S.host.id = j.hostId; S.host.ntakReady = j.ntakReady; } return j; }),
        desc: () => api(U.saveDescription, { id: S.id, description: S.description, contactName: S.contactName, contactEmail: S.contactEmail, contactPhone: S.contactPhone }),
        photos: () => Promise.resolve({ ok: true }),
        rooms: saveRooms,
        meals: () => api(U.saveMeals, {
            id: S.id,
            entries: S.units.map(u => ({ apartmentId: u.id, meals: u.meals })),
            prices: flagPricePayload(S.mealPrices)
        }),
        amenities: () => api(U.saveAmenities, {
            id: S.id, propertyAmenityIds: S.amenityIds,
            evChargingPricePerKwh: S.evChargingPricePerKwh === '' ? null : S.evChargingPricePerKwh
        }),
        conditions: () => api(U.saveConditions, {
            id: S.id, houseRules: S.houseRules,
            entries: S.units.map(u => ({ apartmentId: u.id, conditions: u.conditions })),
            prices: Object.fromEntries(Object.entries(S.conditionPrices)
                .filter(([, p]) => +p.amount > 0)
                .map(([k, p]) => [k, { mode: +p.mode, amount: +p.amount }]))
        }),
        times: () => api(U.saveTimes, { id: S.id, checkInFrom: S.checkInFrom, checkInTo: S.checkInTo, checkOutFrom: S.checkOutFrom, checkOutTo: S.checkOutTo }),
        cleaning: () => api(U.saveCleaning, {
            id: S.id, cleaningMinutes: +S.cleaningMinutes || 0,
            cleaningTiming: +S.cleaningTiming || 0,
            cleaningOffsetMinutes: +S.cleaningOffsetMinutes || 0,
            cleanerNotifyMinutesBefore: +S.cleanerNotifyMinutesBefore || 0,
            cleanerName: S.cleanerName, cleanerPhone: S.cleanerPhone, cleanerEmail: S.cleanerEmail
        }),
        rates: saveRates,
        // Az összegző lépésnek nincs saját menteni valója (a csatorna-szinkron külön oldalon él).
        summary: () => Promise.resolve({ ok: true })
    };
    const numOrNull = v => v === '' || v === null || v === undefined || isNaN(+v) ? null : +v;

    // Flag → ár (Ft/fő/éj) szótár a mentéshez: csak a pozitív árakat küldjük.
    const flagPricePayload = prices => {
        const out = {};
        Object.entries(prices || {}).forEach(([k, v]) => { if (+v > 0) out[k] = +v; });
        return out;
    };

    async function saveRooms() {
        const json = await api(U.saveRooms, {
            id: S.id,
            rooms: S.units.map(u => ({
                id: u.id, name: u.name, shortDescription: u.shortDescription, description: u.description,
                sizeSqm: numOrNull(u.sizeSqm), unitCount: +u.unitCount || 1,
                hasPrivateBathroom: u.hasPrivateBathroom, hasPrivateWc: u.hasPrivateWc, hasBalcony: u.hasBalcony,
                extraCotCount: +u.extraCotCount || 0, extraBedAllowed: u.extraBedAllowed,
                beds: u.beds.filter(b => b.bedTypeId && +b.count > 0).map(b => ({ bedTypeId: +b.bedTypeId, count: +b.count })),
                amenityIds: u.amenityIds
            })),
            spaces: hasSpaces() && S.units[0] ? S.units[0].spaces.map(sp => ({
                id: sp.id, name: sp.name, type: +sp.type, count: +sp.count || 1,
                areaSqm: numOrNull(sp.areaSqm), description: sp.description, capacity: +sp.capacity || 0,
                beds: sp.beds.filter(b => b.bedTypeId && +b.count > 0).map(b => ({ bedTypeId: +b.bedTypeId, count: +b.count }))
            })) : []
        });
        if (json.ok) {
            let idsChanged = false;
            (json.rooms || []).forEach(r => { if (S.units[r.clientIndex] && !S.units[r.clientIndex].id) { S.units[r.clientIndex].id = r.id; idsChanged = true; } });
            (json.spaces || []).forEach(sp => { if (S.units[0].spaces[sp.clientIndex] && !S.units[0].spaces[sp.clientIndex].id) { S.units[0].spaces[sp.clientIndex].id = sp.id; idsChanged = true; } });
            if (idsChanged && STEPS[current].key === 'rooms') renderStep();
        }
        return json;
    }

    async function saveRates() {
        const json = await api(U.saveRates, {
            id: S.id,
            currency: +S.currency || 0,
            plans: S.plans.map(p => ({
                id: p.id || 0, apartmentId: p.apartmentId || null,
                startDate: p.startDate, endDate: p.endDate, days: +p.days || 0,
                minNights: +p.minNights || 1, allowGapFill: !!p.allowGapFill, maxNights: numOrNull(p.maxNights),
                minLeadDays: +p.minLeadDays || 0, maxLeadDays: numOrNull(p.maxLeadDays),
                minOccupancy: +p.minOccupancy || 1, maxOccupancy: +p.maxOccupancy || 1,
                prices: (p.prices || []).map(x => ({
                    guestCount: +x.guestCount || 0, price: +x.price || 0,
                    gapFillSurchargePercent: numOrNull(x.gapFillSurchargePercent)
                }))
            })),
            touristTax: {
                enabled: S.tax.enabled && +S.tax.amount > 0, mode: +S.tax.mode, amount: +S.tax.amount || 0,
                exemptionAgeLimit: +S.tax.exemptionAgeLimit || 0, exemptionReasons: S.tax.exemptionReasons
            },
            freeChildAgeLimit: numOrNull(S.freeChildAgeLimit)
        });
        if (json.ok) (json.plans || []).forEach(r => { if (S.plans[r.clientIndex] && !S.plans[r.clientIndex].id) S.plans[r.clientIndex].id = r.id; });
        return json;
    }

    // ---------- Mező-segédek ----------
    const field = (label, input, o = {}) => `
        <div class="wiz-field ${o.cls || 'mb-3'}" data-f="${o.key || ''}">
            <label>${label}${o.req ? '<span class="req">*</span>' : ''}</label>
            ${input}
            ${o.hint ? `<div class="hint">${o.hint}</div>` : ''}
            <div class="err"></div>
        </div>`;
    const text = (model, val, o = {}) => `<input type="text" class="form-control" data-model="${model}" value="${esc(val)}" placeholder="${esc(o.ph || '')}" ${o.attrs || ''}>`;
    const num = (model, val, o = {}) => `<input type="number" class="form-control" data-model="${model}" value="${val ?? ''}" ${o.min !== undefined ? `min="${o.min}"` : ''} ${o.step ? `step="${o.step}"` : ''} placeholder="${esc(o.ph || '')}">`;
    // Pénzösszeg-mező élő ezres tagolással (pl. "14 000") — a state-be sima számként kerül.
    const money = (model, val, o = {}) => `<input type="text" inputmode="numeric" class="form-control" data-model="${model}" data-fmt="money" value="${val ? Number(val).toLocaleString('hu-HU') : ''}" placeholder="${esc(o.ph || '')}">`;
    const area = (model, val, rows, ph) => `<textarea class="form-control" rows="${rows}" data-model="${model}" placeholder="${esc(ph || '')}">${esc(val)}</textarea>`;
    const timeInput = (model, val) => `<input type="time" class="form-control" data-model="${model}" value="${esc(val || '')}">`;
    const switchRow = (model, val, label) => `
        <label class="form-check form-switch mb-2">
            <input class="form-check-input" type="checkbox" data-model="${model}" ${val ? 'checked' : ''}>
            <span class="form-check-label">${label}</span>
        </label>`;

    // Flags-csempék (étkezés, feltételek) — az elem maga kezeli a flag-összegzést.
    function flagChecks(items, value, onChange, noneToggle) {
        const wrap = document.createElement('div');
        wrap.className = 'wiz-checks';
        items.forEach(it => {
            const on = it.v === 0 ? value === 0 : (value & it.v) !== 0;
            const lbl = document.createElement('label');
            lbl.className = 'wiz-check' + (on ? ' on' : '');
            lbl.innerHTML = `${esc(it.name)} <span class="tick">✓</span>`;
            lbl.onclick = e => {
                e.preventDefault();
                if (it.v === 0 && noneToggle) value = 0;
                else value = (value & it.v) ? (value & ~it.v) : (value | it.v);
                onChange(value);
                const fresh = flagChecks(items, value, onChange, noneToggle);
                wrap.replaceWith(fresh);
            };
            wrap.appendChild(lbl);
        });
        return wrap;
    }

    // Ágy-szerkesztő egy ágylistához.
    function bedEditor(container, beds, onChange) {
        const box = document.createElement('div');
        const render = () => {
            box.innerHTML = '';
            beds.forEach((b, i) => {
                const row = document.createElement('div');
                row.className = 'wiz-bed-row';
                row.innerHTML = `
                    <select class="form-select">${CAT.bedTypes.map(t => `<option value="${t.id}" ${t.id === +b.bedTypeId ? 'selected' : ''}>${esc(t.name)}</option>`).join('')}</select>
                    <input type="number" class="form-control" min="1" value="${b.count || 1}">
                    <span class="cap">${(bedType(b.bedTypeId)?.capacity || 0) * (b.count || 1)} fő</span>
                    <button type="button" class="btn btn-sm btn-outline-danger">✕</button>`;
                const [sel, cnt, , del] = row.children;
                sel.onchange = () => { b.bedTypeId = +sel.value; render(); onChange(); };
                cnt.oninput = () => { b.count = +cnt.value || 1; row.querySelector('.cap').textContent = `${(bedType(b.bedTypeId)?.capacity || 0) * b.count} fő`; onChange(); };
                del.onclick = () => { beds.splice(i, 1); render(); onChange(); };
                box.appendChild(row);
            });
            const add = document.createElement('button');
            add.type = 'button';
            add.className = 'btn btn-sm btn-outline-success mt-1';
            add.textContent = '+ Ágy hozzáadása';
            add.onclick = () => { beds.push({ bedTypeId: CAT.bedTypes[0]?.id || 1, count: 1 }); render(); onChange(); };
            box.appendChild(add);
            const cap = document.createElement('div');
            cap.innerHTML = `<span class="wiz-cap-badge">👥 Férőhely automatikusan: ${capOf(beds)} fő</span>`;
            box.appendChild(cap);
        };
        render();
        container.appendChild(box);
    }

    // Kép-galéria szerkesztő (feltöltés, drag & drop rendezés, borító, törlés).
    function photoManager(container, target, photos, { cover = false } = {}) {
        const box = document.createElement('div');
        const render = () => {
            box.innerHTML = `
                <div class="wiz-drop"><span class="big">📸</span> Húzd ide a képeket, vagy <u>kattints a tallózáshoz</u>
                    <input type="file" accept="image/*" multiple hidden></div>
                <div class="wiz-photos"></div>`;
            const drop = box.querySelector('.wiz-drop');
            const input = drop.querySelector('input');
            const grid = box.querySelector('.wiz-photos');
            drop.onclick = () => input.click();
            drop.ondragover = e => { e.preventDefault(); drop.classList.add('dragover'); };
            drop.ondragleave = () => drop.classList.remove('dragover');
            drop.ondrop = e => { e.preventDefault(); drop.classList.remove('dragover'); upload(e.dataTransfer.files); };
            input.onchange = () => upload(input.files);

            photos.forEach((ph, i) => {
                const cell = document.createElement('div');
                cell.className = 'wiz-photo' + (cover && ph.isCover ? ' cover' : '');
                cell.draggable = true;
                cell.innerHTML = `
                    <img src="${esc(ph.url)}" alt="">
                    <div class="tools">
                        ${cover ? `<button type="button" title="Legyen ez a borítókép" data-a="cover">★</button>` : ''}
                        <button type="button" title="Törlés" data-a="del">🗑</button>
                    </div>
                    ${cover && ph.isCover ? '<span class="cover-tag">Borítókép</span>' : ''}`;
                cell.ondragstart = e => { e.dataTransfer.setData('text/plain', i); cell.classList.add('dragging'); };
                cell.ondragend = () => cell.classList.remove('dragging');
                cell.ondragover = e => e.preventDefault();
                cell.ondrop = e => {
                    e.preventDefault();
                    const from = +e.dataTransfer.getData('text/plain');
                    if (isNaN(from) || from === i) return;
                    photos.splice(i, 0, photos.splice(from, 1)[0]);
                    order(); render(); renderPreview();
                };
                cell.querySelectorAll('button').forEach(btn => btn.onclick = async () => {
                    if (btn.dataset.a === 'del') {
                        const json = await api(U.deletePhoto, { id: S.id, target, photoIds: [ph.id] });
                        if (json.ok) { photos.splice(i, 1); render(); renderPreview(); }
                    } else {
                        photos.forEach(x => x.isCover = false);
                        ph.isCover = true;
                        order(); render(); renderPreview();
                    }
                });
                grid.appendChild(cell);
            });
        };
        const order = () => api(U.orderPhotos, {
            id: S.id, target, photoIds: photos.map(p => p.id),
            coverPhotoId: cover ? (photos.find(p => p.isCover)?.id ?? null) : null
        });
        const upload = async files => {
            if (!files.length) return;
            setSave('saving');
            const fd = new FormData();
            fd.append('id', S.id);
            fd.append('target', target);
            [...files].forEach(f => fd.append('files', f));
            try {
                const res = await fetch(U.uploadPhotos, { method: 'POST', headers: { 'RequestVerificationToken': token }, body: fd });
                const json = await res.json();
                if (json.ok) {
                    json.photos.forEach(p => photos.push({ id: p.id, url: p.url, isCover: !!p.isCover }));
                    setSave('saved'); render(); renderPreview();
                } else setSave('error');
            } catch { setSave('error'); }
        };
        render();
        container.appendChild(box);
    }

    // ---------- Google-alapú címkitöltő (3. lépés) ----------
    // A keresőt és a térképet az address-picker.js kezeli; a varázsló csak az
    // állapotot adja neki, és a visszakapott címet írja a mezőkbe.
    let geoPicker = null;

    function mountAddressPicker() {
        bindManualCoords();   // a kézi koordináta akkor is működjön, ha a Google nem érhető el
        const searchHost = document.getElementById('geoSearch');
        const mapHost = document.getElementById('geoMap');
        if (!searchHost || !mapHost || !window.AddressPicker) return;
        geoPicker = window.AddressPicker.mount({
            searchHost, mapHost,
            statusEl: document.getElementById('geoStatus'),
            locateBtn: document.getElementById('geoLocate'),
            getAddress: () => ({
                country: S.country, zip: S.zip, city: S.city, street: S.street,
                houseNumber: S.houseNumber, lat: S.latitude, lng: S.longitude
            }),
            onPick: applyGeoAddress
        });
    }

    /** Kézi koordináta-megadás: "47.1, 17.6" vagy bemásolt Google Maps link. */
    function bindManualCoords() {
        const input = document.getElementById('geoManual');
        const apply = document.getElementById('geoManualApply');
        const clear = document.getElementById('geoManualClear');
        const st = () => document.getElementById('geoStatus');
        if (!input || !apply || !clear) return;

        const setStatus = (msg, warn) => {
            const el = st();
            if (!el) return;
            el.textContent = msg;
            el.className = 'wiz-geo-status' + (warn ? ' warn' : '');
        };
        apply.onclick = () => {
            const pos = window.AddressPicker ? window.AddressPicker.parseLatLng(input.value) : null;
            if (!pos) {
                setStatus('Nem ismerem fel a koordinátát. Így add meg: 47.12345, 17.65432 — vagy illessz be egy Google Maps linket.', true);
                return;
            }
            S.latitude = pos.lat;
            S.longitude = pos.lng;
            input.value = '';
            if (geoPicker) geoPicker.setPosition(pos);
            else setStatus(`📍 ${pos.lat.toFixed(5)}, ${pos.lng.toFixed(5)}`);
            renderPreview();
            saveStep(current);
        };
        clear.onclick = () => {
            S.latitude = null;
            S.longitude = null;
            setStatus('A pontos hely törölve — a térkép ilyenkor a beírt cím alapján keresi meg a szállást.');
            renderPreview();
            saveStep(current);
        };
        input.onkeydown = e => { if (e.key === 'Enter') { e.preventDefault(); apply.click(); } };
    }

    /** A Google-től kapott cím beírása a mezőkbe (üres értékkel nem írunk felül) + mentés. */
    function applyGeoAddress(addr) {
        ['country', 'zip', 'city', 'street', 'houseNumber'].forEach(k => {
            if (!addr[k]) return;
            S[k] = addr[k];
            const input = document.querySelector(`#stepBody [data-model="${k}"]`);
            if (input) input.value = addr[k];
        });
        if (typeof addr.lat === 'number' && typeof addr.lng === 'number') {
            S.latitude = addr.lat;
            S.longitude = addr.lng;
        }
        showErrors(null);
        renderPreview();
        saveStep(current);
    }

    // ---------- Lépés-renderelők ----------
    const RENDER = {
        // 1. Típus
        type(box) {
            box.innerHTML = `<div class="wiz-types"></div>
                <div class="err" id="typeErr" style="display:none;color:#c04545;margin-top:10px;">Válassz szállástípust a folytatáshoz.</div>`;
            const grid = box.querySelector('.wiz-types');
            TYPES.forEach(t => {
                const card = document.createElement('button');
                card.type = 'button';
                card.className = 'wiz-type' + (S.type === t.v ? ' selected' : '');
                card.innerHTML = `<span class="ico">${t.ico}</span>
                    <span class="name">${esc(t.name)}</span>
                    <div class="desc">${esc(t.desc)}</div>
                    <span class="badge-mode">${t.mode === 'multi' ? 'Külön foglalható szobák' : 'Egy foglalható egység'}</span>`;
                card.onclick = async () => {
                    grid.querySelectorAll('.wiz-type').forEach(c => c.classList.remove('selected'));
                    card.classList.add('selected');
                    document.getElementById('typeErr').style.display = 'none';
                    S.type = t.v;
                    const json = await api(U.saveType, { id: S.id, type: t.v });
                    if (json.ok) {
                        const isNew = !S.id;
                        S.id = json.id;
                        if (isNew && json.unitId) S.units = [{ id: json.unitId, name: '', shortDescription: '', description: '', sizeSqm: null, unitCount: 1, hasPrivateBathroom: false, hasPrivateWc: false, hasBalcony: false, extraCotCount: 0, extraBedAllowed: false, isActive: true, meals: 0, conditions: 0, beds: [], amenityIds: [], photos: [], spaces: [] }];
                        history.replaceState(null, '', location.pathname.replace(/\/?$/, '') .replace(/\/\d+$/, '') + '/' + S.id);
                        renderProgress(); renderPreview();
                    }
                };
                grid.appendChild(card);
            });
        },

        // 2. Alapadatok
        basics(box) {
            box.innerHTML =
                field('A szállás neve', text('name', S.name, { ph: 'pl. Panoráma Vendégház' }), { req: true, key: 'name' }) +
                field('Rövid leírás', area('shortDescription', S.shortDescription, 3, 'Egy-két mondatos ajánló, amely a kereső kártyáin jelenik meg.'), { hint: 'Legfeljebb 500 karakter.' });
        },

        // 3. Cím
        address(box) {
            box.innerHTML =
                field('Cím keresése a Google-lel', `<div id="geoSearch"></div>`,
                    { hint: 'Kezdd el gépelni a szállás címét (vagy a nevét) — a javaslatból választva az alábbi mezőket automatikusan kitöltjük.' }) +
                `<div class="row">
                <div class="col-md-6">${field('Ország', text('country', S.country), { req: true })}</div>
                <div class="col-md-2">${field('Irányítószám', text('zip', S.zip, { ph: '8637' }), { req: true, key: 'zip' })}</div>
                <div class="col-md-4">${field('Város', text('city', S.city, { ph: 'Balatonőszöd' }), { req: true, key: 'city' })}</div>
                <div class="col-md-8">${field('Utca', text('street', S.street, { ph: 'Petőfi Sándor utca' }), { req: true, key: 'street' })}</div>
                <div class="col-md-4">${field('Házszám', text('houseNumber', S.houseNumber, { ph: '12.' }))}</div>
            </div>
            <div class="wiz-geo">
                <div class="wiz-geo-bar">
                    <span id="geoStatus" class="wiz-geo-status">Térkép betöltése...</span>
                    <button type="button" class="btn btn-sm btn-outline-secondary text-nowrap" id="geoLocate"
                            title="A fenti mezőkbe írt cím megkeresése a térképen">🔄 Térkép a megadott cím alapján</button>
                </div>
                <div class="wiz-geo-map" id="geoMap"></div>
                <div class="wiz-geo-manual">
                    <span class="lbl">Pontos hely kézzel:</span>
                    <input type="text" class="form-control form-control-sm" id="geoManual" autocomplete="off"
                           placeholder="47.12345, 17.65432 — vagy illessz be ide egy Google Maps linket">
                    <button type="button" class="btn btn-sm btn-outline-secondary" id="geoManualApply">Beállítás</button>
                    <button type="button" class="btn btn-sm btn-link text-secondary" id="geoManualClear">Törlés</button>
                </div>
            </div>
            <div class="hint">🗺️ A tű helye adja a szállás pontos koordinátáját — ez kerül a publikus kereső térképére és a szállás oldalára is. Ha a térkép nem érhető el, a koordinátát a Google Maps-ből kimásolva kézzel is beillesztheted.</div>`;
            mountAddressPicker();
        },

        // 4. Vendéglátó egység
        host(box) {
            const hosts = B.hosts || [];
            box.innerHTML = `<div class="hint mb-3">💡 A vendéglátó egységeket előre is felveheted a <a href="/HostUnits" target="_blank">Vendéglátó egységek</a> oldalon — itt már csak ki kell választani, és szükség esetén ennél a szálláshelynél felülírhatod az adatokat.</div>` +
                field('Meglévő vendéglátó egység kiválasztása',
                `<div class="d-flex gap-2 align-items-start">` +
                `<select class="form-select" id="hostPick"><option value="">— Új vendéglátó egység —</option>
                 ${hosts.map(h => `<option value="${h.id}" ${S.host.id === h.id ? 'selected' : ''}>${esc(h.officialName)}</option>`).join('')}</select>` +
                `<button type="button" class="btn btn-outline-secondary text-nowrap" id="hostRefresh" title="Ha közben egy másik lapon vetted fel az új egységet, itt frissítheted a listát">🔄 Frissítés</button>` +
                `</div>`) +
                `<div class="row">
                <div class="col-md-8">${field('Hivatalos név', text('host.officialName', S.host.officialName, { ph: 'pl. Kiss Vendéglátó Kft.' }), { req: true, key: 'officialName' })}</div>
                <div class="col-md-4">${field('Adószám', text('host.taxNumber', S.host.taxNumber, { ph: '12345678-1-42' }))}</div>
                <div class="col-md-8">${field('Üzemeltető neve', text('host.operatorName', S.host.operatorName))}</div>
                <div class="col-md-4">${field('Bankszámlaszám', text('host.bankAccount', S.host.bankAccount, { ph: '11700000-12345678' }))}</div>
                </div>
                <div class="wiz-section"><h3>🇭🇺 NTAK adatok</h3>
                <div class="row">
                <div class="col-md-4">${field('NTAK regisztrációs szám', text('host.ntakRegNumber', S.host.ntakRegNumber, { ph: 'MA12345678' }))}</div>
                <div class="col-md-4">${field('Szálláshely típusa (NTAK)', `<select class="form-select" data-model="host.ntakAccommodationType">
                    ${['', 'Magánszálláshely', 'Egyéb szálláshely', 'Panzió', 'Hotel', 'Közösségi szálláshely'].map(o => `<option ${o === (S.host.ntakAccommodationType || '') ? 'selected' : ''}>${o}</option>`).join('')}</select>`)}</div>
                <div class="col-md-4">${field('Kategória / minősítés', text('host.ntakCategory', S.host.ntakCategory))}</div>
                </div></div>
                <div class="wiz-section"><h3>👤 Kapcsolattartó</h3>
                <div class="row">
                <div class="col-md-4">${field('Név', text('host.contactName', S.host.contactName))}</div>
                <div class="col-md-4">${field('Email', text('host.email', S.host.email, { ph: 'info@szallas.hu' }))}</div>
                <div class="col-md-4">${field('Telefon', text('host.phone', S.host.phone, { ph: '+36 30 123 4567' }))}</div>
                </div></div>`;
            const pick = box.querySelector('#hostPick');
            if (pick) pick.onchange = () => {
                const h = hosts.find(x => x.id === +pick.value);
                S.host = h ? { ...h } : { id: 0, officialName: '', taxNumber: '', ntakRegNumber: '', ntakAccommodationType: '', ntakCategory: '', operatorName: '', contactName: '', email: '', phone: '', bankAccount: '' };
                renderStep();
            };
            const refreshBtn = box.querySelector('#hostRefresh');
            refreshBtn.onclick = async () => {
                refreshBtn.disabled = true;
                refreshBtn.textContent = '⏳ Frissítés...';
                try {
                    B.hosts = await fetch(U.hostUnitsList).then(r => r.json());
                } finally {
                    renderStep();
                }
            };
        },

        // 5. Leírás
        desc(box) {
            box.innerHTML =
                field('Hosszú leírás', area('description', S.description, 9, 'Mutasd be részletesen a szállást, a környezetét, a szolgáltatásokat és a vendégek számára fontos tudnivalókat.')) +
                `<div class="wiz-section"><h3>📞 Kapcsolattartási adatok (a vendégek felé)</h3>
                <div class="row">
                <div class="col-md-4">${field('Kapcsolattartó neve', text('contactName', S.contactName))}</div>
                <div class="col-md-4">${field('Email', text('contactEmail', S.contactEmail))}</div>
                <div class="col-md-4">${field('Telefon', text('contactPhone', S.contactPhone))}</div>
                </div></div>`;
        },

        // 6. Képek
        photos(box) {
            box.innerHTML = `<h3 class="mt-0">A szálláshely galériája</h3>
                <div class="hint mb-2">Az első vagy a ★-gal kijelölt kép lesz a borítókép. A sorrendet húzással módosíthatod.</div>
                <div id="propPhotos"></div>`;
            photoManager(box.querySelector('#propPhotos'), 'property', S.photos, { cover: true });
            const info = document.createElement('div');
            info.className = 'wiz-section hint';
            info.textContent = isMulti()
                ? 'A szobák saját galériáját a Szobák lépésben, szobánként töltheted fel.'
                : hasSpaces()
                    ? 'A helyiségek saját képeit a Helyiségek lépésben, helyiségenként töltheted fel.'
                    : 'A foglalható egység saját képeit a következő lépésben töltheted fel.';
            box.appendChild(info);
        },

        // 7. Szobák / helyiségek (ágyakkal együtt — a férőhely az ágyakból számítódik)
        rooms(box) {
            if (hasSpaces()) return renderSpaces(box);
            if (isMulti()) return renderRoomCards(box);
            renderSingleUnit(box);
        },

        // 8. Étkezés (lehetőségek egységenként + Ft/fő/éj felárak a szálláshelyre)
        meals(box) {
            box.innerHTML = '';
            S.units.forEach((u, i) => {
                const card = document.createElement('div');
                card.className = S.units.length > 1 ? 'wiz-item-card' : '';
                if (S.units.length > 1) card.innerHTML = `<div class="item-head"><span class="title"><span class="ico">🍳</span>${esc(u.name || `Szoba ${i + 1}`)}</span></div>`;
                card.appendChild(flagChecks(MEALS, u.meals, v => { u.meals = v; renderPreview(); saveStep(current); }, true));
                box.appendChild(card);
            });
            if (S.units.length > 1) {
                const btn = document.createElement('button');
                btn.type = 'button';
                btn.className = 'btn btn-sm btn-outline-secondary mt-2';
                btn.textContent = 'Az első szoba beállításának másolása mindegyikre';
                btn.onclick = () => { S.units.forEach(u => u.meals = S.units[0].meals); renderStep(); saveStep(current); };
                box.appendChild(btn);
            }
            const prices = document.createElement('div');
            prices.className = 'wiz-section';
            prices.innerHTML = `<h3>💰 Étkezés-árak (${currSuffix()} / fő / éj)</h3>
                <div class="hint mb-2">A vendég a szobát minden bepipált étkezéssel külön sorban látja — az itt megadott felár a szoba fő/éj árához adódik hozzá. Üresen hagyva az étkezés ingyenes (az árban benne van).</div>
                <div class="row">
                    <div class="col-md-4">${field('Reggeli', money('mealPrices.1', S.mealPrices[1], { ph: 'ingyenes' }))}</div>
                    <div class="col-md-4">${field('Félpanzió', money('mealPrices.2', S.mealPrices[2], { ph: 'ingyenes' }))}</div>
                    <div class="col-md-4">${field('Teljes ellátás', money('mealPrices.4', S.mealPrices[4], { ph: 'ingyenes' }))}</div>
                </div>`;
            box.appendChild(prices);
        },

        // 9. A szálláshely szolgáltatásai (szoba-szintűek a Szobák lépésben)
        amenities(box) {
            box.innerHTML = '';
            // Több szobás szállásnál a szoba-szintű elemeket a szobakártyán kínáljuk;
            // egy-egységes szállásnál minden itt választható.
            const pool = isMulti() ? CAT.amenities.filter(a => a.scope !== 1) : CAT.amenities;
            const cats = [...new Set(pool.map(a => a.category || 'Egyéb'))];
            cats.forEach(cat => {
                const div = document.createElement('div');
                div.className = 'wiz-amenity-cat';
                div.innerHTML = `<h4>${esc(cat)}</h4>`;
                const grid = document.createElement('div');
                grid.className = 'wiz-checks';
                pool.filter(a => (a.category || 'Egyéb') === cat).forEach(a => {
                    const on = S.amenityIds.includes(a.id);
                    const lbl = document.createElement('label');
                    lbl.className = 'wiz-check' + (on ? ' on' : '');
                    lbl.innerHTML = `${esc(a.name)} <span class="tick">✓</span>`;
                    lbl.onclick = e => {
                        e.preventDefault();
                        const idx = S.amenityIds.indexOf(a.id);
                        idx >= 0 ? S.amenityIds.splice(idx, 1) : S.amenityIds.push(a.id);
                        lbl.classList.toggle('on');
                        syncEvPrice();
                        renderPreview();
                        debouncedAmenitySave();
                    };
                    grid.appendChild(lbl);
                });
                div.appendChild(grid);
                box.appendChild(div);
            });

            // Elektromos autótöltés: bejelölve mellé a kWh-díj is megadható — a vendégoldalon
            // a szolgáltatások közt a díjjal együtt jelenik meg.
            const ev = document.createElement('div');
            ev.className = 'wiz-section';
            ev.innerHTML = `<h3>🔌 Elektromos autótöltés díja</h3>
                <div class="hint mb-2">A vendégoldalon a szolgáltatások közt jelenik meg (pl. „Elektromos autótöltési lehetőség – 120 Ft/kWh”). Üresen hagyva díj nélkül szerepel.</div>
                <div class="row"><div class="col-md-4">${field(`Díj (${currSuffix()} / kWh)`,
                    num('evChargingPricePerKwh', S.evChargingPricePerKwh, { min: 0, step: '0.01', ph: 'nincs megadva' }))}</div></div>`;
            box.appendChild(ev);
            function syncEvPrice() {
                ev.style.display = CAT.evAmenityId && S.amenityIds.includes(CAT.evAmenityId) ? '' : 'none';
            }
            syncEvPrice();
        },

        // 10. Feltételek (egységenként) + feltétel-felárak + házirend
        conditions(box) {
            box.innerHTML = '';
            S.units.forEach((u, i) => {
                const card = document.createElement('div');
                card.className = S.units.length > 1 ? 'wiz-item-card' : '';
                if (S.units.length > 1) card.innerHTML = `<div class="item-head"><span class="title"><span class="ico">📋</span>${esc(u.name || `Szoba ${i + 1}`)}</span></div>`;
                card.appendChild(flagChecks(CONDS, u.conditions, v => { u.conditions = v; saveStep(current); }));
                box.appendChild(card);
            });
            if (S.units.length > 1) {
                const btn = document.createElement('button');
                btn.type = 'button';
                btn.className = 'btn btn-sm btn-outline-secondary mt-2 mb-2';
                btn.textContent = 'Az első szoba feltételeinek másolása mindegyikre';
                btn.onclick = () => { S.units.forEach(u => u.conditions = S.units[0].conditions); renderStep(); saveStep(current); };
                box.appendChild(btn);
            }
            const prices = document.createElement('div');
            prices.className = 'wiz-section';
            const renderPrices = () => {
                prices.innerHTML = `<h3>💰 Feltétel-felárak</h3>
                    <div class="hint mb-2">Üresen hagyva a feltétel ingyenes — minden foglalási kombinációban benne van. Ha felárat adsz meg, a vendég külön sorban látja a szobát ezzel a feltétellel és nélküle is. A felár lehet a szállás árának %-a, vagy fix összeg ${currSuffix()}/fő/éj — ez minden vendégre és minden éjszakára rászámolódik.</div>
                    <div class="row">
                        ${CONDS.map(c => {
                            const p = S.conditionPrices[c.v];
                            const pct = +p.mode === COND_PRICE_PCT;
                            const input = pct
                                ? num(`conditionPrices.${c.v}.amount`, p.amount, { min: 0, step: '0.1', ph: 'ingyenes' })
                                : money(`conditionPrices.${c.v}.amount`, p.amount, { ph: 'ingyenes' });
                            return `<div class="col-md-6">${field(esc(c.name), `<div class="input-group">
                                ${input}
                                <select class="form-select cond-price-mode" data-flag="${c.v}" style="max-width: 130px">
                                    <option value="${COND_PRICE_PCT}" ${pct ? 'selected' : ''}>%</option>
                                    <option value="${COND_PRICE_PPN}" ${pct ? '' : 'selected'}>${currSuffix()}/fő/éj</option>
                                </select></div>`)}</div>`;
                        }).join('')}
                    </div>`;
                prices.querySelectorAll('.cond-price-mode').forEach(sel => sel.onchange = () => {
                    // Módváltáskor az összeg törlődik: a % és a Ft/fő/éj érték nem váltható át egymásba.
                    S.conditionPrices[sel.dataset.flag] = { mode: +sel.value, amount: null };
                    renderPrices();
                    saveStep(current);
                });
            };
            renderPrices();
            box.appendChild(prices);
            const rules = document.createElement('div');
            rules.className = 'wiz-section';
            rules.innerHTML = `<h3>📜 Házirend / szabályzatok</h3>` +
                field('', area('houseRules', S.houseRules, 6, 'Pl. dohányzás, háziállat, csendes órák, kaució, party tilalom...'), { cls: 'mb-0' });
            box.appendChild(rules);
        },

        // 12. Check-in / Check-out
        times(box) {
            box.innerHTML = `<div class="row">
                <div class="col-md-6"><div class="wiz-item-card"><div class="item-head"><span class="title"><span class="ico">🔑</span>Check-in (érkezés)</span></div>
                    <div class="row"><div class="col-6">${field('Ettől', timeInput('checkInFrom', S.checkInFrom))}</div>
                    <div class="col-6">${field('Eddig', timeInput('checkInTo', S.checkInTo))}</div></div></div></div>
                <div class="col-md-6"><div class="wiz-item-card"><div class="item-head"><span class="title"><span class="ico">🚪</span>Check-out (távozás)</span></div>
                    <div class="row"><div class="col-6">${field('Ettől', timeInput('checkOutFrom', S.checkOutFrom))}</div>
                    <div class="col-6">${field('Eddig', timeInput('checkOutTo', S.checkOutTo))}</div></div></div></div>
            </div>`;
        },

        // 13. Takarítás
        cleaning(box) {
            box.innerHTML = `<div class="row">
                <div class="col-md-6"><div class="wiz-item-card"><div class="item-head"><span class="title"><span class="ico">🧹</span>Mikor és meddig</span></div>
                    ${field('Takarítás időtartama (perc)', num('cleaningMinutes', S.cleaningMinutes, { min: 0 }),
                        { hint: 'Ennyi időre blokkol a naptár. Egy-egy szobánál ez felülbírálható a Szobák oldalon.' })}
                    <div class="wiz-season-chips mb-3">${[60, 90, 120, 180, 240].map(m => `<button type="button" class="wiz-chip" data-m="${m}">${m} perc</button>`).join('')}</div>
                    ${field('Mikor takarítsanak?', `<select class="form-select" data-model="cleaningTiming">
                        <option value="0" ${+S.cleaningTiming === 0 ? 'selected' : ''}>A vendég érkezése ELŐTT</option>
                        <option value="1" ${+S.cleaningTiming === 1 ? 'selected' : ''}>A vendég távozása UTÁN</option>
                    </select>`, { hint: 'Ehhez a ponthoz igazodik a takarítási idősáv.' })}
                    ${field('Eltolás (perc)', num('cleaningOffsetMinutes', S.cleaningOffsetMinutes, { min: 0 }), { hint: '', key: 'offset' })}
                    <div class="hint" id="cleanPreview"></div>
                </div></div>
                <div class="col-md-6"><div class="wiz-item-card"><div class="item-head"><span class="title"><span class="ico">🧑‍🔧</span>Takarító</span></div>
                    ${field('Név', text('cleanerName', S.cleanerName, { ph: 'pl. Takarító Tímea' }))}
                    <div class="row"><div class="col-6">${field('Telefonszám', text('cleanerPhone', S.cleanerPhone))}</div>
                    <div class="col-6">${field('E-mail cím', text('cleanerEmail', S.cleanerEmail, { ph: 'takarito@pelda.hu' }))}</div></div>
                    ${field('Emlékeztető email ennyi perccel előtte', num('cleanerNotifyMinutesBefore', S.cleanerNotifyMinutesBefore, { min: 0 }),
                        { hint: 'A takarítás kezdete előtt ennyivel megy ki a levél a fenti címre, benne a takarítói naptár linkjével. 0 = ne menjen levél.' })}
                </div></div>
            </div>`;

            // Élő előnézet: a perc + eltolás párost nehéz fejben összerakni.
            const fmt = total => {
                const day = ((total % 1440) + 1440) % 1440;
                const shift = Math.floor(total / 1440);
                const t = String(Math.floor(day / 60)).padStart(2, '0') + ':' + String(day % 60).padStart(2, '0');
                return shift === 0 ? t : t + (shift < 0 ? ' (előző nap)' : ' (másnap)');
            };
            const mins = v => { const m = /^(\d{1,2}):(\d{2})/.exec(v || ''); return m ? (+m[1]) * 60 + (+m[2]) : null; };
            const preview = () => {
                const after = +S.cleaningTiming === 1;
                const anchor = mins(after ? S.checkOutTo : S.checkInFrom);
                const hintEl = box.querySelector('[data-f="offset"] .hint');
                if (hintEl) hintEl.textContent = after
                    ? 'Ennyivel a check-out UTÁN kezdődik a takarítás. 0 = rögtön a távozás időpontjában.'
                    : 'Ennyivel a check-in ELŐTT fejeződik be a takarítás. 0 = pontosan az érkezés időpontjáig tart.';

                const el = box.querySelector('#cleanPreview');
                if (!el) return;
                if (anchor === null) { el.textContent = ''; return; }
                const len = +S.cleaningMinutes || 0, off = +S.cleaningOffsetMinutes || 0;
                const start = after ? anchor + off : anchor - off - len;
                el.innerHTML = `🧹 A vendég <b>${after ? 'távozásának' : 'érkezésének'}</b> napján, `
                    + `${fmt(start)}–${fmt(start + len)} között takarítanak.`;
            };

            box.querySelectorAll('[data-m]').forEach(b => b.onclick = () => {
                S.cleaningMinutes = +b.dataset.m;
                box.querySelector('[data-model="cleaningMinutes"]').value = S.cleaningMinutes;
                preview();
                saveStep(current);
            });
            box.addEventListener('input', preview);
            box.addEventListener('change', preview);
            preview();
        },

        // 14. Árak
        rates(box) {
            box.innerHTML = `<div class="wiz-section" style="margin-top:0;"><h3>💱 Pénznem</h3>
                <div class="hint mb-2">Ezen a pénznemen add meg az árszabályokat, az étkezés- és feltétel-felárakat, valamint az IFA összegét — ez jelenik meg a vendégoldalon is.</div>
                <div class="wiz-checks" id="currPicker"></div></div>
                <h3>📅 Árszabályok</h3>
                <div class="hint mb-2">Mindig a napra illeszkedő legrövidebb (legszűkebb) időszakú szabály ára érvényesül. Árszabály nélkül a szállás nem foglalható.</div>
                <div id="planTableWrap"></div>
                <button type="button" class="wiz-add-btn" id="addPlan">+ Új árszabály létrehozása</button>
                <div class="wiz-section" id="childFreeBox"></div>
                <div class="wiz-section" id="taxBox"></div>`;
            const currBox = box.querySelector('#currPicker');
            CURRENCIES.forEach(c => {
                const lbl = document.createElement('label');
                lbl.className = 'wiz-check' + (+S.currency === c.v ? ' on' : '');
                lbl.innerHTML = `<span class="ico">${c.suf}</span> ${esc(c.name)} <span class="tick">✓</span>`;
                lbl.onclick = e => {
                    e.preventDefault();
                    S.currency = c.v;
                    currBox.querySelectorAll('.wiz-check').forEach(x => x.classList.remove('on'));
                    lbl.classList.add('on');
                    renderPlanTable();
                    renderPreview();
                    const taxBox = box.querySelector('#taxBox');
                    const modeOpt = taxBox && taxBox.querySelector('#taxMode option[value="0"]');
                    if (modeOpt) modeOpt.textContent = `${currSuffix()} / fő / éjszaka`;
                    if (+S.tax.mode === 0) {
                        const amountLabel = taxBox && taxBox.querySelector('#taxAmountBox label');
                        if (amountLabel) amountLabel.textContent = `Összeg (${currSuffix()})`;
                    }
                    saveStep(current);
                };
                currBox.appendChild(lbl);
            });
            renderPlanTable();
            box.querySelector('#addPlan').onclick = () => openRatePlanModal(null);
            childFreeEditor(box.querySelector('#childFreeBox'));
            taxEditor(box.querySelector('#taxBox'));
        },

        // 15. Összegzés
        summary(box) { renderSummary(box); }
    };

    const debouncedRoomSave = debounce(() => saveRooms(), 1100);
    const debouncedAmenitySave = debounce(() => SAVE.amenities(), 900);
    const spaceLabel = t => (CAT.spaceTypes.find(x => x.value === +t) || {}).label || 'Helyiség';

    // --- 7. lépés változatai ---
    function renderSingleUnit(box) {
        const u = S.units[0];
        if (!u) { box.innerHTML = '<div class="hint">Előbb válassz szállástípust.</div>'; return; }
        box.innerHTML = `<div class="row">
            <div class="col-md-4">${field('Alapterület (m²)', num('units.0.sizeSqm', u.sizeSqm, { min: 0, step: '0.5' }))}</div>
            <div class="col-md-8">${field('Rövid ajánló az egységről', text('units.0.shortDescription', u.shortDescription, { ph: 'pl. Tágas, világos apartman panorámás terasszal' }))}</div>
            </div>` +
            field('Az egység leírása', area('units.0.description', u.description, 5, 'Írd le a beosztást, hangulatot, kilátást...')) +
            `<div class="wiz-section"><h3>🛏️ Ágyak</h3>
            <div class="hint mb-2">A férőhelyet az ágyakból számoljuk automatikusan.</div>
            <div id="singleBeds"></div></div>
            <div class="wiz-section"><h3>👶 Kiságy és pótágy</h3>${extraBedHtml(0, u)}</div>
            <div class="wiz-section"><h3>📸 Az egység képei</h3>
            <div class="hint mb-2">A szálláshely galériáján felül az egység saját képei — ezek a szállás aloldalán jelennek meg.</div>
            <div class="photobox"></div></div>`;
        bedEditor(box.querySelector('#singleBeds'), u.beds, () => { renderPreview(); debouncedRoomSave(); });
        if (u.id) photoManager(box.querySelector('.photobox'), `room:${u.id}`, u.photos);
        else box.querySelector('.photobox').innerHTML = '<div class="hint">A képfeltöltés az egység első mentése után érhető el (pár másodperc).</div>';
    }

    function extraBedHtml(i, u) {
        return `<div class="row align-items-end">
            <div class="col-md-4">${field('Hány kiságy helyezhető el?', num(`units.${i}.extraCotCount`, u.extraCotCount, { min: 0 }), { hint: '0 = nem kiságyazható' })}</div>
            <div class="col-md-4">${switchRow(`units.${i}.extraBedAllowed`, u.extraBedAllowed, 'Pótágy elhelyezhető')}</div>
        </div>`;
    }
    function extraBedBlock(el, u) {
        const i = S.units.indexOf(u);
        el.innerHTML = `<h3>👶 Kiságy és pótágy</h3>` + extraBedHtml(i, u);
    }

    function renderSpaces(box) {
        const u = S.units[0];
        if (!u) { box.innerHTML = '<div class="hint">Előbb válassz szállástípust.</div>'; return; }
        box.innerHTML = `<div id="spaceList"></div>
            <div class="wiz-season-chips mb-2" id="quickSpaces"></div>
            <button type="button" class="wiz-add-btn" id="addSpace">+ Helyiség hozzáadása</button>
            <div class="wiz-section" id="spacesExtra"></div>`;
        extraBedBlock(box.querySelector('#spacesExtra'), u);
        const list = box.querySelector('#spaceList');
        const rerender = () => { list.innerHTML = ''; u.spaces.forEach((sp, i) => list.appendChild(spaceCard(u, sp, i, rerender))); };
        rerender();
        const quick = box.querySelector('#quickSpaces');
        CAT.spaceTypes.filter(t => t.value !== 99).forEach(t => {
            const b = document.createElement('button');
            b.type = 'button'; b.className = 'wiz-chip'; b.textContent = '+ ' + t.label;
            b.onclick = () => { u.spaces.push(newSpace(t.value)); rerender(); saveRooms(); };
            quick.appendChild(b);
        });
        box.querySelector('#addSpace').onclick = () => { u.spaces.push(newSpace(0)); rerender(); saveRooms(); };
    }
    const newSpace = type => ({ id: 0, name: '', type, count: 1, areaSqm: null, description: '', capacity: 0, beds: [], photos: [] });

    function spaceCard(u, sp, i, rerender) {
        const card = document.createElement('div');
        card.className = 'wiz-item-card';
        card.innerHTML = `<div class="item-head">
                <span class="title"><span class="ico">🚪</span>${esc(sp.name || spaceLabel(sp.type))}</span>
                <button type="button" class="btn btn-sm btn-outline-danger del">Törlés</button>
            </div>
            <div class="row">
                <div class="col-md-4">${field('Típus', `<select class="form-select" data-model="units.0.spaces.${i}.type">
                    ${CAT.spaceTypes.map(t => `<option value="${t.value}" ${+sp.type === t.value ? 'selected' : ''}>${esc(t.label)}</option>`).join('')}</select>`)}</div>
                <div class="col-md-4">${field('Név', text(`units.0.spaces.${i}.name`, sp.name, { ph: spaceLabel(sp.type) }))}</div>
                <div class="col-md-2">${field('Darab', num(`units.0.spaces.${i}.count`, sp.count, { min: 1 }))}</div>
                <div class="col-md-2">${field('Alapterület (m²)', num(`units.0.spaces.${i}.areaSqm`, sp.areaSqm, { min: 0, step: '0.5' }))}</div>
            </div>
            ${field('Rövid leírás', text(`units.0.spaces.${i}.description`, sp.description || ''))}
            <h3>🛏️ Ágyak a helyiségben</h3>
            <div class="bedbox"></div>
            <div class="row mt-2"><div class="col-md-4">${field('Férőhely kézzel (ha nincs ágy megadva)', num(`units.0.spaces.${i}.capacity`, sp.capacity, { min: 0 }))}</div></div>
            <h3>📸 Képek</h3><div class="photobox"></div>`;
        card.querySelector('.del').onclick = () => { u.spaces.splice(i, 1); rerender(); saveRooms(); };
        bedEditor(card.querySelector('.bedbox'), sp.beds, () => { renderPreview(); debouncedRoomSave(); });
        if (sp.id) photoManager(card.querySelector('.photobox'), `space:${sp.id}`, sp.photos);
        else card.querySelector('.photobox').innerHTML = '<div class="hint">A képfeltöltés a helyiség első mentése után érhető el (pár másodperc).</div>';
        return card;
    }

    function renderRoomCards(box) {
        box.innerHTML = `<div id="roomList"></div><button type="button" class="wiz-add-btn" id="addRoom">+ Új szoba hozzáadása</button>`;
        const list = box.querySelector('#roomList');
        const rerender = () => { list.innerHTML = ''; S.units.forEach((u, i) => list.appendChild(roomCard(u, i, rerender))); };
        rerender();
        box.querySelector('#addRoom').onclick = () => {
            S.units.push(newRoom());
            rerender(); saveRooms();
        };
    }

    function newRoom(source = null) {
        if (!source) {
            return { id: 0, name: `Szoba ${S.units.length + 1}`, shortDescription: '', description: '', sizeSqm: null, unitCount: 1, hasPrivateBathroom: false, hasPrivateWc: false, hasBalcony: false, extraCotCount: 0, extraBedAllowed: false, isActive: true, meals: 0, conditions: 0, beds: [], amenityIds: [], photos: [], spaces: [] };
        }

        return {
            id: 0,
            name: `${source.name || 'Szoba'} másolata`,
            shortDescription: source.shortDescription || '',
            description: source.description || '',
            sizeSqm: source.sizeSqm,
            unitCount: source.unitCount || 1,
            hasPrivateBathroom: !!source.hasPrivateBathroom,
            hasPrivateWc: !!source.hasPrivateWc,
            hasBalcony: !!source.hasBalcony,
            extraCotCount: source.extraCotCount || 0,
            extraBedAllowed: !!source.extraBedAllowed,
            isActive: true,
            meals: source.meals || 0,
            conditions: source.conditions || 0,
            beds: (source.beds || []).map(b => ({ bedTypeId: b.bedTypeId, count: b.count })),
            amenityIds: (source.amenityIds || []).slice(),
            // A képek adatbázisrekordokhoz tartoznak, ezért nem hivatkozhat rájuk két szoba.
            photos: [],
            spaces: []
        };
    }

    function roomCard(u, i, rerender) {
        const card = document.createElement('div');
        card.className = 'wiz-item-card';
        card.innerHTML = `<div class="item-head">
                <span class="title"><span class="ico">🛏️</span>${esc(u.name || `Szoba ${i + 1}`)}</span>
                <button type="button" class="btn btn-sm btn-outline-secondary duplicate">Duplikálás</button>
                ${S.units.length > 1 ? '<button type="button" class="btn btn-sm btn-outline-danger del">Törlés</button>' : ''}
            </div>
            <div class="row">
                <div class="col-md-6">${field('Szoba neve', text(`units.${i}.name`, u.name, { ph: 'pl. Levendula szoba' }), { req: true })}</div>
                <div class="col-md-3">${field('Ebből ennyi van (készlet)', num(`units.${i}.unitCount`, u.unitCount, { min: 1 }))}</div>
                <div class="col-md-3">${field('Szobaméret (m²)', num(`units.${i}.sizeSqm`, u.sizeSqm, { min: 0, step: '0.5' }))}</div>
            </div>
            ${field('Rövid leírás', text(`units.${i}.shortDescription`, u.shortDescription))}
            ${field('Leírás', area(`units.${i}.description`, u.description, 3, ''))}
            <div class="d-flex flex-wrap gap-4">
                ${switchRow(`units.${i}.hasPrivateBathroom`, u.hasPrivateBathroom, 'Saját fürdőszoba')}
                ${switchRow(`units.${i}.hasPrivateWc`, u.hasPrivateWc, 'Saját WC')}
                ${switchRow(`units.${i}.hasBalcony`, u.hasBalcony, 'Saját erkély')}
            </div>
            ${extraBedHtml(i, u)}
            <h3>🛏️ Ágyak</h3><div class="bedbox"></div>
            <h3>✨ A szoba felszereltsége</h3><div class="amenbox wiz-checks"></div>
            <h3>📸 A szoba képei</h3><div class="photobox"></div>`;
        card.querySelector('.duplicate').onclick = () => {
            S.units.splice(i + 1, 0, newRoom(u));
            rerender();
            saveRooms();
        };
        const del = card.querySelector('.del');
        if (del) del.onclick = () => {
            if (!confirm(`Biztosan törlöd: ${u.name || 'szoba'}?`)) return;
            S.units.splice(i, 1); rerender(); saveRooms();
        };
        bedEditor(card.querySelector('.bedbox'), u.beds, () => { renderPreview(); debouncedRoomSave(); });
        const amen = card.querySelector('.amenbox');
        // Csak a szoba-szintű (vagy mindkét szinten értelmezhető) szolgáltatások.
        CAT.amenities.filter(a => a.scope === 1 || a.scope === 2).forEach(a => {
            const on = u.amenityIds.includes(a.id);
            const lbl = document.createElement('label');
            lbl.className = 'wiz-check' + (on ? ' on' : '');
            lbl.innerHTML = `${esc(a.name)} <span class="tick">✓</span>`;
            lbl.onclick = e => {
                e.preventDefault();
                const idx = u.amenityIds.indexOf(a.id);
                idx >= 0 ? u.amenityIds.splice(idx, 1) : u.amenityIds.push(a.id);
                lbl.classList.toggle('on');
                debouncedRoomSave();
            };
            amen.appendChild(lbl);
        });
        if (u.id) photoManager(card.querySelector('.photobox'), `room:${u.id}`, u.photos);
        else card.querySelector('.photobox').innerHTML = '<div class="hint">A képfeltöltés a szoba első mentése után érhető el (pár másodperc).</div>';
        return card;
    }

    // --- 14. lépés: árszabály-táblázat + popup szerkesztő + IFA ---

    /// A nap-checkboxok — ebben a sorrendben jelennek meg, a RuleDays (C#) flag-jeivel.
    const RULE_DAYS = [
        { flag: 1, label: 'H' }, { flag: 2, label: 'K' }, { flag: 4, label: 'Sze' }, { flag: 8, label: 'Cs' },
        { flag: 16, label: 'P' }, { flag: 32, label: 'Szo' }, { flag: 64, label: 'V' },
        { flag: 128, label: 'Ü−1' }, { flag: 256, label: 'Ü' }, { flag: 512, label: 'Ü+1' }
    ];
    const ALL_DAYS = RULE_DAYS.reduce((s, d) => s | d.flag, 0);

    function newRatePlanDraft() {
        const iso = new Date().toISOString().slice(0, 10);
        return {
            id: 0, apartmentId: null, startDate: iso, endDate: iso, days: ALL_DAYS,
            minNights: 1, maxNights: null, allowGapFill: false, minLeadDays: 0, maxLeadDays: null,
            minOccupancy: 1, maxOccupancy: 2, prices: []
        };
    }

    const ratePlanRoomLabel = p => {
        if (!p.apartmentId) return 'Minden szoba';
        const u = S.units.find(x => x.id === p.apartmentId);
        return u ? esc(u.name) : 'Törölt szoba';
    };
    const ratePlanPeriodLabel = p => `${huDate(p.startDate)} – ${huDate(p.endDate)}`;
    const ratePlanDaysLabel = p => (+p.days || 0) === ALL_DAYS ? 'Minden nap'
        : RULE_DAYS.filter(d => (+p.days || 0) & d.flag).map(d => d.label).join(' ') || '—';
    const todayIsoDate = () => new Date().toISOString().slice(0, 10);
    // A legalacsonyabb megadott létszám-ár egy szabályban — "-tól" áraz.
    const planMinPrice = p => {
        const vals = (p.prices || []).map(x => +x.price).filter(v => v > 0);
        return vals.length ? Math.min(...vals) : null;
    };

    function renderPlanTable() {
        const wrap = document.getElementById('planTableWrap');
        if (!wrap) return;
        if (!S.plans.length) {
            wrap.innerHTML = `<div class="hint mb-3">Még nincs árszabály felvéve. Árszabály nélkül a szállás nem foglalható.</div>`;
            return;
        }
        const todayIso = todayIsoDate();
        const order = S.plans.map((p, i) => i).sort((a, b) => (S.plans[a].startDate || '').localeCompare(S.plans[b].startDate || ''));
        wrap.innerHTML = `<div class="table-responsive"><table class="table table-sm align-middle wiz-rules-table">
            <thead><tr>
                ${isMulti() ? '<th>Szoba</th>' : ''}
                <th>Időszak</th><th>Napok</th><th>Létszám</th><th>Éj (min–max)</th><th>Előfoglalás (min–max)</th>
                <th>Rövidebb foglalás</th><th></th>
            </tr></thead>
            <tbody>
            ${order.map(i => {
                const p = S.plans[i];
                const expired = (p.endDate || '') < todayIso;
                return `<tr class="${expired ? 'expired' : ''}" data-i="${i}">
                    ${isMulti() ? `<td>${ratePlanRoomLabel(p)}</td>` : ''}
                    <td>${ratePlanPeriodLabel(p)}${expired ? ' <span class="badge text-bg-secondary">Lejárt</span>' : ''}</td>
                    <td>${ratePlanDaysLabel(p)}</td>
                    <td>${p.minOccupancy ?? 1}–${p.maxOccupancy ?? 1} fő${planMinPrice(p) ? ` (${ft(planMinPrice(p))}-tól)` : ''}</td>
                    <td>${p.minNights || 1}–${p.maxNights ?? '∞'}</td>
                    <td>${p.minLeadDays || 0}–${p.maxLeadDays ?? '∞'}</td>
                    <td>${p.allowGapFill ? '✓' : '—'}</td>
                    <td class="text-end text-nowrap">
                        <button type="button" class="btn btn-sm btn-outline-secondary rp-edit">Szerkesztés</button>
                        <button type="button" class="btn btn-sm btn-outline-secondary rp-dup" title="Új szabály ennek a másolatából">Duplikálás</button>
                        <button type="button" class="btn btn-sm btn-outline-danger rp-del">Törlés</button>
                    </td>
                </tr>`;
            }).join('')}
            </tbody>
        </table></div>`;
        wrap.querySelectorAll('.rp-edit').forEach(b => b.onclick = () => openRatePlanModal(+b.closest('tr').dataset.i));
        wrap.querySelectorAll('.rp-dup').forEach(b => b.onclick = () => openRatePlanModal(null, S.plans[+b.closest('tr').dataset.i]));
        wrap.querySelectorAll('.rp-del').forEach(b => b.onclick = async () => {
            if (!confirm('Biztosan törlöd ezt az árszabályt?')) return;
            const i = +b.closest('tr').dataset.i;
            S.plans.splice(i, 1);
            await saveRates();
            renderPlanTable();
            renderPreview();
        });
    }

    /// Egy árszabály popup-os létrehozása/szerkesztése. index = null -> új szabály; copyFrom
    /// megadásával az új szabály egy meglévő másolatából indul (duplikálás).
    function openRatePlanModal(index, copyFrom) {
        const isNew = index == null;
        const original = isNew ? null : S.plans[index];
        const source = isNew ? copyFrom : original;
        const draft = source
            ? { ...source, id: isNew ? 0 : source.id, prices: (source.prices || []).map(x => ({ ...x })) }
            : newRatePlanDraft();

        document.getElementById('ratePlanModal')?.remove();
        const modalEl = document.createElement('div');
        modalEl.className = 'modal fade';
        modalEl.id = 'ratePlanModal';
        modalEl.tabIndex = -1;
        document.body.appendChild(modalEl);

        const readMoneyOrZero = el => +(el.value || '').replace(/\D/g, '') || 0;

        const gapFillOn = () => modalEl.querySelector('#rpGapFill').checked;

        const refreshHints = () => {
            modalEl.querySelectorAll('#rpPrices tbody tr').forEach(tr => {
                const g = +tr.dataset.guest;
                const priceEl = tr.querySelector('.rp-price-value');
                const hintEl = tr.querySelector('.rp-hint');
                const total = readMoneyOrZero(priceEl);
                hintEl.textContent = total ? `≈ ${ft(total / g)}/fő/éj` : '';
                const pctEl = tr.querySelector('.rp-gapfill-pct');
                const gapHintEl = tr.querySelector('.rp-gapfill-hint');
                if (pctEl && gapHintEl) {
                    const pct = +pctEl.value || 0;
                    gapHintEl.textContent = total && pct > 0 ? `→ ${ft(total * (1 + pct / 100))} rövidebb foglalásnál` : '';
                }
            });
        };

        const renderPrices = () => {
            const box = modalEl.querySelector('#rpPrices');
            const min = Math.max(1, +modalEl.querySelector('#rpMinOcc').value || 1);
            const max = Math.max(min, +modalEl.querySelector('#rpMaxOcc').value || min);
            const rows = [];
            for (let g = min; g <= max; g++) rows.push(g);
            const gap = gapFillOn();
            box.innerHTML = `<table class="table table-sm rp-price-table">
                <thead><tr><th></th><th>Létszám</th><th>Ár / éj</th>${gap ? '<th>Felár rövidebb foglalásnál</th>' : ''}</tr></thead>
                <tbody>
                ${rows.map(g => {
                    const existing = draft.prices.find(x => x.guestCount === g);
                    const on = !!existing || draft.prices.length === 0; // új szabálynál minden létszám alapból bejelölt
                    return `<tr data-guest="${g}">
                        <td><input class="form-check-input rp-price-check" type="checkbox" ${on ? 'checked' : ''}></td>
                        <td>${g} fő</td>
                        <td>
                            <div class="input-group input-group-sm">
                                <input type="text" inputmode="numeric" class="form-control rp-price-value" data-fmt="money"
                                    value="${existing && existing.price ? Number(existing.price).toLocaleString('hu-HU') : ''}"
                                    ${on ? '' : 'disabled'}>
                                <span class="input-group-text">${currSuffix()}</span>
                            </div>
                            <div class="rp-hint"></div>
                        </td>
                        ${gap ? `<td>
                            <div class="input-group input-group-sm">
                                <input type="number" min="0" max="500" step="0.1" class="form-control rp-gapfill-pct"
                                    value="${existing && existing.gapFillSurchargePercent ? existing.gapFillSurchargePercent : ''}"
                                    placeholder="0" ${on ? '' : 'disabled'}>
                                <span class="input-group-text">%</span>
                            </div>
                            <div class="rp-hint rp-gapfill-hint"></div>
                        </td>` : ''}
                    </tr>`;
                }).join('')}
                </tbody>
            </table>`;
            box.querySelectorAll('.rp-price-check').forEach(chk => chk.onchange = () => {
                const tr = chk.closest('tr');
                tr.querySelectorAll('.rp-price-value, .rp-gapfill-pct').forEach(el => el.disabled = !chk.checked);
                if (!chk.checked) tr.querySelectorAll('.rp-price-value, .rp-gapfill-pct').forEach(el => el.value = '');
                refreshHints();
            });
            box.querySelectorAll('.rp-gapfill-pct').forEach(el => el.addEventListener('input', refreshHints));
            refreshHints();
        };

        modalEl.innerHTML = `<div class="modal-dialog modal-lg modal-dialog-scrollable">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title">${isNew ? (copyFrom ? 'Árszabály duplikálása' : 'Új árszabály') : 'Árszabály szerkesztése'}</h5>
                    <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
                </div>
                <div class="modal-body">
                    <div id="rpErrors"></div>
                    <div class="row">
                        ${isMulti() ? `<div class="col-md-4">${field('Melyik szobára?', `<select class="form-select" id="rpApartment">
                            <option value="">Minden szobára</option>
                            ${S.units.filter(u => u.id).map(u => `<option value="${u.id}" ${draft.apartmentId === u.id ? 'selected' : ''}>${esc(u.name)}</option>`).join('')}
                            </select>`)}</div>` : ''}
                        <div class="col-md-4">${field('Kezdő dátum', `<input type="date" class="form-control" id="rpStart" value="${draft.startDate || ''}">`)}</div>
                        <div class="col-md-4">${field('Záró dátum', `<input type="date" class="form-control" id="rpEnd" value="${draft.endDate || ''}">`)}</div>
                    </div>
                    <div class="row align-items-end">
                        <div class="col-md-3">${field('Min. éjszaka', `<input type="number" min="1" class="form-control" id="rpMinNights" value="${draft.minNights ?? 1}">`)}</div>
                        <div class="col-md-3">${field('Max. éjszaka', `<input type="number" min="1" class="form-control" id="rpMaxNights" value="${draft.maxNights ?? ''}" placeholder="—">`)}</div>
                        <div class="col-md-3">${field('Min. előfoglalás (nap)', `<input type="number" min="0" class="form-control" id="rpMinLead" value="${draft.minLeadDays ?? 0}">`)}</div>
                        <div class="col-md-3">${field('Max. előfoglalás (nap)', `<input type="number" min="1" class="form-control" id="rpMaxLead" value="${draft.maxLeadDays ?? ''}" placeholder="—">`)}</div>
                    </div>
                    <div class="row align-items-end">
                        <div class="col-md-3">${field('Min. fő', `<input type="number" min="1" class="form-control" id="rpMinOcc" value="${draft.minOccupancy ?? 1}">`)}</div>
                        <div class="col-md-3">${field('Max. fő', `<input type="number" min="1" class="form-control" id="rpMaxOcc" value="${draft.maxOccupancy ?? 1}">`)}</div>
                        <div class="col-md-6">
                            <label class="form-check mb-3">
                                <input class="form-check-input" type="checkbox" id="rpGapFill" ${draft.allowGapFill ? 'checked' : ''}>
                                <span class="form-check-label">Rövidebb foglalás engedélyezése a két foglalás közé szorult napokra</span>
                            </label>
                        </div>
                    </div>

                    <h3>Mely napokon érvényes ez a szabály?</h3>
                    <div class="rp-day-toggle">
                        ${RULE_DAYS.map(d => `<label class="rp-day-btn${(draft.days & d.flag) ? ' on' : ''}">
                            <input type="checkbox" class="rp-day-check" value="${d.flag}" ${(draft.days & d.flag) ? 'checked' : ''}>
                            <span>${d.label}</span>
                        </label>`).join('')}
                    </div>
                    <div class="mb-3"><a href="#" id="rpDaysClear" class="small">Összes törlése</a> · <a href="#" id="rpDaysAll" class="small">Mind kijelölése</a></div>

                    <h3>Ár létszám szerint (${currSuffix()} / éj)</h3>
                    <div class="hint mb-2">A megadott ár a teljes éjszakai ár az adott létszámra — nem szorzódik tovább fejenként.</div>
                    <div id="rpPrices"></div>
                </div>
                <div class="modal-footer">
                    ${!isNew ? '<button type="button" class="btn btn-outline-danger me-auto" id="rpDelete">Törlés</button>' : ''}
                    <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Mégse</button>
                    <button type="button" class="btn btn-primary" id="rpSave">Mentés</button>
                </div>
            </div>
        </div>`;

        modalEl.querySelectorAll('input[data-fmt="money"]').forEach(el => el.addEventListener('input', () => { reformatMoneyInput(el); refreshHints(); }));
        modalEl.querySelector('#rpMinOcc').addEventListener('input', renderPrices);
        modalEl.querySelector('#rpMaxOcc').addEventListener('input', renderPrices);
        modalEl.querySelector('#rpGapFill').addEventListener('change', renderPrices);
        modalEl.querySelector('#rpPrices').addEventListener('input', e => {
            if (!e.target.classList.contains('rp-price-value')) return;
            reformatMoneyInput(e.target);
            refreshHints();
        });
        modalEl.querySelectorAll('.rp-day-check').forEach(c => c.addEventListener('change', () => c.closest('.rp-day-btn').classList.toggle('on', c.checked)));
        modalEl.querySelector('#rpDaysClear').onclick = e => {
            e.preventDefault();
            modalEl.querySelectorAll('.rp-day-check').forEach(c => { c.checked = false; c.closest('.rp-day-btn').classList.remove('on'); });
        };
        modalEl.querySelector('#rpDaysAll').onclick = e => {
            e.preventDefault();
            modalEl.querySelectorAll('.rp-day-check').forEach(c => { c.checked = true; c.closest('.rp-day-btn').classList.add('on'); });
        };
        renderPrices();

        modalEl.querySelector('#rpSave').onclick = async () => {
            draft.apartmentId = isMulti() ? numOrNull(modalEl.querySelector('#rpApartment').value) : null;
            draft.startDate = modalEl.querySelector('#rpStart').value;
            draft.endDate = modalEl.querySelector('#rpEnd').value;
            draft.minNights = +modalEl.querySelector('#rpMinNights').value || 1;
            draft.maxNights = numOrNull(modalEl.querySelector('#rpMaxNights').value);
            draft.minLeadDays = +modalEl.querySelector('#rpMinLead').value || 0;
            draft.maxLeadDays = numOrNull(modalEl.querySelector('#rpMaxLead').value);
            draft.allowGapFill = modalEl.querySelector('#rpGapFill').checked;
            draft.minOccupancy = Math.max(1, +modalEl.querySelector('#rpMinOcc').value || 1);
            draft.maxOccupancy = Math.max(draft.minOccupancy, +modalEl.querySelector('#rpMaxOcc').value || draft.minOccupancy);
            draft.days = RULE_DAYS.reduce((sum, d) => sum | (modalEl.querySelector(`.rp-day-check[value="${d.flag}"]`).checked ? d.flag : 0), 0);
            draft.prices = [];
            modalEl.querySelectorAll('#rpPrices tbody tr').forEach(tr => {
                const chk = tr.querySelector('.rp-price-check');
                if (!chk.checked) return;
                const price = readMoneyOrZero(tr.querySelector('.rp-price-value'));
                if (price <= 0) return;
                const pctEl = tr.querySelector('.rp-gapfill-pct');
                const gapFillSurchargePercent = draft.allowGapFill && pctEl && +pctEl.value > 0 ? +pctEl.value : null;
                draft.prices.push({ guestCount: +tr.dataset.guest, price, gapFillSurchargePercent });
            });

            if (isNew) S.plans.push(draft); else S.plans[index] = draft;
            const json = await saveRates();
            if (json.ok) {
                bootstrap.Modal.getOrCreateInstance(modalEl).hide();
                renderPlanTable();
                renderPreview();
            } else {
                if (isNew) S.plans.pop(); else S.plans[index] = original;
                modalEl.querySelector('#rpErrors').innerHTML = json.errors
                    ? `<div class="alert alert-danger py-2">${Object.values(json.errors).map(esc).join('<br>')}</div>` : '';
            }
        };

        const delBtn = modalEl.querySelector('#rpDelete');
        if (delBtn) delBtn.onclick = async () => {
            if (!confirm('Biztosan törlöd ezt az árszabályt?')) return;
            S.plans.splice(index, 1);
            await saveRates();
            bootstrap.Modal.getOrCreateInstance(modalEl).hide();
            renderPlanTable();
            renderPreview();
        };

        modalEl.addEventListener('hidden.bs.modal', () => modalEl.remove());
        bootstrap.Modal.getOrCreateInstance(modalEl).show();
    }

    function childFreeEditor(box) {
        box.innerHTML = `<h3>👶 Gyermekár</h3>
            <div class="row">
                <div class="col-md-3">${field('Ingyenes életkor-határ (év)', num('freeChildAgeLimit', S.freeChildAgeLimit, { min: 0, max: 17, ph: 'nincs' }), { hint: 'Ez alatti korú gyermek után nem kell szállásdíjat fizetni — a szállás minden egységére (szoba-típusára) érvényes. Üresen hagyva nincs ingyenes kategória.' })}</div>
            </div>`;
    }

    function taxEditor(box) {
        const t = S.tax;
        // Az összeg mező pénznem-módban ezres tagolású money-mező, százalék-módban
        // sima tizedestörtes szám — a kettő nem cserélhető fel egy közös mezőben.
        const amountField = () => +t.mode === 0
            ? field(`Összeg (${currSuffix()})`, money('tax.amount', t.amount, { ph: '0' }))
            : field('Százalék', num('tax.amount', t.amount, { min: 0, max: 100, step: '0.1' }));
        box.innerHTML = `<h3>🏛️ Idegenforgalmi adó (IFA)</h3>
            ${switchRow('tax.enabled', t.enabled, 'IFA felszámítása a foglalásokon')}
            <div class="row" id="taxFields" style="${t.enabled ? '' : 'display:none'}">
                <div class="col-md-3">${field('Típus', `<select class="form-select" data-model="tax.mode" id="taxMode">
                    <option value="0" ${+t.mode === 0 ? 'selected' : ''}>${currSuffix()} / fő / éjszaka</option>
                    <option value="1" ${+t.mode === 1 ? 'selected' : ''}>A szállásdíj százaléka</option></select>`)}</div>
                <div class="col-md-3" id="taxAmountBox">${amountField()}</div>
                <div class="col-md-3">${field('Mentességi korhatár (év)', num('tax.exemptionAgeLimit', t.exemptionAgeLimit, { min: 0 }), { hint: 'Ez alatt nem kell IFA-t fizetni.' })}</div>
                <div class="col-md-9">${field('Mentességi okok', text('tax.exemptionReasons', t.exemptionReasons || '', { ph: 'pl. munkavégzés, tanulmányok, gyógykezelés' }))}</div>
            </div>`;
        box.addEventListener('change', e => {
            if (e.target.dataset.model === 'tax.enabled')
                box.querySelector('#taxFields').style.display = e.target.checked ? '' : 'none';
            if (e.target.id === 'taxMode') {
                t.amount = null;
                box.querySelector('#taxAmountBox').innerHTML = amountField();
            }
        });
    }

    // --- 15. lépés: összegzés ---
    function renderSummary(box) {
        const t = S.type !== null ? typeMeta(S.type) : null;
        const activePlans = S.plans.filter(p => (p.endDate || '') >= todayIsoDate());
        const mealsTxt = u => MEALS.filter(m => m.v && (u.meals & m.v)).map(m => m.name).join(', ') || 'Nincs ellátás';
        box.innerHTML = `
            <div id="sumProblems"></div>
            <div class="wiz-summary-grid">
                <div class="wiz-sumbox"><h4>Alapadatok <a href="#" data-go="1">Szerkesztés</a></h4>
                    <div class="val"><b>${esc(S.name || '—')}</b><br>${t ? t.ico + ' ' + t.name : '—'}<br><span class="muted">${esc(S.shortDescription || '')}</span></div></div>
                <div class="wiz-sumbox"><h4>Cím <a href="#" data-go="2">Szerkesztés</a></h4>
                    <div class="val">${esc([S.zip, S.city].filter(Boolean).join(' ') || '—')}<br>${esc([S.street, S.houseNumber].filter(Boolean).join(' '))}<br>
                    <span class="muted">${S.latitude != null ? `Térkép-pozíció: ${S.latitude.toFixed(5)}, ${S.longitude.toFixed(5)}` : 'Térkép-pozíció nincs megjelölve'}</span></div></div>
                <div class="wiz-sumbox"><h4>Vendéglátó egység <a href="#" data-go="3">Szerkesztés</a></h4>
                    <div class="val">${esc(S.host.officialName || '—')}<br><span class="muted">Adószám: ${esc(S.host.taxNumber || '—')} · NTAK: ${esc(S.host.ntakRegNumber || '—')}</span></div></div>
                <div class="wiz-sumbox"><h4>Egységek és férőhely <a href="#" data-go="6">Szerkesztés</a></h4>
                    <div class="val">${S.units.filter(u => u.isActive).map(u => `${esc(u.name || 'Egység')} — ${unitCap(u)} fő${+u.unitCount > 1 ? ` × ${u.unitCount} db` : ''}`).join('<br>') || '—'}</div></div>
                <div class="wiz-sumbox"><h4>Étkezés <a href="#" data-go="7">Szerkesztés</a></h4>
                    <div class="val">${S.units.map(u => (S.units.length > 1 ? esc(u.name) + ': ' : '') + mealsTxt(u)).join('<br>')}</div></div>
                <div class="wiz-sumbox"><h4>Szolgáltatások <a href="#" data-go="8">Szerkesztés</a></h4>
                    <div class="val">${S.amenityIds.length} kiválasztva</div></div>
                <div class="wiz-sumbox"><h4>Check-in / Check-out <a href="#" data-go="10">Szerkesztés</a></h4>
                    <div class="val">Érkezés: ${esc(S.checkInFrom)} – ${esc(S.checkInTo)}<br>Távozás: ${esc(S.checkOutFrom)} – ${esc(S.checkOutTo)}<br>
                    <span class="muted">Takarítás: ${S.cleaningMinutes} perc, ${+S.cleaningTiming === 1 ? 'távozás után' : 'érkezés előtt'}</span></div></div>
                <div class="wiz-sumbox"><h4>Árszabályok <a href="#" data-go="12">Szerkesztés</a></h4>
                    <div class="val">${activePlans.length ? activePlans.map(p => `${esc(ratePlanRoomLabel(p))}: ${ratePlanPeriodLabel(p)}${planMinPrice(p) ? ` (${ft(planMinPrice(p))}-tól)` : ''}`).join('<br>') : '<span class="muted">Nincs érvényes árszabály!</span>'}
                    ${S.tax.enabled ? `<br><span class="muted">IFA: ${+S.tax.mode === 0 ? ft(S.tax.amount) + ' / fő / éj' : S.tax.amount + '%'}</span>` : ''}</div></div>
            </div>
            <div class="wiz-section">
                <h3>🇭🇺 NTAK állapot</h3>
                <div class="wiz-ntak ${ntakReady() ? 'ready' : 'missing'}">
                    <span class="dot"></span>
                    <div>${ntakReady()
                        ? '<b>NTAK-kész.</b> Minden törzsadat megvan a későbbi NTAK adatszolgáltatáshoz.'
                        : '<b>Hiányos NTAK adatok.</b> A hivatalos név, adószám, NTAK regisztrációs szám és szállástípus szükséges (4. lépés). A szállás enélkül is élesíthető.'}</div>
                </div>
            </div>
            <div class="wiz-section">
                <h3>🔄 Csatorna-szinkron (iCal)</h3>
                <div class="hint mb-2">A Booking.com és a Szállás.hu naptárát iCal-lal kötjük össze. Minden foglalható egységedhez kész linket adunk (azt másolod be a csatornákba), és az ő iCal címüket is ott rögzíted — a rendszer 12 percenként szinkronizál.</div>
                <a class="btn btn-outline-secondary btn-sm" href="/Ical">Csatorna-szinkron megnyitása</a>
            </div>
            <div class="wiz-section text-center">
                <button type="button" class="btn btn-primary btn-lg px-5" id="wizComplete" style="background:#1f513f;border-color:#1f513f;">
                    ${S.wizardCompleted ? '💾 Módosítások véglegesítése' : '🎉 Szállás élesítése'}
                </button>
                <div class="hint mt-2">${S.wizardCompleted ? 'A szállás már élő — a módosításaid automatikusan mentve vannak.' : 'Élesítés után a szállás azonnal foglalható lesz a vendégoldalon.'}</div>
            </div>`;
        box.querySelectorAll('[data-go]').forEach(a => a.onclick = e => { e.preventDefault(); goTo(+a.dataset.go); });
        box.querySelector('#wizComplete').onclick = async () => {
            await SAVE.summary();
            const json = await api(U.complete, { id: S.id, step: 15 });
            const probBox = box.querySelector('#sumProblems');
            if (json.ok) {
                probBox.innerHTML = '';
                window.location.href = U.index;
            } else if (json.problems) {
                probBox.innerHTML = `<div class="wiz-problems"><b>Még néhány dolog hiányzik az élesítéshez:</b>
                    <ul>${json.problems.map(p => `<li>${esc(p)}</li>`).join('')}</ul></div>`;
                probBox.scrollIntoView({ behavior: 'smooth' });
            }
        };
    }
    const ntakReady = () => !!(S.host.officialName && S.host.taxNumber && S.host.ntakRegNumber && S.host.ntakAccommodationType);

    // ---------- Élő előnézet ----------
    function renderPreview() {
        const el = document.getElementById('wizPreview');
        if (!el) return;
        const t = S.type !== null ? typeMeta(S.type) : null;
        const cover = S.photos.find(p => p.isCover) || S.photos[0];
        const addr = [S.zip, S.city, S.street, S.houseNumber].filter(Boolean).join(' ');
        const activePlans = S.plans.filter(p => (p.endDate || '') >= todayIsoDate() && planMinPrice(p) != null);
        const minPrice = activePlans.length ? Math.min(...activePlans.map(planMinPrice)) : null;
        // A szolgáltatásokat névvel soroljuk fel (piktogram helyett), a többit számmal jelezzük.
        const pickedAmenities = CAT.amenities.filter(a => S.amenityIds.includes(a.id));
        const amenityText = pickedAmenities.length
            ? esc(pickedAmenities.slice(0, 4).map(a => a.name).join(' · ')) +
              (pickedAmenities.length > 4 ? ` + még ${pickedAmenities.length - 4}` : '')
            : '';
        const checklist = [
            { ok: S.type !== null, txt: 'Szállástípus' },
            { ok: !!S.name.trim(), txt: 'Név és alapadatok' },
            { ok: !!S.city, txt: 'Cím' },
            { ok: !!S.host.officialName, txt: 'Vendéglátó egység' },
            { ok: S.photos.length > 0, txt: 'Legalább egy kép' },
            { ok: totalCap() > 0, txt: 'Ágyak és férőhely' },
            { ok: activePlans.length > 0, txt: 'Érvényes árszabály' }
        ];
        el.innerHTML = `<div class="pv-card">
            <div class="pv-img">${cover ? `<img src="${esc(cover.url)}" alt="">` : '🏡'}
                ${t ? `<span class="pv-type">${t.ico} ${t.name}</span>` : ''}</div>
            <div class="pv-body">
                <div class="pv-name ${S.name ? '' : 'placeholder'}">${esc(S.name || 'A szállásod neve')}</div>
                <div class="pv-addr ${addr ? '' : 'placeholder'}">📍 ${esc(addr || 'Cím megadása a 3. lépésben')}</div>
                <div class="pv-facts">
                    ${isMulti() ? `<span>🚪 ${S.units.filter(u => u.isActive).length} szoba</span>` : ''}
                    ${hasSpaces() && S.units[0] ? `<span>🚪 ${S.units[0].spaces.length} helyiség</span>` : ''}
                    ${S.photos.length ? `<span>📸 ${S.photos.length} kép</span>` : ''}
                </div>
                ${amenityText ? `<div class="pv-amen">${amenityText}</div>` : ''}
                ${minPrice ? `<div class="pv-price"><b>${ft(minPrice)}</b><small>/ éj ártól</small></div>` : '<div class="pv-price"><small class="text-muted">Az ár a 13. lépésben adható meg</small></div>'}
            </div>
            <div class="pv-check">
                <h4>Élesítéshez szükséges</h4>
                ${checklist.map(c => `<div class="row-item ${c.ok ? 'ok' : ''}"><span class="mark">${c.ok ? '✅' : '⬜'}</span>${c.txt}</div>`).join('')}
            </div>
        </div>`;
    }

    // ---------- Indítás ----------
    renderShell();
    // Mély link egy konkrét lépésre (pl. a Takarítás oldalról: ?step=cleaning).
    const wanted = new URLSearchParams(location.search).get('step');
    const wantedIndex = wanted ? STEPS.findIndex(x => x.key === wanted) : -1;
    if (S.id && wantedIndex >= 0) current = wantedIndex;
    else if (S.id && S.wizardCompleted) current = 0; // szerkesztésnél az elejéről, minden lépés elérhető
    else if (S.id) current = Math.min(Math.max(S.wizardStep - 1, 0), STEPS.length - 1); // folytatás ott, ahol abbahagyta
    renderStep();
})();
