# Szállástér partner-adminisztráció — felhasználói kézikönyv

Ez a kézikönyv a szallaster.hu partnerfelületét (admin.szallaster.hu) írja le: mit hol találsz,
és lépésről lépésre hogyan végzed el a leggyakoribb feladatokat.

---

## 1. Alapfogalmak

| Fogalom | Mit jelent |
| --- | --- |
| **Partner** | Te, a bejelentkezett szállásadó (egy email cím = egy partnerfiók). |
| **Munkaterület** | Egy önálló „üzlet”: saját szállásokkal, foglalásokkal, oldalakkal és designnal. Egy fiókkal több munkaterületed is lehet, közöttük a bal felső legördülővel válthatsz. Az adatok NEM keverednek. |
| **Szálláshely** | A teljes ingatlan (apartman, faház, nyaraló, panzió, vendégház, apartmanház). Itt él a cím, a leírás, a képek, a check-in idők, a szolgáltatások, az árszabályok és az IFA. |
| **Szoba / egység** | A ténylegesen foglalható egység a szálláshely alatt. Apartman/faház/nyaraló esetén ez egyetlen egység; panzió/vendégház esetén több, külön foglalható szoba. |
| **Foglalási típus (ajánlat)** | Egy szobához tartozó árazott csomag (pl. reggelivel / anélkül, rugalmas / nem visszatéríthető). |
| **Vendéglink** | A publikus foglalási oldalad címe, amit a vendégeknek küldesz. Belépés nélkül foglalhatnak rajta. |
| **NTAK / vendéglátó egység** | A hivatalos, jogi adatok (hivatalos név, adószám, NTAK regisztrációs szám, típus, üzemeltető). Külön objektum, több szálláshelyhez is hozzárendelhető. |

---

## 2. Belépés, regisztráció, próbaidő

- **Regisztráció:** `/Account/Register` — email + jelszó, vagy „Belépés Google-fiókkal”.
- **Belépés:** `/Account/Login`. Kilépés: bal alsó sarok → **Kilépés**.
- Regisztráció után automatikusan létrejön az első munkaterületed.
- **Próbaidő:** a bal oldali menü alján látod, hány nap van hátra (`⏳ Próbaidő: N nap`).
  A próbaidő lejárta után csomagot kell választanod, különben a rendszer minden oldalról az
  Előfizetés oldalra terel.

---

## 3. A felület felépítése

Bal oldali menü (minden oldalról elérhető):

**Áttekintés**
- 📊 **Vezérlőpult** — `/Dashboard`

**Szállások**
- 🏢 **Szálláshelyek** — `/Properties`
- 🏛️ **Vendéglátó egységek** — `/HostUnits`
- 📅 **Naptár** — `/Calendar`
- 🔄 **Csatorna-szinkron** — `/Ical` (Booking.com / Szállás.hu naptár-összekötés)
- 🧹 **Takarítás** — `/Cleaning` (a takarító titkos naptár-linkje)
- 🧾 **IFA kimutatás** — `/Reports/Ifa`

**Megjelenés**
- 🎨 **Weboldalaim** — `/Dashboard/Pages`
- 🛠️ **Beállítások** — `/Settings`
- 💳 **Előfizetés** — `/Subscription`

Bal felül: a **munkaterület-váltó** legördülő (ha több munkaterületed van) és a ⚙️ ikon a
munkaterületek kezeléséhez (`/Workspaces`).

Jobb alsó sarok: lebegő **＋** gomb. Megnyitva két lehetőség:
- 💬 **AI súgó** — beépített chat (lásd 17. fejezet),
- 🐞 **Hibajelentés** — üzenet a support csapatnak.

---

## 4. Vezérlőpult (`/Dashboard`)

Itt látod egy helyen:
- a **vendéglinkedet** (📤 „Vendéglinked” doboz) és a **Másolás** gombot,
- a szállásaid, oldalaid, jóváhagyásra váró és közelgő foglalásaid számát,
- a bevételi és foglalási statisztikákat (időszak-választóval: hét / hónap / év),
- a legutóbbi függő és közelgő foglalások listáját.

