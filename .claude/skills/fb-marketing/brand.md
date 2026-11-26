# Szállástér – márka összefoglaló

Forrás: `wwwroot/css/landing.css`, `Views/Home/*.cshtml`, `Services/PublicPages.cs`. Ha ezek változnak, a forrás a mérvadó.

## Termék
- Név: **Szállástér** (logó: 🏡 egy arany, lekerekített négyzetben + „Szállástér” felirat)
- Szállásadói (B2B) oldal, ide mutasson a CTA: https://admin.szallaster.hu (+ `/funkciok`, `/arak`, `/Account/Register`)
- Vendégportál (szálláskereső): https://szallaster.hu – itt jelennek meg a partnerek szállásai
- Kinek: magyar szállásadók (apartman, vendégház, panzió, kisebb szálloda)
- Fő ígéret: „Szálláskezelő és foglalási rendszer szállásadóknak” – foglalások, árak, vendégek egy helyen, saját online foglalható szállásoldal, automatikus vendégértesítés, bevételkövetés.
- Bizalmi pontok (a weboldalról): Bankkártya nélkül · Nincs belépési díj · Nincs hűségidő · Magyar nyelven · ingyenes csomaggal indulhatsz
- Fő funkciók (Funkciok.cshtml): Naptár és foglaláskezelés · Árazás és szabályok · Szálláshelyek és egységek · Weboldal-szerkesztő · Levelek és értesítések · Vendégértékelések · Statisztika a vezérlőpulton · IFA kimutatás · Munkaterületek
- További (kódból): iCal szinkron, takarítási tábla, online fizetés (Stripe), szobatábla (room board), AI segéd e-mailekhez, gyerekkedvezmény-szabályok

## Ellenőrzött tények (képernyőképekből, ezekre lehet építeni)
- iCal szinkron: **Booking.com és Szállás.hu** (+ egyéb, névvel megadható iCal csatorna), **12 percenként** automatikusan; a kiadott link csak foglalt időszakot ad ki, vendégadatot nem.
- Levélsablonok (`emails.webp`): Visszaigazolás (foglalás beérkezett) · Sikeres foglalás (jóváhagyva) · Elutasítás (indoklással) · Értékelés kérése (távozás után) · Takarítási emlékeztető (a takarítónak). **Érkezés előtti vendég-emlékeztető nincs** – ne állítsd.
- Vendéglink: `szallaster.hu/<azonosító>` (pl. szallaster.hu/dunaparti), belépés nélkül foglalható, az azonosító átírható.
- IFA: havi bontás az érkezés hónapja szerint, adóköteles vendégéjszakák, befizetendő összeg; a mentességi korhatár alatti gyermekek nélkül.
- Alap csomag: 0 Ft/hó, határidő nélkül, jutalék csak megvalósult (jóváhagyott, nem lemondott) foglalás után; minden funkció minden csomagban.

## Színek
| Szerep | Szín |
|---|---|
| Elsődleges (mélyzöld) | `#1f513f` |
| Elsődleges sötét | `#163b2e` |
| Legsötétebb háttér | `#16241e` |
| Arany kiemelés | `#c8a24b` (hover `#b3903f`) |
| Világos háttér | `#f4f6f5` |
| Szöveg | `#23312a` |
| Halvány szöveg | `#6d7a73` |
| Naptár: foglalt | `#d24a5c` · szabad `#3daa78` · függő `#e7a33a` · takarítás `#4d8fd8` |

Stílus (hirdetésképek): a `templates/Template.PNG` szerint – sötét mélyzöld háttér, arany címke és kiemelés, fehér UI-kártyák, alul logó + admin.szallaster.hu. Részletek: SKILL.md 3.5.

## Betűk
- **Segoe UI** (`'Segoe UI', system-ui, sans-serif`) – ez a felület betűje, a hirdetésképeken is ezt használd, félkövér címekkel.
- Serif díszbetűt (Playfair, Cormorant) a hirdetésképeken ne használj – „AI-os”, nem a felület része.

## Hangnem
- Tegeződő, barátságos, közvetlen, szakmailag hiteles.
- Szállásadói nyelv: foglalás, vendég, éjszaka, IFA, takarítás, Booking/Airbnb, szezon.
- Rövid mondatok, konkrét problémák, konkrét megoldás.

## Tilos
- Kitalált ügyfélvélemény, név, logó, szám vagy statisztika.
- Nem létező funkció ígérete.
- Versenytárs nevének negatív említése.
- Túl sok emoji, CSUPA NAGYBETŰ, clickbait, túlzó jelzők.
- „AI-os” vizuális sablonok: ragyogó foltok, színátmenetes díszhátterek, serif díszcím, emoji-címkék.
