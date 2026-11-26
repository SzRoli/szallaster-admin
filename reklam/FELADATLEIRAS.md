# Feladatleírás – új hirdetés / poszt / kampány készítése

Ezt a lapot kell kitölteni (vagy Claude-nak bemásolni) minden új hirdetés, reklám vagy poszt előtt.
Claude Code-ban elég ennyit írni: **„Készíts hirdetést a hirdetes-keszites skill alapján, itt a brief: …”**
A módszer magyarázata: `HIRDETES-UTMUTATO.md`. A brand: `README.md`.

---

## 1. Alapadatok

| Kérdés | Válasz |
|---|---|
| Mi készüljön? | ☐ fizetett hirdetés ☐ organikus poszt ☐ videó/reel ☐ teljes kampány ☐ landing-változat |
| Platform(ok) | ☐ Facebook hírfolyam ☐ Instagram hírfolyam ☐ Stories/Reels ☐ TikTok |
| Cél | ☐ regisztráció ☐ visszatérés (újracélzás) ☐ ismertség (csak organikusan!) |
| Havi keret (ha fizetett) | … Ft → ebből jön a kreatívszám (300–500 e Ft: 6–8 db) |
| Cél-CPA (max. ár / regisztráció) | … Ft – előre rögzítjük, ez dönt a kreatívokról |
| Határidő | … |

## 2. Kinek szól? (egy szelet egy hirdetéscsomagban)

- Szállástípus: ☐ apartman ☐ faház ☐ vendégház ☐ nyaraló ☐ panzió ☐ kis szálloda
- Hely (ha számít): … (pl. Balaton, Hévíz, Mátra – a „Hol + kik + figyelem!” sorhoz)
- Jelenlegi helyzetük: ☐ füzet/Excel ☐ Messenger/telefon ☐ csak portálokon (Booking, Szállás.hu) ☐ drága havidíjas rendszer
- Tudatossági szint(ek), amire most írunk: ☐ 1 tudatlan ☐ 2 problématudatos ☐ 3 megoldástudatos ☐ 4 terméktudatos ☐ 5 teljesen tudatos (kampánynál: mind)

## 3. Mit ígérünk? (egy hirdetés = egy ígéret)

- Fő ígéret: … (alapértelmezés: *„Saját, online foglalható szállásoldal egy délután alatt – 0 Ft havidíjjal”*)
- Kockázatcsere: … (alapértelmezés: *csak megvalósult foglalás után 3%, bankkártya és hűségidő nélkül*)
- Landing: `https://admin.szallaster.hu/foglalasi-oldal` – ha az ígéret más, mint a landing H1-e, **új landing-változat is kell.**

## 4. Valós alapanyag (ettől lesz jó – ne találjuk ki)

- Vevői mondatok (min. 5–20): partnerek kérdései, panaszai, vélemények, mit kérdeznek telefonon: …
- Valós vélemény / eset engedéllyel (név, település, szállástípus): …
- Valós szám, amit kiírhatunk (pl. partnerszám, foglalásszám) + forrása: …
- Van valódi videó / fotó / képernyőfelvétel? …

## 5. Mit kérek vissza? (a skill ezt adja)

- Kreatívonként: azonosító · tudatossági szint · platform · horog · elsődleges szöveg · címsor · leírás · CTA-gomb · vizuál-leírás vagy HTML · videónál jelenetenkénti forgatókönyv · alt szöveg · UTM-link
- Mentés: `reklam/kampanyok/<ééééhhnn>-<kampany>.md`, képek: `reklam/forras/*.html` → `sh reklam/forras/render.sh` → `reklam/kepek/`
- Kampánynál: felépítés (kampány / hirdetéscsoport / keretmegosztás), döntési szabályok, újracélzás

## 6. Átadás előtti ellenőrzés

☐ Az első sor a célcsoportot szólítja meg, és az ő gondjáról szól (nem „A Szállástér…”, nem „mi”)
☐ Legalább 6 valóban különböző kreatív (más üzenet ÉS más kép/formátum)
☐ Minden állítás igaz (ár, jutalék, funkciók) – nincs kitalált vélemény, szám, szűkösség
☐ Nincs Meta-tiltott személyes megszólítás (kor, egészség, anyagi helyzet…)
☐ A link a landingre visz UTM-mel, nem a kezdőlapra
☐ A landing címsora ugyanazt ígéri, mint a hirdetés
☐ Méret / biztonsági sáv / felirat rendben (4:5 hírfolyam, 9:16 Reels/TikTok)
☐ Mérés él: Pixel + Conversions API a regisztrációra (fizetett kampány előtt)
