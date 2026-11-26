---
name: fb-marketing
description: Facebook posztokat (szöveg + kép a templates/Template.PNG stílusában) és igény szerint rövid, álló short videókat készít a Szállástér projekt alapján (színek, kinézet, funkciók), egy megadott ütemezés szerint (pl. "a következő hónapra minden szerdán", "holnap 10-re"), majd a Claude in Chrome bővítménnyel a Meta Business Suite-ban előre beütemezi őket a „Szállástér - Szállásadói rendszer” Facebook-oldalra (vagy kérésre csoportba), a short videókat zenével pedig a TikTok Studióban ütemezi (@szallaster.hu). Akkor használd, ha a felhasználó Facebook posztokat, oldal- vagy csoportbejegyzéseket, social media tartalmat, reklámot, reelt vagy short videót kér a Szállástérhez, vagy ha a /fb-marketing parancsot futtatja.
---

# Facebook posztok és short videók – Szállástér

Ez a skill a Szállástér (szállásadóknak szóló foglaláskezelő SaaS) promóciós tartalmait készíti el:
1. a projektből kiolvassa a márkát, a funkciókat és a friss újdonságokat,
2. egy ütemterv szerint egyedi posztokat ír, hozzájuk képet és igény szerint short videót renderel,
3. megmutatja egy előnézeti galériában,
4. jóváhagyás után a Claude in Chrome bővítménnyel, a Meta Business Suite-ban beütemezi őket a Szállástér Facebook-oldalára (`config.json` → `target`).

## 1. Paraméterek

A felhasználó szabad szöveggel és/vagy kapcsolókkal adja meg, mit szeretne. Mindkettőt értelmezd; ha a szöveg és a kapcsoló ütközik, a kapcsoló nyer.

| Kapcsoló | Jelentés | Alapértelmezés |
|---|---|---|
| `--period` | időszak: `next-month`, `next-week`, `2026-12`, vagy `2026-12-01..2026-12-31` | következő naptári hónap |
| `--days` | a hét napjai, amikor poszt megy: `sze`, `k,cs`, `h-p` stb. | `sze` |
| `--per-week` | ennyi poszt egy héten (ha nincs `--days`, egyenletesen szétosztva) | 1 |
| `--time` | közzététel időpontja (helyi idő, Europe/Budapest) | `10:00` |
| `--video` | `none` / `some` (kb. minden második poszt) / `all` | `none` (a felhasználó egyelőre csak képes posztokat kér) |
| `--format` | kép arány: `4:5` (1080×1350), `1:1` (1080×1080) | `4:5` |
| `--topics` | fókusz témák, vesszővel (pl. `ifa,naptar,weboldal`) | vegyes |
| `--tone` | hangnem: `barati`, `szakmai`, `humoros` | `barati` |
| `--publish` | `schedule` = beütemezés FB-n, `draft` = csak legyártja, `now` = azonnal kiposztolja | `schedule` |
| `--no-confirm` | nem kérdez rá a FB-re küldés előtt (csak ha a felhasználó kifejezetten így kéri) | ki |
| `--target` | `page` = a „Szállástér - Szállásadói rendszer” Facebook-oldal (Business Suite), `group` = Facebook-csoport | `page` (`config.json` → `target`) |
| `--group` | a Facebook-csoport URL-je, ha `--target group` (elmentődik a configba) | `config.json`-ból |

Példák:
- `/fb-marketing Generálj posztokat a következő hónapra, minden szerdán, és ütemezd be.`
- `/fb-marketing Holnap 10-re egy poszt az IFA kimutatásról.`
- `/fb-marketing --period 2026-12 --days sze,szo --topics ifa,karacsony`
- `/fb-marketing --period next-week --per-week 3 --publish draft`

Ha valami lényeges hiányzik és nem következik a szövegből sem, kérdezd meg egyszer, aztán mentsd el a `config.json`-ba. Ha a felhasználó nem mond helyet, **az oldalra** ütemezz (ne kérdezz rá külön). A „holnap”, „jövő szerda” stb. relatív dátumokat a mai dátumból számold.

## 2. Mappák és eszközök

