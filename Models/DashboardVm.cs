namespace foglalas.Models;

/// <summary>A vezérlőpult (áttekintés) view-modellje.</summary>
public class DashboardVm
{
    public int WorkspaceId { get; set; }
    public string? WorkspaceSlug { get; set; }

    public int PageCount { get; set; }
    public int PublishedPageCount { get; set; }
    public int ApartmentCount { get; set; }
    public int PendingBookingCount { get; set; }
    public int UpcomingBookingCount { get; set; }
    public int ReviewCount { get; set; }

    public List<Booking> PendingBookings { get; set; } = new();
    public List<Booking> UpcomingBookings { get; set; } = new();

    /// <summary>A vezérlőpult alsó felének statisztika-blokkja (korábban külön /Statistics oldal).</summary>
    public DashboardStatsVm Stats { get; set; } = new();
}

/// <summary>A partner saját statisztikái a vezérlőpulton, a választott időszakra.</summary>
public class DashboardStatsVm
{
    /// <summary>month | quarter | year | all</summary>
    public string Range { get; set; } = "month";

    /// <summary>Emberi felirat az időszakhoz (pl. „utolsó 30 nap”).</summary>
    public string RangeLabel { get; set; } = "";

    public DateOnly From { get; set; }

    /// <summary>Az időszak utolsó napja (inkluzív, megjelenítéshez).</summary>
    public DateOnly To { get; set; }

    // ---- KPI-k ----
    public List<(Currency Currency, decimal Amount)> RevenueByCurrency { get; set; } = new();
    public Currency PrimaryCurrency { get; set; } = Currency.HUF;
    public double? RevenueDeltaPct { get; set; }

    public int BookingCount { get; set; }
    public double? BookingDeltaPct { get; set; }

    public int UnitCount { get; set; }
    public double OccupancyPct { get; set; }
    public double? OccupancyDeltaPoints { get; set; }

    /// <summary>Átlagos értékelés 1–10 skálán (a szempont-pontszámok átlaga), null ha nincs értékelés.</summary>
    public double? AvgRating { get; set; }
    public int TotalReviewCount { get; set; }
    public int ReviewCount { get; set; }
    public double? ReviewDeltaPct { get; set; }

    // ---- Grafikon ----
    public List<string> TrendLabels { get; set; } = new();
    public List<decimal> TrendRevenue { get; set; } = new();
    public List<int> TrendBookings { get; set; } = new();

    /// <summary>A trend-pontok kezdőnapja — ebből épül a diagramon a naptárra mutató átkattintás.</summary>
    public List<DateOnly> TrendKeys { get; set; } = new();

    public List<DashboardTopStayRow> TopStays { get; set; } = new();

    public List<DashboardBookingRow> BookingRows { get; set; } = new();

    /// <summary>Az időszak összes foglalása — a táblázat ennél kevesebbet mutat.</summary>
    public int BookingRowsTotal { get; set; }

    // ---- További mutatók ----
    public double AvgStayNights { get; set; }
    public double AvgLeadDays { get; set; }
    public double CancellationRate { get; set; }
    public double RepeatGuestRate { get; set; }

    // ---- Foglaltsági naptár (hónapokra bontva) ----
    public List<DashboardHeatmapMonth> HeatmapMonths { get; set; } = new();

    /// <summary>A legtöbb foglalt egység-éjszaka egy napon — ehhez arányosítjuk a színt.</summary>
    public int HeatmapMax { get; set; }
}

/// <summary>Egy szálláshely sora a „Top szálláshelyek bevétel szerint” listában.</summary>
public class DashboardTopStayRow
{
    /// <summary>PropertyId, önálló (szálláshelyhez nem rendelt) egységnél a negált ApartmentId.</summary>
    public int Key { get; set; }

    public string Name { get; set; } = "";
    public int Bookings { get; set; }
    public decimal Revenue { get; set; }
    public Currency Currency { get; set; }

    /// <summary>A sáv hossza a legnagyobb bevételű szálláshelyhez arányosítva (0–100).</summary>
    public double Pct { get; set; }

    /// <summary>Átlagos értékelés 1–10 skálán, null ha még nincs értékelés.</summary>
    public double? Rating { get; set; }
}

/// <summary>Egy foglalás sora a vezérlőpult táblázatában.</summary>
public class DashboardBookingRow
{
    public int Id { get; set; }
    public string Guest { get; set; } = "";
    public string Stay { get; set; } = "";
    public string Unit { get; set; } = "";
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public int Nights { get; set; }
    public decimal Amount { get; set; }
    public Currency Currency { get; set; }
    public BookingStatus Status { get; set; }
}

/// <summary>Egy hónap a foglaltsági naptárban — saját kis naptárrácsként jelenik meg.</summary>
public class DashboardHeatmapMonth
{
    /// <summary>A hónap első napja.</summary>
    public DateOnly Month { get; set; }

    /// <summary>Rövid felirat (pl. „szept.”, januárnál évszámmal).</summary>
    public string Label { get; set; } = "";

    /// <summary>Hány üres cella kell a rács elejére, hogy a hónap a jó hétköznapon kezdődjön (hétfő = 0).</summary>
    public int LeadingBlanks { get; set; }

    public List<DashboardHeatmapCell> Days { get; set; } = new();

    /// <summary>Hány napján volt legalább egy foglalt egység.</summary>
    public int BookedDays { get; set; }

    /// <summary>A hónap összes foglalt egység-éjszakája.</summary>
    public int UnitNights { get; set; }

    /// <summary>Kihasználtság a hónapra (0–100), a kiadható egységek számához mérve.</summary>
    public double OccupancyPct { get; set; }
}

/// <summary>Egy nap a foglaltsági naptárban.</summary>
public class DashboardHeatmapCell
{
    public DateOnly Date { get; set; }

    /// <summary>Foglalt egység-éjszakák ezen a napon.</summary>
    public int Count { get; set; }

    /// <summary>A mai nap utáni (még előttünk álló) nap — halványabban jelenik meg.</summary>
    public bool IsFuture { get; set; }

    public bool IsToday { get; set; }
}
