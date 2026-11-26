# Hirdetési útmutató – a Célpontcsere-módszer a Szállástérre

A *2100Labs – A Célpontcsere-módszer* (Várhegyi Viktor, 2026) feldolgozása, a Szállástérre alkalmazva.
Gyakorlati brief: `FELADATLEIRAS.md` · Claude-skill: `.claude/skills/hirdetes-keszites/` · Brand: `README.md`.

## 1. A lényeg

> **Nem a hirdetés rossz, hanem az, ahová a látogatót küldöd.**

A fizetett látogató a kezdőlapon menüt, öt funkciót és sok gombot lát, keresgél, majd továbbáll.
Ezért kicseréljük a célpontot: a hirdetés egy **külön landing oldalra** visz, amely csak azért az
egy ajánlatért készült.

| Lánc | Feladat | Nálunk |
|---|---|---|
| 1. Hirdetés (FB/IG/TikTok) | megállítja a görgetést, odavezeti a jó embert | horog a szállásadó gondjáról |
| 2. Landing page | egy ajánlat, egy gomb, meggyőz | `admin.szallaster.hu/foglalasi-oldal` |
| 3. Lezárás | regisztráció → aktív partner | onboarding, segítség, emlékeztető levelek |

A kezdőlap (`/`) marad a keresőnek és annak, aki a nevünkre keres. **Fizetett forgalom csak a landingre.**

Az illusztratív matek a PDF-ből: 300 000 Ft, 2 000 látogató. Kezdőlapon ~2% konverzió = 40 érdeklődő;
landingen ~6,6% (Unbounce medián) = 132. Ugyanannyi pénzből több mint háromszor annyi.
A kerettel csak akkor emelünk, ha a „vödör” már nem lyukas.

## 2. A landing oldal (`/foglalasi-oldal`)

Kód: `Views/Home/FoglalasiOldal.cshtml`, stílus: `wwwroot/css/landing.css` (`.lp-*`), akció: `HomeController.FoglalasiOldal`.
Noindex (nincs a `PublicPages`-ben), menü nélkül, a logó nem link.

A 7 elem, ahogy megvalósítottuk:

1. **Címsor, amely folytatja a hirdetést** – „Saját, online foglalható szállásoldal egy délután alatt – 0 Ft havidíjjal”
2. **Konkrét eredmény** – link, amin a vendég maga látja a szabad napot és az árat
3. **Bizonyíték** – egyelőre a termék (telefon-mockup, előtte/utána). *Teendő: valós partner-vélemény (név, település, engedéllyel) a kijelölt helyre.*
4. **Egyetlen cselekvés** – „Elkészítem a foglalási oldalam” → regisztráció, 4× ismételve
5. **Kockázatcsökkentés** – 0 Ft havidíj, csak foglalás után 3%, bankkártya és hűségidő nélkül
6. **Rövid űrlap** – a regisztráció (Google-fiókkal egy kattintás)
7. **Gyors, mobilra építve** – képek nélküli, CSS-es vizuál

**Üzenetegyezés:** ha egy hirdetés mást ígér (pl. „iCal-szinkron a Bookinggal”), ahhoz külön landing-változat kell, ugyanazokkal a szavakkal.

## 3. Meta (Facebook/Instagram): az 5 pénzégető hiba

| # | Hiba | Helyette |
|---|---|---|
| 1 | „Kiemelés” gomb (lájkvadász) | Hirdetéskezelő, *Potenciális ügyfelek* / *Értékesítés* cél |
| 2 | Túl szűk célzás | Széles célzás – a kreatív válogat |
| 3 | Egyetlen kreatív hónapokig | 6–12 valóban különböző kreatív, tudatossági szintekre |
| 4 | Nincs horog (cégnévvel kezd) | Első sor: kinek szól + mi a gondja, első 3 másodperc |
| 5 | Vakrepülés (nincs mérés) | Előbb Pixel + Conversions API a regisztrációra, utána hirdetés |

**Ma a gép céloz:** a Meta AI-ja elolvassa a képet és a szöveget, és az alapján dönti el, kinek mutassa.
Ha a kreatív a Messengerben egyeztető faházasoknak szól, ők fognak reagálni.

## 4. Kreatívok

- **Célközönség-megszólítás:** „Hol + kik + figyelem!” – pl. „Balatoni apartmantulajdonosok, figyelem!”
  Szakma, hely rendben; kor, egészség, anyagi helyzet tilos.