- Skill mappa: `.claude/skills/fb-marketing/`
  - `config.json` – cél (`target`: page/group), oldal neve, Business Suite URL-ek, csoport URL, alapértelmezett időpont, hashtagek
  - `brand.md` – márka összefoglaló (színek, betűk, hangnem, tilos dolgok) – **mindig olvasd el**
  - `templates/ad.css` + `templates/ad-post.html` – **a hirdetéskép sablonja (ezt használd)**
  - `templates/brand.css` + `templates/video-reel.html` – csak videóhoz (ha `--video` nem `none`)
  - `tools/render.mjs` – renderelés (Playwright + ffmpeg-static)
  - `tools/gallery.mjs` – előnézeti galéria a `plan.json`-ból
- Kimenet: `.claude/marketing/<időszak>/` (gitignore-olt), pl. `.claude/marketing/2026-12/`
  - `plan.json` – az ütemterv és minden poszt állapota
  - `NN-YYYY-MM-DD-slug/` posztonként: `post.md`, `image.html`, `image.png`, (`video.html`, `video.mp4`)
  - `index.html` – előnézeti galéria
- Előzmények: `.claude/marketing/history.json` – minden valaha elkészült poszt címe, témája, horga, dátuma. **Olvasd el generálás előtt**, és ne ismételd a korábbi témákat/horgokat/címeket.

Első futáskor (ha nincs `tools/node_modules`):
```bash
cd .claude/skills/fb-marketing/tools && npm install && npx playwright install chromium
```

## 3. Munkafolyamat

### 3.0 Meglévő terv
Ha az adott időszakhoz már van `plan.json` (pl. korábban `--publish draft`-tal készült, és a felhasználó azóta átnézte/átírta), **ne generálj újra**: a meglévő `post.md`-ket, képeket, videókat használd, és ugorj a 3.8 (jóváhagyás) lépésre. Ha a felhasználó módosított egy `image.html`/`video.html`-t, rendereld újra azt az egyet. Új generálás csak akkor, ha kifejezetten kéri.

### 3.1 Dátumok
Számold ki a pontos közzétételi dátumokat (mai dátumtól, Europe/Budapest). Múltbeli időpontot ne ütemezz. Írd ki röviden a listát (pl. „dec. 2., 9., 16., 23., 30. – szerda 10:00”).

### 3.2 Márka és termék megismerése
Olvasd el ezeket (ne találj ki funkciót, csak ami a kódban tényleg létezik):
- `.claude/skills/fb-marketing/brand.md`
- `Views/Home/Index.cshtml`, `Views/Home/Funkciok.cshtml`, `Views/Home/Arak.cshtml` – üzenetek, funkciók, árazás
- `Services/PublicPages.cs` – márkanév, oldalcímek, meta leírások
- `wwwroot/css/landing.css` – színek, gombok, kártyák stílusa
- `Views/Admin/Changelog.cshtml` és `git log --since="60 days ago" --oneline` – friss újdonságok (ezekből lesznek a „Újdonság!” posztok)

**Valódi képernyőképek:** `wwwroot/images/sugo/*.webp` (56 db, a súgó képei, demó adatokkal). A képekhez ezeket használd, ne rajzolt mockupot. Nézd meg Read-del, mielőtt kiválasztod, és a poszt állításait vesd össze azzal, ami a képen és a kódban látszik (pl. az `emails.webp` mutatja, milyen levelek léteznek ténylegesen).
Fontosabb képek: `dashboard_1` (vezérlőpult, vendéglink, foglalások), `calendar_1` (naptár napi árakkal, jóváhagyás), `ical_1` (Booking.com/Szállás.hu szinkron), `editor.webp` (weboldal-szerkesztő), `emails.webp` (levélsablonok), `ifa.webp` (IFA kimutatás), `wiz-*` (szállás varázsló lépései), `cleaning_1`, `cleaner-view` (takarítás), `properties-tags`, `calendar-bulk`.
A nyilvános landing oldalról is készíthetsz képet: `node .claude/skills/fb-marketing/tools/render.mjs shot https://admin.szallaster.hu <kimenet.png> 1440 900` (élő oldalt, ne localhostot – ott a Maps kulcs nem működik).

