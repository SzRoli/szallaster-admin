// Email sablon szerkesztő: TinyMCE 6 (MIT, saját kiszolgálásból) a vizuális nézethez, mellette
// nyers HTML nézet és szerver-oldali előnézet minta-adatokkal, valamint teszt levél küldése.
//
// A mentés mindig a #mailHtml mezőből történik (name="htmlBody"), ezért minden nézetváltásnál
// és beküldés előtt oda szinkronizálunk.
(function () {
    const root = document.getElementById('mailEditor');
    if (!root) return;

    const html = document.getElementById('mailHtml');
    const subject = document.getElementById('mailSubject');
    const flash = document.getElementById('mailFlash');
    const stage = document.getElementById('mailPreviewStage');
    const frame = document.getElementById('mailPreviewFrame');
    const previewSubject = document.getElementById('mailPreviewSubject');
    const token = document.querySelector('#mailTokenForm input[name="__RequestVerificationToken"]').value;
    const urls = { preview: root.dataset.previewUrl, test: root.dataset.testUrl, upload: root.dataset.uploadUrl };
    const type = root.dataset.type;

    const ownLinks = JSON.parse(document.getElementById('mailOwnLinks').textContent || '[]');

    let mode = 'visual';
    let editor = null;

    // ---------- segédek ----------

    function say(message, cls) {
        flash.textContent = message;
        flash.className = 'mail-flash mt-2 ' + (cls || '');
    }

    function escapeHtml(s) {
        return String(s).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c]);
    }

    // A levelezőprogramok nem tudnak külső CSS-t: a képekre inline stílus kell, különben egy
    // nagy felbontású kép szétfeszíti a levelet mobilon.
    function withInlineImageStyles(source) {
        const wrap = document.createElement('div');
        wrap.innerHTML = source;
        wrap.querySelectorAll('img').forEach(function (img) {
            const style = img.getAttribute('style') || '';
            if (!/max-width/i.test(style)) {
                img.setAttribute('style', (style ? style.replace(/;?\s*$/, '; ') : '') + 'max-width:100%;height:auto;');
            }
        });
        return wrap.innerHTML;
    }

    function syncToHtml() {
        if (editor) html.value = withInlineImageStyles(editor.getContent());
    }

    function syncToVisual() {
        if (editor) editor.setContent(html.value || '');
    }

    // ---------- kész blokkok ----------

    function block(id) {
        const tpl = document.getElementById('block-' + id);
        return tpl ? tpl.innerHTML.trim() : '';
    }

    function ctaHtml(text, url, color) {
        return '<p style="text-align:center;margin:24px 0;">'
            + '<a href="' + escapeHtml(url) + '" style="display:inline-block;padding:12px 24px;background:'
            + escapeHtml(color || '#1a7f5a') + ';color:#ffffff;text-decoration:none;border-radius:6px;font-weight:bold;">'
            + escapeHtml(text) + '</a></p>';
    }

    // ---------- TinyMCE ----------

    tinymce.init({
        selector: '#mailVisual',
        base_url: '/lib/tinymce',
        language: 'hu_HU',
        height: 560,
        menubar: false,
        branding: false,
        promotion: false,
        plugins: 'advlist autolink lists link image charmap searchreplace visualblocks code fullscreen table wordcount quickbars preview help',
        toolbar: 'undo redo | blocks fontsize | bold italic underline strikethrough forecolor backcolor '
            + '| alignleft aligncenter alignright | bullist numlist | link mailcta image table hr '
            + '| mailtokens mailblocks | removeformat code preview fullscreen',
        // Több sorba tördel ahelyett, hogy a "…" mögé rejtené a gombokat — a Jelölő és a
        // Blokkok menü keskenyebb képernyőn is látszik.
        toolbar_mode: 'wrap',
        // A levélben csak a px-es méret értelmezhető megbízhatóan.
        font_size_formats: '10px 11px 12px 13px 14px 15px 16px 18px 20px 22px 24px 28px 32px 36px 48px',
        block_formats: 'Bekezdés=p; Címsor 1=h1; Címsor 2=h2; Címsor 3=h3',
        // A szerkesztőfelület a levél tipográfiáját mutatja, hogy ne érjen meglepetés küldéskor.
        content_style: 'body{font-family:Arial,Helvetica,sans-serif;font-size:15px;line-height:1.55;color:#222;margin:16px;}'
            + 'img{max-width:100%;height:auto;}table{border-collapse:collapse;}',
        // Képkezelés: fájlválasztó, fogd-és-vidd és vágólap is a saját feltöltő végpontunkra megy.
        automatic_uploads: true,
        paste_data_images: true,
        image_dimensions: false,
        image_description: false,
        file_picker_types: 'image',
        images_upload_handler: uploadImage,
        file_picker_callback: pickImage,
        // A link-ablak legördülőjében a partner saját oldalai jelennek meg.
        link_list: ownLinks,
        link_default_protocol: 'https',
        quickbars_insert_toolbar: false,
        quickbars_selection_toolbar: 'bold italic | link mailcta',
        setup: function (ed) {
            editor = ed;

            // Gomb (CTA) beszúrása saját ablakkal — a cél a partner oldalai közül is választható.
            ed.ui.registry.addButton('mailcta', {
                text: 'Gomb',
                tooltip: 'Gomb beszúrása linkkel',
                onAction: openCtaDialog
            });

            // Jelölők: a listából kiválasztva a kurzorhoz kerülnek.
            ed.ui.registry.addMenuButton('mailtokens', {
                text: 'Jelölő',
                tooltip: 'Behelyettesíthető jelölő beszúrása',
                fetch: function (callback) {
                    callback([...document.querySelectorAll('.mail-token')].map(function (el) {
                        return {
                            type: 'menuitem',
                            text: el.dataset.token,
                            onAction: function () { ed.insertContent(el.dataset.token); }
                        };
                    }));
                }
            });

            // Kész blokkok: gombok a saját oldalakra + gyakori levélelemek.
            ed.ui.registry.addMenuButton('mailblocks', {
                text: 'Blokkok',
                tooltip: 'Kész blokk beszúrása',
                fetch: function (callback) {
                    const items = ownLinks.map(function (link, i) {
                        const label = i === 0 ? 'Szállásaim megtekintése' : link.title.replace(' (nincs publikálva)', '');
                        return {
                            type: 'menuitem',
                            text: '🔘 ' + link.title,
                            onAction: function () { ed.insertContent(ctaHtml(label, link.value, '#1a7f5a')); }
                        };
                    });

                    items.push({ type: 'separator' });
                    items.push({
                        type: 'menuitem', text: 'Foglalás-adatok táblázat',
                        onAction: function () { ed.insertContent(block('details')); }
                    });
                    items.push({
                        type: 'menuitem', text: 'Elválasztó',
                        onAction: function () { ed.insertContent(block('divider')); }
                    });
                    items.push({
                        type: 'menuitem', text: 'Aláírás',
                        onAction: function () { ed.insertContent(block('signature')); }
                    });

                    callback(items);
                }
            });

            ed.on('init', function () {
                ed.setContent(html.value || '');
            });
        }
    });

    function openCtaDialog() {
        editor.windowManager.open({
            title: 'Gomb beszúrása',
            body: {
                type: 'panel',
                items: [
                    { type: 'input', name: 'text', label: 'Gomb felirata' },
                    {
                        type: 'listbox', name: 'target', label: 'Saját oldalaim',
                        items: [{ text: '— válassz, vagy írd be a címet lent —', value: '' }]
                            .concat(ownLinks.map(l => ({ text: l.title, value: l.value })))
                    },
                    { type: 'input', name: 'url', label: 'Cím (URL)' },
                    { type: 'colorinput', name: 'color', label: 'Gomb színe' }
                ]
            },
            initialData: {
                text: 'Szállásaim megtekintése',
                target: '',
                url: ownLinks.length ? ownLinks[0].value : 'https://',
                color: '#1a7f5a'
            },
            onChange: function (api, details) {
                // A legördülő kiválasztása kitölti az URL mezőt, ami utána kézzel is átírható.
                if (details.name !== 'target') return;
                const data = api.getData();
                if (data.target) api.setData({ url: data.target });
            },
            buttons: [
                { type: 'cancel', text: 'Mégse' },
                { type: 'submit', text: 'Beszúrás', primary: true }
            ],
            onSubmit: function (api) {
                const data = api.getData();
                const url = (data.url || '').trim();
                if (!url || url === 'https://') {
                    say('Adj meg egy címet a gombhoz (vagy válassz a saját oldalaid közül).', 'text-danger');
                    return;
                }
                editor.insertContent(ctaHtml((data.text || '').trim() || 'Kattints ide', url, data.color));
                api.close();
            }
        });
    }

    // ---------- képfeltöltés ----------

    // TinyMCE ezt hívja fogd-és-vidd, vágólapról beillesztés és a fájlválasztó esetén is.
    function uploadImage(blobInfo, progress) {
        return new Promise(function (resolve, reject) {
            const data = new FormData();
            data.append('file', blobInfo.blob(), blobInfo.filename());

            fetch(urls.upload, {
                method: 'POST',
                headers: { 'RequestVerificationToken': token },
                body: data
            })
                .then(r => r.json().then(json => ({ ok: r.ok, json: json })))
                .then(function (res) {
                    if (!res.ok) {
                        // remove: true → a sikertelenül feltöltött kép ne maradjon benne a levélben.
                        reject({ message: (res.json && res.json.error) || 'A kép feltöltése nem sikerült.', remove: true });
                        return;
                    }
                    if (progress) progress(100);
                    resolve(res.json.url);
                })
                .catch(function () {
                    reject({ message: 'A kép feltöltése nem sikerült.', remove: true });
                });
        });
    }

    // A "Kép" gomb tallózója: a kiválasztott fájlt a fenti feltöltő kezeli.
    function pickImage(callback) {
        const input = document.createElement('input');
        input.type = 'file';
        input.accept = 'image/*';
        input.addEventListener('change', function () {
            const file = input.files[0];
            if (!file) return;
            const reader = new FileReader();
            reader.onload = function () {
                const id = 'blobid' + Date.now();
                const cache = editor.editorUpload.blobCache;
                const blob = cache.create(id, file, reader.result.split(',')[1]);
                cache.add(blob);
                callback(blob.blobUri(), { title: file.name });
            };
            reader.readAsDataURL(file);
        });
        input.click();
    }

    // ---------- nézetváltás ----------

    function show(next) {
        if (mode === 'visual') syncToHtml();
        else if (mode === 'html') syncToVisual();

        mode = next;
        document.querySelectorAll('.mail-tabs button').forEach(b => b.classList.toggle('active', b.dataset.pane === next));
        document.querySelectorAll('.mail-pane').forEach(p => p.classList.toggle('active', p.dataset.pane === next));

        if (next === 'preview') loadPreview();
        else if (next === 'html') html.focus();
        else if (editor) editor.focus();
    }

    document.querySelectorAll('.mail-tabs button').forEach(b => {
        b.addEventListener('click', () => show(b.dataset.pane));
    });

    document.getElementById('mailForm').addEventListener('submit', function () {
        if (mode === 'visual') syncToHtml();
    });

    // ---------- jelölők a jobb oldali panelről ----------

    root.querySelectorAll('.mail-token').forEach(function (el) {
        el.addEventListener('mousedown', e => e.preventDefault());
        el.addEventListener('click', function () {
            const value = el.dataset.token;

            if (mode === 'html') {
                const start = html.selectionStart ?? html.value.length;
                const end = html.selectionEnd ?? start;
                html.value = html.value.slice(0, start) + value + html.value.slice(end);
                html.selectionStart = html.selectionEnd = start + value.length;
                html.focus();
            } else {
                if (mode === 'preview') show('visual');
                if (editor) {
                    editor.focus();
                    editor.insertContent(value);
                }
            }

            if (navigator.clipboard) navigator.clipboard.writeText(value).catch(() => { });
            say(value + ' beszúrva (és a vágólapra másolva).', 'text-success');
        });
    });

    // ---------- előnézet ----------

    function loadPreview() {
        if (mode !== 'preview') return;
        frame.srcdoc = '<p style="font:14px Arial;color:#888;padding:16px;">Előnézet betöltése…</p>';

        const form = new URLSearchParams();
        form.set('type', type);
        form.set('subject', subject.value);
        form.set('htmlBody', html.value);

        fetch(urls.preview, {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'RequestVerificationToken': token },
            body: form.toString()
        })
            .then(r => r.json())
            .then(function (res) {
                previewSubject.textContent = res.subject;
                // Az iframe elszigeteli a levelet az admin stílusaitól — így az látszik, amit
                // a levelezőprogram is mutatna.
                frame.srcdoc = '<!doctype html><html lang="hu"><head><meta charset="utf-8">'
                    + '<meta name="viewport" content="width=device-width,initial-scale=1">'
                    + '<style>body{margin:0;padding:20px;background:#fff;'
                    + 'font-family:Arial,Helvetica,sans-serif;font-size:15px;line-height:1.55;color:#222;}'
                    + 'img{max-width:100%}</style></head><body>' + res.html + '</body></html>';
            })
            .catch(function () {
                frame.srcdoc = '<p style="font:14px Arial;color:#b3212f;padding:16px;">Az előnézet betöltése nem sikerült.</p>';
            });
    }

    document.querySelectorAll('[data-viewport]').forEach(function (b) {
        b.addEventListener('click', function () {
            stage.classList.toggle('mobile', b.dataset.viewport === 'mobile');
            document.querySelectorAll('[data-viewport]').forEach(x => x.classList.toggle('on', x === b));
        });
    });

    // ---------- AI sablon-tervező ----------
    // A partner leírásából az AI tárgyat + HTML törzset készít (a szerver rögzíti a feladatát,
    // a színeket és a jelölőket). Az eredmény csak a szerkesztőbe kerül — mentés a szokásos gombbal.

    const aiCard = document.getElementById('aiMailCard');
    if (aiCard) {
        const aiUrls = { status: root.dataset.aiStatusUrl, generate: root.dataset.aiGenerateUrl };
        const aiDesc = document.getElementById('aiMailDesc');
        const aiRework = document.getElementById('aiMailRework');
        const aiBtn = document.getElementById('aiMailGenerate');
        const aiUndo = document.getElementById('aiMailUndo');
        const aiMsg = document.getElementById('aiMailMsg');
        const aiRemaining = document.getElementById('aiMailRemaining');
        let aiLimit = 0, aiLeft = 0, before = null;

        function aiSay(text, cls) {
            aiMsg.textContent = text;
            aiMsg.className = 'small mt-2 ' + (cls || '');
        }
        function setRemaining(n) {
            if (typeof n === 'number') aiLeft = n;
            aiRemaining.textContent = 'Ma még ' + aiLeft + '/' + aiLimit;
            aiBtn.disabled = aiLeft <= 0;
        }
        function applyContent(subj, body) {
            subject.value = subj;
            html.value = body;
            if (editor) editor.setContent(body);
            if (mode === 'preview') loadPreview();
        }

        fetch(aiUrls.status, { headers: { 'Accept': 'application/json' } })
            .then(r => r.json())
            .then(function (st) {
                if (!st.enabled) return;
                aiLimit = st.limit;
                aiCard.classList.remove('d-none');
                setRemaining(st.remaining);
                if (aiLeft <= 0) aiSay('Elérted a mai keretet — holnap újra generálhatsz.', 'text-muted');
            })
            .catch(() => { });

        aiBtn.addEventListener('click', function () {
            if (mode === 'visual') syncToHtml();
            if (!aiDesc.value.trim() && !aiRework.checked) {
                aiSay('Írd le, milyen legyen a levél.', 'text-danger');
                aiDesc.focus();
                return;
            }

            aiBtn.disabled = true;
            aiSay('Az AI dolgozik a levélen… (akár fél percig is tarthat)', 'text-muted');

            const form = new URLSearchParams();
            form.set('type', type);
            form.set('description', aiDesc.value);
            form.set('reworkCurrent', aiRework.checked ? 'true' : 'false');
            form.set('subject', subject.value);
            form.set('htmlBody', html.value);

            fetch(aiUrls.generate, {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'RequestVerificationToken': token },
                body: form.toString()
            })
                .then(r => r.json().then(json => ({ ok: r.ok, json: json })))
                .then(function (res) {
                    if (typeof res.json.remaining === 'number') setRemaining(res.json.remaining);
                    if (!res.ok) {
                        aiSay(res.json.error || 'A generálás nem sikerült.', 'text-danger');
                        return;
                    }
                    before = { subject: subject.value, html: html.value };
                    applyContent(res.json.subject, res.json.html);
                    aiUndo.classList.remove('d-none');
                    const warn = (res.json.warnings || []).join(' ');
                    aiSay('Kész! Nézd át az előnézetben, és ha tetszik, mentsd el.' + (warn ? ' ⚠️ ' + warn : ''),
                        warn ? 'text-warning-emphasis' : 'text-success');
                })
                .catch(function () {
                    aiBtn.disabled = aiLeft <= 0;
                    aiSay('A generálás nem sikerült (hálózati hiba).', 'text-danger');
                });
        });

        aiUndo.addEventListener('click', function () {
            if (!before) return;
            applyContent(before.subject, before.html);
            before = null;
            aiUndo.classList.add('d-none');
            aiSay('A generálás előtti tartalom visszaállítva.', 'text-muted');
        });
    }

    // ---------- teszt email ----------

    document.getElementById('mailTestBtn').addEventListener('click', function () {
        const btn = this;
        if (mode === 'visual') syncToHtml();

        btn.disabled = true;
        say('Teszt levél küldése…', 'text-muted');

        const form = new URLSearchParams();
        form.set('type', type);
        form.set('subject', subject.value);
        form.set('htmlBody', html.value);

        fetch(urls.test, {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'RequestVerificationToken': token },
            body: form.toString()
        })
            .then(r => r.json().then(json => ({ ok: r.ok, json: json })))
            .then(function (res) {
                btn.disabled = false;
                if (res.ok) say('Teszt levél elküldve ide: ' + res.json.to, 'text-success');
                else say((res.json && res.json.error) || 'A teszt levél küldése nem sikerült.', 'text-danger');
            })
            .catch(function () {
                btn.disabled = false;
                say('A teszt levél küldése nem sikerült.', 'text-danger');
            });
    });
})();
