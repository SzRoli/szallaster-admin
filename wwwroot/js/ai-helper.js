// AI súgó — a lebegő csevegő panel logikája (Views/Shared/_AiHelper.cshtml).
// A végpontok és az antiforgery token a panel data-* attribútumaiból jönnek.
(function () {
    const panel = document.getElementById('aiPanel');
    if (!panel) return;

    const urls = {
        status: panel.dataset.statusUrl,
        list: panel.dataset.listUrl,
        conversation: panel.dataset.conversationUrl,
        send: panel.dataset.sendUrl,
        del: panel.dataset.deleteUrl
    };
    const token = document.querySelector('#aiTokenForm input[name="__RequestVerificationToken"]').value;

    const body = document.getElementById('aiBody');
    const history = document.getElementById('aiHistory');
    const input = document.getElementById('aiInput');
    const sendBtn = document.getElementById('aiSend');
    const meta = document.getElementById('aiMeta');
    const titleEl = document.getElementById('aiTitle');

    let conversationId = null;
    let busy = false;
    let statusLoaded = false;

    // ---------- segédek ----------

    function esc(s) {
        return String(s).replace(/[&<>"']/g, c => ({
            '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
        })[c]);
    }

    // A modell markdown-szerűen válaszol; csak a biztonságos alapokat jelenítjük meg.
    function format(text) {
        const lines = esc(text).split('\n');
        let html = '';
        let inList = false;
        for (const raw of lines) {
            const line = raw.trim();
            const bullet = line.match(/^[-*•]\s+(.*)$/);
            if (bullet) {
                if (!inList) { html += '<ul>'; inList = true; }
                html += '<li>' + inline(bullet[1]) + '</li>';
                continue;
            }
            if (inList) { html += '</ul>'; inList = false; }
            if (line) html += '<p>' + inline(line) + '</p>';
        }
        if (inList) html += '</ul>';
        return html || '<p></p>';
    }

    function inline(s) {
        return s
            .replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>')
            .replace(/`([^`]+)`/g, '<code>$1</code>');
    }

    function addMessage(role, text) {
        const el = document.createElement('div');
        el.className = 'ai-msg ' + role;
        el.innerHTML = role === 'user' ? '<p>' + esc(text).replace(/\n/g, '<br/>') + '</p>' : format(text);
        body.appendChild(el);
        body.scrollTop = body.scrollHeight;
        return el;
    }

    function addTyping() {
        const el = document.createElement('div');
        el.className = 'ai-msg bot ai-typing';
        el.innerHTML = '<span></span><span></span><span></span>';
        body.appendChild(el);
        body.scrollTop = body.scrollHeight;
        return el;
    }

    function greeting() {
        body.innerHTML = '';
        const hint = document.createElement('div');
        hint.className = 'ai-hint';
        hint.innerHTML = 'Szia! Kérdezz bátran a rendszerről, vagy a saját adataidról — '
            + 'a válaszhoz csak a te szállásaidat nézem meg.';
        [
            'Hány szállásom van, és melyik hány szobás?',
            'Mennyi volt a bevételem az elmúlt 30 napban?',
            'Melyik szállásomat nézték a legtöbben az elmúlt héten?',
            'Hogyan tudok új szálláshelyet létrehozni?'
        ].forEach(function (sample) {
            const b = document.createElement('button');
            b.type = 'button';
            b.className = 'ai-sample';
            b.textContent = sample;
            b.onclick = function () { input.value = sample; input.focus(); };
            hint.appendChild(b);
        });
        body.appendChild(hint);
    }

    function setMeta(text) { meta.textContent = text; }

    // ---------- adatok ----------

    function loadStatus() {
        fetch(urls.status, { headers: { 'Accept': 'application/json' } })
            .then(r => r.json())
            .then(function (s) {
                statusLoaded = true;
                if (!s.enabled) {
                    setMeta('Az AI súgó jelenleg nincs bekapcsolva.');
                    input.disabled = true;
                    sendBtn.disabled = true;
                    return;
                }
                setMeta('Ma még ' + s.remaining + ' kérdést küldhetsz be (napi ' + s.limit + ').');
            })
            .catch(function () { setMeta(''); });
    }

    function newChat() {
        conversationId = null;
        titleEl.textContent = 'AI súgó';
        history.classList.remove('open');
        greeting();
        input.focus();
    }

    function openHistory() {
        history.classList.add('open');
        history.innerHTML = '<div class="ai-empty">Betöltés…</div>';

        fetch(urls.list, { headers: { 'Accept': 'application/json' } })
            .then(r => r.json())
            .then(function (items) {
                if (!items.length) {
                    history.innerHTML = '<div class="ai-empty">Még nincs korábbi csevegésed.</div>';
                    return;
                }
                history.innerHTML = '';
                items.forEach(function (item) {
                    const row = document.createElement('div');
                    row.className = 'ai-history-item';

                    const open = document.createElement('button');
                    open.type = 'button';
                    open.className = 'open-btn';
                    open.innerHTML = esc(item.title) + '<div class="when">'
                        + new Date(item.updatedAt).toLocaleString('hu-HU') + ' · '
                        + item.messageCount + ' üzenet</div>';
                    open.onclick = function () { openConversation(item.id); };

                    const del = document.createElement('button');
                    del.type = 'button';
                    del.className = 'del-btn';
                    del.title = 'Csevegés törlése';
                    del.textContent = '🗑';
                    del.onclick = function () { removeConversation(item.id, row); };

                    row.appendChild(open);
                    row.appendChild(del);
                    history.appendChild(row);
                });
            })
            .catch(function () {
                history.innerHTML = '<div class="ai-empty">Az előzmények betöltése nem sikerült.</div>';
            });
    }

    function openConversation(id) {
        fetch(urls.conversation + '?id=' + id, { headers: { 'Accept': 'application/json' } })
            .then(r => r.json())
            .then(function (c) {
                conversationId = c.id;
                titleEl.textContent = c.title;
                body.innerHTML = '';
                c.messages.forEach(function (m) { addMessage(m.role === 'user' ? 'user' : 'bot', m.content); });
                history.classList.remove('open');
                input.focus();
            })
            .catch(function () { history.innerHTML = '<div class="ai-empty">A csevegés megnyitása nem sikerült.</div>'; });
    }

    function removeConversation(id, row) {
        const form = new URLSearchParams();
        form.set('id', id);
        fetch(urls.del, {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'RequestVerificationToken': token },
            body: form.toString()
        }).then(function (r) {
            if (!r.ok) return;
            row.remove();
            if (conversationId === id) newChat();
            if (!history.querySelector('.ai-history-item')) {
                history.innerHTML = '<div class="ai-empty">Még nincs korábbi csevegésed.</div>';
            }
        });
    }

    function send() {
        const text = input.value.trim();
        if (!text || busy) return;

        busy = true;
        sendBtn.disabled = true;
        history.classList.remove('open');
        if (body.querySelector('.ai-hint')) body.innerHTML = '';
        addMessage('user', text);
        input.value = '';
        input.style.height = 'auto';
        const typing = addTyping();

        const form = new URLSearchParams();
        form.set('message', text);
        if (conversationId) form.set('conversationId', conversationId);

        fetch(urls.send, {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'RequestVerificationToken': token },
            body: form.toString()
        })
            .then(r => r.json().then(json => ({ ok: r.ok, json: json })))
            .then(function (res) {
                typing.remove();
                if (res.ok) {
                    conversationId = res.json.conversationId;
                    titleEl.textContent = res.json.title || 'AI súgó';
                    addMessage('bot', res.json.reply);
                    setMeta('Ma még ' + res.json.remaining + ' kérdést küldhetsz be.');
                } else {
                    addMessage('error', (res.json && res.json.error) || 'Nem sikerült választ kapni.');
                }
            })
            .catch(function () {
                typing.remove();
                addMessage('error', 'Hálózati hiba — próbáld újra.');
            })
            .finally(function () {
                busy = false;
                sendBtn.disabled = false;
                input.focus();
            });
    }

    // ---------- események ----------

    window.aiHelperToggle = function () {
        panel.classList.toggle('open');
        if (panel.classList.contains('open')) {
            if (!statusLoaded) loadStatus();
            if (!body.children.length) greeting();
            input.focus();
        }
    };

    document.getElementById('aiClose').onclick = function () { panel.classList.remove('open'); };
    document.getElementById('aiNew').onclick = newChat;
    document.getElementById('aiHistoryBtn').onclick = function () {
        if (history.classList.contains('open')) history.classList.remove('open');
        else openHistory();
    };
    sendBtn.onclick = send;

    input.addEventListener('keydown', function (e) {
        if (e.key === 'Enter' && !e.shiftKey) {
            e.preventDefault();
            send();
        }
    });

    // A beviteli mező a tartalommal együtt nő (a max-height a CSS-ben van).
    input.addEventListener('input', function () {
        input.style.height = 'auto';
        input.style.height = Math.min(input.scrollHeight, 120) + 'px';
    });
})();