### 3.3 Tartalomterv
Állíts össze egy változatos mixet (egymás után ne legyen két azonos típus):
**Minden poszt hirdetés:** azt mutatja meg, *milyen problémát old meg* a Szállástér és *mit kap* érte a szállásadó. Egy poszt = egy probléma → egy funkció. Témák (ne ismételd a `history.json`-ban lévőket):
- bemutatkozás / minden egy helyen (vezérlőpult)
- dupla foglalás → iCal szinkron (Booking.com, Szállás.hu)
- saját foglalási oldal → weboldal-szerkesztő + vendéglink
- kézi árazás → árszabályok, ünnepnapi felár, napi ár
- vendégkommunikáció → automatikus levelek
- IFA számolgatás → IFA kimutatás
- takarítás szervezése → takarítási tábla, takarítói emlékeztető
- telefonos foglalás → kézi foglalásrögzítés
- szálloda/panzió → szobaszámok, Szobatábla
- ingyenes kezdés → Alap csomag, 0 Ft havidíj
A szezonhoz illeszd a horgot (pl. december: szilveszteri árazás, ünnepi levelek, év végi IFA), de a poszt akkor is a funkcióról szóljon.

### 3.4 Szöveg
Szabályok (magyar nyelven):
Felépítés (hirdetés, nem blog):
1. **Probléma** – egy ismerős, konkrét helyzet 1–2 mondatban (ez látszik a „Továbbiak” előtt).
2. **Megoldás** – „A Szállástér …” + 3–4 konkrét előny `✓` jellel: mit csinál a rendszer, mit kap a szállásadó.
3. **Ár / kockázat** – röviden, ha illik: ingyenes Alap csomag, nincs havidíj, bankkártya nélkül.
4. **CTA** egy linkkel.
- 70–130 szó. Emoji legfeljebb 2: egy a probléma-bekezdés végén (pl. 📅), és 👉 a CTA előtt (`👉 Próbáld ki ingyen: https://admin.szallaster.hu`); a felsoroláshoz `✓` (nem ✅). Nincs „🎉🚀✨”, nincs túlzó jelző („forradalmi”, „tökéletes”).
- Tegeződés (mint a weboldalon).
- Egyetlen világos CTA a végén, linkkel. **A szállásadói oldalak az `https://admin.szallaster.hu` alatt vannak**: `/` (kezdőlap), `/funkciok`, `/arak`, `/Account/Register` (regisztráció). A `szallaster.hu` a vendégeknek szóló szálláskereső portál – szállásadói CTA-hoz ne azt linkeld (csak ha pl. a „a szállásod megjelenik a Szállástér.hu kereséseiben” üzenetről van szó).
- 2–4 hashtag a végén (`config.json` → `hashtags` + témához illő).
- **Tilos:** kitalált vélemény, ügyfél név, statisztika vagy szám („500 szállásadó használja”); versenytárs lejáratása; olyan funkció, ami nincs a kódban; valótlan ígéret.
- Konkrét, ellenőrizhető állítások (pl. „12 percenként szinkronizál”), ne általánosságok.

Mentsd `post.md`-be (csak a kész poszt szöveg, pontosan úgy, ahogy ki lesz posztolva).

### 3.5 Kép
Stílus: **a `templates/Template.PNG` referencia-kép** (ez a mérvadó, nézd meg Read-del) – sötét mélyzöld háttér (`#1c4434` → `#143226`), halvány ház-vonalrajz jobb alul, arany keretes címke-pill nagybetűvel, nagy fehér félkövér cím, a második sor arany, világos szürkészöld alcím, alatta két egymásra csúszó fehér UI-kártya (a valódi felület elemei a témához: naptár, foglaláslista, csatornák, levelek, IFA tábla…), alul vékony elválasztó vonal, bal oldalt arany logó + „Szállástér”, jobb oldalt arany `admin.szallaster.hu`. Segoe UI betű. **Tilos:** serif díszcím, ragyogó foltok, emoji-címkék, kitalált vendégnév/statisztika a kártyákon, olyan funkció a kártyán, ami nincs a kódban.
- **Állandó elemek (ezek adják a felismerhetőséget):** sötétzöld háttér, arany címke-pill (`.tag`), fehér cím + arany második sor (`h1` + `<em>`), alcím (`.sub`), lábléc logóval és `admin.szallaster.hu`-val (`.foot`). Ezeket mindig a `templates/ad.css` adja.
- **Az illusztráció posztonként EGYEDI legyen** (a felhasználó kifejezetten kérte: „ne legyen egy kaptafa, legyen kreatív”). Ne ismételd ugyanazt a két-kártyás elrendezést egymás után. Egy sorozaton belül minden poszt más vizuális ötletet kapjon, a témából kiindulva. Jóváhagyott minták (`.claude/marketing/2026-12/0N-*/image.html`):
  - telefon a foglalási oldallal + lebegő link-kártya (saját oldal)
  - napi árcédulák sávban, a kiemelt nap kiugrik, mellette „árcímke” (árazás)
  - éjszakai hangulat holddal, legyezőszerűen elcsúsztatott e-mail értesítések (levelek)
  - függőleges idővonal dátumokkal, vonalas seprű-ikon (takarítás)
  - függő karácsonyi gömbök és vonalas hópelyhek, középre zárt cím (ünnepi)
  - 6 funkciócsempe ikonokkal, körvonalas évszám a háttérben (általános)
  - óriási körvonalas évszám, tűzijáték-vonalak, ár-kártya (szilveszter)
  - a klasszikus két-kártyás elrendezés (`templates/ad-post.html`) is használható, de sorozatban legfeljebb egyszer.
  Az illusztráció vonalas (stroke) SVG vagy fehér UI-kártya legyen, arany/zöld színekkel; posztonként a saját `<style>` blokkban írd meg.
