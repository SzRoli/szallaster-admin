# Szállástér – reklám és közösségi média

Brand és Facebook-anyagok a weboldal (`wwwroot/css/landing.css`) kinézete alapján.

## Mappák

| Mappa / fájl | Mi van benne |
|---|---|
| `kepek/` | **A kész, feltölthető képek** (PNG) + `logo.svg` |
| `posztok.md` | Az 5 poszt szövege, hashtagekkel, alt szöveggel, időzítési tippekkel |
| `HIRDETES-UTMUTATO.md` | **A hirdetési módszer** (Célpontcsere-módszer): landing, kreatívok, tesztelés, mérés |
| `FELADATLEIRAS.md` | **Brief-sablon** – ezt töltsd ki minden új hirdetés/poszt előtt (Claude: `hirdetes-keszites` skill) |
| `forras/` | A képek HTML-forrása – itt kell szerkeszteni, ha változtatnál |
| `forras/brand.css` | Közös színek, betűk és elemek (logó, címke, kártya, naptár, lábléc) |
| `forras/render.sh` | Újragenerálja a PNG-ket a HTML-ekből |

## Kész képek

| Fájl | Méret | Hova |
|---|---|---|
| `profilkep.png` | 1080×1080 | Facebook profilkép (a FB körre vágja – a logó középen van) |
| `boritokep.png` | 1640×924 | Facebook borítókép (asztali gépen a középső sáv látszik, mobilon a teljes kép – a tartalom a biztonságos zónában van) |
| `poszt-1…5-*.png` | 1080×1350 | Hírfolyam-posztok (4:5) |

## Hirdetési landing

Fizetett hirdetés (FB, IG, TikTok) mindig ide vigyen, ne a kezdőlapra: **`https://admin.szallaster.hu/foglalasi-oldal`** (+ UTM, lásd a skillt).

## Brand

**Név:** Szállástér · **Web:** admin.szallaster.hu
**Szlogen:** *Szálláskezelő és foglalási rendszer szállásadóknak*
**Hangnem:** tegező, barátságos, egyszerű; konkrét előnyök (0 Ft havidíj, nincs hűségidő, magyar nyelven), túlzások nélkül.

### Színek

| Szerep | Szín | Hex |
|---|---|---|
| Elsődleges zöld | mélyzöld | `#1f513f` |
| Sötét zöld | címek világos háttéren | `#163b2e` |
| Legmélyebb zöld | sötét hátterek | `#16241e` |
| Arany (kiemelő) | gombok, kiemelt szavak, logó | `#c8a24b` |
| Sötét arany | arany szöveg világos háttéren | `#96742a` |
| Világos arany | arany szöveg sötét háttéren | `#e6c97f` |
| Háttér | világos szürkészöld | `#f4f6f5` |
| Szöveg | | `#23312a` |
| Halvány szöveg | | `#6d7a73` |

**Hátterek:** sötét zöld átmenet arany fényfolttal (mint a weboldal hero része), vagy világos `#f4f6f5` fehér kártyákkal. Váltogasd a kettőt, hogy a hírfolyam változatos legyen.

### Betűtípus

Segoe UI (mint a weboldalon), vastag (800) címek, normál szövegtörzs. A cím egyik fontos része mindig **arany** kiemelést kap.

### Logó

Arany lekerekített négyzet, benne fehér vonalas házikó kéménnyel (`kepek/logo.svg`). Mellette a „Szállástér” felirat félkövér betűvel.
Változatok a `forras/` mappában: `logo-haz.svg` (csak fehér házikó), `logo-zold.svg` (zöld házikó, világos háttérre).

### Poszt-felépítés

1. Arany címke (pl. „INGYENES KEZDÉS”)
2. Nagy cím, egy része aranyban
3. 1–2 soros magyarázó szöveg
4. Vizuális elem (kártya, naptár, lépések)
5. Lábléc: logó + admin.szallaster.hu

## Új kép készítése / módosítás

1. Másold le egy meglévő `forras/poszt-*.html` fájlt, írd át a szöveget.
2. Futtasd: `sh reklam/forras/render.sh` (Git Bash; a Google Chrome-ot használja).
3. A kész PNG a `kepek/` mappába kerül.

Gyors előnézet: nyisd meg a HTML-t böngészőben.