- **4 kreatív szög:** fájdalom → megoldás → bizonyíték → ajánlat. Mind egyszerre fusson.
- **5 tudatossági szint** (Schwartz) és **10 horogsablon** – lásd `.claude/skills/hirdetes-keszites/references/horgok-es-sablonok.md`.
- **Ne nézzen ki hirdetésnek:** natív formátum (Messenger-képernyő, értesítés, füzetlap, keresés),
  mintatörés (karika, áthúzás), egy ígéret. Legerősebb a valódi, telefonnal felvett videó.
- **TikTok / Reels:** 9:16, horog az első 1–2 mp-ben a képen is, felirat kötelező, natív stílus.

**AI-kreatívgyár (13 kreatív egy délután):** valós vevői mondatok (TE) → szintenként 5 horog (AI) →
a legjobbak kiválasztása (TE) → különböző formátumok (TE + AI) → feltöltés tesztre.
Minta prompt: *„Eugene Schwartz modellje alapján írj 5 Facebook-horgot a PROBLÉMATUDATOS szintre.
Célcsoport: [szállástípus, hely, helyzet]. Itt van 20 valódi vevői mondat: […]. Csak az ő szavaikat használd. Egy horog legfeljebb 12 szó.”*

## 5. Tesztelés és döntés

| Havi keret | Felépítés | Élő kreatív | Új koncepció |
|---|---|---|---|
| 300–500 e Ft | 1 kampány, 1 hirdetéscsoport | 6–8 | 2–3 / 2 hét |
| 0,5–1,5 M Ft | teszt (20–30%) + Advantage+ (70–80%) | 10–12 | 3–5 / hét |

Előre rögzített cél-ár / regisztráció. **Ki:** 2× cél-ár elköltve regisztráció nélkül. **Hagyd:** van jel, kevés adat (3–4 nap).
**Marad / átkerül:** cél alatt hoz regisztrációt. Hétfő számok, kedd utánpótlás, folyamatos csere.

## 6. Pszichológia – csak igazat

Veszteségkerülés · társas bizonyíték · tekintély · kölcsönösség · kis igen · szűkösség (csak valós) ·
horgony · az ingyenes ereje („0 Ft”) · a „mert” szó · egység („szállásadóknak”). Egy hirdetésben 4–6 elég.
Kitalált vélemény, szám, visszaszámláló = megtévesztő reklám kockázata, és a Meta is letilthatja.

## 7. A rendszer a hirdetés után

- **Három hőfok:** hideg (horog a problémáról) → meleg (bizonyíték, újracélzás) → forró (ajánlat újra).
- **Újracélzás** külön kampányban, Advantage+ közönség nélkül: videónézők, landing-látogatók regisztráció nélkül, regisztrált de szállást fel nem vitt partnerek.
- **Felmelegítő levélsor** (regisztráció után): 0. nap segítség az első lépéshez · 1. nap tipp · 3. nap példa · 5. nap ellenvetések (idő, ár, „fent vagyok a Bookingon”) · 7. nap emlékeztető.
- **Heti 4 szám:** CTR · landing-konverzió · gyakoriság · költség / aktív partner.
- **Diagnózis:** kevés kattintás → horog · sok kattintás, kevés regisztráció → landing · sok regisztráció, kevés aktív partner → onboarding · zuhanás → kifáradt kreatív.

## 8. 30 napos terv

1. hét – mérés (Pixel + CAPI), ajánlat, landing kész ✔
2. hét – kampány 6–8 kreatívval, széles célzás, nem nyúlunk hozzá naponta
3. hét – felmelegítő levelek, újracélzás
4. hét – diagnózis, a nyertes marad, a gyenge megy; kiszámoljuk: mennyibe kerül egy aktív partner

## 9. Önellenőrzés (10 pont)

1. A hirdetés a landingre visz, nem a kezdőlapra · 2. Tudjuk a regisztráció árát · 3. Tudjuk az aktív partner árát ·
4. Pixel + CAPI bekötve · 5. ≥6 valóban különböző kreatív · 6. Az első sor a célcsoportot szólítja meg ·
7. A landing címsora = a hirdetés ígérete · 8. Rövid regisztráció · 9. Felmelegítés + újracélzás fut ·
10. Az új partnert gyorsan segítjük (onboarding).

8–10: jó úton · 5–7: havonta pénzt veszítünk · 0–4: előbb ezt kell megállítani.
