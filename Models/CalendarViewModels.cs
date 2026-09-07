namespace foglalas.Models;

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
