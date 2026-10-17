(function () {
    "use strict";

    // ---------- Konfiguráció + állapot ----------
    var cfg = JSON.parse(document.getElementById("editor-config").textContent);
    var state = JSON.parse(document.getElementById("model-data").textContent);
    var token = document.querySelector('input[name="__RequestVerificationToken"]').value;

    // A design (Site) a partner ÖSSZES oldalára közös — ezt örökli minden aloldal.
    // A page.sections csak EBBEN az egy oldalban jelenik meg.
    state.site = state.site || {};
    state.site.theme = state.site.theme || {};
    state.site.brand = state.site.brand || {};
    state.site.menu = state.site.menu || [];
    state.site.footer = state.site.footer || { visible: true, showMenu: true };

    // A vendégoldali szállásoldal beállításai. Az alapértékeknek egyezniük kell a
    // Models/SiteContent.cs PropertyPageSettings osztályával — régi, még e nélkül mentett
    // design-nál a szerver úgyis kitölti, ez csak biztonsági háló.
    var PROPERTY_PAGE_DEFAULTS = {
        surfaceColor: "", successColor: "", warningColor: "",
        summaryBgColor: "", summaryTextColor: "", buttonColor: "", buttonTextColor: "",
        titleColor: "", linkColor: "",
        roomNameColor: "", priceColor: "", selectRoomButtonColor: "", selectRoomButtonTextColor: "",
        finalizeModalBgColor: "", finalizeModalTextColor: "",
        quickFactsBgColor: "", quickFactsTextColor: "",
        showBreadcrumb: true, showRating: true, showShareButton: true, showGallery: true,
        showQuickFacts: true, showDescription: true, showAmenities: true, showPolicies: true,
        showReviews: true, showContact: true, showMap: true, stickySummary: true,
        galleryRowHeight: 155
    };
    state.site.propertyPage = state.site.propertyPage || {};
    Object.keys(PROPERTY_PAGE_DEFAULTS).forEach(function (k) {
        if (state.site.propertyPage[k] === undefined) state.site.propertyPage[k] = PROPERTY_PAGE_DEFAULTS[k];
    });
    state.page = state.page || {};
    state.page.sections = state.page.sections || [];

    // Publikus URL-ek: ha a partnernek van vendéglink-azonosítója (partnerSlug), a szép
    // domain/{partnerSlug}/{slug} formát adjuk, egyébként a numerikus /s/{partnerId}/{slug}-ot.
    function pageUrl(slug) {
        return cfg.partnerSlug ? "/" + cfg.partnerSlug + "/" + slug : "/s/" + cfg.partnerId + "/" + slug;
    }
    function bookingUrl() {
        return cfg.partnerSlug ? "/" + cfg.partnerSlug : "/s/" + cfg.partnerId + "/szallasok";
    }
    // A szerkesztő maga az admin domainen fut (admin.szallaster.hu), de az oldal éles
    // állapotban a publikus portálon (szallaster.hu) jelenik meg — új fület nyitva ezért
    // abszolút URL kell, különben a relatív útvonal tévesen az admin domainre navigálna.
    function liveUrl(slug) {
        return (cfg.baseUrl || "") + pageUrl(slug);
    }

    var PALETTES = [["forest", "Erdő"], ["lavender", "Levendula"], ["terracotta", "Terrakotta"], ["slate", "Pala"]];
    var HEAD_FONTS = ["Cormorant Garamond", "Playfair Display", "EB Garamond", "Marcellus"];
    var BODY_FONTS = ["Jost", "Poppins", "Mulish"];
    var ANIMS = [["up", "Felúszás"], ["scale", "Nagyítás"], ["left", "Balról"], ["right", "Jobbról"], ["none", "Nincs"]];

    // Egy galéria-kép: a felirat a kép jobb alsó sarkában jelenik meg (üresen nincs felirat).
    var GALLERY_IMAGE_ITEM = [
        { key: "url", type: "image", label: "Kép" },
        { key: "caption", type: "text", label: "Felirat (a kép jobb alsó sarkában)" }
    ];

    // Widget-típusok. Új típus itt vehető fel (a szerver PageHtmlBuilder-ében is).
    // A def() semleges, sablonos kezdőtartalmat ad (nincs konkrét név/hely).
    var SECTION_DEFS = {
        hero: {
            label: "Hero – fejléc kép", icon: "🖼",
            def: function () { return { title: "Főcím ide", subtitle: "Rövid bevezető szöveg ide.", imageUrl: "", buttons: [{ label: "Gomb", href: "#" }] }; },
            fields: [
                { key: "title", type: "text", label: "Cím" },
                { key: "subtitle", type: "textarea", label: "Alcím" },
                { key: "imageUrl", type: "image", label: "Háttérkép" },
                { key: "buttons", type: "list", label: "Gombok", item: [{ key: "label", type: "text", label: "Felirat" }, { key: "href", type: "link", label: "Link" }] }
            ]
        },
        richText: {
            label: "Szöveg", icon: "¶",
            def: function () { return { heading: "Címsor", html: "<p>Ide írhatod a szöveget.</p>" }; },
            fields: [
                { key: "heading", type: "text", label: "Címsor" },
                { key: "html", type: "richtext", label: "Tartalom" }
            ]
        },
        imageText: {
            label: "Kép + szöveg", icon: "🔲",
            def: function () { return { heading: "Címsor", html: "<p>Ide írhatod a szöveget.</p>", imageUrl: "", imageSide: "right" }; },
            fields: [
                { key: "heading", type: "text", label: "Címsor" },
                { key: "html", type: "richtext", label: "Szöveg" },
                { key: "imageUrl", type: "image", label: "Kép" },
                { key: "imageSide", type: "select", label: "Kép oldala", options: [["right", "Jobb"], ["left", "Bal"]] }
            ]
        },
        gallery: {
            label: "Galéria", icon: "▦",
            def: function () { return { heading: "Galéria", intro: "Rövid leírás.", images: [{ url: "" }, { url: "" }, { url: "" }] }; },
            fields: [
                { key: "heading", type: "text", label: "Címsor" },
                { key: "intro", type: "textarea", label: "Bevezető" },
                { key: "images", type: "list", label: "Képek", item: GALLERY_IMAGE_ITEM },
                // Csoportok egy galérián belül (pl. „X hotel”, alatta a képei; „Y hotel”...).
                // A csoport nélküli képek (fent) a csoportok előtt jelennek meg.
                { key: "groups", type: "list", label: "Csoportok (pl. X hotel, Y hotel)", item: [
                    { key: "title", type: "text", label: "Csoport neve" },
                    { key: "images", type: "list", label: "A csoport képei", item: GALLERY_IMAGE_ITEM }
                ] }
            ]
        },
        band: {
            label: "Kiemelt sáv", icon: "▬",
            def: function () { return { text: "Kiemelt üzenet ide.", ctaLabel: "Gomb", ctaHref: "#" }; },
            fields: [
                { key: "text", type: "textarea", label: "Szöveg" },
                { key: "ctaLabel", type: "text", label: "Gomb felirat" },
                { key: "ctaHref", type: "link", label: "Gomb link" }
            ]
        }
    };

    // Előre gyártott, jól kinéző szekció-sablonok: behúzod, átírod a szöveget/képet, kész.
    // Egy sablon több szekciót is beszúrhat (pl. teljes kezdőlap).
    var TEMPLATES = [
        {
            label: "Hero – panorámás", icon: "🏞",
            hint: "Nagy nyitókép címmel és foglalás gombbal",
            sections: [{ type: "hero", anim: "up", data: { title: "Pihenj a természet szívében", subtitle: "Kényelmes szállás, felejthetetlen kilátás — töltsd nálunk a következő szabadságod.", imageUrl: "https://images.unsplash.com/photo-1470770841072-f978cf4d019e?w=1600&q=80", buttons: [{ label: "FOGLALÁS", href: "#foglalas" }] } }]
        },
        {
            label: "Hero – letisztult", icon: "🖼",
            hint: "Kép nélküli, elegáns nyitány",
            sections: [{ type: "hero", anim: "scale", data: { title: "Üdvözlünk nálunk!", subtitle: "Írd át ezt a bemutatkozó szöveget néhány kattintással.", imageUrl: "", buttons: [{ label: "TUDJ MEG TÖBBET", href: "#rolunk" }] } }]
        },
        {
            label: "Bemutatkozás – kép jobbra", icon: "🔲",
            hint: "Szöveg + hangulatkép jobb oldalon",
            sections: [{ type: "imageText", anim: "left", data: { heading: "Rólunk", html: "<p>Családias hangulatú szálláshelyünk tökéletes választás pihenéshez. Írd át ezt a szöveget, és cseréld ki a képet a sajátodra.</p>", imageUrl: "https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?w=1200&q=80", imageSide: "right" } }]
        },
        {
            label: "Bemutatkozás – kép balra", icon: "◧",
            hint: "Szöveg + hangulatkép bal oldalon",
            sections: [{ type: "imageText", anim: "right", data: { heading: "A szálláshelyünk", html: "<p>Modern, minden igényt kielégítő apartmanjaink várnak rád. Írd át ezt a szöveget a saját bemutatkozásodra.</p>", imageUrl: "https://images.unsplash.com/photo-1505693416388-ac5ce068fe85?w=1200&q=80", imageSide: "left" } }]
        },
        {
            label: "Galéria – 6 kép", icon: "▦",
            hint: "Képrács kész példaképekkel",
            sections: [{ type: "gallery", anim: "up", data: { heading: "Galéria", intro: "Nézz körül nálunk — cseréld ki a képeket a sajátjaidra.", images: [
                { url: "https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?w=900&q=80" },
                { url: "https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?w=900&q=80" },
                { url: "https://images.unsplash.com/photo-1505693416388-ac5ce068fe85?w=900&q=80" },
                { url: "https://images.unsplash.com/photo-1540541338287-41700207dee6?w=900&q=80" },
                { url: "https://images.unsplash.com/photo-1501785888041-af3ef285b470?w=900&q=80" },
                { url: "https://images.unsplash.com/photo-1470770841072-f978cf4d019e?w=900&q=80" }
            ] } }]
        },
        {
            label: "CTA – foglalj most", icon: "▬",
            hint: "Kiemelt sáv foglalás gombbal",
            sections: [{ type: "band", anim: "up", data: { text: "Foglald le még ma a következő pihenésed!", ctaLabel: "FOGLALÁS", ctaHref: "#foglalas" } }]
        },
        {
            label: "Vendégvélemény-sáv", icon: "💬",
            hint: "Idézet-jellegű kiemelt sáv",
            sections: [{ type: "band", anim: "scale", data: { text: "„Csodálatos hely, figyelmes vendéglátás — jövőre is jövünk!” – Egy elégedett vendégünk", ctaLabel: "VÉLEMÉNYEK", ctaHref: "#velemenyek" } }]
        },
        {
            label: "Teljes kezdőlap", icon: "📄",
            hint: "Hero + bemutatkozás + galéria + CTA egyben",
            sections: [
                { type: "hero", anim: "up", data: { title: "Pihenj a természet szívében", subtitle: "Kényelmes szállás, felejthetetlen kilátás.", imageUrl: "https://images.unsplash.com/photo-1470770841072-f978cf4d019e?w=1600&q=80", buttons: [{ label: "FOGLALÁS", href: "#foglalas" }] } },
                { type: "richText", anim: "up", data: { heading: "Üdvözlünk!", html: "<p>Írd át ezt a bemutatkozó szöveget: mesélj a szálláshelyedről, a környékről és arról, miért érdemes nálad megszállni.</p>" } },
                { type: "imageText", anim: "left", data: { heading: "A szálláshelyünk", html: "<p>Modern, minden igényt kielégítő apartmanok, gyönyörű környezetben.</p>", imageUrl: "https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?w=1200&q=80", imageSide: "right" } },
                { type: "gallery", anim: "up", data: { heading: "Galéria", intro: "Nézz körül nálunk.", images: [
                    { url: "https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?w=900&q=80" },
                    { url: "https://images.unsplash.com/photo-1505693416388-ac5ce068fe85?w=900&q=80" },
                    { url: "https://images.unsplash.com/photo-1540541338287-41700207dee6?w=900&q=80" }
                ] } },
                { type: "band", anim: "scale", data: { text: "Foglald le még ma a következő pihenésed!", ctaLabel: "FOGLALÁS", ctaHref: "#foglalas" } }
            ]
        }
    ];

    // ---------- Segédek ----------
    function h(tag, attrs, kids) {
        var e = document.createElement(tag);
        if (attrs) for (var k in attrs) {
            if (k === "class") e.className = attrs[k];
            else if (k === "text") e.textContent = attrs[k];
            else e.setAttribute(k, attrs[k]);
        }
        (kids || []).forEach(function (c) { if (c) e.appendChild(typeof c === "string" ? document.createTextNode(c) : c); });
        return e;
    }
    function field(label, inputEl) { return h("div", { class: "ed-field" }, [h("label", { text: label }), inputEl]); }
    function uid() { return "s" + Math.random().toString(36).slice(2, 9); }
    function cssUrl(s) { return (s || "").replace(/['"()]/g, ""); }

    function normalizeUrl(s) {
        s = (s || "").trim(); if (!s) return s;
        var l = s.toLowerCase();
        if (l.indexOf("http://") === 0 || l.indexOf("https://") === 0 || l.indexOf("//") === 0
            || l.indexOf("mailto:") === 0 || l.indexOf("tel:") === 0 || s[0] === "#" || s[0] === "/") return s;
        if (l.indexOf("www.") === 0) return "https://" + s;
        if (s.indexOf(".") > -1 && s.indexOf(" ") === -1) return "https://" + s;
        return s;
    }

    // ---------- Beviteli mezők ----------
    function textInput(obj, key, multiline) {
        var input = h(multiline ? "textarea" : "input");
        if (!multiline) input.type = "text";
        input.value = obj[key] != null ? obj[key] : "";
        input.addEventListener("input", function () { obj[key] = input.value; onChange(); });
        return input;
    }
    function selectInput(obj, key, options) {
        var sel = h("select");
        options.forEach(function (o) {
            var val = Array.isArray(o) ? o[0] : o, txt = Array.isArray(o) ? o[1] : o;
            var opt = h("option", { value: val, text: txt });
            if ((obj[key] != null ? obj[key] : "") === val) opt.selected = true;
            sel.appendChild(opt);
        });
        sel.addEventListener("change", function () { obj[key] = sel.value; onChange(); });
        return sel;
    }
    function checkInput(obj, key, label) {
        var cb = h("input"); cb.type = "checkbox"; cb.checked = !!obj[key];
        cb.addEventListener("change", function () { obj[key] = cb.checked; onChange(); });
        return h("label", { class: "ed-check" }, [cb, label]);
    }
    function colorOverride(obj, key, label) {
        var wrap = h("div", { class: "ed-field" });
        var cb = h("input"); cb.type = "checkbox"; cb.checked = !!obj[key];
        var color = h("input"); color.type = "color"; color.value = /^#/.test(obj[key]) ? obj[key] : "#888888";
        color.disabled = !obj[key];
        cb.addEventListener("change", function () { color.disabled = !cb.checked; obj[key] = cb.checked ? color.value : ""; onChange(); });
        color.addEventListener("input", function () { obj[key] = color.value; onChange(); });
        wrap.appendChild(h("div", { class: "ed-inline" }, [cb, h("span", { text: label, style: "font-size:12px;color:#5a6472;flex:1" }), color]));
        return wrap;
    }
    function rangeInput(obj, key, min, max) {
        var wrap = h("div", { class: "ed-inline" });
        var r = h("input"); r.type = "range"; r.min = min; r.max = max; r.value = obj[key] || 0;
        var out = h("span", { text: (obj[key] || 0) + "px", style: "width:42px;text-align:right;font-size:12px" });
        r.addEventListener("input", function () { obj[key] = parseInt(r.value, 10); out.textContent = r.value + "px"; onChange(); });
        wrap.appendChild(r); wrap.appendChild(out);
        return wrap;
    }

    // A publikus oldalba betöltött Google Fontok (lásd PageHtmlBuilder/_PublicLayout) —
    // csak ezekre érdemes betűstílust váltani, mert csak ezek jelennek meg helyesen élesben.
    var RTE_FONTS = ["Cormorant Garamond", "Playfair Display", "EB Garamond", "Marcellus", "Jost", "Poppins", "Mulish"];
    var RTE_SIZES = [["13px", "Kicsi"], ["15px", "Normál"], ["18px", "Közepes"], ["22px", "Nagy"], ["28px", "Extra nagy"], ["36px", "Óriás"]];

    // Rich text (WYSIWYG) mező – contenteditable + eszköztár (betűstílus/méret/szín/igazítás is).
    function richText(obj, key) {
        var wrap = h("div", { class: "ed-rte" });
        var bar = h("div", { class: "ed-rte-bar" });
        var area = h("div", { class: "ed-rte-area" });
        area.contentEditable = "true";
        area.innerHTML = obj[key] || "";
        function sync() { obj[key] = area.innerHTML; onChange(); }
        function cmd(command, val) { area.focus(); document.execCommand(command, false, val || null); sync(); }
        function tb(label, fn, title) {
            var b = h("button", { class: "ed-rte-btn", type: "button", title: title || label, text: label });
            b.addEventListener("mousedown", function (e) { e.preventDefault(); });
            b.addEventListener("click", fn);
            return b;
        }
        function sep() { return h("span", { class: "ed-rte-sep" }); }
        // Egyedi méret (px) beállítása: a fontSize(7) trükkel jelölt <font size="7"> elemet
        // inline style-ra cseréljük, mert az execCommand csak 1-7 közti "méretkódot" ismer.
        function applySize(px) {
            area.focus();
            document.execCommand("fontSize", false, "7");
            area.querySelectorAll('font[size="7"]').forEach(function (f) {
                f.removeAttribute("size");
                f.style.fontSize = px;
            });
            sync();
        }
        function pick(placeholder, options, onPick) {
            var sel = h("select", { class: "ed-rte-sel", title: placeholder });
            sel.appendChild(h("option", { value: "", text: placeholder }));
            options.forEach(function (o) {
                sel.appendChild(h("option", { value: o[0], text: o[1], style: o[2] || "" }));
            });
            sel.addEventListener("mousedown", function (e) { e.stopPropagation(); });
            sel.addEventListener("change", function () {
                if (sel.value) onPick(sel.value);
                sel.value = "";
            });
            return sel;
        }
        function colorPick(title, icon, onPick) {
            var lbl = h("label", { class: "ed-rte-color", title: title });
            lbl.appendChild(h("span", { text: icon }));
            var input = h("input"); input.type = "color"; input.value = "#000000";
            input.addEventListener("mousedown", function (e) { e.stopPropagation(); });
            input.addEventListener("input", function () { onPick(input.value); });
            lbl.appendChild(input);
            return lbl;
        }

        bar.appendChild(tb("B", function () { cmd("bold"); }, "Félkövér"));
        bar.appendChild(tb("I", function () { cmd("italic"); }, "Dőlt"));
        bar.appendChild(tb("U", function () { cmd("underline"); }, "Aláhúzott"));
        bar.appendChild(tb("H2", function () { cmd("formatBlock", "H2"); }, "Nagy címsor"));
        bar.appendChild(tb("H3", function () { cmd("formatBlock", "H3"); }, "Kis címsor"));
        bar.appendChild(tb("¶", function () { cmd("formatBlock", "P"); }, "Bekezdés"));
        bar.appendChild(sep());
        bar.appendChild(pick("Betűtípus", RTE_FONTS.map(function (f) { return [f, f, "font-family:'" + f + "'"]; }),
            function (font) { cmd("fontName", font); }));
        bar.appendChild(pick("Méret", RTE_SIZES, function (px) { applySize(px); }));
        bar.appendChild(sep());
        bar.appendChild(colorPick("Betűszín", "A", function (c) { cmd("foreColor", c); }));
        bar.appendChild(colorPick("Kiemelés", "🖊", function (c) { cmd("hiliteColor", c); }));
        bar.appendChild(sep());
        bar.appendChild(tb("Bal", function () { cmd("justifyLeft"); }, "Balra igazítás"));
        bar.appendChild(tb("Közép", function () { cmd("justifyCenter"); }, "Középre igazítás"));
        bar.appendChild(tb("Jobb", function () { cmd("justifyRight"); }, "Jobbra igazítás"));
        bar.appendChild(tb("Sorki", function () { cmd("justifyFull"); }, "Sorkizárt"));
        bar.appendChild(sep());
        bar.appendChild(tb("• —", function () { cmd("insertUnorderedList"); }, "Felsorolás"));
        bar.appendChild(tb("1. —", function () { cmd("insertOrderedList"); }, "Számozott lista"));
        bar.appendChild(tb("🔗", function () { var u = prompt("Link URL:"); if (u) cmd("createLink", normalizeUrl(u)); }, "Link"));
        bar.appendChild(sep());
        // Kép beszúrása a szöveg közé: a kurzor helyét a fájlválasztó megnyitása előtt
        // elmentjük (a natív fájldialógus elveszi a fókuszt), feltöltés után oda illesztjük vissza.
        var savedRange = null;
        var imgInput = h("input"); imgInput.type = "file"; imgInput.accept = "image/*"; imgInput.style.display = "none";
        var imgBtn = tb("🖼", function () {
            var sel = window.getSelection();
            if (sel.rangeCount && area.contains(sel.anchorNode)) savedRange = sel.getRangeAt(0).cloneRange();
            imgInput.click();
        }, "Kép beszúrása");
        imgInput.addEventListener("change", async function () {
            if (!imgInput.files[0]) return;
            imgBtn.disabled = true;
            try {
                var url = await uploadImage(imgInput.files[0]);
                area.focus();
                var sel = window.getSelection();
                sel.removeAllRanges();
                if (savedRange) sel.addRange(savedRange);
                document.execCommand("insertHTML", false, '<img src="' + url + '" alt="" style="max-width:100%;height:auto;display:block;margin:8px 0;">');
                sync();
            } catch (e) { alert("A kép feltöltése nem sikerült: " + e.message); }
            imgBtn.disabled = false; imgInput.value = "";
        });
        bar.appendChild(imgBtn);
        bar.appendChild(tb("⌫", function () { cmd("removeFormat"); }, "Formázás törlése"));
        area.addEventListener("input", sync);
        area.addEventListener("blur", sync);
        wrap.appendChild(bar); wrap.appendChild(area); wrap.appendChild(imgInput);
        return wrap;
    }

    // Kép mező: URL + feltöltés + előnézet.
    function imageField(obj, key, label) {
        var wrap = h("div", { class: "ed-field" });
        wrap.appendChild(h("label", { text: label || "Kép" }));
        var thumb = h("div", { class: "ed-img-thumb" });
        function setThumb() {
            thumb.style.backgroundImage = obj[key] ? "url('" + cssUrl(normalizeUrl(obj[key])) + "')" : "";
            thumb.classList.toggle("empty", !obj[key]);
        }
        var input = h("input"); input.type = "text"; input.placeholder = "URL, vagy tölts fel →"; input.value = obj[key] || "";
        input.addEventListener("input", function () { obj[key] = input.value; setThumb(); onChange(); });
        var file = h("input"); file.type = "file"; file.accept = "image/*"; file.style.display = "none";
        var up = h("button", { class: "ed-btn-mini", type: "button", title: "Feltöltés", text: "⬆" });
        up.addEventListener("click", function () { file.click(); });
        file.addEventListener("change", async function () {
            if (!file.files[0]) return;
            up.textContent = "…";
            try { var url = await uploadImage(file.files[0]); obj[key] = url; input.value = url; setThumb(); onChange(); }
            catch (e) { alert("A feltöltés nem sikerült: " + e.message); }
            up.textContent = "⬆"; file.value = "";
        });
        var clr = h("button", { class: "ed-btn-mini danger", type: "button", title: "Törlés", text: "✕" });
        clr.addEventListener("click", function () { obj[key] = ""; input.value = ""; setThumb(); onChange(); });
        var col = h("div", { style: "flex:1" }, [input, h("div", { class: "ed-inline", style: "margin-top:4px" }, [up, clr])]);
        setThumb();
        wrap.appendChild(h("div", { class: "ed-img-field" }, [thumb, col]));
        wrap.appendChild(file);
        return wrap;
    }

    // Egyezzen a szerver oldali korláttal (EditorController.MaxImageBytes) — a kliens-oldali
    // ellenőrzés azért kell, mert a méretkorlátot túllépő kérést a szerver (IIS/Kestrel) már a
    // vezérlő lefutása előtt elutasítja, egy sima HTML hibaoldallal — a JSON-t váró kliens kód
    // ekkor csak annyit tudna kiírni, hogy "hiba", a valódi ok (túl nagy fájl) nélkül.
    var MAX_IMAGE_BYTES = 5 * 1024 * 1024;

    async function uploadImage(fileObj) {
        if (fileObj.size > MAX_IMAGE_BYTES) {
            throw new Error("A kép túl nagy (" + (fileObj.size / 1024 / 1024).toFixed(1) + " MB) — legfeljebb 5 MB engedélyezett.");
        }
        var fd = new FormData(); fd.append("file", fileObj);
        var res = await fetch("/Editor/UploadImage/" + cfg.pageId, {
            method: "POST", headers: { "RequestVerificationToken": token }, body: fd
        });
        if (!res.ok) {
            var msg = res.status === 413 ? "A kép túl nagy a szerver számára." : "A feltöltés nem sikerült (hálózati vagy szerverhiba).";
            try { msg = (await res.json()).error || msg; } catch (e) {}
            throw new Error(msg);
        }
        return (await res.json()).url;
    }

    // Link-választó: a saját (korábban elkészített) oldalak közül választhat,
    // vagy beír bármilyen külső URL-t (pl. YouTube) — az is működik.
    function linkInput(obj, key) {
        var wrap = h("div", { class: "ed-linkpick" });
        var sel = h("select");
        sel.appendChild(h("option", { value: "", text: "✏️ Egyéni URL vagy #horgony…" }));
        if (cfg.pages && cfg.pages.length) {
            var ogPages = h("optgroup", { label: "Saját oldalaid" });
            cfg.pages.forEach(function (p) {
                ogPages.appendChild(h("option", {
                    value: pageUrl(p.slug),
                    text: "📄 " + p.title + (p.isPublished ? "" : " (piszkozat)")
                }));
            });
            sel.appendChild(ogPages);
        }
        var ogSys = h("optgroup", { label: "Foglalási rendszer" });
        ogSys.appendChild(h("option", { value: bookingUrl(), text: "🛏 Szállások + foglalás" }));
        sel.appendChild(ogSys);

        var input = h("input");
        input.type = "text";
        input.placeholder = "https://… (pl. YouTube) vagy #horgony";
        input.value = obj[key] || "";

        function syncSel() {
            var v = obj[key] || "", match = false;
            [].forEach.call(sel.options, function (o) { if (o.value && o.value === v) match = true; });
            sel.value = match ? v : "";
        }
        sel.addEventListener("change", function () {
            if (sel.value) { obj[key] = sel.value; input.value = sel.value; onChange(); }
            else { input.focus(); }
        });
        input.addEventListener("input", function () { obj[key] = input.value; syncSel(); onChange(); });
        input.addEventListener("blur", function () {
            var n = normalizeUrl(input.value);
            if (n !== input.value) { input.value = n; obj[key] = n; onChange(); }
        });

        syncSel();
        wrap.appendChild(sel);
        wrap.appendChild(input);
        return wrap;
    }

    // Univerzális mező-építő a típus alapján (text/textarea/richtext/image/select/list/link).
    function makeField(obj, f) {
        if (f.type === "link") return field(f.label, linkInput(obj, f.key));
        if (f.type === "image") return imageField(obj, f.key, f.label);
        if (f.type === "richtext") return field(f.label, richText(obj, f.key));
        if (f.type === "select") return field(f.label, selectInput(obj, f.key, f.options));
        if (f.type === "list") {
            obj[f.key] = obj[f.key] || [];
            return h("div", { class: "ed-field" }, [h("label", { text: f.label }), listEditor(obj[f.key], f.item)]);
        }
        return field(f.label, textInput(obj, f.key, f.type === "textarea"));
    }

    function miniBtn(txt, title, danger, fn) {
        var b = h("button", { class: "ed-btn-mini" + (danger ? " danger" : ""), type: "button", title: title, text: txt });
        b.addEventListener("click", fn);
        return b;
    }
    function move(arr, idx, dir) {
        var j = idx + dir; if (j < 0 || j >= arr.length) return;
        var tmp = arr[idx]; arr[idx] = arr[j]; arr[j] = tmp;
    }

    // Általános lista-szerkesztő (menü, gombok, képek).
    function listEditor(arr, itemFields) {
        var box = h("div");
        arr.forEach(function (it, idx) {
            var item = h("div", { class: "ed-item" });
            item.appendChild(h("div", { class: "ed-item-head" }, [
                h("span", { class: "ed-item-title", text: "#" + (idx + 1) }),
                h("div", { class: "ed-item-actions" }, [
                    miniBtn("↑", "Fel", false, function () { move(arr, idx, -1); rebuild(); }),
                    miniBtn("↓", "Le", false, function () { move(arr, idx, 1); rebuild(); }),
                    miniBtn("✕", "Törlés", true, function () { arr.splice(idx, 1); rebuild(); })
                ])
            ]));
            itemFields.forEach(function (f) { item.appendChild(makeField(it, f)); });
            box.appendChild(item);
        });
        var add = h("button", { class: "ed-add", type: "button", text: "+ Új elem" });
        add.addEventListener("click", function () {
            var o = {}; itemFields.forEach(function (x) { o[x.key] = ""; }); arr.push(o); rebuild();
        });
        box.appendChild(add);
        return box;
    }

    function group(title, open, bodyKids) {
        var det = h("details", { class: "ed-group" });
        if (open) det.setAttribute("open", "");
        det.appendChild(h("summary", { text: title }));
        det.appendChild(h("div", { class: "ed-group-body" }, bodyKids));
        return det;
    }

    // ---------- Panel ----------
    var panel = document.getElementById("panel");

    function newSection(type) {
        return { id: uid(), type: type, visible: true, anim: "up", data: SECTION_DEFS[type].def() };
    }

    // Sablon beszúrása: a sablon szekcióit mély-másolva, új azonosítókkal illesztjük be.
    function insertTemplate(tplIdx, at) {
        var t = TEMPLATES[tplIdx];
        if (!t) return;
        var copies = JSON.parse(JSON.stringify(t.sections)).map(function (s) {
            return { id: uid(), type: s.type, visible: true, anim: s.anim || "up", data: s.data };
        });
        state.page.sections.splice.apply(state.page.sections, [at, 0].concat(copies));
        rebuild();
    }

    function siteHint(text) { return h("div", { class: "ed-hint ed-hint-site", text: "🌐 " + text }); }

    function buildPanel() {
        panel.innerHTML = "";
        var site = state.site, page = state.page, pp = state.site.propertyPage;

        panel.appendChild(group("Téma", true, [
            siteHint("Minden oldaladra érvényes."),
            field("Színpaletta", selectInput(site.theme, "palette", PALETTES)),
            checkInput(site.theme, "animations", "Animációk"),
            field("Fejléc betűtípus", selectInput(site.theme, "headingFont", HEAD_FONTS)),
            field("Szöveg betűtípus", selectInput(site.theme, "bodyFont", BODY_FONTS)),
            field("Lekerekítés", rangeInput(site.theme, "cornerRadius", 0, 40)),
            h("div", { class: "ed-section-type", style: "margin:10px 0 6px", text: "Egyéni színek (paletta felülírása)" }),
            colorOverride(site.theme, "primaryColor", "Elsődleges"),
            colorOverride(site.theme, "accentColor", "Kiemelő"),
            colorOverride(site.theme, "headingColor", "Címsor"),
            colorOverride(site.theme, "textColor", "Szöveg"),
            colorOverride(site.theme, "bgColor", "Háttér")
        ]));

        panel.appendChild(group("Szállásoldal", false, [
            siteHint("A vendégoldali szállás- és foglalási oldalra érvényes."),
            h("a", {
                class: "ed-hint", href: bookingUrl(), target: "_blank", rel: "noopener",
                text: "↗ Szállásoldal megnyitása új lapon",
                style: "display:block;color:#2f6fb0;text-decoration:underline;margin-bottom:8px"
            }),
            h("div", { class: "ed-hint", text: "A színek üresen hagyva a Téma beállításait öröklik — csak ott írj be egyedi színt, ahol el akarsz térni." }),

            h("div", { class: "ed-section-type", style: "margin:4px 0 6px", text: "Címsor és szövegek" }),
            colorOverride(pp, "titleColor", "A szállás címe"),
            colorOverride(pp, "linkColor", "Linkek (morzsa, „még N fotó” stb.)"),

            h("div", { class: "ed-section-type", style: "margin:12px 0 6px", text: "Szoba-lista" }),
            colorOverride(pp, "roomNameColor", "Szoba neve"),
            colorOverride(pp, "priceColor", "Ár"),
            colorOverride(pp, "selectRoomButtonColor", "„Szoba kiválasztása” gomb háttere"),
            colorOverride(pp, "selectRoomButtonTextColor", "„Szoba kiválasztása” gomb szövege"),

            h("div", { class: "ed-section-type", style: "margin:12px 0 6px", text: "Gyors adatsáv („A szállás alapadatai”)" }),
            colorOverride(pp, "quickFactsBgColor", "Háttér"),
            colorOverride(pp, "quickFactsTextColor", "Szöveg"),

            h("div", { class: "ed-section-type", style: "margin:12px 0 6px", text: "Kártyák és jelzések" }),
            colorOverride(pp, "surfaceColor", "Kártyák háttere"),
            colorOverride(pp, "successColor", "Kedvező jelzés (pipa, „árban van”)"),
            colorOverride(pp, "warningColor", "Figyelmeztetés („nem foglalható”)"),

            h("div", { class: "ed-section-type", style: "margin:12px 0 6px", text: "Foglalási összesítő (oldalsáv)" }),
            colorOverride(pp, "summaryBgColor", "Háttér"),
            colorOverride(pp, "summaryTextColor", "Szöveg"),
            colorOverride(pp, "buttonColor", "„Foglalás véglegesítése” gomb háttere"),
            colorOverride(pp, "buttonTextColor", "„Foglalás véglegesítése” gomb szövege"),

            h("div", { class: "ed-section-type", style: "margin:12px 0 6px", text: "Véglegesítés (felugró ablak)" }),
            colorOverride(pp, "finalizeModalBgColor", "Az ablak háttere"),
            colorOverride(pp, "finalizeModalTextColor", "Az ablak szövege"),

            h("div", { class: "ed-section-type", style: "margin:12px 0 6px", text: "Galéria" }),
            field("Galéria sormagasság", rangeInput(pp, "galleryRowHeight", 90, 420)),
            h("div", { class: "ed-section-type", style: "margin:12px 0 6px", text: "Megjelenő blokkok" }),
            checkInput(pp, "showBreadcrumb", "Morzsa (Főoldal › Város › Szállás)"),
            checkInput(pp, "showRating", "Értékelés a címsor mellett"),
            checkInput(pp, "showShareButton", "Megosztás gomb"),
            checkInput(pp, "showGallery", "Képgaléria"),
            checkInput(pp, "showQuickFacts", "Gyors adatsáv (ár, be-/kijelentkezés, szobák)"),
            checkInput(pp, "showDescription", "Leírás"),
            checkInput(pp, "showAmenities", "Szolgáltatások"),
            checkInput(pp, "showPolicies", "Házirend / fizetés / megközelítés"),
            checkInput(pp, "showReviews", "Vendégértékelések"),
            checkInput(pp, "showContact", "Kapcsolat doboz"),
            checkInput(pp, "showMap", "Térkép"),
            checkInput(pp, "stickySummary", "Az összesítő görgetéskor a képernyőn marad")
        ]));

        panel.appendChild(group("Márka / fejléc", false, [
            siteHint("Minden oldaladra érvényes."),
            field("Név", textInput(site.brand, "name")),
            field("Alcím", textInput(site.brand, "sub")),
            field("CTA felirat", textInput(site, "ctaLabel")),
            field("CTA link", linkInput(site, "ctaHref"))
        ]));

        panel.appendChild(group("Menü", false, [
            siteHint("Minden oldaladra érvényes — ugyanaz a menü jelenik meg mindenhol."),
            listEditor(site.menu, [{ key: "label", type: "text", label: "Felirat" }, { key: "href", type: "link", label: "Link" }])
        ]));

        // --- Szekciók: kész sablonok + paletta (DnD) + lista + ürítés — CSAK ezen az oldalon ---
        var secWrap = h("div");

        secWrap.appendChild(h("div", { class: "ed-hint", text: "✨ Kész sablonok — húzd be vagy kattints, aztán csak írd át a szöveget/képet:" }));
        var tplPalette = h("div", { class: "ed-palette" });
        TEMPLATES.forEach(function (t, i) {
            var chip = h("div", { class: "ed-chip ed-chip-tpl", draggable: "true", title: t.hint || "" },
                [h("span", { text: t.icon + " " })]);
            chip.appendChild(document.createTextNode(t.label));
            chip.addEventListener("dragstart", function (e) { e.dataTransfer.setData("application/x-template", String(i)); e.dataTransfer.effectAllowed = "copy"; });
            chip.addEventListener("click", function () { insertTemplate(i, page.sections.length); });
            tplPalette.appendChild(chip);
        });
        secWrap.appendChild(tplPalette);

        secWrap.appendChild(h("div", { class: "ed-hint", text: "Vagy építkezz üres widgetekből:" }));
        var palette = h("div", { class: "ed-palette" });
        Object.keys(SECTION_DEFS).forEach(function (t) {
            var chip = h("div", { class: "ed-chip", draggable: "true", title: "Húzd az oldalra vagy kattints" },
                [h("span", { text: SECTION_DEFS[t].icon + " " })]);
            chip.appendChild(document.createTextNode(SECTION_DEFS[t].label));
            chip.addEventListener("dragstart", function (e) { e.dataTransfer.setData("application/x-widget", t); e.dataTransfer.effectAllowed = "copy"; });
            chip.addEventListener("click", function () { page.sections.push(newSection(t)); rebuild(); });
            palette.appendChild(chip);
        });
        secWrap.appendChild(palette);

        var secBox = h("div", { class: "ed-seclist" });
        if (page.sections.length === 0) {
            secBox.appendChild(h("div", { class: "ed-empty", text: "Üres oldal – húzz ide egy widgetet a fentiek közül." }));
        } else {
            page.sections.forEach(function (sec, idx) { secBox.appendChild(sectionEditor(sec, idx)); });
        }
        wireDnd(secBox);
        secWrap.appendChild(secBox);

        var clear = h("button", { class: "ed-clear", type: "button", text: "🗑 Üres oldal – összes szekció törlése" });
        clear.addEventListener("click", function () {
            if (page.sections.length && confirm("Biztosan törlöd az összes szekciót? Az oldal üres lesz.")) {
                page.sections = []; rebuild();
            }
        });
        secWrap.appendChild(clear);

        panel.appendChild(group("Tartalom — csak ezen az oldalon (" + page.sections.length + ")", true, [secWrap]));

        panel.appendChild(group("Lábléc", false, [
            siteHint("Minden oldaladra érvényes."),
            checkInput(site.footer, "visible", "Lábléc megjelenítése"),
            checkInput(site.footer, "showMenu", "Menü a láblécben"),
            field("Copyright szöveg", textInput(site.footer, "copyright"))
        ]));
    }

    function sectionEditor(sec, idx) {
        sec.data = sec.data || {};
        var def = SECTION_DEFS[sec.type] || SECTION_DEFS.richText;
        var item = h("div", { class: "ed-item ed-sec-card" });
        item.setAttribute("data-idx", idx);
        item.setAttribute("data-sec-edit", sec.id);

        var handle = h("span", { class: "ed-drag-handle", title: "Húzással átrendezhető", text: "⠿", draggable: "true" });
        handle.addEventListener("dragstart", function (e) { e.dataTransfer.setData("application/x-move", String(idx)); e.dataTransfer.effectAllowed = "move"; item.classList.add("dragging"); });
        handle.addEventListener("dragend", function () { item.classList.remove("dragging"); });

        item.appendChild(h("div", { class: "ed-item-head" }, [
            h("span", { class: "ed-item-title" }, [handle, h("span", { class: "ed-section-type", text: (def.icon + " " + def.label) })]),
            h("div", { class: "ed-item-actions" }, [
                miniBtn(sec.visible === false ? "🚫" : "👁", "Láthatóság", false, function () { sec.visible = sec.visible === false; rebuild(); }),
                miniBtn("↑", "Fel", false, function () { move(state.page.sections, idx, -1); rebuild(); }),
                miniBtn("↓", "Le", false, function () { move(state.page.sections, idx, 1); rebuild(); }),
                miniBtn("✕", "Törlés", true, function () { if (confirm("Törlöd ezt a szekciót?")) { state.page.sections.splice(idx, 1); rebuild(); } })
            ])
        ]));

        def.fields.forEach(function (f) { item.appendChild(makeField(sec.data, f)); });
        item.appendChild(field("Animáció", selectInput(sec, "anim", ANIMS)));
        return item;
    }

    // ---------- Drag & drop a szekciólistán ----------
    function dropIndex(box, y) {
        var cards = [].slice.call(box.querySelectorAll(".ed-sec-card"));
        for (var i = 0; i < cards.length; i++) {
            var r = cards[i].getBoundingClientRect();
            if (y < r.top + r.height / 2) return i;
        }
        return cards.length;
    }
    function clearDrop(box) {
        box.querySelectorAll(".drop-before,.drop-after").forEach(function (c) { c.classList.remove("drop-before", "drop-after"); });
    }
    function showDrop(box, y) {
        clearDrop(box);
        var idx = dropIndex(box, y);
        var cards = box.querySelectorAll(".ed-sec-card");
        if (idx < cards.length) cards[idx].classList.add("drop-before");
        else if (cards.length) cards[cards.length - 1].classList.add("drop-after");
        box.classList.add("drop-active");
    }
    function wireDnd(box) {
        box.addEventListener("dragover", function (e) {
            if (!e.dataTransfer.types.length) return;
            e.preventDefault();
            e.dataTransfer.dropEffect = e.dataTransfer.types.indexOf("application/x-widget") > -1 ? "copy" : "move";
            showDrop(box, e.clientY);
        });
        box.addEventListener("dragleave", function (e) { if (!box.contains(e.relatedTarget)) { clearDrop(box); box.classList.remove("drop-active"); } });
        box.addEventListener("drop", function (e) {
            e.preventDefault();
            var idx = dropIndex(box, e.clientY);
            clearDrop(box); box.classList.remove("drop-active");
            var w = e.dataTransfer.getData("application/x-widget");
            var t = e.dataTransfer.getData("application/x-template");
            var m = e.dataTransfer.getData("application/x-move");
            if (w) { state.page.sections.splice(idx, 0, newSection(w)); rebuild(); }
            else if (t !== "") { insertTemplate(+t, idx); }
            else if (m !== "") { var from = +m; var it = state.page.sections[from]; state.page.sections.splice(from, 1); if (from < idx) idx--; state.page.sections.splice(idx, 0, it); rebuild(); }
        });
    }

    function rebuild() { buildPanel(); onChange(); }

    // ---------- AI szerkesztés (csak admin-módban; a szerver is ellenőrzi) ----------
    // Az utasítás + a teljes aktuális állapot megy a szervernek; a visszakapott állapot a
    // szerkesztőbe töltődik (előnézet + autosave a szokásos úton), és egy lépésben visszavonható.
    if (cfg.aiEdit) {
        var aiBox = document.getElementById("aiEditBox");
        var aiText = document.getElementById("aiEditText");
        var aiRun = document.getElementById("aiEditRun");
        var aiUndo = document.getElementById("aiEditUndo");
        var aiMsg = document.getElementById("aiEditMsg");
        var aiBefore = null;

        function aiSay(text, color) { aiMsg.textContent = text; aiMsg.style.color = color || ""; }
        function applyState(next) {
            state.site = next.site;
            state.page = next.page;
            // A régi/hiányos design-nál is legyenek meg a szállásoldal alapértékei.
            state.site.propertyPage = state.site.propertyPage || {};
            Object.keys(PROPERTY_PAGE_DEFAULTS).forEach(function (k) {
                if (state.site.propertyPage[k] === undefined) state.site.propertyPage[k] = PROPERTY_PAGE_DEFAULTS[k];
            });
            state.site.theme = state.site.theme || {};
            state.site.brand = state.site.brand || {};
            state.site.menu = state.site.menu || [];
            state.site.footer = state.site.footer || { visible: true, showMenu: true };
            state.page.sections = state.page.sections || [];
            rebuild();
        }

        document.getElementById("btnAiEdit").addEventListener("click", function () {
            aiBox.hidden = !aiBox.hidden;
            if (!aiBox.hidden) aiText.focus();
        });
        document.getElementById("aiEditClose").addEventListener("click", function () { aiBox.hidden = true; });

        aiRun.addEventListener("click", async function () {
            var instruction = aiText.value.trim();
            if (!instruction) { aiSay("Írd le, mit változtasson az AI.", "#dc3545"); aiText.focus(); return; }
            aiRun.disabled = true;
            aiSay("Az AI dolgozik az oldalon… (akár egy percig is tarthat)", "#6c757d");
            try {
                var res = await fetch("/Editor/AiEdit/" + cfg.pageId, {
                    method: "POST",
                    headers: { "Content-Type": "application/json", "RequestVerificationToken": token },
                    body: JSON.stringify({ instruction: instruction, state: { site: state.site, page: state.page } })
                });
                var json = null;
                try { json = await res.json(); } catch (e) {}
                if (!res.ok || !json) {
                    aiSay((json && json.error) || "Az AI-os szerkesztés nem sikerült (" + res.status + ").", "#dc3545");
                } else {
                    aiBefore = JSON.parse(JSON.stringify({ site: state.site, page: state.page }));
                    applyState({ site: json.site, page: json.page });
                    aiUndo.hidden = false;
                    aiSay("✓ " + json.summary, "#198754");
                }
            } catch (e) {
                aiSay("Az AI-os szerkesztés nem sikerült (hálózati hiba).", "#dc3545");
            }
            aiRun.disabled = false;
        });

        aiUndo.addEventListener("click", function () {
            if (!aiBefore) return;
            applyState(aiBefore);
            aiBefore = null;
            aiUndo.hidden = true;
            aiSay("Az AI előtti állapot visszaállítva.", "#6c757d");
        });
    }


    // ---------- Változás → render + broadcast + autosave ----------
    var bc = ("BroadcastChannel" in window) ? new BroadcastChannel("foglalas-editor-" + cfg.pageId) : null;
    var previewTimer = null, autosaveTimer = null;

    function onChange() {
        setStatus("Nem mentett változások", "#e0a800");
        clearTimeout(previewTimer);
        previewTimer = setTimeout(function () { renderPreview(); if (bc) bc.postMessage({ type: "model", model: state }); }, 180);
        clearTimeout(autosaveTimer);
        autosaveTimer = setTimeout(save, 1500);
    }

    var frame = document.getElementById("previewFrame");
    async function renderPreview() {
        try {
            var res = await fetch("/Editor/Render/" + cfg.pageId, {
                method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(state)
            });
            if (res.ok) {
                var scrollY = 0; try { scrollY = frame.contentWindow.scrollY || 0; } catch (e) {}
                frame.srcdoc = await res.text();
                frame.onload = function () { try { frame.contentWindow.scrollTo(0, scrollY); } catch (e) {} };
            }
        } catch (e) {}
    }

    async function save() {
        clearTimeout(autosaveTimer);
        setStatus("Mentés…", "#6c757d");
        try {
            var res = await fetch("/Editor/Save/" + cfg.pageId, {
                method: "POST",
                headers: { "Content-Type": "application/json", "RequestVerificationToken": token },
                body: JSON.stringify(state)
            });
            setStatus(res.ok ? "Mentve ✓" : "Mentés sikertelen (" + res.status + ")", res.ok ? "#28a745" : "#dc3545");
        } catch (e) { setStatus("Mentés sikertelen", "#dc3545"); }
    }

    function setStatus(txt, color) { var el = document.getElementById("saveStatus"); el.textContent = txt; el.style.color = color || ""; }

    // ---------- Preview kattintás → ugrás a szerkesztőben ----------
    window.addEventListener("message", function (e) {
        if (e.data && e.data.type === "foglalas-select") selectSection(e.data.secId);
    });
    function selectSection(secId) {
        var card = panel.querySelector('[data-sec-edit="' + secId + '"]');
        if (!card) return;
        var grp = card.closest("details.ed-group"); if (grp) grp.open = true;
        card.scrollIntoView({ behavior: "smooth", block: "center" });
        card.classList.add("flash");
        setTimeout(function () { card.classList.remove("flash"); }, 1400);
    }

    // ---------- Felső sáv ----------
    document.getElementById("btnSave").addEventListener("click", save);
    document.getElementById("btnPreviewTab").addEventListener("click", function () {
        window.open("/Editor/Preview/" + cfg.pageId, "foglalas-preview-" + cfg.pageId);
    });

    // Élő (publikált) oldal megnyitása — az előnézetben a linkek szándékosan nem
    // navigálnak (kattintás = szekció-kijelölés), itt viszont minden kipróbálható.
    document.getElementById("btnLive").addEventListener("click", function () {
        if (!published) {
            alert("Az oldal még nincs publikálva. Előbb kattints a Publikálás gombra, utána tudod élőben kipróbálni a linkeket/gombokat.");
            return;
        }
        window.open(liveUrl(cfg.slug), "_blank");
    });

    var published = cfg.isPublished;
    var pubBtn = document.getElementById("btnPublish");
    function refreshPubBtn() {
        pubBtn.textContent = published ? "Publikálva ✓ (visszavonás)" : "Publikálás";
        pubBtn.className = "btn btn-sm " + (published ? "btn-outline-warning" : "btn-warning");
    }
    refreshPubBtn();
    pubBtn.addEventListener("click", async function () {
        await save();
        try {
            var res = await fetch("/Editor/Publish/" + cfg.pageId + "?publish=" + (!published), {
                method: "POST", headers: { "RequestVerificationToken": token }
            });
            if (res.ok) {
                published = (await res.json()).isPublished; refreshPubBtn();
                setStatus(published ? "Publikálva ✓" : "Publikálás visszavonva", "#28a745");
                if (published) window.open(liveUrl(cfg.slug), "_blank");
            }
        } catch (e) { setStatus("Publikálás sikertelen", "#dc3545"); }
    });

    // Előnézet-szélesség (asztali/tablet/mobil). FONTOS: nem maxWidth-et állítunk, hanem a
    // tényleges szélességet — csak így kapja meg az oldal a valódi mobil viewportot (a media
    // query-k a 390/360px-es szélességre reagálnak). A választást megjegyezzük.
    var VP_KEY = "foglalas-editor-viewport";

    function applyViewport(vp) {
        var buttons = document.querySelectorAll(".ed-viewport-toggle button");
        buttons.forEach(function (x) { x.classList.toggle("active", x.getAttribute("data-vp") === vp); });
        frame.style.width = vp;
        frame.style.maxWidth = "100%";
        frame.classList.toggle("ed-device", vp !== "100%");
        try { localStorage.setItem(VP_KEY, vp); } catch (e) { }
    }

    document.querySelectorAll(".ed-viewport-toggle button").forEach(function (b) {
        b.addEventListener("click", function () { applyViewport(b.getAttribute("data-vp")); });
    });

    // ---------- Indítás ----------
    var savedVp = null;
    try { savedVp = localStorage.getItem(VP_KEY); } catch (e) { }
    applyViewport(savedVp && document.querySelector('.ed-viewport-toggle button[data-vp="' + savedVp + '"]') ? savedVp : "100%");
    buildPanel();
    renderPreview();
    setStatus("Betöltve", "#6c757d");
})();
