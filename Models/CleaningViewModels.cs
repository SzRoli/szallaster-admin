namespace foglalas.Models;

/// <summary>Egy takarítási feladat — egy jóváhagyott foglaláshoz tartozó idősáv.</summary>
public class CleaningTask
{
    public int BookingId { get; set; }

    /// <summary>A takarítás kezdete (helyi idő).</summary>
    public DateTime Start { get; set; }

    /// <summary>A takarítás vége (helyi idő).</summary>
    public DateTime End { get; set; }

    /// <summary>Melyik naptári napra kerül a feladat (a kezdés napja).</summary>
    public DateOnly Date => DateOnly.FromDateTime(Start);

    public CleaningTiming Timing { get; set; }

    public string UnitName { get; set; } = string.Empty;
    public string PropertyName { get; set; } = string.Empty;

    /// <summary>A szállás címe — a takarító ebből tudja, hova menjen.</summary>
    public string? Address { get; set; }

    /// <summary>Hány vendég volt/lesz — a takarítás mennyiségéhez ad támpontot.</summary>
    public int Guests { get; set; }

    /// <summary>A tartózkodás első és utolsó napja — csak tájékoztatásul, vendégadat nélkül.</summary>
    public DateOnly StayStart { get; set; }
    public DateOnly StayEnd { get; set; }

    /// <summary>Ugyanazon a napon távozik is és érkezik is vendég — szoros a fordulás.</summary>
    public bool SameDayTurnover { get; set; }

    public string TimeRange => $"{Start:HH:mm}–{End:HH:mm}";
}

/// <summary>A takarítói naptár (bejelentkezés nélküli, tokenes oldal) nézete.</summary>
public class CleaningBoardVm
{
    public string Token { get; set; } = string.Empty;

    public string UnitName { get; set; } = string.Empty;
    public string PropertyName { get; set; } = string.Empty;
    public string? Address { get; set; }

    public int Year { get; set; }
    public int Month { get; set; }

    /// <summary>A hónap napjai hétfő-kezdésű rácsban (a hónapot lefedve).</summary>
    public List<DayCell> Days { get; set; } = new();

    /// <summary>A hónap feladatai időrendben (a rács alatti lista).</summary>
    public List<CleaningTask> Tasks { get; set; } = new();

    /// <summary>A mai naptól előre eső legközelebbi feladatok — a mobilos nézet ezzel indul.</summary>
    public List<CleaningTask> Upcoming { get; set; } = new();

    public string? CleanerName { get; set; }

    public class DayCell
    {
        public DateOnly Date { get; set; }
        public bool InMonth { get; set; }
        public bool IsWeekend { get; set; }
        public List<CleaningTask> Tasks { get; set; } = new();
    }
}

/// <summary>Egy foglalható egység sora a partneri Takarítás oldalon.</summary>
public class CleaningUnitVm
{
    public int ApartmentId { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public string PropertyName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    /// <summary>A takarítónak továbbküldhető titkos link.</summary>
    public string BoardUrl { get; set; } = string.Empty;

    /// <summary>A szálláshely azonosítója — a takarítási beállítások a varázsló
    /// takarítás lépésében, tehát a szálláshelyen élnek.</summary>
    public int? PropertyId { get; set; }

    public int CleaningMinutes { get; set; }
    public CleaningTiming Timing { get; set; }
    public int OffsetMinutes { get; set; }
    public int NotifyMinutesBefore { get; set; }

    public string? CleanerName { get; set; }
    public string? CleanerEmail { get; set; }
    public string? CleanerPhone { get; set; }

    /// <summary>A következő takarítás — a partner rögtön látja, él-e a beállítás.</summary>
    public CleaningTask? NextTask { get; set; }
}

/// <summary>A partneri "Takarítás" oldal adatai.</summary>
public class CleaningPageVm
{
    public List<CleaningUnitVm> Units { get; set; } = new();

    public int WithoutEmail => Units.Count(u => string.IsNullOrWhiteSpace(u.CleanerEmail));
}
