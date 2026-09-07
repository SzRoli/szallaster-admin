/* ============================================================================
   Google-alapú címkitöltő (szálláshely-varázsló "Cím" lépése).

   Két dolgot ad:
     1) Címkiegészítés — gépelés közben a Google Places javaslataiból választva
        az ország / irányítószám / település / utca / házszám mezők automatikusan
        kitöltődnek, és megkapjuk a pontos koordinátát is.
     2) Térkép mozgatható tűvel — a pin húzásával (vagy a térképre kattintva) a
        partner pontosíthatja a helyet; a rendszer visszafejti (reverse geocode) a
        címet, a koordináta pedig mindig oda kerül, ahová a tűt tette.

   A modul mindig "megengedő": ha a Google bármiért nem érhető el (nincs kulcs,
   referrer-tiltás, kikapcsolt API, hálózati hiba), csak egy magyarázó sor jelenik
   meg, a cím-mezők kézzel ugyanúgy kitölthetők maradnak.

   Betöltési sorrend: ez a fájl a Maps script ELŐTT fut le, mert az a
   window.wizMapsReady callback-et hívja (lásd Views/Properties/Wizard.cshtml).
   ========================================================================== */
(function () {
    "use strict";

    var CFG = window.WIZ_MAPS || { key: "" };
    var state = CFG.key ? "loading" : "error";   // loading | ready | error
    var waiting = [];
    var authCode = CFG.key ? "" : "NO_API_KEY";

    // A Google a pontos okot (RefererNotAllowedMapError, ApiNotActivatedMapError...) csak a
    // konzolra írja — a gm_authFailure paraméter nélkül hívódik. Ezt elkapva a partnernek is
    // meg tudjuk mutatni, mi a baj, nem kell a fejlesztői eszközöket nyitogatni.
    var origError = console.error ? console.error.bind(console) : function () {};
    console.error = function () {
        try {
            var text = Array.prototype.join.call(arguments, " ");
            if (text.indexOf("Google Maps JavaScript API error") >= 0) {
                var m = text.match(/Google Maps JavaScript API error:\s*(\S+)/);
                authCode = m ? m[1] : "";
                fail();
            }
        } catch (e) { /* a diagnosztika soha ne törje el a naplózást */ }
        origError.apply(console, arguments);
    };
    window.gm_authFailure = function () { fail(); };

    // A kulcs-hiba (pl. RefererNotAllowedMapError) jellemzően a script BETÖLTŐDÉSE UTÁN derül ki:
    // a wizMapsReady már lefutott, a térkép mégis szürke marad. Ezért a hibát a már felépült
    // példányoknak is jelezni kell — nem elég a betöltésre váró callback-eket értesíteni.
    var failed = false;
    var failListeners = [];
    function onFail(cb) {
        if (failed) { cb(); return; }
        failListeners.push(cb);
    }

    function fail() {
        failed = true;
        if (state === "loading") { state = "error"; flush(); }
        var list = failListeners;
        failListeners = [];
        list.forEach(function (cb) { try { cb(); } catch (e) { /* ne törjön meg a lánc */ } });
    }
    function flush() {
        var w = waiting;
        waiting = [];
        w.forEach(function (cb) { cb(state === "ready"); });
    }
    /** A Maps JS API betöltésének callback-je (?callback=wizMapsReady). */
    window.wizMapsReady = function () { state = "ready"; flush(); };

    function whenReady(cb) {
        if (state === "ready") { cb(true); return; }
        if (state === "error") { cb(false); return; }
        waiting.push(cb);
    }
    // Ha a script sosem töltődik be (hálózat, adblock), ne várjunk rá örökké.
    if (state === "loading") {
        setTimeout(function () {
            if (state === "loading") { authCode = "TIMEOUT"; fail(); }
        }, 12000);
    }

    // ---------- Cím-komponensek feldolgozása ----------
    // A Places (New) longText/shortText, a Geocoder long_name/short_name néven adja
    // ugyanazt — egy alakra hozzuk.
    function normalize(list) {
        return (list || []).map(function (c) {
            return {
                text: c.longText != null ? c.longText : c.long_name,
                short: c.shortText != null ? c.shortText : c.short_name,
                types: c.types || []
            };
        });
    }

    function coord(loc) {
        if (!loc) return null;
        var lat = typeof loc.lat === "function" ? loc.lat() : loc.lat;
        var lng = typeof loc.lng === "function" ? loc.lng() : loc.lng;
        return (typeof lat === "number" && typeof lng === "number") ? { lat: lat, lng: lng } : null;
    }

    /** Google cím-komponensekből a varázsló mezőit adja vissza (üres = nem tudjuk). */
    function toAddress(components, location) {
        var comps = normalize(components);
        function pick(types) {
            for (var i = 0; i < types.length; i++) {
                for (var j = 0; j < comps.length; j++) {
                    if (comps[j].types.indexOf(types[i]) >= 0) return comps[j].text;
                }
            }
            return "";
        }
        var num = pick(["street_number"]);
        var sub = pick(["subpremise"]);
        var pos = coord(location);
        return {
            country: pick(["country"]),
            zip: pick(["postal_code"]),
            // Magyarországon a település "locality"; a külföldi eseteket a többi szint fedi.
            city: pick(["locality", "postal_town", "administrative_area_level_2", "administrative_area_level_1"]),
            street: pick(["route"]),
            houseNumber: [num, sub].filter(Boolean).join("/"),
            lat: pos ? pos.lat : null,
            lng: pos ? pos.lng : null
        };
    }

    function addressText(a) {
        return [a.country, [a.zip, a.city].filter(Boolean).join(" "), [a.street, a.houseNumber].filter(Boolean).join(" ")]
            .filter(Boolean).join(", ");
    }

    var HU_CENTER = { lat: 47.1625, lng: 19.5033 };   // az ország közepe — ha még nincs koordináta

    /**
     * Koordináta kiolvasása kézzel beírt szövegből — akkor is működik, ha a Google nem
     * érhető el. Elfogad "47.12345, 17.65432" alakot és Google Maps linket is
     * (a linkben az @lat,lng, a ?q=lat,lng és a !3dlat!4dlng formákat).
     */
    function parseLatLng(raw) {
        var s = String(raw || "").trim();
        if (!s) return null;
        var m = s.match(/[@?&=\/]?(-?\d{1,3}[.,]\d+)[,\s]+(-?\d{1,3}[.,]\d+)/);
        var d = s.match(/!3d(-?\d{1,3}\.\d+)!4d(-?\d{1,3}\.\d+)/);
        if (d) m = d;
        if (!m) return null;
        var lat = parseFloat(m[1].replace(",", "."));
        var lng = parseFloat(m[2].replace(",", "."));
        if (isNaN(lat) || isNaN(lng) || lat < -90 || lat > 90 || lng < -180 || lng > 180) return null;
        return { lat: lat, lng: lng };
    }

    /**
     * Beépíti a címkeresőt és a térképet.
     * @param {object} o
     *   o.searchHost  — konténer a kereső mezőnek
     *   o.mapHost     — konténer a térképnek
     *   o.statusEl    — (opcionális) állapotsor eleme
     *   o.locateBtn   — (opcionális) "térkép a megadott cím alapján" gomb
     *   o.getAddress  — fn(): { country, zip, city, street, houseNumber, lat, lng }
     *   o.onPick      — fn(addr): a kitöltendő mezők (csak a megtalált értékek) + lat/lng
     */
    function mount(o) {
        var map = null, marker = null, geocoder = null, disposed = false;

        function status(msg, kind) {
            if (!o.statusEl) return;
            o.statusEl.textContent = msg;
            o.statusEl.className = "wiz-geo-status" + (kind ? " " + kind : "");
        }

        function coordsText(pos) {
            return "📍 " + pos.lat.toFixed(5) + ", " + pos.lng.toFixed(5) + " — a tűt húzva pontosíthatod a helyet.";
        }

        function getGeocoder() {
            if (geocoder) return geocoder;
            try { geocoder = new google.maps.Geocoder(); } catch (e) { geocoder = null; }
            return geocoder;
        }

        /** A megtalált adatokat átadja a varázslónak (üres értékkel nem írunk felül semmit). */
        function apply(addr) {
            var out = { lat: addr.lat, lng: addr.lng };
            ["country", "zip", "city", "street", "houseNumber"].forEach(function (k) {
                if (addr[k]) out[k] = addr[k];
            });
            o.onPick(out);
        }

        function setPin(pos, zoom) {
            if (!map || !pos) return;
            var latLng = new google.maps.LatLng(pos.lat, pos.lng);
            marker.setPosition(latLng);
            marker.setVisible(true);
            map.setCenter(latLng);
            if (zoom) map.setZoom(zoom);
        }

        /** A tű új helyéhez visszafejti a címet; a koordináta marad, ahová a partner tette. */
        function reverse(latLng) {
            var pos = coord(latLng);
            if (!pos) return;
            status(coordsText(pos));
            var g = getGeocoder();
            if (!g) { apply({ lat: pos.lat, lng: pos.lng }); return; }
            g.geocode({ location: latLng, language: "hu" }, function (results, gstatus) {
                if (disposed) return;
                if (gstatus !== "OK" || !results || !results.length) {
                    // A koordinátát ilyenkor is elmentjük — csak a mezőket nem tudjuk frissíteni.
                    apply({ lat: pos.lat, lng: pos.lng });
                    status(coordsText(pos) + " (a cím visszafejtése nem sikerült: " + gstatus + ")", "warn");
                    return;
                }
                var best = null;
                for (var i = 0; i < results.length && !best; i++) {
                    if ((results[i].types || []).indexOf("street_address") >= 0) best = results[i];
                }
                best = best || results[0];
                apply(toAddress(best.address_components, latLng));
                status(coordsText(pos));
            });
        }

        /** Előre-geokódolás: a kézzel beírt címhez keres pozíciót (a "🔄" gomb hívja). */
        function locate() {
            var a = o.getAddress();
            var text = addressText(a);
            if (!text) { status("Előbb töltsd ki a cím mezőket.", "warn"); return; }
            var g = getGeocoder();
            if (!g) { status("A címkeresés most nem érhető el.", "warn"); return; }
            status("Keresés a térképen...");
            g.geocode({ address: text, language: "hu", region: "hu" }, function (results, gstatus) {
                if (disposed) return;
                if (gstatus !== "OK" || !results || !results.length) {
                    status("Ezt a címet nem találtuk meg a térképen (" + gstatus + ").", "warn");
                    return;
                }
                var r = results[0];
                var addr = toAddress(r.address_components, r.geometry && r.geometry.location);
                apply(addr);
                if (addr.lat != null) {
                    setPin({ lat: addr.lat, lng: addr.lng }, 17);
                    status(coordsText({ lat: addr.lat, lng: addr.lng }));
                }
            });
        }

        // ---------- Kereső mező ----------
        function buildSearch() {
            var places = google.maps && google.maps.places;
            if (!places) { o.searchHost.innerHTML = ""; return; }

            // Places (New) — a Google által ajánlott, önálló web-komponens.
            if (places.PlaceAutocompleteElement) {
                var el;
                try {
                    el = new places.PlaceAutocompleteElement({ requestedLanguage: "hu", requestedRegion: "hu" });
                } catch (e) { el = null; }
                if (el) {
                    el.className = "wiz-geo-ac";
                    o.searchHost.appendChild(el);
                    var onSelect = function (ev) {
                        var pred = ev.placePrediction || (ev.detail && ev.detail.placePrediction);
                        var place = pred ? pred.toPlace() : (ev.place || (ev.detail && ev.detail.place));
                        if (!place) return;
                        status("Hely betöltése...");
                        place.fetchFields({ fields: ["addressComponents", "location", "formattedAddress"] })
                            .then(function () {
                                if (disposed) return;
                                var addr = toAddress(place.addressComponents, place.location);
                                apply(addr);
                                if (addr.lat != null) {
                                    setPin({ lat: addr.lat, lng: addr.lng }, 17);
                                    status(coordsText({ lat: addr.lat, lng: addr.lng }));
                                } else {
                                    status("A kiválasztott helyhez nincs koordináta.", "warn");
                                }
                            })
                            .catch(function () { if (!disposed) status("A hely adatait nem sikerült betölteni.", "warn"); });
                    };
                    el.addEventListener("gmp-select", onSelect);
                    el.addEventListener("gmp-placeselect", onSelect); // korábbi eseménynév
                    return;
                }
            }

            // Tartalék: a régi Autocomplete (ha a projekten még a klasszikus Places API él).
            if (places.Autocomplete) {
                var input = document.createElement("input");
                input.type = "text";
                input.className = "form-control";
                input.placeholder = "Kezdd el gépelni a címet...";
                input.autocomplete = "off";
                o.searchHost.appendChild(input);
                var ac = new places.Autocomplete(input, { fields: ["address_components", "geometry", "formatted_address"] });
                ac.addListener("place_changed", function () {
                    var p = ac.getPlace();
                    if (!p || !p.address_components) return;
                    var addr = toAddress(p.address_components, p.geometry && p.geometry.location);
                    apply(addr);
                    if (addr.lat != null) {
                        setPin({ lat: addr.lat, lng: addr.lng }, 17);
                        status(coordsText({ lat: addr.lat, lng: addr.lng }));
                    }
                });
            }
        }

        // ---------- Térkép ----------
        function buildMap() {
            var a = o.getAddress();
            var has = typeof a.lat === "number" && typeof a.lng === "number";
            var center = has ? { lat: a.lat, lng: a.lng } : HU_CENTER;
            map = new google.maps.Map(o.mapHost, {
                center: center,
                zoom: has ? 17 : 7,
                mapTypeControl: false,
                streetViewControl: false,
                fullscreenControl: true,
                gestureHandling: "cooperative"
            });
            marker = new google.maps.Marker({ map: map, position: center, draggable: true, visible: has });
            marker.addListener("dragend", function () { reverse(marker.getPosition()); });
            map.addListener("click", function (e) {
                marker.setPosition(e.latLng);
                marker.setVisible(true);
                reverse(e.latLng);
            });
            status(has ? coordsText(center)
                : "Keresd ki a címet fent, vagy kattints a térképre a pontos hely megjelöléséhez.");
        }

        var offlineShown = false;
        function offline() {
            if (disposed || offlineShown) return;
            offlineShown = true;
            map = null;
            var why = authCode === "NO_API_KEY" ? "nincs beállítva API-kulcs"
                : authCode === "TIMEOUT" ? "a térkép nem töltődött be"
                : authCode ? "Google hiba: " + authCode
                : "a Google elutasította a kérést";
            var extra = /Referer|Referrer/i.test(authCode)
                ? ' Ezt a Google Cloud Console-ban lehet feloldani: az API-kulcs "HTTP-referrer" listájára fel kell venni a(z) <b>' +
                  location.origin + '/*</b> címet.'
                : "";
            o.searchHost.innerHTML = '<div class="wiz-geo-off">🔌 A Google címkereső most nem érhető el (' + why + ').' + extra +
                ' Addig is: a cím mezőket kézzel kitöltheted, a pontos helyet pedig a lenti koordináta-mezőben adhatod meg.</div>';
            if (o.mapHost && o.mapHost.parentElement) o.mapHost.parentElement.classList.add("off");
            // A státuszsor térkép nélkül is látszik — ide írjuk a kézi koordináta visszajelzését.
            status("Térkép nélkül: a pontos helyet koordinátaként add meg.");
        }

        whenReady(function (ok) {
            if (disposed) return;
            if (!ok) { offline(); return; }
            buildSearch();
            buildMap();
        });
        // Ha a kulcshiba csak a betöltés UTÁN derül ki, a már kirakott (szürke) térképet cseréljük.
        onFail(function () { offline(); });

        if (o.locateBtn) o.locateBtn.addEventListener("click", locate);

        return {
            /** Koordináta beállítása kívülről (kézi megadás) — a tű is odaugrik, ha van térkép. */
            setPosition: function (pos) {
                if (!pos) return;
                setPin(pos, 17);
                status(coordsText(pos));
            },
            /** A varázsló a lépés elhagyásakor hívja — a késleltetett callback-ek ne dolgozzanak tovább. */
            destroy: function () { disposed = true; }
        };
    }

    window.AddressPicker = { mount: mount, parseLatLng: parseLatLng };
})();