- Írás: indulhatsz a `templates/ad-post.html` vázából (head + ház-SVG + `.top` + `.foot`), a középső részt cseréld le az egyedi illusztrációra.
- Ha a cím 3 sorra törne, rövidítsd, vagy vedd kisebbre a `h1`-et (76–84px), és az illusztráció ne csússzon rá az alcímre (kb. 640px alatt kezdődjön).
- Ha a felhasználó képcserét kér már ütemezett posztokhoz, készíts összehasonlító oldalt (régi → új, mellette a poszt dátuma és állapota), nyisd meg, és csak jóváhagyás után cserélj.
- A klasszikus elrendezés mintája: `.claude/marketing/2026-12/00-2026-11-25-dupla-foglalas/image.html` (naptár kártya jobbra fent kb. `top:585px`, lista kártya balra lent kb. `top:910px`). Tanulságok:
  - a naptár celláiba ne írj apró címkét (nem fér el), helyette `.legend` jelmagyarázat;
  - a lenti kártya ne takarja a felső kártya jelmagyarázatát;
  - a kártyák alja ne érjen a lábléc vonaláig (≤ 1170px), legfeljebb 2–3 sor kártyánként;
  - a kártyákon ne legyen kitalált vendégnév vagy statisztika, csak semleges demó adat (pl. „2 éj · 2 fő”).
- A régi, világos (képernyőképes) sablon: `templates/ad-post-light.html` + `ad-light.css` – csak ha a felhasználó kéri.
- Renderelés:
```bash
node .claude/skills/fb-marketing/tools/render.mjs image <mappa>/image.html <mappa>/image.png 1080 1350
```
- Nézd meg a kapott PNG-t a Read eszközzel, és javíts, ha valami lóg, levágódik vagy rosszul olvasható.

### 3.6 Short videó (csak ha `--video` nem `none`, vagy TikTokra/Reelsre kér videót)
- Álló 1080×1920, 17–23 mp, hang nélkül is érthető (minden üzenet felirat).
- Stílus: `templates/video-dark.css` (a posztok sötétzöld/arany stílusa; felső márkasáv, haladásjelző, `.scene` jelenetek `--in/--out` időzítéssel, `.pop/.up/.fade` elemek `--d` késleltetéssel, `.notif` értesítés-kártya, `.cal` naptár, `.cta` záró jelenet). A régi `video-reel.html` csak kiindulási ötlet.
- Jóváhagyott minták: `.claude/marketing/tiktok-2026-11/*/video.html`. Típusok, amelyeket a felhasználó kért:
  - **bemutatkozó** (mi a Szállástér, kinek, mit tud, ingyenes; „így indulsz 3 lépésben”) – egy sorozat ezekkel kezdődjön;
  - **helyzetbemutató**: konkrét szituáció időbélyeggel (pl. „Péntek este, 21:40” → Booking foglalás; „Szombat reggel” → telefonos foglalás → „Két vendég, egy szoba”), majd „Szállástérrel” jelenet, ahol a felület elkerüli/megoldja a gondot;
  - **funkció** (pl. szilveszteri ár, saját foglalási oldal).
