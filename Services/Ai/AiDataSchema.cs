namespace foglalas.Services.Ai;

/// <summary>
/// Az AI súgó adat-homokozója. A modell SOSEM a valódi táblákat kérdezi le, hanem az itt
/// definiált, "v" előtagú nézeteket — ezek CTE-ként kerülnek a lekérdezés elé, és mind a
/// bejelentkezett partner (@pid) saját soraira vannak szűrve. Így akkor sem szivároghat ki
/// másik partner adata, ha a modell rossz vagy szándékosan tág WHERE-t ír.
///
/// Két szabály tartja együtt a rendszert:
///  1. A lekérdezés csak az AllowedViews nevekre hivatkozhat (AiSqlGuard ellenőrzi).
///  2. Minden nézet definíciója maga tartalmazza a partner-szűrést (itt, egy helyen).
/// </summary>
public static class AiDataSchema
{
    /// <summary>Amire a modell hivatkozhat FROM/JOIN után. Minden más név elutasított lekérdezés.</summary>
    public static readonly IReadOnlySet<string> AllowedViews = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "vWorkspaces", "vProperties", "vApartments", "vBookings", "vCalendarBlocks", "vDayPrices",
        "vReviews", "vReviewScores", "vHostUnits", "vPages", "vGuestVisits", "vRatePlans", "vRatePlanPrices",
        "vPriceRules", "vPriceRuleItems", "vAvailabilityRules", "vRoomOffers", "vTouristTaxes",
        "vSubscriptions"
    };

    /// <summary>
    /// A nézeteket definiáló CTE-blokk. A partner lekérdezése közvetlenül ez után fűződik,
    /// tehát a modell SELECT-je csak ezeket a neveket látja. A fel nem használt CTE-ket az
    /// SQL Server nem értékeli ki, így nincs teljesítmény-ára annak, hogy mindet felsoroljuk.
    /// </summary>
    public const string CtePrefix = """
        WITH vWorkspaces AS (
            SELECT w.Id, w.Name, w.Slug, w.ReviewsEnabled, w.IsActive, w.CreatedAtUtc
            FROM Workspaces w WHERE w.PartnerId = @pid
        ),
        vProperties AS (
            SELECT p.Id, p.WorkspaceId, p.Name,
                   CASE p.Type WHEN 0 THEN 'Apartman' WHEN 1 THEN 'Faház' WHEN 2 THEN 'Nyaraló'
                               WHEN 3 THEN 'Panzió' WHEN 4 THEN 'Vendégház' WHEN 5 THEN 'Apartmanház' WHEN 6 THEN 'Szálloda'
                               ELSE 'Egyéb' END AS TypeName,
                   p.ShortDescription, p.Country, p.Zip, p.City, p.Street, p.HouseNumber,
                   p.Latitude, p.Longitude, p.ContactName, p.ContactEmail, p.ContactPhone,
                   p.HostUnitId, p.CheckInFrom, p.CheckInTo, p.CheckOutFrom, p.CheckOutTo,
                   p.CleaningMinutes, p.CleaningTiming, p.CleaningOffsetMinutes,
                   p.CleanerNotifyMinutesBefore, p.CleanerName,
                   CASE p.Currency WHEN 1 THEN 'EUR' ELSE 'HUF' END AS Currency,
                   p.FreeChildAgeLimit,
                   p.IsActive, p.Slug, p.WizardStep, p.WizardCompleted, p.CreatedAtUtc, p.UpdatedAtUtc
            FROM Properties p
            JOIN Workspaces w ON w.Id = p.WorkspaceId
            WHERE w.PartnerId = @pid
        ),
        vApartments AS (
            SELECT a.Id, a.WorkspaceId, a.PropertyId, a.Name, a.ShortDescription,
                   CASE a.Type WHEN 0 THEN 'Apartman' WHEN 1 THEN 'Faház' WHEN 2 THEN 'Nyaraló'
                               WHEN 3 THEN 'Panzió' WHEN 4 THEN 'Vendégház' WHEN 5 THEN 'Apartmanház' WHEN 6 THEN 'Szálloda'
                               ELSE 'Egyéb' END AS TypeName,
                   a.UnitCount, a.IsActive, a.SizeSqm, a.BedroomCount, a.BathroomCount,
                   CASE a.PriceMode WHEN 1 THEN 'fő/éj' ELSE 'éjszaka' END AS PriceModeName,
                   a.PriceRuleId, a.AvailabilityRuleId, a.City, a.CreatedAtUtc, a.UpdatedAtUtc
            FROM Apartments a
            JOIN Workspaces w ON w.Id = a.WorkspaceId
            WHERE w.PartnerId = @pid
        ),
        vBookings AS (
            SELECT b.Id, b.WorkspaceId, b.ApartmentId, b.StartDate, b.EndDate,
                   DATEDIFF(day, b.StartDate, b.EndDate) AS Nights,
                   b.Adults, b.Children, b.FreeChildren, b.Units,
                   CASE b.Status WHEN 0 THEN 'Függőben' WHEN 1 THEN 'Jóváhagyott'
                                 WHEN 2 THEN 'Elutasított' WHEN 3 THEN 'Lemondott' END AS StatusName,
                   CASE b.Source WHEN 0 THEN 'Saját oldal' WHEN 1 THEN 'Kézi' WHEN 2 THEN 'Booking.com'
                                 WHEN 3 THEN 'Airbnb' ELSE 'Egyéb' END AS SourceName,
                   b.TotalPrice, b.TouristTaxAmount, b.OfferLabel,
                   b.LastName, b.FirstName, b.Email, b.Phone, b.City, b.Zip, b.Country,
                   b.Note, b.ArrivalWindow, b.RejectReason,
                   b.CreatedAtUtc, b.DecidedAtUtc
            FROM Bookings b
            JOIN Workspaces w ON w.Id = b.WorkspaceId
            WHERE w.PartnerId = @pid
        ),
        vCalendarBlocks AS (
            SELECT c.Id, c.WorkspaceId, c.ApartmentId, c.StartDate, c.EndDate, c.Note, c.CreatedAtUtc
            FROM CalendarBlocks c
            JOIN Workspaces w ON w.Id = c.WorkspaceId
            WHERE w.PartnerId = @pid
        ),
        vDayPrices AS (
            SELECT d.Id, d.WorkspaceId, d.ApartmentId, d.Date, d.Price, d.CreatedAtUtc
            FROM DayPrices d
            JOIN Workspaces w ON w.Id = d.WorkspaceId
            WHERE w.PartnerId = @pid
        ),
        vReviews AS (
            SELECT r.Id, r.WorkspaceId, r.PropertyId, r.ApartmentId, r.BookingId,
                   r.GuestName, r.Comment, r.CreatedAtUtc
            FROM Reviews r
            JOIN Workspaces w ON w.Id = r.WorkspaceId
            WHERE w.PartnerId = @pid
        ),
        vReviewScores AS (
            SELECT s.Id, s.ReviewId, s.CriterionId, k.Name AS CriterionName, s.Score
            FROM ReviewScores s
            JOIN Reviews r ON r.Id = s.ReviewId
            JOIN Workspaces w ON w.Id = r.WorkspaceId
            LEFT JOIN ReviewCriteria k ON k.Id = s.CriterionId
            WHERE w.PartnerId = @pid
        ),
        vHostUnits AS (
            SELECT h.Id, h.WorkspaceId, h.OfficialName, h.TaxNumber, h.NtakRegNumber,
                   h.NtakAccommodationType, h.NtakCategory, h.OperatorName,
                   h.ContactName, h.Email, h.Phone, h.BankAccount, h.CreatedAtUtc
            FROM HostUnits h
            JOIN Workspaces w ON w.Id = h.WorkspaceId
            WHERE w.PartnerId = @pid
        ),
        vPages AS (
            SELECT g.Id, g.WorkspaceId, g.Title, g.Slug, g.IsPublished, g.CreatedAtUtc, g.UpdatedAtUtc
            FROM Pages g
            JOIN Workspaces w ON w.Id = g.WorkspaceId
            WHERE w.PartnerId = @pid
        ),
        vGuestVisits AS (
            SELECT v.Id, v.TimestampUtc, v.VisitorId, v.Path, v.Controller, v.Action,
                   CASE v.Kind WHEN 1 THEN 'API' ELSE 'Oldal' END AS KindName,
                   v.StatusCode, v.DurationMs
            FROM PageViews v
            WHERE v.TargetPartnerId = @pid
        ),
        vRatePlans AS (
            SELECT rp.Id, rp.PropertyId, rp.ApartmentId, rp.StartDate, rp.EndDate, rp.Days,
                   rp.MinNights, rp.MaxNights, rp.MinLeadDays, rp.MaxLeadDays,
                   rp.MinOccupancy, rp.MaxOccupancy, rp.CreatedAtUtc
            FROM RatePlans rp
            JOIN vProperties p ON p.Id = rp.PropertyId
        ),
        vRatePlanPrices AS (
            SELECT o.Id, o.RatePlanId, o.GuestCount, o.Price
            FROM RatePlanOccupancyPrices o
            JOIN vRatePlans rp ON rp.Id = o.RatePlanId
        ),
        vPriceRules AS (
            SELECT r.Id, r.WorkspaceId, r.Name, r.CreatedAtUtc
            FROM PriceRules r
            JOIN Workspaces w ON w.Id = r.WorkspaceId
            WHERE w.PartnerId = @pid
        ),
        vPriceRuleItems AS (
            SELECT i.Id, i.PriceRuleId, i.MonthFrom, i.MonthTo, i.FixedPrice,
                   i.WeekdayPrice, i.WeekendPrice, i.HolidayPrice, i.HolidayExtendDays
            FROM PriceRuleItems i
            JOIN vPriceRules r ON r.Id = i.PriceRuleId
        ),
        vAvailabilityRules AS (
            SELECT r.Id, r.WorkspaceId, r.Name, r.OpenAllYear, r.MonthFrom, r.MonthTo,
                   r.WeekendsOnly, r.MinNights, r.MaxNights, r.CheckInTime, r.CheckOutTime,
                   r.CreatedAtUtc
            FROM AvailabilityRules r
            JOIN Workspaces w ON w.Id = r.WorkspaceId
            WHERE w.PartnerId = @pid
        ),
        vRoomOffers AS (
            SELECT o.Id, o.ApartmentId, o.Name, o.MinimumGuests, o.MinimumRoomPricePerNight,
                   CASE o.PriceMode WHEN 1 THEN 'fő/éj' ELSE 'éjszaka' END AS PriceModeName,
                   o.FlexibleReschedule, o.RefundableDaysBefore, o.IsActive, o.SortOrder
            FROM RoomOffers o
            JOIN vApartments a ON a.Id = o.ApartmentId
        ),
        vTouristTaxes AS (
            SELECT t.Id, t.PropertyId, t.IsActive,
                   CASE t.Mode WHEN 1 THEN 'a szállásdíj százaléka' ELSE 'Ft/fő/éj' END AS ModeName,
                   t.Amount, t.ValidFrom, t.ValidTo, t.ExemptionAgeLimit
            FROM TouristTaxes t
            JOIN vProperties p ON p.Id = t.PropertyId
        ),
        vSubscriptions AS (
            SELECT s.Id, pl.Name AS PlanName, pl.MonthlyFee, pl.CommissionPercent,
                   CASE s.Status WHEN 0 THEN 'Aktív' WHEN 1 THEN 'Lemondott' WHEN 2 THEN 'Szüneteltetett'
                                 ELSE 'Egyéb' END AS StatusName,
                   CASE s.Cycle WHEN 0 THEN 'Havi' WHEN 1 THEN 'Féléves' WHEN 2 THEN 'Éves' END AS CycleName,
                   s.StartedAtUtc, s.CurrentPeriodEndUtc, s.CancelAtPeriodEnd, s.CancelledAtUtc
            FROM Subscriptions s
            LEFT JOIN SubscriptionPlans pl ON pl.Id = s.PlanId
            WHERE s.PartnerId = @pid
        )
        """;

    /// <summary>A modellnek adott séma-leírás (a rendszerüzenet része).</summary>
    public const string Doc = """
        Elérhető nézetek (MINDEGYIK eleve a bejelentkezett partner saját adataira van szűrve,
        tehát NE tegyél bele partner- vagy felhasználó-szűrést):

        vWorkspaces(Id, Name, Slug, ReviewsEnabled, IsActive, CreatedAtUtc)
          — a partner munkaterületei. Slug = a vendéglink azonosítója.

        vProperties(Id, WorkspaceId, Name, TypeName, ShortDescription, Country, Zip, City, Street,
          HouseNumber, Latitude, Longitude, ContactName, ContactEmail, ContactPhone, HostUnitId,
          CheckInFrom, CheckInTo, CheckOutFrom, CheckOutTo, CleaningMinutes, CleaningTiming,
          CleaningOffsetMinutes, CleanerNotifyMinutesBefore, CleanerName, Currency, FreeChildAgeLimit,
          IsActive, Slug, WizardStep, WizardCompleted, CreatedAtUtc, UpdatedAtUtc)
          — szálláshelyek. "Hány szállásom van?" = COUNT(*) a vProperties-ből.
          FreeChildAgeLimit = ez alatti korú gyermek díjmentes a szállásdíjban (NULL = nincs ilyen kedvezmény),
          a szálláshely MINDEN egységére (apartman/szoba-típusára) egységesen érvényes.

        vApartments(Id, WorkspaceId, PropertyId, Name, ShortDescription, TypeName, UnitCount,
          IsActive, SizeSqm, BedroomCount, BathroomCount, PriceModeName, PriceRuleId,
          AvailabilityRuleId, City, CreatedAtUtc, UpdatedAtUtc)
          — foglalható egységek (szobák/apartmanok) a szálláshelyek alatt.

        vBookings(Id, WorkspaceId, ApartmentId, StartDate, EndDate, Nights, Adults, Children,
          FreeChildren, Units,
          StatusName, SourceName, TotalPrice, TouristTaxAmount, OfferLabel, LastName, FirstName,
          Email, Phone, City, Zip, Country, Note, ArrivalWindow, RejectReason, CreatedAtUtc, DecidedAtUtc)
          — foglalások. StatusName: 'Függőben' | 'Jóváhagyott' | 'Elutasított' | 'Lemondott'.
          SourceName: 'Saját oldal' | 'Kézi' | 'Booking.com' | 'Airbnb' | 'Egyéb'.
          StartDate = érkezés, EndDate = távozás napja (az az éjszaka már NEM foglalt).
          A TotalPrice nem tartalmazza az idegenforgalmi adót (az a TouristTaxAmount).
          FreeChildren = a szálláshely FreeChildAgeLimit-je alatti, díjmentes gyermekek száma
          (nem számít bele a TotalPrice-ba, a Children-től külön kategória).

        vCalendarBlocks(Id, WorkspaceId, ApartmentId, StartDate, EndDate, Note, CreatedAtUtc)
          — kézi zárolások a naptárban (karbantartás, saját használat).

        vDayPrices(Id, WorkspaceId, ApartmentId, Date, Price, CreatedAtUtc) — egy napra beállított egyedi ár.

        vReviews(Id, WorkspaceId, PropertyId, ApartmentId, BookingId, GuestName, Comment, CreatedAtUtc)
        vReviewScores(Id, ReviewId, CriterionId, CriterionName, Score) — pontszám (1-5) szempontonként.

        vHostUnits(Id, WorkspaceId, OfficialName, TaxNumber, NtakRegNumber, NtakAccommodationType,
          NtakCategory, OperatorName, ContactName, Email, Phone, BankAccount, CreatedAtUtc)
          — vendéglátó egységek (hivatalos/NTAK adatok).

        vPages(Id, WorkspaceId, Title, Slug, IsPublished, CreatedAtUtc, UpdatedAtUtc) — saját weboldalak.

        vGuestVisits(Id, TimestampUtc, VisitorId, Path, Controller, Action, KindName, StatusCode, DurationMs)
          — a partner PUBLIKUS oldalainak vendég-látogatásai (nem a saját admin használat).
          A Path formája kétféle lehet:
            * beállított vendéglink esetén '/{munkaterület-slug}' vagy '/{munkaterület-slug}/{oldal-slug}',
            * enélkül '/s/{WorkspaceId}/szallasok', '/s/{WorkspaceId}/apartman/{ApartmentId}',
              illetve '/s/{WorkspaceId}/{oldal-slug}'.
          Egy szoba nézettségéhez: Path LIKE '%/apartman/' + CAST(a.Id AS varchar(10)) vagy
          Path LIKE '%/apartman/' + CAST(a.Id AS varchar(10)) + '/%'.
          Egy szálláshely nézettségéhez a vProperties.Slug is használható: Path LIKE '%/' + p.Slug + '%'.
          Ha nem egyértelmű, add vissza a Path szerinti bontást, és magyarázd el, mit takar.
          Egyedi látogató = COUNT(DISTINCT VisitorId), megnyitás = COUNT(*).

        vRatePlans(Id, PropertyId, ApartmentId, StartDate, EndDate, Days, MinNights, MaxNights,
          MinLeadDays, MaxLeadDays, MinOccupancy, MaxOccupancy, CreatedAtUtc) — szálláshely
          árszabályai: StartDate–EndDate a szabály konkrét (nem ismétlődő) érvényességi
          tartománya. Days bitmaszk (melyik napokra vonatkozik): Hétfő=1, Kedd=2, Szerda=4,
          Csütörtök=8, Péntek=16, Szombat=32, Vasárnap=64, Ünnep előtti nap=128, Ünnepnap=256,
          Ünnep utáni nap=512 (pl. Days & 1 <> 0 → hétfőre is vonatkozik). A tényleges éjszakai
          árat a MinOccupancy–MaxOccupancy létszám-tartományhoz tartozó vRatePlanPrices sorok adják.

        vRatePlanPrices(Id, RatePlanId, GuestCount, Price) — egy árszabály adott létszámhoz
          (GuestCount, felnőtt+gyerek összesen) tartozó teljes éjszakai ára.

        vPriceRules(Id, WorkspaceId, Name, CreatedAtUtc)
        vPriceRuleItems(Id, PriceRuleId, MonthFrom, MonthTo, FixedPrice, WeekdayPrice, WeekendPrice,
          HolidayPrice, HolidayExtendDays)
        vAvailabilityRules(Id, WorkspaceId, Name, OpenAllYear, MonthFrom, MonthTo, WeekendsOnly,
          MinNights, MaxNights, CheckInTime, CheckOutTime, CreatedAtUtc)

        vRoomOffers(Id, ApartmentId, Name, MinimumGuests, MinimumRoomPricePerNight, PriceModeName,
          FlexibleReschedule, RefundableDaysBefore, IsActive, SortOrder) — foglalási típusok/ajánlatok.

        vTouristTaxes(Id, PropertyId, IsActive, ModeName, Amount, ValidFrom, ValidTo, ExemptionAgeLimit)

        vSubscriptions(Id, PlanName, MonthlyFee, CommissionPercent, StatusName, CycleName,
          StartedAtUtc, CurrentPeriodEndUtc, CancelAtPeriodEnd, CancelledAtUtc) — a partner előfizetései.

        Kapcsolatok: vProperties.WorkspaceId -> vWorkspaces.Id; vApartments.PropertyId -> vProperties.Id;
        vBookings.ApartmentId -> vApartments.Id; vReviews.PropertyId/ApartmentId -> a megfelelő nézet Id-ja.
        """;
}
