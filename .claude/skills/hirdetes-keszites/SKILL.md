---
name: hirdetes-keszites
description: Szállástér hirdetések, reklámok és közösségi posztok készítése Facebookra, Instagramra, TikTokra (szöveg, horog, kép/videó-forgatókönyv, kampányterv, landing-egyeztetés) a Célpontcsere-módszer alapján. Használd, ha a felhasználó hirdetést, reklámot, posztot, kreatívot, reelt, TikTok-videót, kampányt vagy landing page-szöveget kér a Szállástérhez.
---

# Szállástér hirdetés- és posztkészítés (Célpontcsere-módszer)

Forrás: *2100Labs – A Célpontcsere-módszer* (Várhegyi Viktor, 2026), a Szállástérre alkalmazva.
A teljes, emberi olvasásra szánt útmutató: `reklam/HIRDETES-UTMUTATO.md`. A brand (színek, logó,
képsablonok, render): `reklam/README.md`. A kitöltendő brief: `reklam/FELADATLEIRAS.md`.
Részletes sablonok: `references/horgok-es-sablonok.md`.

## Az alapelv egy mondatban

**A hirdetés megállítja és odavezeti a megfelelő embert, a landing page meggyőzi, a regisztráció lezárja.**
Fizetett forgalom SOHA nem megy a kezdőlapra (`/`), hanem a hirdetési landingre:
`https://admin.szallaster.hu/foglalasi-oldal` (+ UTM). A hirdetés ígérete = a landing H1-e.

## Igazságforrás – csak ezeket állítsd

| Tény | Érték |
|---|---|
| Alap csomag | 0 Ft/hó, a megvalósult foglalások árbevételének 3%-a |
| Prémium | 9 990 Ft/hó, 1,5% jutalék (ellenőrizd: `Data/AppDbContext.cs` seed vagy DB) |
| Nincs | belépési díj, hűségidő, bankkártya a regisztrációhoz |
| Regisztráció | ~2 perc, Google-fiókkal is |
| Indulás | regisztrációtól a megosztható linkig „általában egy délután” |
| Funkciók | saját foglalható oldal + link, foglalási naptár jóváhagyással, szezonális/hétvégi/min. éj árazás, magyar ünnepnaptár, automatikus vendéglevelek, iCal-szinkron (Booking, Szállás.hu), bevétel/kihasználtság, IFA-kimutatás, több szállás egy fiókban, takarítói naptár |
| Vendég | regisztráció nélkül foglal |

**Tilos:** kitalált vélemény, ügyfélszám, „X szállásadó már velünk” szám, eredmény-%, hamis
szűkösség/visszaszámláló, „eredeti ár”. Ha egy állításhoz nincs valós adat, kérdezd meg a
felhasználót, vagy hagyd ki. Valós véleményt csak névvel, településsel, engedéllyel.

## Célcsoport és megszólítás

Szállásadók: apartman, faház, vendégház, nyaraló, panzió, kis szálloda tulajdonosai,
akik füzetből / Excelből / Messengerből kezelik a foglalásokat, vagy csak portálokon vannak fent.

Első sor = **Hol + kik + figyelem!** vagy **Kik, ha…** (a Meta AI ebből is céloz):
- „Balatoni apartmantulajdonosok, figyelem!”
- „Faházat adsz ki, és még füzetben vezeted a foglalásokat?”
- „Vendégházasok, akik Messengeren egyeztetnek minden árat:”

Meta-tilalom: ne állíts/sugallj személyes tulajdonságot (kor, egészség, anyagi helyzet, vallás…).
Szakma, hely, szállástípus rendben van. NE: „Nehezen jössz ki a pénzedből?”

## A munkafolyamat (mindig ebben a sorrendben)

1. **Brief** – töltsd ki (vagy kérd be) a `reklam/FELADATLEIRAS.md` kérdéseit: platform, cél,
   célcsoport-szelet, ajánlat, landing, keret. Ami hiányzik és nem triviális, kérdezd meg egyben.