**Vendéglink-azonosító beállítása:**
1. `/Dashboard` → a felső sávban a **vendéglink** mező (pl. `x-jakab`).
2. Írd be a kívánt azonosítót (csak ékezet nélküli kisbetű, szám, kötőjel), majd **Mentés**.
3. Ezután a foglalási oldalad címe: `szallaster.hu/x-jakab`.
   Ha nincs azonosító, a numerikus link él: `szallaster.hu/s/{munkaterület azonosító}/szallasok`.
4. Az azonosítót bármikor átírhatod, de nem ütközhet másik munkaterületével — ilyenkor hibaüzenetet kapsz.

A foglalások CSV-be exportálhatók a vezérlőpult statisztika-blokkjából (`/Dashboard/ExportBookings`).

---

## 5. Munkaterületek (`/Workspaces`)

- **Új munkaterület:** `/Workspaces` → név megadása → **✨ Új munkaterület létrehozása**.
- **Váltás:** bal felső legördülő, vagy `/Workspaces` → **Váltás erre**.
- **Átnevezés:** `/Workspaces` → **Átnevezés** → új név → **Mentés**.
- **Törlés:** `/Workspaces` → **Törlés**. A munkaterület minden adata (szállások, foglalások,
  oldalak) törlődik, ezért csak akkor tedd, ha biztos vagy benne. Az utolsó munkaterületed nem törölhető.

---

## 6. Vendéglátó egység (NTAK-adatok) rögzítése

A vendéglátó egység a hivatalos adatok gyűjtője. Érdemes előre felvenni, mert a
szálláshely-varázslóban már csak ki kell választanod.

**Új egység felvétele:**
1. Bal menü → **Vendéglátó egységek** (`/HostUnits`).
2. **+ Új vendéglátó egység**.
3. Töltsd ki a mezőket:
   - **Hivatalos név** (kötelező) — a működési engedély / cégjegyzék szerinti név,
   - **Adószám**,
   - **NTAK regisztrációs szám**,
   - **NTAK szálláshely-típus** (pl. magánszálláshely, egyéb szálláshely),
   - **NTAK kategória/minősítés**,
   - **Üzemeltető neve** (ha eltér a hivatalos névtől),
   - **Kapcsolattartó neve, email, telefon**,
   - **Bankszámlaszám**.
4. **Mentés**.

**NTAK-készenlét:** az egység akkor számít hiánytalannak, ha a *hivatalos név*, az *adószám*, az
*NTAK regisztrációs szám* és az *NTAK szálláshely-típus* is ki van töltve. A listában látod, melyik
egység hiányos, és azt is, hány szálláshely használja.

**Módosítás:** `/HostUnits` → **Szerkesztés**.
**Törlés:** `/HostUnits` → **Törlés** — csak akkor lehetséges, ha egyetlen szálláshely sem használja.

---

## 7. Szálláshely létrehozása (varázsló)

**Indítás:** Bal menü → **Szálláshelyek** (`/Properties`) → **+ Új szálláshely**.
A varázsló 14 lépésből áll, **automatikusan ment** minden lépésnél: bármikor kiléphetsz, és
később ugyanonnan folytathatod (a szálláshely kártyáján a **Folytatás/Szerkesztés** gombbal).

1. **🏷️ Típus** — Apartman, Faház, Nyaraló, Panzió, Vendégház vagy Apartmanház.
   Ez dönti el a további lépéseket: az apartman/faház/nyaraló *egyetlen* foglalható egység, a
   panzió/vendégház *több szobás*, az apartmanháznál belső helyiségeket is megadhatsz.
2. **📝 Alapadatok** — a szállás neve és rövid ajánló szövege (ez látszik a kereső kártyáin).
3. **📍 Cím** — kezdd el gépelni a címet, a Google keresője kitölti a mezőket; a térképen a tűvel
   pontosíthatod a helyet (ország, irányítószám, város, utca, házszám, GPS).
