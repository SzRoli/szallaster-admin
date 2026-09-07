// Közös admin JS.

// Élő ezres tagolás pénzösszeg-mezőkön: bármely <input class="money-input"> elemen
// működik, akár JS-ből utólag beszúrt elemeken is (eseménydelegálás a document-en).
// Beküldés előtt a szóközök eltávolítása, hogy a szerver sima számként kapja.
(function () {
    function digitsOnly(raw) { return String(raw || "").replace(/\D/g, ""); }
    function format(raw) {
        var digits = digitsOnly(raw);
        return digits ? Number(digits).toLocaleString("hu-HU") : "";
    }
    document.addEventListener("input", function (e) {
        var el = e.target;
        if (!el.classList || !el.classList.contains("money-input")) return;
        var before = el.value;
        var caret = el.selectionStart != null ? el.selectionStart : before.length;
        var digitsBeforeCaret = digitsOnly(before.slice(0, caret)).length;
        var formatted = format(before);
        el.value = formatted;
        var pos = formatted.length;
        if (digitsBeforeCaret === 0) pos = 0;
        else {
            var seen = 0;
            for (var i = 0; i < formatted.length; i++) {
                if (/\d/.test(formatted[i])) seen++;
                if (seen === digitsBeforeCaret) { pos = i + 1; break; }
            }
        }
        if (el.setSelectionRange) el.setSelectionRange(pos, pos);
    });
    document.addEventListener("DOMContentLoaded", function () {
        document.querySelectorAll("input.money-input").forEach(function (el) {
            el.value = format(el.value);
        });
    });
    document.addEventListener("submit", function (e) {
        var form = e.target;
        if (!form.querySelectorAll) return;
        form.querySelectorAll("input.money-input").forEach(function (el) {
            el.value = digitsOnly(el.value);
        });
    }, true);
})();

// Vágólapra másolás: minden [data-copy="#cél"] gomb a hivatkozott input értékét másolja.
document.addEventListener("click", function (e) {
    var btn = e.target.closest("[data-copy]");
    if (!btn) return;
    var input = document.querySelector(btn.getAttribute("data-copy"));
    if (!input) return;

    var done = function () {
        var old = btn.textContent;
        btn.textContent = "✓ Másolva!";
        btn.disabled = true;
        setTimeout(function () { btn.textContent = old; btn.disabled = false; }, 1600);
    };

    if (navigator.clipboard && navigator.clipboard.writeText) {
        navigator.clipboard.writeText(input.value).then(done, function () {
            input.select(); document.execCommand("copy"); done();
        });
    } else {
        input.select(); document.execCommand("copy"); done();
    }
});