- TikTok biztonsági zóna: a szöveg ne menjen jobbra 170px-nél, alul 360px-nél közelebb a széléhez (a TikTok gombjai takarják).
- Ellenőrizd a kódban az állításokat; pl. a csatorna-szinkron 12 percenként fut → videóban „automatikusan, percek alatt” (a felhasználó így kérte), **ne** „percenként”.
- Ikonokhoz vonalas SVG-t használj, ne emojit.
- A teljes hossz másodpercben a `<body data-duration="18">` attribútumban legyen.
- **Zene:** minden videó alá saját generált, jogdíjmentes zene kerül (más-más variánssal):
```bash
python .claude/skills/fb-marketing/tools/music.py <mappa>/zene.wav <hossz_mp> <variáns 0-7>
tools/node_modules/ffmpeg-static/ffmpeg.exe -y -i <mappa>/video.mp4 -i <mappa>/zene.wav -map 0:v -map 1:a -c:v copy -c:a aac -b:a 160k -shortest <mappa>/tiktok.mp4
```
  A feltöltendő fájl a `tiktok.mp4` (hanggal). Mindegyikhez `caption.md` (leírás, 2 emoji max, 5 hashtag, a végén szóköz).
- Renderelés:
```bash
node .claude/skills/fb-marketing/tools/render.mjs video <mappa>/video.html <mappa>/video.mp4 1080 1920
```
- Ellenőrzés: készíts pár állóképet a videó HTML-ből adott időpontokban:
```bash
node .claude/skills/fb-marketing/tools/render.mjs frames <mappa>/video.html <mappa>/frames 1080 1920 1,5,10,16
```
és nézd meg őket Read-del.

### 3.7 plan.json és galéria
Írd meg a `plan.json`-t:
```json
{
  "period": "2026-12",
  "group": "https://www.facebook.com/groups/...",
  "posts": [
    { "id": "01-2026-12-02-dupla-foglalas", "date": "2026-12-02", "time": "10:00",
      "type": "funkcio", "title": "Dupla foglalás? Soha többé", "hook": "…",
      "text": "post.md", "image": "image.png",
      "status": "ready" }
  ]
}
```
`status`: `ready` → `scheduled` / `posted` / `failed` (+ `error` mező).

Galéria:
```bash
node .claude/skills/fb-marketing/tools/gallery.mjs .claude/marketing/<időszak>
start "" ".claude/marketing/<időszak>/index.html"
```

### 3.8 Jóváhagyás
Ha `--publish draft`: itt vége, foglald össze, hol vannak a fájlok.

Egyébként – hacsak nincs `--no-confirm` – kérdezz rá egyszer (AskUserQuestion), a dátumokkal és a céllal együtt: „Mehet mind a N poszt a Szállástér oldalra ütemezve (dátumok…)?” opciók: mehet mind / csak a kiválasztottak / még módosítanék. A Facebookra küldés nyilvános, nehezen visszavonható művelet, ezért ez a lépés fontos.

### 3.9 Beütemezés Facebookon (Claude in Chrome, Meta Business Suite)
Ez a bevált menet (2026-11-24-én így sikerült). Az elemeket mindig `find` / `read_page` alapján keresd; a Facebook felülete változik, a leírt gombnevek tájékoztatók.