4. **🏛️ Vendéglátó** — válaszd ki a korábban felvett vendéglátó egységet, vagy itt is felvehetsz
   újat (adószám, NTAK szám, típus, üzemeltető, bankszámla).
5. **📖 Leírás** — részletes bemutatkozás és a vendégeknek szóló kapcsolattartási adatok.
6. **📸 Képek** — képfeltöltés, sorrendezés húzással, borítókép kijelölése.
7. **🚪 Szobák / helyiségek** — szobás típusnál itt veszed fel a foglalható szobákat
   (név, leírás, méret, darabszám, ágyak ágytípusonként, saját fürdő/WC, erkély, pótágy,
   kiságy, szoba-szintű felszereltség). Apartmanháznál a belső helyiségeket
   (hálószoba, nappali, fürdő, konyha, terasz…) adod meg.
8. **🍳 Étkezés** — reggeli / félpanzió / teljes ellátás. Az árazott étkezés **Ft/fő/éj** felárként
   adódik a szoba árához.
9. **✨ Szolgáltatás** — a teljes szálláshelyre vonatkozó szolgáltatások (parkoló, lift, kert,
   medence, akadálymentesítés…). A szoba-szintű felszereltséget a *Szobák* lépésben adod meg.
10. **📋 Feltételek** — lemondás, visszatérítés, fizetés (ingyenes lemondás, teljes/részleges
    visszatérítés, nem visszatéríthető, rugalmas átfoglalás, azonnali vagy helyszíni fizetés) és a
    házirend. Az **árazott** feltétel egyszeri felárként jelenik meg a vendégnek, az ár nélküli
    minden foglalásban benne van.
11. **🕑 Check-in** — mikortól meddig érkezhetnek, és meddig kell elhagyni a szállást.
12. **🧹 Takarítás** — hány percet blokkoljon a naptár két foglalás között.
13. **💰 Árak** — árszabályok és **idegenforgalmi adó (IFA)**.
    - Az **alap szabály** egész évben él, a **szezonális szabályok** hónap-tartományra szólnak
      (pl. 6–8. hónap).
    - Megadható hétköznapi, pénteki, szombati, vasárnapi és ünnepnapi ár, valamint minimum/maximum
      éjszakaszám és előfoglalási korlát.
    - Ütközésnél mindig a **legszűkebb (legszigorúbb)** szabály ára érvényesül.
    - Az IFA lehet Ft/fő/éj vagy a szállásdíj százaléka; megadható korhatáros mentesség.
14. **🎉 Összegzés** — nézd át az adatokat, majd **🎉 Szállás élesítése**. Élesítés után a szállás
    azonnal foglalható a vendégoldalon. Későbbi szerkesztésnél a gomb neve
    **💾 Módosítások véglegesítése**.

**Szálláshely szerkesztése:** `/Properties` → a kártyán **Szerkesztés** — a varázsló bármelyik
lépésére ugorhatsz.

**Szálláshely saját linkje:** `/Properties` → a kártyán az azonosító (slug) mező → **Mentés**.
Ezzel a szállás közvetlen címe `szallaster.hu/{vendéglink}/{szállás-azonosító}` lesz.

**Szálláshely törlése:** `/Properties` → **Törlés** (a hozzá tartozó szobák és adatok is törlődnek).

---

## 8. Szobák (`/Apartments`)

A szobás szálláshelyek foglalható egységeit itt is kezelheted a varázslón kívül:
- **Szerkesztés** — képek, ágyak, felszereltség, méret, leírás, foglalási típusok (ajánlatok),
  ár- és naptár-szabály hozzárendelése.
- **Naptár** — ugrás a szoba naptárára.
- **Törlés**.

Új szobát a szálláshely-varázsló **Szobák** lépésében veszel fel
(`/Properties` → Szerkesztés → 7. lépés).

