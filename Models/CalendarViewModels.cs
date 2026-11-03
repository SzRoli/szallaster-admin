namespace foglalas.Models;

/// <summary>A szobatábla (homlokzat / folyosó nézet) oldala.</summary>
public class RoomBoardVm
{
    public sealed record PropertyOption(int Id, string Name, ApartmentType Type);

    /// <summary>A szobaszámokkal rendelkező szálláshelyek.</summary>
    public List<PropertyOption> Properties { get; set; } = new();
    public int? SelectedPropertyId { get; set; }

    /// <summary>A kliensnek átadott adatmodell (lásd CalendarController.BuildBoardAsync).</summary>
    public object? Data { get; set; }
}

/// <summary>Kézi foglalásrögzítés a naptárból (telefonos/emailes megkeresés, másik csatorna).</summary>
public class ManualBookingDto
{
    public int ApartmentId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    /// <summary>Hány egység (szoba) a szobatípusból.</summary>
    public int Units { get; set; } = 1;

    /// <summary>Kézzel választott szobák (szobaszámos típusnál) — a hiányzók automatikusan.</summary>
    public List<int> RoomUnitIds { get; set; } = new();

    public int Adults { get; set; } = 1;
    public int Children { get; set; }
    public int FreeChildren { get; set; }

    public string? LastName { get; set; }
    public string? FirstName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Country { get; set; }
    public string? Zip { get; set; }
    public string? City { get; set; }
    public string? Address { get; set; }
    public string? Note { get; set; }
    public string? ArrivalWindow { get; set; }

    /// <summary>Szállásdíj — üresen a rendszer által kalkulált ár.</summary>
    public decimal? TotalPrice { get; set; }

    /// <summary>Idegenforgalmi adó — üresen a kalkulált összeg.</summary>
    public decimal? TouristTaxAmount { get; set; }

    public BookingSource Source { get; set; } = BookingSource.Manual;

    /// <summary>Visszaigazoló email a vendégnek (csak ha van email-cím).</summary>
    public bool SendEmail { get; set; }

    /// <summary>A foglalási szabályok (min./max. éj, előfoglalás, nem kiadható nap) felülbírálása.
    /// A szabad készletet ez sem írja felül — túlfoglalás nem lehetséges.</summary>
    public bool IgnoreRules { get; set; }
}

/// <summary>A partner-naptár havi nézetének view-modellje.</summary>
public class CalendarVm
{
    public List<Apartment> Apartments { get; set; } = new();
    public Apartment? Selected { get; set; }

    public int Year { get; set; }
    public int Month { get; set; }

    /// <summary>A rács napjai (hétfő-kezdésű hetek, a hónapot lefedve).</summary>
    public List<DayCell> Days { get; set; } = new();

    /// <summary>Jóváhagyásra váró foglalások (a partner összes apartmanjára).</summary>
    public List<Booking> PendingBookings { get; set; } = new();

    /// <summary>A hónapot érintő foglalások a kiválasztott apartmanra.</summary>
    public List<Booking> MonthBookings { get; set; } = new();

    /// <summary>A hónapot érintő kézi zárolások a kiválasztott apartmanra.</summary>
    public List<CalendarBlock> MonthBlocks { get; set; } = new();

    /// <summary>A kiválasztott szobatípus aktív szobái (szobaszámai) — üres, ha nincs szobaszám.</summary>
    public List<RoomUnit> Rooms { get; set; } = new();

    /// <summary>Foglalásonként (Id) a hozzárendelhető szobák (a foglalás saját szobáival együtt).</summary>
    public Dictionary<int, List<RoomUnit>> FreeRooms { get; set; } = new();

    public class DayCell
    {
        public DateOnly Date { get; set; }
        public bool InMonth { get; set; }
        public bool IsWeekend { get; set; }
        public bool IsHoliday { get; set; }

        /// <summary>A naptár-szabály szerint kiadható éjszaka.</summary>
        public bool Open { get; set; }

        /// <summary>A napot (éjszakát) elfoglaló foglalás, ha van.</summary>
        public Booking? Booking { get; set; }

        public CalendarBlock? Block { get; set; }

        /// <summary>Az ezen a napon esedékes takarítások. Hogy az érkezés elé vagy a távozás
        /// után esnek-e, a naptár-szabály takarítási beállítása dönti el.</summary>
        public List<CleaningTask> Cleanings { get; set; } = new();

        /// <summary>Az éjszaka effektív ára (napi egyedi ár, ha van, különben a szabályból).</summary>
        public decimal? Price { get; set; }

        /// <summary>A partnernaptárban az ár alapértelmezetten személyenként jelenik meg.</summary>
        public bool PricePerPerson { get; set; }

        /// <summary>Igaz, ha a napra egyedi (naptárból beállított) ár érvényes.</summary>
        public bool HasOverride { get; set; }
    }
}