1. Hívd meg a `claude-in-chrome` skillt, majd **egyetlen** ToolSearch-csel töltsd be: `tabs_context_mcp, tabs_create_mcp, tabs_close_mcp, navigate, computer, find, read_page, file_upload, javascript_tool, browser_batch`.
2. `tabs_context_mcp` (`createIfEmpty: true`), és az így kapott üres fülön dolgozz (vagy nyiss újat `tabs_create_mcp`-vel). Ha nincs bejelentkezve a Facebookba, állj meg és kérd meg a felhasználót, hogy lépjen be.
3. **Oldal (alapértelmezés, `target: page`):** `navigate` → `config.json` → `composerUrl` (`https://business.facebook.com/latest/composer`). Ellenőrizd, hogy a „Közzététel helye” mezőben a **„Szállástér - Szállásadói rendszer”** áll.
4. Posztonként, ebben a sorrendben:
   1. **Kép feltöltése.** A „Fénykép/videó feltöltése” gomb a rendszer natív fájlválasztóját nyitná meg (azt nem lehet kezelni, és az oldalon előre nincs `input[type=file]`). Ezért **a kattintás előtt** futtasd ezt `javascript_tool`-lal – a Facebook így a saját file-inputját a DOM-ba teszi ahelyett, hogy megnyitná:
      ```js
      if(!window.__clickPatched){const orig=HTMLInputElement.prototype.click;HTMLInputElement.prototype.click=function(){if(this.type==='file'){this.setAttribute('aria-label','claude-file-input');if(!this.isConnected){this.style.display='none';document.body.appendChild(this);}return;}return orig.call(this);};window.__clickPatched=true;} 'patched'
      ```
      Utána kattints a „Fénykép/videó feltöltése” gombra, `find`-dal keresd meg a `claude-file-input` nevű file-inputot, és `file_upload`-dal add át neki az `image.png` (vagy `video.mp4`) **abszolút** útvonalát. Ha több `claude-file-input` is van (az oldal nem töltődött újra), a legutolsó (legnagyobb ref-számú) kell. Várd meg, amíg a „Médiatartalom” alatt megjelenik a kép (1080 × 1350) és az előnézetben is látszik.
   2. **Szöveg.** Kattints a „Szöveg” mezőbe, és `computer` `type`-pal írd be a `post.md` teljes tartalmát, **a végére egy szóközzel** (így az utolsó hashtaget nem nyeli el a hashtag-javaslat). A sima sortörés itt jó, nem küldi el a posztot. Utána kattints egy üres helyre (pl. az előnézet melletti területre), hogy bezáródjon a javaslatlista.
   3. **Szöveg ellenőrzése.** A hashtag-javaslat elnyelheti az utolsó hashtaget. `javascript_tool`-lal olvasd ki a szerkesztő szövegét (`[...document.querySelectorAll('[contenteditable=true]')].map(e=>e.innerText)`), és vesd össze a `post.md`-vel. Ha hiányzik valami, kattints a szöveg végére és írd be újra. Ha csak egy hashtag veszett el és 2–4 így is maradt, hagyhatod, de **igazítsd a `post.md`-t** ahhoz, ami ténylegesen kimegy.
   4. **Időzítés.** `scroll_to` az „Időzítés” részhez, kapcsold be a „Dátum és időpont megadása” kapcsolót, és várj kb. 2 mp-et, amíg megjelenik a dátum- és az időmező.
      - Dátum: kattints a dátummezőbe, `ctrl+a`, írd be pl. `2026. 12. 09.`, majd a megnyíló naptárban kattints a kiemelt napra (`zoom`-mal nézd meg, hol van).
      - **Limit:** a Facebook csak kb. 4 hétre (kb. 29 napra) előre enged ütemezni; a későbbi napok szürkék a naptárban. Ezeket ne erőltesd: hagyd `ready` állapotban a `plan.json`-ban (`note` mezővel), és a végén mondd meg, melyik naptól ütemezhetők.
      - Idő: kattints az óra részre, írd be pl. `10`, kattints a perc részre, írd be `00`.
      - `zoom`-mal ellenőrizd, hogy a helyes dátum és idő látszik (pl. „2026. november 25. | 10:00”).
   5. **Véglegesítés.** Kattints a jobb alsó kék **„Időzítés”** gombra (`--publish now` esetén „Közzététel”). Siker esetén felugrik „A bejegyzésed időzítése megtörtént” ablak (fizetős kiemelést ajánl), vagy az „Újabb bejegyzés időzítésével…” ablak: mindkettőt **„Talán később”**-kel zárd be, a „Kiemelés” gombra soha ne kattints.
   6. Frissítsd a `plan.json`-ban a poszt `status`-át `scheduled`-re (`channel` mezővel). A következő posztnál kezdd újra a 3. lépéstől (új composer).