---

## 9. Naptár és foglaláskezelés (`/Calendar`)

Felül választod ki a szobát/egységet és a hónapot.

**Jóváhagyásra váró foglalások:** a naptár felett listában jelennek meg.
- **Jóváhagyás:** a foglalás sorában **Jóváhagyás** — a vendég azonnal kap visszaigazoló emailt,
  a naptárban a napok foglalttá válnak, és a rendszer a takarítási időt is blokkolja.
- **Elutasítás:** **Elutasítás** → add meg az indoklást → küldés. Az indoklás bekerül a vendégnek
  kimenő emailbe.
- **Lemondás:** már jóváhagyott foglalásnál a foglalás megnyitása → **Lemondás**.

**Egy napra kattintva:**
- foglalt napnál a foglalás részleteit látod (vendég, létszám, ár, elérhetőségek),
- szabad napnál:
  - **💰 Egyedi ár beállítása erre a napra** — felülírja a szabály szerinti árat
    (később **Egyedi ár módosítása** / törlés),
  - **🔒 Nap zárolása** — kézi zárolás megjegyzéssel (karbantartás, saját használat),
  - zárolt napnál **🔓 Ez a nap legyen újra foglalható**.

Több napra szóló zárolást a naptár alatti **zárolás hozzáadása** űrlappal tehetsz fel
(kezdő és záró nap + megjegyzés).

---

## 10. Naptár-szabályok és árszabályok (`/Rules`)

> Ez az oldal **nincs benne a bal menüben**, mert a napi munkához nem kell: a szoba
> foglalhatósági beállításait a **Szobák → Szerkesztés** űrlapon adod meg, és a mentés
> minden szobához saját szabályt hoz létre. Az oldal a `/Rules/Availability` címen
> továbbra is elérhető, ha rá akarsz nézni a legenerált szabályokra.

Két fül van: **Naptár-szabályok** és **Árszabályok**.

**Naptár-szabály** (`/Rules/Availability` → **+ Új naptár-szabály**):
- név, egész évben nyitva vagy szezon (hónaptól hónapig), csak hétvégén,
- minimum/maximum éjszakaszám,
- check-in / check-out idő.

A **takarítás** beállítása NEM itt van, hanem a szálláshely varázslójának 🧹 Takarítás
lépésében (lásd a 12. fejezetet) — onnan érvényes a szálláshely minden egységére.

**Árszabály** (`/Rules/Prices` → **+ Új árszabály**):
- név (pl. „Főszezon”, „Alap árazás”),
- tételek hónap-tartományonként: fix ár vagy hétköznapi / hétvégi / ünnepnapi ár,
- ünnep körüli napok kiterjesztése.

A szabályokat a **Szobák** oldalon (`/Apartments` → Szerkesztés) rendeled a szállásokhoz.
A naptár napi árai ezekből, illetve a szálláshely árszabályaiból számolódnak — az egyedi napi ár
mindig mindent felülír.

---

## 11. Csatorna-szinkron iCal-lal (`/Ical`)

Itt kötöd össze a naptáradat a Booking.com-mal, a Szállás.hu-val (és bármely más iCal-t
támogató oldallal, pl. Airbnb), hogy ne legyen dupla foglalás. A rendszer **12 percenként
magától szinkronizál** — kézzel nem kell semmit indítani, de a jobb felső **🔄 Szinkronizálás
most** gombbal azonnal is lefuttathatod.

Két, egymástól független irány van:

**1. A mi naptárunk → a csatornák (export)**

Minden foglalható egységedhez tartozik egy kész link, pl.
`https://admin.szallaster.hu/ical/8f2c...e1.ics`. Ez magától létrejön: ha felveszel egy új
szobát, a link azonnal ott van mellette az oldalon — nem kell hozzá kérned vagy beállítanod
semmit. A **Másolás** gombbal viszed vágólapra, és beilleszted:
- Booking.com: Extranet → Naptár → Naptárak szinkronizálása → Naptár importálása,
- Szállás.hu: admin → naptár szinkronizálás → iCal import.