2. **Vevői mondatok** – ha van valós alapanyag (vélemények, gyakori kérdések, panaszok a
   versenytársakra / portálokra), abból dolgozz, a vevő szavaival.
3. **Horgok tudatossági szintenként** – az 5 Schwartz-szintre szintenként ~5 horog
   (max. 12 szó), a sablonokból (`references/horgok-es-sablonok.md`). Válaszd ki a legerősebbeket.
4. **Kreatívmátrix** – kis keretnél (havi 300–500 e Ft alatt is) **6–8 valóban különböző**
   kreatív: más üzenet ÉS más kép/formátum. Ugyanaz a kép 4 színben = 1 kreatív.
5. **Kreatívok elkészítése** platformonként (lásd lent), mindegyikhez: elsődleges szöveg,
   címsor, leírás, CTA-gomb, kép/videó-leírás vagy HTML-forrás, alt szöveg, UTM-link.
6. **Üzenetegyezés ellenőrzése** – a landing H1-e / célcsoport-sávja ugyanazt mondja?
   Ha új ajánlat → új landing-változat (`Views/Home/FoglalasiOldal.cshtml` mintájára).
7. **Önellenőrzés** (lent), majd mentés a `reklam/` mappába.

## Az 5 tudatossági szint – Szállástér példákkal

| Szint | Mit tud a vevő | Mit mondj | Példa horog |
|---|---|---|---|
| 1 Tudatlan | nem tudja, hogy gondja van | érdekesség, sztori | „Hány foglalást veszítesz azzal, hogy este 10-kor válaszolsz?” |
| 2 Problématudatos | érzi a gondot | fájdalom, aztán kiút | „Tizedszer kérdezik ma Messengeren, hogy szabad-e augusztus 5-től?” |
| 3 Megoldástudatos | tudja, hogy van megoldás | miben más ez | „Foglalási oldal havidíj nélkül: csak foglalás után fizetsz.” |
| 4 Terméktudatos | ismer, de bizonytalan | bizonyíték, összevetés | „3% a foglalás után vs. havidíj üres hónapban is.” (valós vélemény, ha van) |
| 5 Teljesen tudatos | csak lökés kell | ajánlat, garancia | „0 Ft havidíj, bankkártya nélkül. Ma délután kész a foglalási linked.” |

Mind fusson egyszerre; a Meta dönti el, kinek melyiket mutatja.

## Kreatívszabályok

- **Az első mondat / első 3 másodperc dönt.** Ne a cégnévvel kezdj („A Szállástér…”), és ne „mi”-vel.
  A vevő helyzetével kezdj.
- **Ne nézzen ki hirdetésnek** – natív formátumok: Messenger-üzenet-képernyő, értesítés
  („🔔 Új foglalási kérés”), füzetlap kézzel áthúzva, telefonos jegyzet, keresés, komment,
  előtte–utána. Mintatörés: karika, áthúzás, váratlan szám. Egy kép = egy ígéret, telefonon is olvasható.
- **Legerősebb: valódi videó** telefonnal (szállásadó a saját szállásán, képernyőfelvétel a
  foglalásról). Stúdió nem kell.
- **Konkrét, nem általános:** „0 Ft havidíj”, „egy délután”, „3% csak foglalás után” – a
  „modern”, „megbízható”, „professzionális” szavak semmit nem mondanak.
- 4–6 pszichológiai elv elég egy hirdetésben (veszteségkerülés, társas bizonyíték, tekintély,
  kölcsönösség, kis igen, valódi szűkösség, horgony, ingyenes, „mert”, egység) – csak igazat.

## Platform-specifikáció

| Platform / hely | Méret | Megjegyzés |
|---|---|---|
| FB / IG hírfolyam | 1080×1350 (4:5) | elsődleges szöveg első 125 karaktere látszik; meglévő sablonok: `reklam/forras/poszt-*.html` |
| FB / IG Stories, Reels | 1080×1920 (9:16) | felső ~250 px és alsó ~350 px biztonsági sáv szöveg nélkül |
| TikTok | 1080×1920, 9–30 mp | horog az első 1–2 mp-ben szövegként is a képen; feliratozás kötelező (hang nélkül nézik); natív, telefonos stílus; a jobb oldali ikonsáv és az alsó ~400 px szabadon |
| Organikus FB-poszt | 1080×1350 | link az első kommentbe is; heti 1–2, kedd/csüt 19–21 óra |

