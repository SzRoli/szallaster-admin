using foglalas.Models;
using static foglalas.Models.ChangeKind;

namespace foglalas.Services;

/// <summary>
/// A projekt verziókövetése (changelog). EZ AZ IGAZSÁG FORRÁSA a verzióoldalhoz.
///
/// FONTOS – karbantartási szabály: MINDEN fejlesztésnél vegyél fel ide egy új
/// ReleaseNote-ot a pontos dátummal és a változásokkal (legfrissebb legelöl a listában
/// nem szükséges — a megjelenítés úgyis dátum/verzió szerint rendez). A verziószám
/// séma: v[major].[minor].[patch].
/// </summary>
public static class ChangeLog
{
    public const string CurrentVersion = "0.36.0";

    public static readonly IReadOnlyList<ReleaseNote> Releases = new List<ReleaseNote>
    {
        new("0.1.0", new DateOnly(2026, 7, 13), "Alaprendszer – adatbázis", new List<ChangeItem>
        {
            new(Added, "SQL Server adatbázis-kapcsolat és EF Core beállítása."),
            new(Added, "Adatmodell: Partner, Page (oldal JSON-modellként), LogEntry táblák."),
            new(Added, "EF Core migráció és induláskori automatikus séma-alkalmazás."),
        }),
        new("0.2.0", new DateOnly(2026, 7, 13), "Regisztráció és belépés", new List<ChangeItem>
        {
            new(Added, "Partner regisztráció és belépés (cookie alapú hitelesítés)."),
            new(Security, "Jelszavak PBKDF2 hash-eléssel tárolva (nincs nyílt jelszó)."),
            new(Security, "Egységes „hibás email vagy jelszó” üzenet (nem szivárogtat)."),
            new(Added, "Csak regisztrált partner léphet be."),
        }),
        new("0.3.0", new DateOnly(2026, 7, 13), "Központi naplózás", new List<ChangeItem>
        {
            new(Added, "Minden művelet (létrehozás, mentés, belépés, oldal-nyitás) naplózva a LogEntries táblába."),
            new(Added, "Globális hiba-middleware: minden kezeletlen kivétel részletes stack trace-szel naplózódik."),
            new(Added, "A napló rögzíti a partnert, időpontot, forrást, HTTP-útvonalat és IP-t."),
        }),
        new("0.4.0", new DateOnly(2026, 7, 13), "Partner dashboard", new List<ChangeItem>
        {
            new(Added, "Belépés utáni felület a partner saját oldalainak kezelésére."),
            new(Added, "Új oldal létrehozása, törlés, állapot (piszkozat/publikálva)."),
            new(Security, "Minden lekérdezés PartnerId-re szűr – más partner oldala nem érhető el."),
        }),
        new("0.5.0", new DateOnly(2026, 7, 13), "Vizuális szerkesztő (v1)", new List<ChangeItem>
        {
            new(Added, "Drag-and-drop jellegű szerkesztő: bal oldalt paraméterezés, jobb oldalt élő előnézet."),
            new(Added, "Widgetek: hero, szöveg (HTML), kép+szöveg, galéria, kiemelt CTA-sáv."),
            new(Added, "Univerzális menü-, szekció- és téma-szerkesztés (akárhány elem, átrendezés, láthatóság)."),
            new(Added, "Téma: színpaletta, egyéni színek, betűtípusok, lekerekítés, animációk."),
            new(Added, "Két-monitoros élő szinkron (BroadcastChannel) külön előnézet-ablakkal."),
            new(Added, "Automatikus mentés, kézi mentés és publikálás."),
            new(Added, "Publikus oldal kiszolgálása output cache-sel (/s/{partnerId}/{slug})."),
            new(Security, "Egyetlen szerver-oldali renderelő (PageHtmlBuilder) + modell-normalizálás mentéskor."),
        }),
        new("0.6.0", new DateOnly(2026, 7, 13), "Verziókövető admin oldal", new List<ChangeItem>
        {
            new(Added, "Admin-védett verziókövető (changelog) oldal timeline nézettel."),
            new(Added, "Admin mód: konfigurációból (Admin:Emails) vezérelt „Admin” szerep."),
            new(Added, "Minden jövőbeli fejlesztés ide kerül dátummal és verziószámmal."),
        }),
        new("0.7.0", new DateOnly(2026, 7, 14), "Apartman- és foglalási rendszer", new List<ChangeItem>
        {
            new(Added, "Apartman-törzs: típus, méret, szobaszám, pontos helyszín, leírások, képek, szolgáltatás-katalógus (Booking-szerű)."),
            new(Added, "Ágytípusok darabszámmal — a férőhely automatikusan kalkulálódik (saját ágytípus is felvehető, az oldal megjegyzi)."),
            new(Added, "Elnevezhető árszabályok: hónap-tartományra fix vagy hétköznap/hétvége/ünnepnap ár, ünnepnap ±N nap kiterjesztéssel (magyar ünnepnaptár)."),
            new(Added, "Elnevezhető naptár-szabályok: egész éves/szezonális/csak hétvégés kiadás, min/max éj, check-in/out, takarítási idő és takarító kontakt."),
            new(Added, "Naptár törzs: havi foglaltsági nézet (szabad/jóváhagyás alatt/foglalt/zárolt/nem kiadható), takarítási blokkok, kézi zárolás."),
            new(Added, "Publikus szállásoldal: szűrő (tól-ig, felnőtt/gyerek/szoba), lista árakkal, részletoldal képnézegetővel, Google Maps térképpel, szolgáltatásokkal és szabad helyekkel."),
            new(Added, "Foglalási folyamat: vendégadatok (kötelező mezőkkel), érkezési idősáv, házirend-elfogadás, összegzés; a foglalás „jóváhagyás alatt” státuszba kerül."),
            new(Added, "Partner jóváhagyás/elutasítás (indoklással) a naptárból; jóváhagyáskor takarítási blokk generálódik."),
            new(Added, "Email sablonok: visszaigazolás, sikeres foglalás, elutasítás — partnerenként szerkeszthető {{jelölőkkel}}, előnézettel, SMTP-küldéssel."),
            new(Added, "Értékelési rendszer: partner által ki/be kapcsolható, saját szempontokkal (1–10 pont) és görgethető komment-sávval."),
            new(Security, "Minden partner-művelet PartnerId-re szűr; a publikus foglalás ütközés- és szabály-ellenőrzéssel véd a dupla foglalás ellen."),
        }),
        new("0.8.0", new DateOnly(2026, 7, 14), "Szerkesztő: kész sablonok és link-választó", new List<ChangeItem>
        {
            new(Added, "Kész szekció-sablon galéria a szerkesztőben (hero, bemutatkozás, galéria, CTA, teljes kezdőlap) — behúzod, átírod, kész."),
            new(Added, "Link-választó: gombok és menüpontok linkje a saját oldalak közül választható, vagy külső URL (pl. YouTube) is megadható."),
            new(Added, "A szállás-foglalási oldal egy kattintással belinkelhető a menübe/gombokba."),
            new(Changed, "Szerkesztő megjelenés: hiányzó stílusok pótolva (paletta-chipek, sablon-chipek, drag & drop jelzők, rich text mező)."),
        }),
        new("0.9.0", new DateOnly(2026, 7, 15), "Modern felület, naptár 2.0 és kezdőoldal", new List<ChangeItem>
        {
            new(Added, "Új vezérlőpult: üdvözlő sáv, statisztikák, első lépések, függő/közelgő foglalások és funkció-áttekintő kártyák."),
            new(Added, "Naptár 2.0: modern rács napi árakkal; bármely napra kattintva oldalpanel — foglalásnál vendégadatok, ár, megjegyzés és jóváhagyás/elutasítás/törlés."),
            new(Added, "Napi egyedi ár: a naptárból bármelyik nap ára felülírható (erősebb az árszabálynál), és egy kattintással vissza is állítható."),
            new(Added, "Egy napos zárolás/feloldás a naptárból — hosszabb zárolás közepén feloldott nap esetén a zárolás automatikusan kettéválik."),
            new(Added, "Megosztható vendéglink a vezérlőpulton és a Weboldalaim oldalon: a vendég belépés nélkül nézelődik és foglal."),
            new(Added, "Új kezdő (marketing) oldal animációkkal: bemutatja a szálláskezelést, foglalásokat, takarítás-szervezést, árazást és a weboldal-készítőt."),
            new(Changed, "Belépés és regisztráció: modern, kétpaneles dizájn az admin felülettel összhangban."),
            new(Changed, "Partner-oldalak egységes modern megjelenése: oldal-fejlécek, üres állapotok, fül-váltók (Apartmanok, Szabályok, Beállítások, Email sablonok)."),
            new(Changed, "Felszereltség piktogramok nélkül: a partner-szerkesztőben és a vendégoldalon is egyszerű lista."),
            new(Fixed, "A weboldal-menü „Foglalás” pontja eddig üres #horgonyra mutatott — mostantól az új oldalak alapból a foglalási oldalra linkelnek, a meglévő oldal linkje javítva."),
            new(Fixed, "Vezérlőpult betöltési hiba javítva (hiányzó nézet), a Weboldalaim külön oldalra került."),
        }),
        new("0.10.0", new DateOnly(2026, 7, 15), "Apartman–szoba hierarchia és Booking-stílusú vendégoldalak", new List<ChangeItem>
        {
            new(Added, "Apartman–szoba hierarchia: akárhány apartman, mindegyikhez akárhány szoba. A vendég apartmant választ, majd szobát — egyetlen apartmannál rögtön a szobák jönnek be."),
            new(Added, "Új admin Apartmanok oldal: cím, leírás, szobák hozzárendelése/leválasztása; a szoba szerkesztőjében apartman-választó."),
            new(Added, "Booking-stílusú apartman-kártyák a vendégoldalon: kép, név, cím, értékelés-jelvény szöveges minősítéssel és darabszámmal."),
            new(Added, "Apartman részletoldal: mozaik-galéria (1 nagy + oldalsó + alsó képek, „Még N kép”), teljes képernyős képnézegető lapozóval, értékelés-panel, térkép."),
            new(Added, "Szolgáltatások teljes szélességben, fekete-fehér piktogramokkal (a rosszul illeszkedő ikonok kicserélve: mikró, vasaló, mosógép)."),
            new(Added, "Szabad helyek szobatáblázat: szoba adatokkal és ágyakkal, vendégszám-ikonok, időszaki ár, Lefoglalom gomb."),
            new(Added, "Vendégértékelések blokk: nagy átlag-jelvény, értékelésszám és szempontonkénti pontszámok sávokkal."),
            new(Added, "Kétholnapos dátumválasztó: 1. kattintás érkezés, 2. távozás, színes tartomány-kirajzolás, napi árak a cellákban, múltbeli nap nem választható, a távozás nem lehet az érkezés előtt."),
            new(Added, "A foglalási oldalak a partner weboldalának fejlécét, menüjét, színeit, betűtípusát és láblécét öröklik — a vendég a menüből navigálhat az oldalak között."),
            new(Fixed, "Árszabály: a szűkebb hónap-tartomány (pl. nyári tétel) mostantól felülírja az egész éves alapárat."),
        }),
        new("0.11.0", new DateOnly(2026, 7, 16), "Szálláshely-varázsló (Booking-szintű admin)", new List<ChangeItem>
        {
            new(Added, "15 lépéses szálláshely-varázsló: típus, alapadatok, cím+GPS, vendéglátó egység, leírás, képek, szobák/helyiségek, ágyak, étkezés, szolgáltatások, feltételek, check-in/out, takarítás, árak, összegzés — progress bárral, élő előnézettel és automatikus mentéssel."),
            new(Added, "A szállástípus vezérli a folyamatot: Apartman (egy egység), Apartmanház (egy egység + bemutatható helyiségek típussal, alapterülettel, ágyakkal, képekkel), Vendégház és Panzió (külön foglalható szobák)."),
            new(Added, "Vendéglátó egység külön objektumként: hivatalos név, adószám, NTAK regisztráció, üzemeltető, bankszámla, kapcsolattartó — NTAK állapot-panellel az összegzésben."),
            new(Added, "Új időszakos árszabályok: dátumtartomány, min/max éj, min/max előfoglalás, aktív/inaktív, és külön ár hétköznapra, péntekre, szombatra, vasárnapra, ünnepnapra, ünnep előtti és utáni napra (hivatalos magyar ünnepnaptárból). Árszabály nélküli időszak nem foglalható — a naptári nyitvatartást is az árszabály adja."),
            new(Added, "Idegenforgalmi adó (IFA): Ft/fő/éj vagy százalékos mód, érvényesség, mentességi korhatár és okok; foglaláskor automatikus számítás, külön sor a foglalás részleteiben, havi/éves IFA kimutatás oldal."),
            new(Added, "Tételes árbontás a foglalási összegzőben: „2 hétköznap × 10 000 Ft” stílusban, szállásdíj + IFA + fizetendő végösszeg; a bontás pillanatképe a foglalásra is elmentődik."),
            new(Added, "Képkezelés a varázslóban: drag & drop feltöltés és átrendezés, borítókép-kijelölés; a szobáknak és az Apartmanház helyiségeinek saját galéria."),
            new(Added, "Szobánként megadható: saját fürdőszoba/WC/erkély, szobaméret, készlet, kiságy darabszám, pótágy, ágyak (a férőhely automatikusan számolódik), szoba-felszereltség."),
            new(Added, "Étkezési lehetőségek (több is): reggeli, félpanzió, teljes ellátás, All Inclusive. Foglalási feltételek: ingyenes lemondás, teljes/részleges visszatérítés, nem visszatéríthető, rugalmas átfoglalás, azonnali/helyszíni fizetés."),
            new(Added, "Kategorizált szolgáltatás-katalógus (Általános, Fürdőszoba, Konyha, Szórakozás, Kültér, Gyermekek, Akadálymentesség) 39 elemmel; új ágytípusok: queen, king, kihúzható kanapé."),
            new(Added, "Booking.com szinkron előkészítése: Property/Room/Rate Plan/Channel ID tárolás, szinkron-kapcsoló; a foglalások forrás-mezőt kaptak (saját, kézi, Booking, Airbnb) a naptár színezéséhez."),
            new(Changed, "A Szálláshelyek oldal a varázslóra épül: állapot-jelvény (élő / kitöltés alatt), kitöltési haladás, folytatás gomb; minden korábbi önálló egység automatikusan szálláshely alá került."),
            new(Changed, "A foglalási motor egységesen az új időszakos árszabályokból áraz (napi egyedi ár > időszakos szabály > örökölt havi szabály), és betartja a min/max éjszaka és előfoglalási korlátokat."),
            new(Fixed, "A foglalási űrlap nem nyílt meg, ha a szálláshoz házirend tartozott — a házirend-elfogadást mostantól csak beküldéskor ellenőrizzük."),
        }),
        new("0.12.0", new DateOnly(2026, 7, 17), "Varázsló 2.0 + étkezés/feltétel kombós szobatáblázat", new List<ChangeItem>
        {
            new(Changed, "Árszabályok mostantól hónap-alapúak: az alap szabály egész évben él, a szezonális szabályok hónap-tartományra (pl. júniustól augusztusig) szólnak és minden évben ismétlődnek. Mindig a legszűkebb (legszigorúbb) szabály ára érvényesül; azonos szűkösségnél a magasabb ár nyer. A meglévő dátum-tartományos szabályok automatikusan átkonvertálódtak."),
            new(Added, "Étkezés-árak: a partner minden étkezéshez (reggeli, félpanzió, teljes ellátás) külön Ft/fő/éj felárat adhat meg — a felár a szoba árához adódik hozzá a vendégoldali kalkulációban."),
            new(Added, "Feltétel-felárak: minden foglalási feltételhez (pl. ingyenes lemondás, teljes visszatérítés) külön Ft/fő/éj ár adható. Ár nélküli feltétel minden foglalásban ingyen benne van; az árazottból a vendégoldalon „vele / nélküle” kombinációk generálódnak."),
            new(Added, "Booking-stílusú szobatáblázat a vendégoldalon (szoba.PNG minta): a szoba egyszer jelenik meg a fontos adataival, azon belül soronként az étkezés × feltétel kombók, mindegyik automatikusan kalkulált árral; a vendég-ikonok a kért létszám és a férőhely kisebbikét mutatják; a kiválasztott kombó felára a foglalás árába beszámít, a címkéje a foglalásra mentődik."),
            new(Added, "Vendéglátó egységek külön admin oldalon (🏛️ Vendéglátó egységek): előre felvehetők, a varázslóban már csak kiválasztod és szükség esetén felülírod — NTAK-készültség jelvénnyel, használat-számlálóval."),
            new(Changed, "Szolgáltatások szétválasztva: a szoba-szintűek (TV, klíma, kávéfőző, fürdőszoba-felszerelés...) a Szobák lépésben a szobakártyán, a szálláshely-szintűek (parkoló, lift, kert, akadálymentesítés...) a Szolgáltatások lépésben választhatók."),
            new(Changed, "A varázsló 14 lépésre rövidült: a külön Ágyak lépés megszűnt (az ágyak a Szobák lépésben adhatók meg, egy-egységes szállásnál is), a „Teljes férőhely” összesítő kikerült."),
            new(Changed, "A cím lépésből kikerültek a GPS koordináták — a térkép-pozíciót a cím alapján határozzuk meg."),
            new(Changed, "All Inclusive étkezési opció kivezetve (a Teljes ellátás fedi le) — a meglévő beállítások automatikusan Teljes ellátásra váltottak."),
            new(Changed, "Varázsló UX: a Vissza/Tovább gombsor fixen a képernyő alján marad, a lépés tartalma felette görgethető; a felső lépéssávon előre is lehet ugrani a már meglátogatott lépésekre."),
            new(Changed, "A Szobák (Apartments) régi szerkesztő felülete lekerült az admin menüről — a szobák kezelése teljes egészében a szálláshely-varázslóban történik."),
        }),
        new("0.13.0", new DateOnly(2026, 8, 25), "Több munkaterület egy bejelentkezés alatt", new List<ChangeItem>
        {
            new(Added, "Új Workspace (munkaterület) fogalom: egy Partner (login) tetszőleges számú, egymástól teljesen elkülönített munkaterületet birtokolhat — mindegyiknek saját szállásai, foglalásai, oldalai/designja és publikus vendéglinkje van, ugyanazzal a bejelentkezéssel."),
            new(Added, "Munkaterület-váltó az admin oldalsávban: legördülőből azonnal, újra-bejelentkezés nélkül lehet váltani (sima cookie tárolja a kiválasztást, nem az auth-cookie-t érinti); „⚙️” ikon a Munkaterületek kezelése oldalra (létrehozás, átnevezés, törlés)."),
            new(Changed, "Minden korábban PartnerId-vel szűrt üzleti tábla (szállások, apartmanok, foglalások, naptár-blokkok, egyedi napi árak, árszabályok, elérhetőségi szabályok, oldalak, design, email sablonok, értékelési szempontok/értékelések, saját ágytípusok) mostantól WorkspaceId-vel van elkülönítve."),
            new(Changed, "A vendéglink-azonosító (domain/{slug}) és az értékelések ki/be kapcsolása a Partnerről a Workspace-re költözött, mivel ezek munkaterület-szintű beállítások."),
            new(Security, "Minden admin-lekérdezés a jelenleg kiválasztott (és a bejelentkezett partneréhez tartozó, ownership-ellenőrzött) WorkspaceId-re szűr — egy munkaterület adatai soha nem látszanak egy másikban."),
            new(Added, "Új partner regisztrálásakor / az első admin-oldal megnyitásakor automatikusan létrejön az első munkaterület, hogy azonnal legyen mire építeni."),
        }),
        new("0.14.0", new DateOnly(2026, 8, 31), "Előfizetés-kezelés: próbaidő, csomagok, Stripe és jutalék-dashboard", new List<ChangeItem>
        {
            new(Added, "30 napos ingyenes próbaidő minden Partnernek a regisztráció időpontjától; lejárta után minden bejelentkezéskor kötelező csomagot választani, amíg ez nem történik meg."),
            new(Added, "Új Előfizetés oldal (💳) nagy, választható csempékkel: Alap csomag (ingyenes, 5% jutalék), Prémium csomag (havi 9 990 Ft, 1,5% jutalék, Stripe-előfizetéssel), és Egyedi ajánlat (üzenetküldő űrlap, ami emailben megy az üzemeltetőnek)."),
            new(Added, "Előfizetési ciklusok: havi, féléves (1 hónap kedvezmény) és éves (2 hónap kedvezmény) — a Prémium csomagnál választható, Stripe Checkoutra irányítva."),
            new(Added, "Stripe-előfizetés webhookkal szinkronizálva (létrehozás, megújítás, lemondás); a Prémium csomag Stripe Price-ai induláskor automatikusan létrejönnek."),
            new(Added, "Admin-only Jutalék-dashboard (📊, csak Admin szerepű felhasználónak): havi bontásban partnerenként a foglalási bevétel, a csomag szerinti jutalék % és a számított jutalék összeg — az Alap csomagnál ez a teljes elszámolás, mivel azt Stripe nem tudja automatán levonni."),
            new(Added, "Sidebar-jelvény a próbaidő hátralévő napjaival vagy az aktuális csomag nevével."),
        }),
        new("0.14.1", new DateOnly(2026, 8, 31), "Stripe webhook: türelmi idő sikertelen terhelésnél", new List<ChangeItem>
        {
            new(Added, "Sikertelen havi Stripe-terhelésnél (kártya elutasítva) a partner NEM veszíti el azonnal a hozzáférést — amíg a Stripe újrapróbálkozik (\"past_due\" állapot), az előfizetés a rendszerben is aktív marad; csak végleges meghiúsulásnál (lemondás/törlés) zárja ki a rendszer."),
            new(Added, "A jutalék-dashboard (📊) most jelzi, ha egy partnernél éppen fizetési probléma van (⚠️ Fizetési gond jelvény)."),
            new(Fixed, "Stripe.net API-verzió-eltérés miatti hibás webhook-elutasítás javítva (throwOnApiVersionMismatch: false) — ez a fiók Stripe API-verziója és az SDK pinnelt verziója közti egyszerű eltérésnél is hibát dobott volna éles eseményeknél."),
        }),
        new("0.15.0", new DateOnly(2026, 8, 31), "Admin eszközök + analitika + partner-statisztika", new List<ChangeItem>
        {
            new(Added, "Admin Előfizetés-kezelés (💳): minden partner előfizetése egy listában, dátum-módosítás (Stripe trial_end trükkel, arányosítás nélkül), szüneteltetés/feloldás (Stripe pause_collection, a partner közben tovább használhatja az appot), lemondás a jelenlegi időszak végén (cancel_at_period_end) — mindegyik közvetlenül szinkronban a Stripe-pal, nem csak a webhookra várva."),
            new(Added, "Új SubscriptionStatus.Paused állapot és Subscription.CancelAtPeriodEnd mező; a webhook a Stripe pause_collection mezőjéből szinkronizálja a szüneteltetést, akár admin, akár közvetlenül Stripe felől történt."),
            new(Added, "Admin Email-napló (✉️): minden kiküldött email (SentEmail tábla) listázva, HTML-előnézet, .eml letöltés, címzett-módosítással újraküldés."),
            new(Added, "Admin Élő napló (🪵): a meglévő hiba/info/warning napló szűrhető admin nézete, 3 percenként automatikusan frissül."),
            new(Added, "Új PageView-követés: minden oldalmegnyitást/API-hívást rögzít (bejelentkezve és anonim módon is — érdeklődő a login/regisztráción, vendég egy partner publikus foglalási oldalán, külön mérve), állandó anonim látogató-cookie-val (vid)."),
            new(Added, "Admin Analitika (📈): látogatottsági grafikon, élő \"ki néz most\" lista, anonim érdeklődő/vendég bontás partnerenként, partnerenkénti hét×óra heatmap (kattintható cellákkal a napszaki oldalmegnyitásokhoz)."),
            new(Added, "Partner Statisztika (📈): foglalások/bevétel grafikonja (napi/heti/havi bontásban), szálláshelyenkénti bontás, forrás szerinti megoszlás, átlagos tartózkodás/előrefoglalási idő, lemondási arány, visszatérő vendégek aránya, és egy 365 napos, GitHub-stílusú heatmap a foglalási sűrűségről."),
        }),
        new("0.15.1", new DateOnly(2026, 8, 31), "Szálláshely-varázsló: vendéglátó egység javítások", new List<ChangeItem>
        {
            new(Fixed, "„Mentés és kilépés”: a gomb eddig csak egy sima link volt, ami azonnal navigált — ha az utolsó begépelt adat még nem futott le az automatikus (900ms késleltetett) mentés, a kilépés elveszejtette. Most kilépés előtt megvárja a mentés befejezését."),
            new(Added, "A varázsló „Vendéglátó” lépésén 🔄 Frissítés gomb a meglévő egység-választó mellett — ha időközben (pl. másik lapon) új vendéglátó egységet vettél fel, ezzel újratöltheted a listát anélkül, hogy a teljes varázslót újra kellene indítanod."),
        }),
        new("0.16.0", new DateOnly(2026, 9, 3), "Szállástér portál: új kezdőlap, új szállásoldal, három nyelv", new List<ChangeItem>
        {
            new(Changed, "A publikus kezdőlap (szallaster.hu) teljesen új arculatot kapott a jóváhagyott Szállástér dizájn alapján: papír-tónusú háttér, antikva (EB Garamond) címek, sötétkék + borostyán kiemelés, saját fejléc, hírlevél-sáv és lábléc."),
            new(Changed, "A kereső felső sávja Hova / Érkezés–elutazás / Vendégek / Keresés mezőkre állt át; a bal oldali szűrők ugyanazok maradtak (ár, értékelés, típus, kisállat, szolgáltatások, szoba-felszereltség, távolság, akadálymentesítés), csak nyitható-csukható csoportokba rendezve, élő találatszámokkal."),
            new(Changed, "A rugalmas dátumválasztó (Naptár / „Rugalmas vagyok” hónap-csempék, ± napos tűrés) megmaradt, az új dizájnnal; a naptárban választott tartomány felirata már beküldés előtt frissül."),
            new(Changed, "A találati lista/rács kártyái a valós, rögzített szálláshelyeket mutatják képpel, értékeléssel, a tartózkodás teljes árával és éjszakánkénti árral."),
            new(Added, "Nyelvváltás magyar / angol / német között, zászlós választóval a fejlécben; a választás egy évig érvényes sütiben marad, és a böngésző Accept-Language fejléce adja az alapértelmezést."),
            new(Added, "Új Translations tábla: a portál minden felirata kulcs+nyelv párokban, adatbázisból szerkeszthetően. Induláskor a hiányzó kulcsok automatikusan bekerülnek (a kézzel átírt sorokat nem bántja), a szótár memóriában gyorsítótárazva."),
            new(Changed, "A szállásoldal szerkezete a Szállástér szállásoldal-dizájnt követi: morzsa, típus- és értékelés-jelvény, nagy antikva cím, mozaik-galéria „+N fotó” gombbal, gyors adatsáv (ár ettől / be- és kijelentkezés / szobák / típus), leírás, pipás szolgáltatás-rács, nyitható házirend-blokkok, kártyás szobaválasztó és értékelés-panel szempont-sávokkal."),
            new(Added, "Ragadós foglalási összesítő a szállásoldal jobb oldalán: a kiválasztott szobák tételesen, élő végösszeggel és férőhely-figyelmeztetéssel."),
            new(Changed, "A szállásoldal továbbra is a partner saját szín- és betű-beállításait használja — az új szerkezet minden színe a partner témájából származik, nincs benne fix paletta."),
        }),
        new("0.16.1", new DateOnly(2026, 9, 3), "Google-térkép a keresőben", new List<ChangeItem>
        {
            new(Added, "Térkép-előnézet a kezdőlap szűrői fölött: a bal oldalsáv tetején kis Google-térkép mutatja, hol vannak az aktuális találatok."),
            new(Added, "Új „📍 Térkép” nézet a Lista/Rács mellett: nagy térkép ár-pirulás jelölőkkel, mellette görgethető találati lista — a jelölőre kattintva fotós buborék nyílik (név, értékelés, ár, „Megnézem” gomb), a listasorra kattintva a térkép ráugrik a jelölőre."),
            new(Added, "A jelölők a MÁR LESZŰRT találatokból épülnek, így minden szűrő (ár, értékelés, típus, kisállat, szolgáltatások, szoba-felszereltség, távolság, akadálymentesítés, dátum) a térképre is hat."),
            new(Added, "Google Maps API kulcs az appsettings.json „Google:MapsApiKey” beállításában; kulcs nélkül a térkép-nézet és az előnézet egyszerűen nem jelenik meg, a kereső változatlanul működik."),
            new(Security, "A térkép jelölő-adatait tartalmazó JSON-blokk HTML-re veszélyes karakterei escape-elve (egy „</script>”-et tartalmazó szállásnév sem törhet ki a script-blokkból)."),
            new(Added, "Térkép-feliratok mindhárom nyelven a szótárban; a Google-térkép is a választott nyelven jelenik meg."),
            new(Added, "Ha a Google elutasítja a kulcs hitelesítését (nincs számlázás a projekten, nincs engedélyezve a Maps JavaScript API, vagy a hivatkozó nincs engedélyezve), a térkép helyén saját, érthető üzenet jelenik meg a Google szürke hibafoltja és felugró ablaka helyett."),
        }),
        new("0.17.0", new DateOnly(2026, 9, 3), "A szállásoldal kinézete szerkeszthető az adminból", new List<ChangeItem>
        {
            new(Added, "Új „Szállásoldal” csoport a Szerkesztő bal paneljén: a vendégoldali szállás-/foglalási oldal külön testreszabható, a többi oldaltól függetlenül."),
            new(Added, "Állítható színek: kártyák háttere, foglalási összesítő háttere és szövege, foglalás gomb, kedvező jelzés (pipa) és figyelmeztetés színe. Üresen hagyva mind a Téma színeit örökli, tehát a meglévő partnereknél semmi nem változik."),
            new(Added, "Blokkonként ki-be kapcsolható a morzsa, az értékelés a címsor mellett, a megosztás gomb, a képgaléria, a gyors adatsáv, a leírás, a szolgáltatások, a házirend-blokkok, a vendégértékelések, a kapcsolat doboz és a térkép; a foglalási összesítő „ragadós” viselkedése szintén kapcsolható."),
            new(Added, "Állítható galéria-sormagasság (90–420 px)."),
            new(Fixed, "A publikus foglalási felület eddig CSAK akkor kapta meg a partner téma-változóit, ha a partner már megnyitotta a Szerkesztőt (volt Site sora). Mostantól mindig kimennek a CSS-változók — design nélküli partnernél az alapértelmezett témával, ami megegyezik a korábbi beépített értékekkel."),
            new(Changed, "A kezdőlap „Legyél partner” gombja diszkrétebb, halványabb kék (#41729b) lett."),
            new(Fixed, "A „Legyél partner” gomb szövege nem volt fehér: a portál link-alaphelyzete (.portal a { color: inherit }) erősebb volt az osztály-szabálynál, és felülírta. A link-szabály :where()-be került, így nulla specifikussággal már minden osztály-szín érvényesül."),
            new(Changed, "A „Segítség” menüpont egyelőre lekerült a kezdőlap fejlécéről."),
        }),
        new("0.18.0", new DateOnly(2026, 9, 3), "Vezérlőpult: a saját statisztikáid rögtön belépés után", new List<ChangeItem>
        {
            new(Added, "Belépés után a vezérlőpulton azonnal ott a saját statisztikád, a jóváhagyott „Statisztika” dizájn szerint: sötétzöld fejléc időszak-váltóval (Hó / Negyedév / Év / Összesen), öt mutató-csempe, bevétel-görbe, „Top szálláshelyek bevétel szerint”, foglalás-táblázat és éves foglaltsági heatmap."),
            new(Added, "Öt mutató-csempe: bevétel, foglalások száma, kihasználtság (körgyűrűvel), átlagos értékelés és a vélemények száma — mindegyik az ELŐZŐ, azonos hosszú időszakhoz mért változással. Ha az előző időszakban nem volt mihez hasonlítani, „nincs összevetés” látszik, nem félrevezető százalék."),
            new(Added, "Kihasználtság-számítás: a lefoglalt egység-éjszakák aránya az összes kiadható egység-éjszakához (az aktív egységek darabszáma alapján), az időszak szélén lógó foglalások arányosan levágva."),
            new(Added, "„⬇ Exportálás Excelbe”: a választott időszak ÖSSZES foglalása pontosvesszős, BOM-os CSV-ben — a magyar Excel ékezethelyesen, oszlopokra bontva nyitja meg. A táblázat maga csak a legfrissebb 25 sort mutatja."),
            new(Changed, "A külön „📈 Statisztika” menüpont megszűnt: minden tartalma (forrás szerinti megoszlás, átlagos tartózkodás és előrefoglalás, lemondási arány, visszatérő vendégek aránya, 365 napos heatmap) átkerült a vezérlőpultra."),
            new(Changed, "A vezérlőpult eddigi tartalma (üdvözlő sáv, vendéglink, első lépések, jóváhagyásra váró és közelgő foglalások) változatlanul megmaradt — a statisztika alá került."),
            new(Changed, "A dizájn krém/arany színvilága szándékosan csak a vezérlőpult statisztika-blokkjára vonatkozik (külön dashboard.css), a többi admin oldal a megszokott színeket használja."),
            new(Fixed, "A bevétel-görbe az üres időszakokat is kirajzolja nullával, így nem mutat hamis, folyamatos emelkedést; több pénznem esetén a legnagyobb bevételű pénznem szerint rajzol, a csempén viszont mindegyik összeg külön sorban látszik."),
        }),
        new("0.19.0", new DateOnly(2026, 9, 4), "Piktogram-mentes varázsló és 3%-os Alap jutalék", new List<ChangeItem>
        {
            new(Fixed, "Az „Egyedi ajánlat” kérés értesítője beégetett magáncímre ment. Mostantól az App:SupportEmail beállításba (support@szallaster.hu) érkezik, ugyanoda, ahova a hibajelentés. A kérés magát a QuoteRequests tábla eddig is rögzítette, és rögzíti akkor is, ha a support cím nincs kitöltve."),
            new(Fixed, "A jobb alsó lebegő gomb (＋) nem nyílt ki, így a piros hibajelentő gomb elérhetetlen volt. A widget szkriptje a lap közepén fut, a Bootstrap viszont csak a lap alján töltődik be — a modal ablak előre létrehozása ezért kivételt dobott, és a kattintás-figyelők már nem kerültek fel. A modal példány mostantól csak kattintáskor jön létre."),
            new(Changed, "Minden kimenő levél a support@szallaster.hu címről megy (feladó és SMTP-felhasználó is); az info@szallaster.hu kikerült a beállításokból. A hibajelentő űrlap eddig is a support címre érkezett."),
            new(Fixed, "Nem mentek ki a levelek. Az email-küldés a beépített System.Net.Mail.SmtpClient helyett MailKitre állt át, expliciten STARTTLS-sel (SecureSocketOptions.StartTls), külön Connect–Authenticate–Send–Disconnect lépésekkel — ugyanaz a bevált megoldás, mint az FRMS Accountant projektben, amely ugyanerre az SMTP szerverre küld."),
            new(Changed, "A levelek HTML mellett sima szöveges változatot is tartalmaznak (a HTML-ből generálva) — a levélszűrők a csak-HTML leveleket szigorúbban ítélik meg."),
            new(Changed, "Az Alap csomag jutaléka 5%-ról 3%-ra csökkent. Az Előfizetés oldal és a jutalék-dashboard is az adatbázisból olvassa az értéket, így mindenhol együtt változik."),
            new(Changed, "A szálláshely-varázslóban a szolgáltatás-csempék piktogram nélkül, csak névvel jelennek meg. A katalógus ikonjai kétféle rendszerből jöttek (10 maszkolt SVG és sok színes emoji), és több tétel ugyanazt a jelet viselte — a ♿ például hat különböző szolgáltatáson —, így a piktogram nem azonosított."),
            new(Changed, "Az élő előnézetben a felirat nélküli ikonsáv helyett a kiválasztott szolgáltatások neve olvasható (az első négy, utána „+ még N”) — érintőképernyőn a korábbi tooltip amúgy sem látszott."),
            new(Changed, "Az étkezési lehetőségek, a foglalási feltételek (lemondás, visszatérítés, fizetés), a hozzájuk tartozó felár-mezők, valamint a Saját fürdőszoba / Saját WC / Saját erkély kapcsolók szintén emoji nélkül jelennek meg."),
            new(Changed, "A szoba-felszereltség tíz maszkolt SVG piktogramjának CSS-blokkja (site.css) törölve — máshol nem hivatkozott rá semmi. Az Amenity.Icon adatbázis-oszlop megmaradt."),
        }),
        new("0.19.1", new DateOnly(2026, 9, 4), "A vendégoldali visszaigazoló levelek is kimennek", new List<ChangeItem>
        {
            new(Fixed, "A vendég nem kapta meg a foglalás-visszaigazolást a szállás oldaláról. A portál email-küldése a beépített System.Net.Mail.SmtpClient helyett — az adminnal azonos módon — MailKitre állt át, expliciten STARTTLS-sel (Connect–Authenticate–Send–Disconnect). A levelek eddig is elkészültek, csak a küldés hasalt el a szerveren."),
            new(Changed, "A portál levelei is HTML mellett sima szöveges változatot is tartalmaznak (a HTML-ből generálva), így a levélszűrők engedékenyebbek."),
            new(Changed, "A portál MailKit 4.17.0-t használ (az admin 4.14.1-e ellen a NuGet ismert sérülékenységet jelez)."),
        }),
        new("0.19.2", new DateOnly(2026, 9, 4), "Kapcsolat oldal és partner-linkek a portál láblécében", new List<ChangeItem>
        {
            new(Changed, "A lábléc „Kapcsolat” pontja eddig mailto-link volt, tehát a látogató levelezőprogramját nyitotta meg (mobilon gyakran semmit). Mostantól egy saját oldalra visz (/kapcsolat), ahol a kapcsolattartói cím ki van írva, egy gombbal vágólapra másolható, és mellette ott a válaszidő is."),
            new(Added, "A cím nincs beégetve a nézetbe: az App:SupportEmail beállításból jön (support@szallaster.hu) — ugyanaz a kulcs, amit az admin is használ. A lábléc alsó sávjában is ez látszik az eddigi info@szallaster.hu helyett."),
            new(Added, "Új lábléc-oszlop, „Egyéb partnereink”: accountant.frms.hu (Pénzügyi és kiadás követő alkalmazás) és idopontprofil.hu (Időpont foglalási rendszer) — mindkettő új lapon nyílik."),
            new(Added, "Mindkét blokk felirata bekerült a szótárba (11 új kulcs magyarul, angolul és németül), így a nyelvváltóval együtt vált; a „kapcsolat” szó felkerült a foglalt slugok listájára, hogy egy partner vendéglinkje se fedhesse el az új oldalt."),
        }),
        new("0.20.0", new DateOnly(2026, 9, 4), "Kereső-optimalizálás: beszálló oldalak, sitemap, analitika", new List<ChangeItem>
        {
            new(Added, "Hat kereső-optimalizált beszálló oldal a portálon, szállástípusonként, beszédes magyar URL-en: /fahaz-kiadas, /panzio-kiadas, /apartman-kiadas, /vendeghaz-kiadas, /nyaralo-kiadas és /szalloda-foglalasi-rendszer. Mindegyik egy konkrét Google-keresésre válaszol („panzió kiadás”, „faház kiadás”), és a regisztrációig viszi az érkezőt."),
            new(Added, "Az oldalak tartalma egyetlen forrásból, a SeoLandingPages listából jön (cím, meta leírás, előnyök, gyakori kérdések), így új oldal felvételekor az útvonal, a sitemap és a lábléc-link magától létrejön."),
            new(Added, "Gyakori kérdések FAQPage strukturált adattal (JSON-LD): a Google a találat alatt kibontható kérdéseket is megjeleníthet."),
            new(Added, "Belső linkháló: minden beszálló oldal hivatkozik a többire és a Partnereknek oldalra, a lábléc pedig új „Szállásadóknak” oszlopban listázza mindet — így a kereső az egész csoportot bejárja."),
            new(Added, "Dinamikus /sitemap.xml és /robots.txt a portálon. A sitemap a beszálló oldalakat és a marketing oldalakat sorolja fel prioritással; a robots kizárja a foglalási folyamatot és a nyelvváltót."),
            new(Added, "Minden portál-oldal kap meta leírást, canonical URL-t (lekérdezés-paraméterek nélkül, a duplikált tartalom ellen) és közösségi megosztási (Open Graph, Twitter) címkéket."),
            new(Added, "Google Analytics 4 és Google Search Console beépítés a Google:AnalyticsId és a Google:SearchConsoleVerification beállításból. Üres értéknél egyik sem kerül ki az oldalra, tehát fejlesztés közben nem szennyezi az éles mérést."),
            new(Security, "Az admin felület (admin.szallaster.hu) kapott egy robots.txt-t, ami mindent tilt: bejelentkezés mögötti tartalom, nem való a Google indexébe."),
        }),
        new("0.20.1", new DateOnly(2026, 9, 4), "Beszálló oldalak: a lépések tördelése javítva", new List<ChangeItem>
        {
            new(Fixed, "A beszálló oldalakon („Három lépés az első foglalásig”) a lépések leírása egy 42 pixel széles oszlopba szorult, szavanként tördelve. A lista-elem kétoszlopos rácsában három elem van (a sorszám, a cím és a leírás), így az automatikus elrendezés a leírást a MÁSODIK SOR ELSŐ, sorszámnak szánt cellájába tette. A sorszám mostantól explicit módon két sort fog át, a cím és a leírás pedig egymás alatt, a teljes szélességű jobb oszlopban áll."),
        }),
        new("0.21.0", new DateOnly(2026, 9, 4), "Kereső-optimalizálás és analitika az admin felületen is", new List<ChangeItem>
        {
            new(Added, "Az admin.szallaster.hu kapott egy valódi, bejelentkezés nélkül elérhető kezdőlapot: eddig a gyökér azonnal a belépésre irányított, így a Google semmit nem talált rajta. Belépve továbbra is a vezérlőpult jön, kijelentkezve (tehát a Googlebotnak is) a partnerszerző kezdőlap."),
            new(Added, "Két új publikus aloldal beszédes URL-en: /funkciok (mit tud a rendszer, kilenc funkcióblokk) és /arak (a csomagok az ADATBÁZISBÓL, így az ár és a jutalék együtt változik az Előfizetés oldallal). Mindkettő a szoftverre irányuló keresésekre válaszol („szálláskezelő rendszer”, „foglalási rendszer szállásadóknak”)."),
            new(Added, "Szándékos munkamegosztás a portállal, hogy a két oldal ne ugyanarra a keresésre versenyezzen: a szallaster.hu a szállástípusokra megy („faház kiadás”, „panzió kiadás”), az admin a szoftverre. A két oldal kölcsönösen hivatkozik egymásra — az admin láblécében ott a hat portál-beszálló oldal, a kezdőlapon pedig kártyaként is."),
            new(Added, "Gyakori kérdések a kezdőlapon és az Árak oldalon, FAQPage strukturált adattal (JSON-LD), hogy a Google a találat alatt kibontható kérdéseket is mutathasson."),
            new(Added, "Dinamikus /robots.txt és /sitemap.xml az adminon. A korábbi statikus robots.txt törölve: az mindent tiltott, és statikus fájlként amúgy is elfedte volna az útvonalat."),
            new(Security, "Csak a Services/PublicPages listájában szereplő öt oldal indexelhető; MINDEN más — a vezérlőpult, a naptár, a szerkesztő, a beállítások, sőt a belépés is — kifejezett „noindex, nofollow” fejlécet kap. A robots.txt és a meta címke ugyanabból az egy listából dolgozik, így nem tudnak szétcsúszni."),
            new(Added, "Google Analytics 4 és Google Search Console beépítés az adminon is (Google:AnalyticsId, Google:SearchConsoleVerification). Az analitika CSAK a bejelentkezés előtti oldalakon fut: a napi munkamenetek különben elnyomnák a partnerszerzés forgalmát, a belépés utáni használatot pedig a beépített Analitika oldal méri."),
            new(Added, "Új beállítás: App:AdminBaseUrl (https://admin.szallaster.hu). A canonical URL, az Open Graph címkék és a sitemap abszolút címet várnak; üresen hagyva a kérésből olvassuk ki."),
            new(Changed, "A publikus oldalak fejléce és lábléce megújult: a fejlécben Funkciók és Árak menüpont, a láblécben három hasáb belső hivatkozásokkal (admin oldalak, szállástípusok a portálon, vendégoldali linkek). A márkanév a címsorokban „Foglalás” helyett „Szállástér”, hogy a keresőben egységes legyen a két domain."),
            new(Fixed, "A sitemap.xml-ekből (portál és admin) hiányzott az XML-deklaráció, így egy üres sorral kezdődtek."),
        }),
        new("0.22.0", new DateOnly(2026, 9, 4), "Bejelentkezés Google-fiókkal", new List<ChangeItem>
        {
            new(Added, "A belépés és a regisztráció oldalon megjelent a „Folytatás Google-fiókkal” gomb. Aki még nem partner, annak az első Google-belépéskor magától létrejön a fiókja — külön regisztráció nélkül."),
            new(Added, "Meglévő, jelszavas fiók automatikusan összekapcsolódik a Google-fiókkal, ha ugyanaz a — Google által megerősített — email cím. Innentől mindkét módon be lehet lépni, és nem jön létre kettő fiók ugyanarra a címre."),
            new(Security, "A Google-fiók azonosítására nem az email címet, hanem az állandó „sub” azonosítót tároljuk (Partner.GoogleSubject, szűrt egyedi indexszel). Az email a Google-fióknál megváltoztatható, a sub soha — így nem lehet email-cserével átvenni egy fiókot."),
            new(Security, "Ha a Google kifejezetten megerősítetlennek jelöli az email címet, nem kötjük hozzá meglévő fiókhoz. A Google-tól kapott identitás egy külön, 10 percig élő „External” cookie-ba kerül, és csak a partner-fiók megtalálása után léptetünk be a saját cookie-nkkal — a nyers Google-principal soha nem lesz a belépési cookie-nk tartalma."),
            new(Added, "A Google-belépés kikapcsolható: ha a Google:ClientId vagy a Google:ClientSecret üres, a hitelesítési séma be sem regisztrálódik, és a gomb sem jelenik meg. Így a rendszer beállított OAuth-kliens nélkül is elindul."),
            new(Changed, "Jelszó nélküli (csak Google-fiókos) partnernél a jelszavas belépés meg sem próbálkozik. A hibaüzenet továbbra is az egységes „Hibás email vagy jelszó”, hogy ne lehessen kideríteni, létezik-e a fiók; a belépés oldalon viszont ki van írva, hogy Google-fiókkal a gombbal kell belépni."),
        }),
        new("0.22.1", new DateOnly(2026, 9, 4), "Search Console és Analytics élesítve", new List<ChangeItem>
        {
            new(Changed, "A portál (szallaster.hu) Google Search Console hitelesítő kódja bekerült a beállításokba (Google:SearchConsoleVerification), így a google-site-verification meta címke minden portál-oldal fejlécében kimegy. Eddig üres volt az érték, ezért a címke egyáltalán nem jelent meg, és a tulajdon nem volt hitelesíthető. Az admin oldalon a kód már korábban be volt állítva."),
            new(Changed, "Beállt a Google Analytics 4 mérési azonosító, KÜLÖN tulajdonsággal a két domainnek: a portál a G-SR1WLEDJFH, az admin a G-WC2K1NWM6S azonosítóra mér (Google:AnalyticsId). Így a szállásadóknak szóló portál és a szoftvert kínáló admin forgalma nem keveredik egy riportban. A portálon minden oldal mér; az adminon — a korábbi döntés szerint — csak a bejelentkezés előtti marketing oldalak, hogy a napi munkamenetek ne nyomják el a partnerszerzés forgalmát."),
        }),
        new("0.23.0", new DateOnly(2026, 9, 6), "Csatorna-szinkron iCal-lal (Booking.com, Szállás.hu)", new List<ChangeItem>
        {
            new(Added, "Minden foglalható egység kap egy SAJÁT, azonnal használható iCal linket (/ical/{token}.ics), amit a partner bemásolhat a Booking.com Extranetbe és a Szállás.hu adminba. A link magától generálódik: új szoba felvétele után rögtön ott van a Csatorna-szinkron oldalon, üzemeltetői beállítás vagy publikálás nélkül."),
            new(Added, "Új partner-oldal: Csatorna-szinkron (/Ical). Egységenként mutatja a mi linkünket (egy kattintásos másolással), és itt lehet rögzíteni a csatornák saját iCal címét — egységenként akárhányat (Booking.com, Szállás.hu, Airbnb, egyéb). Mentéskor azonnal le is fut a szinkron, így a partner rögtön látja, jó-e a cím."),
            new(Added, "Automatikus szinkron 12 percenként (IcalSyncJob): végigmegy minden kitöltött címen, letölti a naptárat, és a külső foglalásokból zárolás lesz a naptárunkban. A sorozatosan hibázó címeket ritkábban (óránként) próbáljuk, hogy egy elgépelt link ne terhelje folyamatosan a csatornát."),
            new(Added, "Üzemeltetői áttekintő (/Admin/Ical): minden partner minden foglalható egysége egy listában — a mi export-címünk és a partner által beillesztett külső címek, a legutóbbi szinkron eredményével (időpont, eseményszám, hibaüzenet). Partnerre szűrhető, és innen is indítható azonnali szinkron."),
            new(Added, "A naptárban a külső csatornáról érkezett foglalás 🔄 jellel, a forrás csatorna nevével jelenik meg. Feloldani nálunk nem lehet (a következő szinkron úgyis visszahozná, amíg a foglalás ott él) — ezt a nap-panel és a zárolás-lista is kiírja."),
            new(Changed, "A zárolás mostantól részleges is lehet: a külső naptárból importált foglalás EGY egységet foglal le a szobatípus készletéből, a kézi zárolás továbbra is az egészet. Enélkül egy háromszobás szobatípusnál egyetlen Booking-foglalás az egész típust lezárta volna. A foglaltság-számítás (szabad egységek, ütközés, telt napok) ehhez igazodott."),
            new(Changed, "Az iCal export csak azokat a napokat adja ki lezárásként, amikor a szobatípusból egyetlen szabad egység sincs. Az iCal nem ismeri a készlet fogalmát — egy esemény ott „zárva” jelentésű —, így a részben foglalt napokat nem szabad kifelé lezárni."),
            new(Changed, "A naptár-olvasás szándékosan csatorna-független: a szabvány (RFC 5545) mindenhol ugyanaz, csak a mezők kitöltése tér el, ezért csak az UID / DTSTART / DTEND mezőkre építünk, és nincs platformonként külön feldolgozó. Az elemzést az Ical.Net könyvtár végzi (hajtogatott sorok, escape-elés, időzónás és csak-dátum formák), nem saját szövegdarabolás."),
            new(Changed, "A Booking.com API-előkészítés (Property ID / Room ID / Rate Plan ID / Channel ID mezők a varázsló összegző lépésében) eltűnt a felületről, amíg nincs meg a tényleges API-kapcsolat — helyette a csatorna-szinkron oldalra mutató hivatkozás került oda. A tárolt azonosítók adatbázis-oldalon megmaradtak, tehát semmi nem veszett el."),
            new(Security, "Az export-cím kitalálhatatlan, véletlen tokenre épül, bejelentkezés nélkül elérhető (a csatornák szervere kéri le), és NEM tartalmaz vendégadatot — csak a foglalt időszakokat. A partner által megadott letöltési címeket ellenőrizzük: csak http(s) mehet, belső hálózati cím (localhost, 10.x, 192.168.x) nem, a válasz mérete pedig 5 MB-ban korlátozott."),
        }),
        new("0.24.0", new DateOnly(2026, 9, 6), "Takarítói naptár és emlékeztető", new List<ChangeItem>
        {
            new(Added, "Minden foglalható egység kap egy SAJÁT, titkos takarítói linket (/takaritas/{token}). A partner ezt küldi tovább a takarítójának — fiók, jelszó és regisztráció nélkül megnyitható, telefonra tervezve. A link magától létrejön, mint az iCal cím: új szoba felvétele után rögtön ott van."),
            new(Added, "Új partner-oldal: Takarítás (/Cleaning). Egységenként mutatja a takarító linkjét (egy kattintásos másolással és „Küldés emailben” gombbal), a beállított takarítási idősávot, a következő takarítás időpontját, és innen generálható új link, ha a régi rossz kézbe került."),
            new(Added, "A takarítói naptár a következő két hét időpontjait emeli ki, alatta lapozható havi naptárral és a hónap teljes listájával. Minden időponton látszik a vendégszám és az, hogy aznap érkezik-e új vendég (szoros fordulás)."),
            new(Added, "Automatikus emlékeztető email a takarítónak a takarítás kezdete előtt — alapból 2 órával, szálláshelyenként állítható (0 = ne menjen). A levélben ott az időpont, a szállás címe és a takarítói naptár linkje; a szövege a Beállítások → Email sablonok alatt testre szabható („Takarítási emlékeztető”)."),
            new(Added, "A szálláshely-varázsló Takarítás lépése kibővült: eddig csak a takarítás hossza volt megadható, most ott van az is, hogy a takarítás a vendég ÉRKEZÉSE ELŐTT vagy a TÁVOZÁSA UTÁN legyen, mennyivel csússzon el a check-in / check-out időponttól, ki a takarító (név, telefon, email), és mennyivel előtte menjen ki neki az emlékeztető. A lépés élő szövegben mutatja, mi jön ki a beállításból: „A vendég érkezésének napján, 12:00–14:00 között takarítanak.”"),
            new(Changed, "A takarítás EGY helyen állítható: a szálláshelyen. Eddig a takarítási perc három helyen élt párhuzamosan (szálláshely, naptár-szabály, szoba-felülbírálás), és a szoba mentése csendben felülírta a szabályban beállított értéket. Mostantól a szálláshely az igazság forrása, és egyedül a takarítás HOSSZA bírálható felül szobánként (pl. nagyobb apartman) — üresen hagyva a szálláshely értéke érvényes. A korábban is tárolt, de sehol nem használt Property.CleaningMinutes ezzel élővé vált."),
            new(Fixed, "A varázsló „Check-in / Check-out” lépésében megadott időpont eddig sehol nem érvényesült: a foglalási logika a szoba mentésekor magától létrejövő naptár-szabályból olvasta, és ha ott nem volt kitöltve, 14:00/10:00-t használt. Mostantól a sorrend: szoba-felülbírálás → szálláshely (varázsló) → szabály → alapérték. A takarítási idősáv is ehhez a két időponthoz igazodik, így a varázsló előnézete azt mutatja, ami tényleg történik."),
            new(Changed, "A takarító elérhetősége (név, telefon, email) a naptár-szabályról átkerült a szálláshelyre — oda, ahol a takarítás többi beállítása is van. A meglévő adatok a migrációval automatikusan átkerülnek a szálláshelyre."),
            new(Changed, "A Naptár-szabályok menüpont eltűnt a bal menüből. Már nem törzsadat: a Szobák űrlap mentése minden egységhez saját, rejtett szabályt hoz létre, tehát az oldalon a partner csak a legenerált másolatokat látta volna. Az oldal a /Rules/Availability címen továbbra is elérhető, és a takarítási blokk kikerült róla."),
            new(Changed, "A partnernaptár takarítási sávja mostantól ugyanabból a számításból jön, mint a takarító naptára — így a partner pontosan azt látja, ami a takarítónál is megjelenik. A nap-panel felirata is követi a beállítást („Érkezés előtt” / „Távozás után”)."),
            new(Changed, "A foglalás jóváhagyásakor a takarítási hossz mellé az időzítés és az eltolás is pillanatképként rögzül. A szabály későbbi módosítása így nem írja át a már legenerált — és a takarítónak esetleg már kiküldött — időpontokat."),
            new(Security, "A takarítói link kitalálhatatlan, véletlen tokenre épül, és SZÁNDÉKOSAN nem tartalmaz vendégadatot: se nevet, se elérhetőséget, se árat — csak az időpontot, a szállás címét és a vendégek számát. Az oldal noindex fejlécet kap, a link pedig bármikor újragenerálható, amivel a korábban kiadott cím azonnal érvényét veszti."),
        }),
        new("0.25.0", new DateOnly(2026, 9, 8), "Mobilbarát partner-oldalak", new List<ChangeItem>
        {
            new(Changed, "A szerkesztővel készült oldalak mostantól alapból reszponzívak: telefonon és tableten is olvasható, ép elrendezést adnak. A partnernek NINCS teendője vele — az oldalak minden megnyitáskor újra generálódnak, így minden korábban publikált oldal magától megújul."),
            new(Changed, "A renderelő eddig kizárólag inline stílusokat írt ki, amiben fizikailag nem lehet képernyőméret-szabály (@media). Az elrendezés átkerült egy osztály-alapú stíluslapba (PageHtmlBuilder.PageChromeCss) — ez az egyetlen hely, ahol méret és térköz van, a színek/betűk pedig a téma CSS-változóiból jönnek. Az asztali megjelenés lényegében változatlan."),
            new(Added, "Mobil menü: a fejléc telefonon hamburger gombbá alakul, a menüpontok egy koppintásra nyílnak. Ez a foglalási oldalakra is hat, mert azok ugyanezt a fejlécet ágyazzák be. A menü JavaScript nélkül működik."),
            new(Fixed, "Kis kijelzőn (≈384px alatt) a „kép + szöveg” és a galéria rácsa szélesebb volt, mint a rendelkezésre álló hely, a kilógó tartalom pedig levágódott. Mostantól a kép+szöveg egy oszlopba rendeződik (a képpel elöl), a galéria pedig a kijelzőhöz igazodik."),
            new(Fixed, "A szövegblokkba beillesztett képek, táblázatok és hosszú linkek nem lóghatnak ki többé az oldalból (a széles táblázat keskeny kijelzőn oldalra görgethető)."),
            new(Fixed, "A Téma → Animációk kikapcsolása eddig üres oldalt eredményezett: a szekciókat elrejtő szabály kiment az oldalra, de a megjelenítő script nem — így semmi nem látszott belőlük. Animációk nélkül mostantól minden azonnal látható."),
            new(Changed, "A hero (nyitókép) telefonon nem tölti ki az egész képernyőt, a címsorok és a törzsszöveg mobilra hangolt méretet kapnak, a gombok pedig egymás alatt, jól megnyomható méretben jelennek meg. A fix magasságú képek helyett arányos (4:3) képek jelennek meg keskeny kijelzőn, így nem vágódik le a fotók lényege."),
            new(Added, "A szerkesztő előnézetében új „Mobil S” (360px) nézet a meglévő Asztali / Tablet / Mobil mellé, eszköz-kerettel; a választott nézet megjegyződik a következő szerkesztésre is. Az előnézet mostantól valódi mobil-szélességet állít be, tehát pontosan azt mutatja, amit a vendég lát."),
        }),
        new("0.25.1", new DateOnly(2026, 9, 8), "Vendégportál – takarítás-átállás utójavítás", new List<ChangeItem>
        {
            new(Fixed, "A vendégportál (szallaster.hu) szállás- és foglalási oldalai hibaüzenettel álltak le („Invalid column name 'CleanerEmail'…”). A takarítás áthelyezése a naptár-szabályról a szálláshelyre az adatbázisban megtörtént, a portál adatmodellje viszont még a közben törölt oszlopokat kérte le. A portál modellje követi az adminét: a takarítás a szálláshelyen él."),
            new(Changed, "A portálon a takarítási hossz is a szálláshelyről jön (szoba-felülbírálás → szálláshely → 120 perc), így az új foglalásra mentett takarítási pillanatkép ugyanazt az értéket rögzíti, amit a partner az adminban beállított."),
        }),
        new("0.26.0", new DateOnly(2026, 9, 9), "Díjmentes kisgyermek a foglalásnál", new List<ChangeItem>
        {
            new(Added, "A vendégportálon a felnőtt és gyermek mellett megjelenik egy harmadik vendég-kategória: „X éves alatti gyermek” — ahol X a szálláshely regisztrációjában (varázsló) megadott díjmentes korhatár. Csak azoknál a szállásoknál látszik, ahol a partner megadta ezt a korhatárt."),
            new(Added, "A díjmentes gyermekekből legfeljebb annyi választható, ahány kiságy elfér: a szűrőben a szálláshely összes kiságyának száma a felső határ, a szobák kiválasztásakor pedig a ténylegesen kiválasztott szobák kiságy-kapacitása. Ha nem fér el mind, a foglalás összesítője figyelmeztet és a „Foglalás véglegesítése” gomb nem aktív."),
            new(Added, "A szobakártyán és a „Szabad helyek” táblázatban látszik, hány kiságy tehető az adott szobába, és milyen korhatárig díjmentes a gyermek."),
            new(Changed, "A díjmentes gyermek nem számít bele a szállásdíjba (a fő/éj árazásba) és a szoba férőhelyébe sem — külön, a kiságyak számából fogy. A foglalási űrlap összesítője, a hátralévő lépések és a mentett foglalás is külön kezeli (Booking.FreeChildren), így a partner a naptárban látja, hány kiságyat kell előkészítenie."),
            new(Fixed, "Ha a szálláshelyhez nincs kiságyazható szoba (vagy a partner nem adott meg korhatárt), a mező meg sem jelenik — a szerver pedig visszautasítja a kézzel átírt kérést is („A kiválasztott szobákba legfeljebb N kiságy fér el”)."),
            new(Fixed, "A díjmentes korhatár (Properties.FreeChildAgeLimit) és a foglalás kiságyas gyermek-száma (Bookings.FreeChildren) oszlopokhoz hiányzott az adatbázis-migráció: az éles adatbázisban léteztek, egy frissen felépített adatbázisban viszont nem jöttek volna létre. A migráció visszakerült a projektbe (AddPricingChildFreeAgeAndFreeChildren), létezés-ellenőrzéssel — a meglévő adatbázisokon nem csinál semmit."),
        }),
        new("0.26.1", new DateOnly(2026, 9, 26), "Portál: új árszabály-modell követése", new List<ChangeItem>
        {
            new(Fixed, "A vendégportál (szallaster.hu) oldalai hibaüzenettel álltak le („Invalid column name 'AllYear' … 'WeekdayPrice'”). Az árszabályok dátumtartományos, létszám szerinti átalakítása (RatePlanDateRangeOccupancyAndDayFlags migráció) az adatbázisban lefutott, a portál adatmodellje viszont még a törölt oszlopokat kérte le. A portál árszabály-modellje és árazó motorja követi az adminét."),
            new(Changed, "A portál foglalhatóság-ellenőrzése a szobára jutó fizető vendégszám alapján választja ki az árszabályt, és a létszám szerinti árakat (RatePlanOccupancyPrices) is betölti."),
        }),
        new("0.27.0", new DateOnly(2026, 9, 26), "Portál: létszám szerinti szobaválasztás", new List<ChangeItem>
        {
            new(Changed, "A szállásoldalon csak azok a szobák jelennek meg, amelyekkel a kért létszám pontosan elszállásolható — mindegyik szobába csak olyan létszám kerülhet, amelyre a partner az árszabályban árat töltött ki. Több szoba együtt is kiadhatja a létszámot (pl. két 5 fős szoba 10 főre); ha semmilyen összeállítás nem jó, a lista helyett magyarázat jelenik meg."),
            new(Changed, "A szobasor ára a tényleges létszám kitöltött árából számol (a kért létszámig a legnagyobb árazott létszám), nem a létszámtól független legolcsóbb árból. A foglaláskor a vendégek egységenként a kitöltött árú létszámokra oszlanak el."),
            new(Changed, "A kereső találati listájában is megjelenik a szállás, ha a létszám csak több szobával fér el — eddig egyetlen szobának kellett befogadnia mindenkit."),
            new(Added, "Ha egy szobatípusból csak egy egység szabad, nincs darabszám-lenyíló: a „Kiválasztom” gombbal választható ki (újra kattintva visszavonható)."),
            new(Changed, "A foglalási összesítő és a „Foglalás véglegesítése” gomb az oldalsávból közvetlenül a szobalista alá került, görgetés közben a képernyő alján marad, így a kiválasztás után azonnal látszik."),
        }),
        new("0.28.0", new DateOnly(2026, 9, 26), "Foglalási azonosító és szállásadói értesítő", new List<ChangeItem>
        {
            new(Added, "Minden foglalás 6 jegyű, csak számokból álló egyedi azonosítót kap (pl. 482913). Megjelenik a vendég emailjeiben, a visszaigazoló oldalon, a naptárban és a vezérlőpulton; a sablonokban a {{foglalasSzam}} jelölővel használható. A meglévő foglalások is kaptak azonosítót (AddBookingNumber migráció)."),
            new(Added, "Új foglaláskor a szállásadó is kap egy értesítő emailt minden fontos adattal: azonosító, szállás és szoba, érkezés–távozás, vendégszám, a vendég neve, email címe, telefonszáma, címe, megjegyzése, valamint a szállásdíj, az idegenforgalmi adó és a végösszeg. Címzett a partner fiókjának email címe és — ha eltér — a szállás kapcsolattartói címe. Több szobás foglalásról egy összesítő megy."),
            new(Changed, "A szallaster.hu és a partnerek saját oldalai alapból magyarul jelennek meg; a böngésző nyelvi beállítása már nem vált automatikusan angolra vagy németre, csak a nyelvváltó."),
            new(Changed, "A szolgáltatások mellől kikerültek a piktogramok (és az üres helyük) a szállásoldalon és a szoba részletoldalán."),
            new(Changed, "A szállásoldal adatsávjában a szobák száma helyett a „Maximum férőhelyek száma: x fő” szerepel (a szobák ágyhelyei × darabszám)."),
        }),
        new("0.28.1", new DateOnly(2026, 9, 27), "Kért szobaszám ellenőrzése", new List<ChangeItem>
        {
            new(Added, "Ha a vendég a szűrőben (dátum, létszám, szobaszám) több szobát kér, mint amennyi a kiválasztott időszakra szabad, a szállásoldal és a szoba részletoldala azonnal jelzi: „Nincs elérhető X szoba a megadott feltételekkel”, a szabad szobák számával — nem kell a szobaválasztásig eljutnia. Eddig a szobaszám-szűrő nem volt figyelembe véve."),
        }),
        new("0.29.0", new DateOnly(2026, 9, 27), "Feltétel-felárak %-ban vagy Ft/fő/éj", new List<ChangeItem>
        {
            new(Changed, "A foglalási feltételek felára választhatóan a szállás árának %-a vagy fix összeg Ft/fő/éj (eddig egyszeri fix díj volt). A korábban megadott fix díjak Ft/fő/éj értékként élnek tovább — érdemes átnézni őket."),
            new(Changed, "Kikerült a feltételek közül az ingyenes lemondás, az „Azonnali fizetés szükséges” és a helyszíni fizetés; a meglévő szobákról is lekerültek (RetireBookingConditions migráció)."),
            new(Changed, "A rugalmas átfoglalás mellett megjelenik: „(átfoglalás esetén egyeztessen a szállásfoglalóval)”."),
            new(Added, "Naptár → „Tömeges árszerkesztés”: ugyanaz az ár-szerkesztő, mint a varázsló Árak lépésén (időszak, napok, min/max fő, 1 fő / 2 fő… ár, min/max éjszaka, előfoglalás, rövidebb foglalás felára), de alapból nem hoz létre szabályt: a beállítás közvetlenül a kijelölt napokra íródik (AddRatePlanDayOverride migráció). Ezeken a napokon a szabályok helyett ez érvényes, a varázsló szabálytáblázatában nem jelenik meg, és a „Vissza a szabály szerinti árra” gombbal visszaállítható. Ugyanebben a popupban hozható létre új szabály is."),
            new(Added, "Tömeges árazás popup egy űrlappal: a „Mit szeretnél?” lenyílóban alapból a tömeges árszerkesztés van kiválasztva — a kezdő dátum megadásakor az aznap érvényes beállítással töltődik ki, mentéskor csak a kijelölt napok íródnak felül, a szabály nem változik. Ugyanitt választható az új árszabály létrehozása, vagy egy meglévő árszabály, ami közvetlenül szerkeszthető, duplikálható és törölhető (hatókör: csak ez a szoba / minden szoba). A naptárban egy napra kattintva is megnyitható erre a napra."),
            new(Added, "Varázsló → Árak: „Duplikálás” gomb a szabályok táblázatában — egy meglévő szabály másolatából indít új szabályt."),
        }),
        new("0.30.0", new DateOnly(2026, 10, 1), "Töltési díj, galéria-feliratok és -csoportok, szállás-címkék, AI email-sablon", new List<ChangeItem>
        {
            new(Added, "Varázsló → Szolgáltatás: az „Elektromos autótöltési lehetőség” (a korábbi „Elektromos jármű töltőpont” új neve) bejelölésekor megadható a díja (Ft/kWh) — a vendégoldalon a szolgáltatások közt a díjjal együtt jelenik meg (AddPropertyEvChargingAndTags migráció)."),
            new(Changed, "Több szobás szállásnál (vendégház, panzió) a vendégoldali szolgáltatás-listában a szálláshely-szintű szolgáltatások (parkoló, autótöltés...) is megjelennek, nem csak a szobákéi."),
            new(Added, "Weboldal-szerkesztő → Galéria: minden képhez felirat adható, ami a kép jobb alsó sarkában jelenik meg; a galérián belül csoportok is létrehozhatók (pl. „X hotel”, alatta a képei, majd „Y hotel”...). A felirat és a csoportok együtt is használhatók."),
            new(Added, "Szálláshelyek → „🏷 Címkék”: szállásonként tetszőleges címke (felirat, háttér- és betűszín, masni vagy 45°-os átlós sáv) hozható létre, módosítható és törölhető; a kiválasztott aktív címke a foglalási oldal „Szállásaink” kártyáján, a kép bal felső sarkában jelenik meg. A kártyán a kijelölt borítókép látszik (eddig mindig az első kép)."),
            new(Added, "Email sablonok → „✨ Tervezd meg AI-val”: leírás alapján az AI megtervezi a levél tárgyát és HTML törzsét a partner weboldalának színeivel és a rendszer jelölőivel ({{vendegNev}}, {{erkezes}}, {{ar}}...). Az eredmény a szerkesztőbe töltődik (visszavonható), mentés előtt átnézhető. Partnerenként napi 10 generálás (OpenAI:EmailDailyLimit, AddAiEmailGenerations migráció)."),
            new(Security, "Az AI sablon-tervező feladatát a rendszerüzenet rögzíti — a partner leírása csak kívánság, más feladatra nem használható; a generált HTML-ből a szkript, eseménykezelő és javascript: link szerver-oldalon kiszűrődik."),
        }),
        new("0.31.0", new DateOnly(2026, 10, 1), "Admin: belépés partnerként, AI-os oldalszerkesztés", new List<ChangeItem>
        {
            new(Added, "Admin → Előfizetés-kezelés: „👁 Belépés” gomb partnerenként — az admin a partner admin-felületén dolgozik (minden menüpontot úgy lát és szerkeszthet, mint a partner: szállások, naptár, weboldalak, beállítások...). Felül piros sáv jelzi az admin módot, „↩ Vissza az adminhoz” gombbal. Admin fiókba így nem lehet belépni; a munkamenet 8 óráig él."),
            new(Security, "A partner nevében végzett műveletek a naplóban „[Admin: email]” előtaggal jelennek meg; a visszalépés csak akkor engedett, ha az eredeti fiók ma is admin (Admin:Emails)."),
            new(Added, "Weboldal-szerkesztő → „✨ AI szerkesztés” (CSAK admin-módban, korlátlan): szöveges utasításra az AI átírja az oldal szekcióit és/vagy a közös designt (szövegek, új szekciók, színek, menü...), a partner szállásainak adataival és fotóival. Az eredmény az előnézetben azonnal látszik, egy lépésben visszavonható. Partnerek számára a gomb nem jelenik meg, a végpont pedig 403-at ad."),
        }),
        new("0.32.0", new DateOnly(2026, 10, 17), "„Ár ettől”: a legközelebbi foglalható ár", new List<ChangeItem>
        {
            new(Changed, "Szállásoldal → „Ár ettől”: időszak választása nélkül a legközelebbi foglalható éjszaka ára látszik „Ár egyeztetés alatt” helyett; választott időszaknál annak ára, ha arra nincs ár, akkor a választott kezdőnaptól a legközelebbi foglalható ár."),
            new(Changed, "Szállástér főoldal: ha a böngészési időszakban (alapból a következő 60 nap, ill. a kiválasztott hónapok) nincs ár, a kártyán és a térképen a legközelebbi foglalható ár jelenik meg (legfeljebb egy évre előre)."),
        }),
        new("0.33.0", new DateOnly(2026, 10, 18), "Súgó és interaktív bemutatók", new List<ChangeItem>
        {
            new(Added, "Súgó és bemutató (oldalsáv → „📘 Súgó és bemutató”, ill. a jobb alsó ＋ menü 📘 gombja): témaválasztó 16 témával (vezérlőpult, munkaterületek, vendéglátó egység, szálláshelyek, a varázsló mind a 14 lépése, árazás, szobák, naptár, csatorna-szinkron, takarítás, IFA, weboldal, beállítások, email sablonok, előfizetés, gyorsmenü), kereshető."),
            new(Added, "Képes, lépésenkénti bemutatók: valódi képernyőképeken kiemelt régió, a leíró panelből nyíl mutat rá; Vissza/Tovább gombok, ← → és Esc billentyűk, lépésjelző. Minden oldalról és felugró ablakról (naptár-fiók, tömeges árazás, árszabály, címkék, email-szerkesztő, előfizetés…) — 56 kép, 232 lépés (wwwroot/images/sugo, wwwroot/js/onboarding-tours.js)."),
            new(Added, "Élő menü-bemutató: végigvezet az oldalsáv menüpontjain; regisztráció után, illetve az első belépéskor magától elindul, a Súgóból bármikor újraindítható."),
        }),
        new("0.33.1", new DateOnly(2026, 10, 30), "Mobilos dátumválasztó javítása", new List<ChangeItem>
        {
            new(Fixed, "Szállástér kereső (mobil): a naptár balra kicsúszott a képernyőről, és az „Előző hónap” gomb nem volt elérhető — most teljes szélességben, középen jelenik meg."),
            new(Fixed, "Szállásoldal (mobil): a dátumválasztó a képernyő közepén, elsötétített háttér előtt nyílik meg, nem lóg ki; a hónapok kitöltik a szélességet, a lapozó gombok nagyobbak és nem takarják a napok fejlécét."),
            new(Fixed, "Szállásoldal (mobil): a vendég-választók sora tördel, így az oldal nem görgethető oldalra; a „Módosítás” gomb teljes szélességű."),
            new(Changed, "Szállástér kereső (mobil): a dátum-panel „Dátumok kiválasztása” gombja görgetés közben is a panel alján marad; a találati lista eszköztára (rendezés, nézetváltó, Szűrők) tördel, nem okoz oldalirányú görgetést."),
        }),
        new("0.34.0", new DateOnly(2026, 10, 31), "Stripe-kapcsolat bontása", new List<ChangeItem>
        {
            new(Added, "Beállítások → Online fizetés: „Stripe kapcsolat bontása” gomb (megerősítéssel) az összekötött és a hiányos regisztrációjú fióknál is. Bontás után a kártyás fizetés kikapcsol, és a „Stripe összekötése” új fiókot hoz létre — így lehet fiókot cserélni vagy újracsatlakozni."),
            new(Changed, "A bontás tiltott, amíg egy vendég kártyás fizetése folyamatban van; a már kifizetett foglalások visszatérítése bontás után is működik."),
        }),
        new("0.35.0", new DateOnly(2026, 11, 3), "Szálloda típus, szobaszámok és kézi foglalásrögzítés", new List<ChangeItem>
        {
            new(Added, "Új szállástípus: Szálloda — több szobás, mint a panzió (szobatípusok darabszámmal, árszabályok, étkezés), konkrét szobaszámokkal."),
            new(Added, "Szobaszámok (varázsló → Szobák, ill. a szoba szerkesztése): szobatípusonként megadhatók („101-108, 201”); ilyenkor a darabszám a szobák száma. A szobaszám a szálláshelyen belül egyedi, a vendég nem látja."),
            new(Added, "Szobakiosztás: jóváhagyáskor a foglalás automatikusan szabad szobát kap; a naptárban a foglalás részleteinél kézzel módosítható, ill. „Automatikus kiosztás” gombbal pótolható. Egy szoba egy időszakra csak egy élő foglaláshoz rendelhető."),
            new(Changed, "Naptár: a hónap foglalásai és a jóváhagyásra várók listája mutatja a kiosztott szobákat, a ki nem osztottakat jelölve."),
            new(Added, "Kézi foglalásrögzítés minden szállástípushoz (Naptár → „➕ Foglalás rögzítése”, ill. egy napra kattintva „Vendég rögzítése erre a napra”): szobatípus, időszak, szobák száma, létszám, vendégadatok, forrás (telefon/email, Booking.com, Airbnb, egyéb). A foglalás azonnal Foglalt státuszú, takarítási blokkal; email-cím esetén visszaigazoló levél is küldhető."),
            new(Added, "A rögzítő űrlap élőben mutatja a szabad egységeket és szobaszámokat, kiszámolja a szállásdíjat és az IFA-t (átírható), és jelzi, ha a foglalás sérti a szabályokat (min. éjszaka, előfoglalás, nem kiadható nap) — ez felülbírálható, a túlfoglalás viszont nem."),
            new(Added, "Szobaszámos szobatípusnál rögzítéskor konkrét szoba választható; üresen hagyva a rendszer osztja ki az első szabadot."),
            new(Fixed, "Naptár: email-cím (vagy más vendégadat) nélküli foglalásnál a nap-panel nem nyílt meg; a cím sorában az üres részek nem jelennek meg."),
            new(Changed, "Kézi rögzítés: ha a foglalás sérti a szabályokat (min. éjszaka, előfoglalás), az ár akkor is kiszámolódik a szabályok tartózkodás-feltételei nélkül."),
            new(Changed, "Panzió: a típus leírása pontosítva — szobatípusok darabszámmal, a foglalások a típus készletéből fogynak."),
        }),
        new("0.36.0", new DateOnly(2026, 11, 3), "Szobatábla: homlokzat és folyosós nézet", new List<ChangeItem>
        {
            new(Added, "Szobatábla (oldalsáv → Szobatábla, ill. a naptárból): a szobaszámos szálláshely szobái emeletenként — az emeletet a szobaszám adja (0xx földszint, 1xx 1. emelet…). Két nézet, egy kattintással váltható (a választást megjegyzi): homlokzat (ajtók a szobaszámmal, kilincsre akasztott tábla, krétatábla az időszakkal, nyíló ajtó) és félig felülnézetes folyosós alaprajz (babaház-szobák, lebegő infótáblák, liftpanel emeletváltással, nagyítás és forgatás)."),
            new(Added, "Napválasztó két hétre (hetente lapozható), foglaltság, érkezők, távozók, jóváhagyásra várók és szoba nélküli foglalások száma; kereső vendégnévre és szobaszámra."),
            new(Added, "A szobára kattintva a foglalás adatai az ajtóból nyílnak; innen áthelyezhető azonos típusú szabad szobába, jóváhagyható, megnyitható a naptárban, szabad szobánál pedig a naptár előtöltött rögzítő űrlapja nyílik (szoba + nap)."),
            new(Changed, "Szobatábla gyorsítás: a táblák csak rámutatáskor lengenek, az épület nem követi az egeret, könnyebb fények és árnyékok, gyorsabb ajtónyitás és kártya, az állapotok gyorsítótárazva — gyengébb gépen is folyamatos."),
            new(Added, "Szoba nélküli foglalások sávja „Kiosztás” gombbal; a külső naptárból (iCal) érkezett, szobához nem köthető foglalások jelzése."),
        }),
    };
}