A link csak a **foglalt időszakokat** adja ki, vendégadatot nem tartalmaz. Foglaltnak számít
a jóváhagyott és a jóváhagyásra váró foglalás, a kézi zárolás és a más csatornáról importált
foglalás is — ezért terjed át egy Booking-foglalás a Szállás.hu-ra is (rajtunk keresztül).

Ha egy szobatípusból több szoba van (készlet), kifelé csak azok a napok mennek ki lezárásként,
amikor **mind foglalt**. Az iCal nem ismeri a darabszám fogalmát: ott egy esemény azt jelenti,
hogy „zárva”.

**2. A csatornák → a mi naptárunk (import)**

A csatorna is ad egy iCal címet (Booking.com: „Naptár exportálása”; Szállás.hu: iCal export
link). Ezt illeszted be az adott egységnél a **Csatorna** kiválasztása után. Egy egységhez
akárhány cím felvehető (Booking + Szállás.hu + Airbnb...).

Mentéskor a rendszer azonnal le is tölti a naptárat, és kiírja, hány foglalt időszakot kapott,
vagy ha nem sikerült, mi volt a hiba. Az onnan érkező foglalások a naptáradban 🔄 jellel
zárolásként jelennek meg (a megjegyzésben a csatorna nevével). Ezeket **nálunk nem lehet
feloldani**: amíg a foglalás a csatornán él, a következő szinkron visszahozná — a lemondást
ott kell elvégezni, utána nálunk is felszabadul.

A sorok gombjai:
- **Mentés** — a cím vagy a csatorna módosítása (új címnél a régi zárolások törlődnek),
- **Szünet / Indít** — a szinkron átmeneti felfüggesztése (a cím megmarad, a zárolások törlődnek),
- **Törlés** — a cím és a belőle származó zárolások eltávolítása.

Ha egy cím többször egymás után hibára fut, ritkábban (óránként) próbálkozunk vele — a hibaüzenet
a sor mellett látszik, így tudod, hogy le kell cserélni a linket.

---

## 12. Takarítás (`/Cleaning`)

A takarítódnak nem kell fiókot nyitnia nálad: minden foglalható egységedhez tartozik egy
**titkos link** (pl. `https://admin.szallaster.hu/takaritas/8f2c...e1`), amit egyszerűen
továbbküldesz neki. Azon **csak a takarítási időpontokat** látja — vendégnevet, telefonszámot,
árat nem.