5. **Már ütemezett poszt módosítása (pl. képcsere):** Tervező (`calendarUrl`) → a hét/hónap léptetésével keresd meg a posztot → kattints rá → a felugró ablak jobb felső „…” gombja → **„Bejegyzés módosítása”** (a „Közzététel most” gombhoz ne nyúlj!). A szerkesztőben: file-input trükk, „Fénykép eltávolítása”, majd „Fénykép/videó feltöltése” és az új kép, végül ellenőrizd, hogy a dátum és az idő megmaradt (`javascript_tool`), és kattints az „Időzítés” gombra. Törölni csak akkor törölj, ha a felhasználó kifejezetten kéri.
6. **Ellenőrzés a végén:** `navigate` → `config.json` → `calendarUrl` (Tervező). Képernyőképpel nézd meg, hogy minden poszt a jó napon és időpontban látszik, majd zárd be a fület (`tabs_close_mcp`).
7. **Csoport (`--target group`):** a csoport URL-jét nyisd meg → „Írj valamit…” → szöveg, kép (ugyanazzal a file-input trükkel), majd a „Közzététel” melletti ütemezés (óra ikon). Ez csak csoport adminnak érhető el. Ha nincs ilyen opció, vagy a Chrome-ban az oldal profilja aktív (annak nincs csoportja), állj meg és szólj.
8. Ha 2–3 próbálkozás után sem megy egy lépés, állj meg, írd le, mi történt, és kérdezz. Ne posztolj ugyanazt kétszer: ha egy poszt `scheduled`/`posted`, hagyd ki; hiba után a `plan.json` alapján csak a hiányzókat csináld.
9. Ne kattints törlés gombokra, ne módosíts más bejegyzéseit, ne fogadj el fiók- vagy oldalbeállítás-változást. Ne kapcsold be a „Kiemelés”-t és az „Átalakítás hirdetési bejegyzéssé” kapcsolót, mert ezek fizetős hirdetést indítanak.

### 3.9b TikTok ütemezés (TikTok Studio, @szallaster.hu)
Alapértelmezés: heti 3 videó, **kedd, csütörtök, szombat 18:00** (Europe/Budapest). A TikTok csak **10 napra előre** enged ütemezni; a későbbieket `ready` állapotban hagyd, és mondd meg, mikortól mehetnek. Fiók: @szallaster.hu (profilkép és bemutatkozás: `.claude/marketing/tiktok-2026-11/profil/`; a bemutatkozás max. 80 karakter, az emoji 2-nek számít).
Videónként (bevált menet):
1. `navigate` → `https://www.tiktok.com/tiktokstudio/upload`; `find` „video file input” → `file_upload` a `tiktok.mp4` abszolút útvonalával; várj ~6 mp-et.
2. Felugró ablakok: az „automatikus tartalom-ellenőrzés bekapcsolása” ajánlatnál **Mégse** (fiókbeállítás, nem kérte), a tippeknél „Értem”.
3. Leírás: kattints a „Leírás” mezőbe, `ctrl+a`, `Delete`, majd `type` a `caption.md` szövegével (a végén szóköz), kattints üres helyre; `javascript_tool`-lal ellenőrizd a `[contenteditable=true]` szövegét.
4. Borító: „Borító szerkesztése” → az idővonalon húzd a kijelölőt a címes képkockára (~2–3 mp), „Mentés”. (Az első képkocka üres, ezért ez kötelező.)
5. „Ütemezés” rádiógomb → első alkalommal „Engedélyezed a videó mentését…?” → **Engedélyezés** (ez az ütemezés feltétele). Dátum: „Select date” → nap a naptárban. Idő: az óra oszlopot görgesd (6 kattintás ≈ 17-es sor), kattints a 18-ra, a perc oszlopot görgesd fel 00-ig; `zoom`-mal ellenőrizd.
6. „Több megjelenítése” → **„Közlés tartalmának a besorolása”** bekapcsolása → **„A saját márkád”** bejelölése (saját szolgáltatás népszerűsítése, a TikTok szabályai szerint kötelező jelölni). Az „MI által generált tartalom” címkét ne kapcsold be (programmal rajzolt animáció, nem MI-videó).
7. Az alsó „Ütemezés” gombra `find` ref alapján kattints (`scroll_to` után), majd a `tiktokstudio/content` listában ellenőrizd a dátumot (ha nem jelenik meg azonnal, töltsd újra).
Ha CAPTCHA/kirakós jön, állj meg, és kérd meg a felhasználót, hogy oldja meg.

### 3.10 Lezárás
- Frissítsd a `.claude/marketing/history.json`-t (id, date, type, title, hook, topics, status).
- Röviden foglald össze: hány poszt, mely napokra, melyikhez van videó, mi lett beütemezve, mi hiúsult meg és miért, hol vannak a fájlok.
- Mondd meg, hol lehet ellenőrizni: oldal esetén Meta Business Suite → **Tervező** (business.facebook.com/latest/content_calendar); csoport esetén Adminisztrálás → Ütemezett bejegyzések.