Videó-forgatókönyv formátuma: `0–2 mp HOROG (képen szöveg + kimondva) → 2–8 mp FÁJDALOM/helyzet →
8–20 mp MEGOLDÁS (képernyőfelvétel) → utolsó 3–5 mp AJÁNLAT + CTA`. Minden jelenethez: kép, felirat, hang.

## Kampány-beállítási szabályok (ha a felhasználó kampányt is kér)

- Ne a „Kiemelés” gombbal. Hirdetéskezelő, **Potenciális ügyfelek** vagy **Értékesítés** cél
  (konverzió: regisztráció). Előbb mérés: Meta Pixel + Conversions API a regisztrációra, utána hirdetés.
- **Széles célzás**, a kreatív válogat. Ország: Magyarország; ne 15 érdeklődési kör.
- Keret szerint: 300–500 e Ft/hó → 1 kampány, 1 hirdetéscsoport, 6–8 élő kreatív, 2–3 új / 2 hét.
  500 e – 1,5 M → tesztkampány (20–30%) + Advantage+ (70–80%), 10–12 élő kreatív.
- Döntés előre rögzített cél-CPA (költség/regisztráció) alapján: 2× cél-CPA költés regisztráció
  nélkül → ki; van jel, kevés adat → 3–4 napig hozzá se nyúlj; cél alatt → marad / átkerül.
- Újracélzás külön kampányban (Advantage+ közönség nélkül): videónézők → bizonyíték; landing-látogatók
  regisztráció nélkül → ajánlat újra; regisztrált, de szállást nem vitt fel → segítség, GYIK.
- Heti 4 szám: CTR, landing-konverzió (látogató → regisztráció), gyakoriság, költség / aktív partner.
- Diagnózis: kevés kattintás → horog; sok kattintás, kevés regisztráció → landing / üzenetegyezés;
  sok regisztráció, kevés aktív partner → onboarding; jó szám, aztán zuhanás → kifáradt kreatív.

## UTM-sablon

`https://admin.szallaster.hu/foglalasi-oldal?utm_source={facebook|instagram|tiktok}&utm_medium={paid|organic}&utm_campaign={kampany-slug}&utm_content={kreativ-azonosito}`

## Kimenet és mentés

- Szöveg: `reklam/kampanyok/<ééééhhnn>-<kampany-slug>.md` – kreatívonként: azonosító, szint,
  platform, horog, elsődleges szöveg, címsor, leírás, CTA-gomb, vizuál/forgatókönyv, alt szöveg, UTM.
- Kép: új HTML a `reklam/forras/` mappában a meglévő `brand.css`-sel (színek: `#1f513f`, `#163b2e`,
  `#16241e`, arany `#c8a24b`; Segoe UI 800-as cím, egy rész aranyban; lábléc: logó + admin.szallaster.hu),
  majd render: `sh reklam/forras/render.sh` (9:16-hoz vedd fel a scriptbe 1080×1920-szal).
- Organikus posztok a `reklam/posztok.md` formátumát kövessék.

## Önellenőrzés átadás előtt (mind legyen igen)

1. Az első sor megszólítja a célcsoportot, és a vevő gondjáról szól, nem a Szállástérről.
2. Legalább 6 valóban különböző kreatív, több tudatossági szintre.
3. Minden állítás szerepel az igazságforrásban (vagy a felhasználó igazolta).
4. Nincs kitalált vélemény, szám, szűkösség; nincs Meta-tiltott személyes megszólítás.
5. A link a landingre visz UTM-mel, nem a kezdőlapra.
6. A landing H1 / célcsoport-sáv ugyanazt ígéri, mint a hirdetés.
7. Egy hirdetés = egy ígéret = egy CTA.
8. Méret, biztonsági sáv, felirat (videónál) rendben a platformhoz.