**1. Beállítod, mikor legyen takarítás.** A takarítás a **szálláshelyen** él, a varázsló
**🧹 Takarítás** lépésében (`/Properties/Wizard/{id}?step=cleaning` — a Takarítás oldal
„Takarítás beállítása" gombja is ide visz). Egy helyen, a szálláshely minden egységére:
- **Takarítás hossza (perc)** — ennyi ideig tart egy takarítás (alap: 120 perc),
- **Mikor takarítson?** — a vendég **érkezése előtt** vagy a **távozása után**,
- **Eltolás (perc)** — érkezés előtti takarításnál ennyivel a check-in *előtt* fejeződik be,
  távozás utáninál ennyivel a check-out *után* kezdődik. 0 = pontosan a check-in / check-out
  időpontjához csatlakozik.
- **Takarító neve, telefonszáma, e-mail címe**,
- **Emlékeztető email ennyi perccel előtte** — alapból 120 perc (2 óra); 0 = ne menjen levél.

A mezők alatt élő szövegben látod, mi jön ki belőle, pl. *„A vendég érkezésének napján,
12:00–14:00 között takarítanak."* A horgonypont a varázsló **Check-in / Check-out** lépésében
megadott időpont.

Egyetlen dolog bírálható felül szobánként: a **takarítás hossza**, a Szobák → Szerkesztés
űrlap „Takarítás hossza (perc)" mezőjében (pl. egy nagyobb apartman tovább tart). Üresen
hagyva a szálláshely értéke érvényes.

**2. Elküldöd a linket.** Bal menü → **🧹 Takarítás**. Egységenként ott a link **Másolás**
gombbal, illetve — ha megadtad a takarító e-mail címét — egy **Küldés emailben** gombbal.
A **Megnyitás** gombbal te is megnézheted, pontosan mit lát a takarító.

**3. Emlékeztetőt is kap.** A takarítás kezdete előtt a beállított idővel (alapból 2 órával)
automatikusan levelet küldünk a varázslóban megadott **takarító e-mail címre**, benne az
időponttal, a szállás címével és ugyanezzel a naptár-linkkel. A levél szövege a
**Beállítások → Email sablonok → Takarítási emlékeztető** alatt szabható testre. Emlékeztető
csak akkor megy ki, ha van megadva takarító e-mail cím, és az „ennyi perccel előtte" érték nem 0.

**Mit lát a takarító?** A szállás nevét és címét, a következő két hét időpontjait kiemelve,
egy havi naptárat (lapozható), és a hónap összes időpontját listában. Minden sornál látszik a
vendégszám és az, hogy **aznap érkezik-e új vendég** (szoros fordulás — ott nincs csúszási
lehetőség). A telefonon is jól olvasható, bejelentkezés nélkül nyílik.

**Ha rossz kézbe került a link:** az **Új link generálása** gombbal új cím készül, és a régi
azonnal érvénytelen lesz. Utána küldd el az újat a takarítódnak.

A takarítási időpont a foglalás **jóváhagyásakor** rögzül (hossz, időzítés, eltolás), így a
beállítás későbbi módosítása nem írja át a már kiadott — és a takarítónak esetleg már
kiküldött — időpontokat. A partner naptárában (`/Calendar`) ugyanez a sáv jelenik meg a 🧹 jellel.

---

## 13. IFA kimutatás (`/Reports/Ifa`)

A jóváhagyott foglalásokra számolt idegenforgalmi adó havi bontásban, az **érkezés hónapja**
szerint. Fent válaszd ki az évet. A kimutatás a bevallás elkészítéséhez ad összesítést.

---

## 14. Saját weboldal létrehozása (`/Dashboard/Pages`)

A vendégeidnek saját, testreszabható oldalakat készíthetsz (kezdőlap, bemutatkozás, programok,
kapcsolat), kód nélkül, vizuális szerkesztővel.

**Új oldal:**
1. Bal menü → **Weboldalaim** (`/Dashboard/Pages`).
2. Írd be az oldal címét → **✨ Új oldal létrehozása**.
3. A rendszer létrehozza az oldalt, és rögtön megnyitja a szerkesztőt.

**A szerkesztőben** (`/Editor/Index/{id}`):
- bal oldalt a blokkok és beállítások panelje, jobbra az **élő előnézet**
  (Asztali / Tablet / Mobil nézet),
- **Mentés** — piszkozat mentése (automatikus mentés is van),
- **Publikálás** — az oldal élesítése; csak publikált oldal látszik a vendégeknek,
- **⧉ Preview másik ablakban** — előnézet másik monitoron, szinkronban,
- **🌐 Élő oldal** — a publikált változat megnyitása,
- **← Oldalaim** — vissza a listához.

**Linkek megosztása:** `/Dashboard/Pages` felül megtalálod a **foglalási oldalad** linkjét, alatta
pedig oldalanként a saját linket, **Másolás** gombbal. Az oldal címe:
`szallaster.hu/{vendéglink}/{oldal-azonosító}`.

**Oldal törlése:** `/Dashboard/Pages` → a sor végén **Törlés**.

> A design (téma, fejléc-menü, lábléc) munkaterületenként közös: az első oldal létrehozásakor jön
> létre, és minden további aloldal örökli.

---

## 15. Beállítások (`/Settings`)

**Vendégértékelések:**
- ki-/bekapcsolható, hogy a rendszer értékelést kérjen a vendégektől (a tartózkodás után
  automatikus emailben, egyedi linkkel),
- **értékelési szempontok** kezelése: név megadása → **Felvétel**; a meglévők aktiválhatók
  vagy törölhetők.

**Email sablonok** (`/Settings/Emails` — vagy `/Settings` → **Email sablonok szerkesztése**):
négy levéltípust szabhatsz testre:
1. **Foglalás beérkezett** — a vendég visszajelzést kap, hogy a foglalás jóváhagyásra vár,
2. **Foglalás jóváhagyva**,
3. **Foglalás elutasítva** (az indoklásoddal),
4. **Értékelés-kérés**.

**A sablon szerkesztése** (`/Settings/EmailEdit?type=…`): felül a **Tárgy** mező, alatta három fül
ugyanarra a tartalomra — a hármat bármikor váltogathatod, a tartalom együtt mozog:

1. **🎨 Vizuális** — teljes értékű szövegszerkesztő (TinyMCE) magyar felülettel. Eszköztár:
   visszavonás/újra, bekezdés-stílus (címsorok), **betűméret pixelben**, félkövér/dőlt/aláhúzott/
   áthúzott, betűszín és kiemelés, igazítás, felsorolás és számozott lista, link, gomb, kép,
   táblázat, elválasztó vonal, formázás törlése, forráskód, előnézet és teljes képernyő.
   - **Kép:** a **🖼** gombbal tallózol a gépedről, vagy egyszerűen **ráhúzod** a szerkesztőre,
     illetve **beilleszted a vágólapról** (jpg, png, webp, gif, max. 5 MB). A rendszer feltölti,
     és teljes URL-lel teszi a levélbe, hogy a címzettnél is látszódjon.
   - **Gomb:** a **Gomb** gombbal felirat, cél és szín megadásával szúrsz be gombot. A
     *Saját oldalaim* legördülőben ott a foglalási oldalad és minden elkészített oldalad.
   - **Link:** a lánc ikon; itt is választhatsz a saját oldalaid közül (a link-ablak
     „Hivatkozás listája" mezőjében).
   - **Jelölő** menü: a behelyettesíthető jelölők ({{vendegNev}}, {{apartman}}…) beszúrása.
   - **Blokkok** menü: kész elemek — **gombok a saját oldalaidra** (foglalási oldal, rólunk,
     kapcsolat…), foglalás-adatok táblázat, elválasztó, aláírás.

2. **&lt;/&gt; HTML** — a nyers HTML forrás közvetlen szerkesztése (a korábbi szerkesztő).
3. **👁 Előnézet** — a levél úgy, ahogy a vendég látná: minta-adatokkal behelyettesítve, a
   levelezőprogramhoz hasonló elszigetelt nézetben, **Asztali / Mobil** szélességváltóval.
   A behelyettesített tárgy is látszik.

**Jelölők beszúrása:** a jobb oldali listában kattints a jelölőre (pl. `{{vendegNev}}`) — a
kurzorhoz szúrjuk be, és a vágólapra is másoljuk. A jelölő mindkét szerkesztő-nézetben működik.

**✉️ Teszt email küldése:** a Mentés melletti gombbal a rendszer minta-adatokkal kitöltött
próbalevelet küld a **saját email címedre** (a tárgy elé `[TESZT]` kerül). Így éles foglalás
nélkül ellenőrizheted, hogyan fest a levél a valódi postafiókodban. A teszt levél nem menti a
sablont — a módosítást külön el kell mentened.

A **Visszaállítás** gomb visszatölti a beépített alapértelmezett szöveget. Ha nem szabod testre,
az alapértelmezett levél megy ki.

> Tipp: a levelezőprogramok nem támogatják a külső CSS-t, ezért a formázás közvetlenül az elemekre
> kerül (`style="…"`). A képeket teljes URL-lel hivatkozd, és tartsd a szélességet 600 px alatt.

---

## 16. Előfizetés (`/Subscription`)

Három csomag közül választhatsz:
- **Alap csomag** — ingyenes, magasabb (3%) jutalékkal a foglalások árbevételéből,
- **Prémium csomag** — havidíjas, alacsonyabb (1,5%) jutalékkal; havi, féléves vagy éves
  fizetéssel (hosszabb ciklus olcsóbb),
- **Egyedi ajánlat** — nagyobb szálláshelyeknek: **Ajánlatot kérek** → írd le az igényed → **Küldés**.

**Előfizetés indítása:** a Prémium csempén válaszd ki a ciklust (Havi / Féléves / Éves) →
**Előfizetek** → bankkártyás fizetés (Stripe).

**Ciklusváltás:** ugyanitt, a ciklus kiválasztása után **Váltás a kiválasztott ciklusra**.
Hosszabb ciklusra azonnal váltunk és a bennmaradt napokat jóváírjuk (csak a különbözetet fizeted);
rövidebb ciklus a mostani időszak végén lép életbe.

**Előfizetés lemondása:** a Prémium (vagy egyedi) csempén → **Előfizetés megszüntetése** →
a felugró ablakban válaszd ki a lemondás okát → **Előfizetés megszüntetése**.
A kifizetett időszak végéig minden marad, utána a rendszer az Alap csomagra vált.
Ha meggondolod magad, a figyelmeztető sávban a **Mégis maradok** gombbal visszavonhatod.

**Fiók törlése:** `/Subscription` alján **Felhasználó törlése** → indok kiválasztása →
**Fiók végleges lezárása**. A fiók azonnal lezárul, nem tudsz többé belépni, és a futó
előfizetésed is megszűnik.

---

## 17. AI súgó és hibajelentés

**AI súgó:** jobb alsó sarok **＋** → 💬. A panelben:
- **Küldés** (vagy Enter) — kérdés beküldése,
- **＋** — új csevegés indítása,
- **🕘** — korábbi csevegések: bármelyiket megnyithatod és folytathatod, vagy törölheted,
- **✕** — panel bezárása.

Az AI a kézikönyv alapján válaszol a „hogyan csináljam” kérdésekre, és a saját adataidból
(szállások, foglalások, bevételek, látogatottság, értékelések) is lekérdezhet bármit.
Csak **olvasni** tud, és kizárólag a te adataidat látja — módosítani semmit nem tud.
Naponta **50 kérdést** küldhetsz be; a panel alján mindig látod, mennyi maradt mára.

**Hibajelentés:** jobb alsó sarok **＋** → 🐞 → írd le, mit tapasztaltál → **Küldés**.
Az üzenet a support@szallaster.hu címre megy.

---

## 18. Gyakori kérdések

**Nem látszik a szállásom a vendégoldalon.**
Ellenőrizd, hogy a varázsló végigment-e (élesítetted-e a szállást a 14. lépésben), a szálláshely
aktív-e, és van-e hozzá árszabály. Beállított vendéglink nélkül csak a numerikus link él.

**A vendég nem tud foglalni egy napra.**
Nézd meg a naptárban, nincs-e zárolás vagy takarítási blokk azon a napon, és hogy a
naptár-szabály (szezon, hétvége, min/max éjszaka) engedi-e az adott dátumot.

**Nem érkezik meg a foglalási email a vendéghez.**
Ellenőrizd a foglalásnál megadott email címet, és hogy a sablon nem üres-e
(`/Settings/Emails`). Alapértelmezett sablonnal is kimegy a levél.

**Más adatokat látok, mint amire számítok.**
Valószínűleg másik munkaterületen vagy — válts a bal felső legördülővel.

**Rossz a vendéglinkem.**
`/Dashboard` → a vendéglink mezőbe írj új azonosítót → **Mentés**. Ha foglalt, más azonosítót kér a rendszer.
