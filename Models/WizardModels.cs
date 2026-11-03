namespace foglalas.Models;

// A szálláshely-varázsló lépésenkénti autosave kéréseinek DTO-i.
// Minden kérés JSON-ben érkezik; a PropertyId alapján a controller
// mindig ellenőrzi, hogy a szálláshely a bejelentkezett partneré-e.

public class WizardTypeDto
{
    public int Id { get; set; }
    public ApartmentType Type { get; set; }
}

public class WizardBasicsDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ShortDescription { get; set; }
}

public class WizardAddressDto
{
    public int Id { get; set; }
    public string Country { get; set; } = "Magyarország";
    public string? Zip { get; set; }
    public string? City { get; set; }
    public string? Street { get; set; }
    public string? HouseNumber { get; set; }

    /// <summary>A Google-térképen kiválasztott (vagy a tűvel pontosított) pozíció.
    /// Nem kötelező: ha a partner kézzel tölti a címet és nem nyúl a térképhez, null marad.</summary>
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public class WizardHostDto
{
    public int Id { get; set; }
    public string OfficialName { get; set; } = string.Empty;
    public string? TaxNumber { get; set; }
    public string? NtakRegNumber { get; set; }
    public string? NtakAccommodationType { get; set; }
    public string? NtakCategory { get; set; }
    public string? OperatorName { get; set; }
    public string? ContactName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? BankAccount { get; set; }
}

public class WizardDescriptionDto
{
    public int Id { get; set; }
    public string? Description { get; set; }
    public string? ContactName { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
}

public class WizardBedDto
{
    public int BedTypeId { get; set; }
    public int Count { get; set; } = 1;
}

public class WizardSpaceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public SpaceType Type { get; set; }
    public int Count { get; set; } = 1;
    public decimal? AreaSqm { get; set; }
    public string? Description { get; set; }
    public int Capacity { get; set; }
    public List<WizardBedDto> Beds { get; set; } = new();
}

public class WizardRoomDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ShortDescription { get; set; }
    public string? Description { get; set; }
    public decimal? SizeSqm { get; set; }
    public int UnitCount { get; set; } = 1;

    /// <summary>Szobaszámok szövegesen („101-108, 201”) — megadásuk esetén a darabszám ebből adódik.</summary>
    public string? RoomNumbers { get; set; }

    public bool HasPrivateBathroom { get; set; }
    public bool HasPrivateWc { get; set; }
    public bool HasBalcony { get; set; }
    public int ExtraCotCount { get; set; }
    public bool ExtraBedAllowed { get; set; }
    public List<WizardBedDto> Beds { get; set; } = new();
    public List<int> AmenityIds { get; set; } = new();
}

public class WizardRoomsDto
{
    public int Id { get; set; }
    public List<WizardRoomDto> Rooms { get; set; } = new();
    public List<WizardSpaceDto> Spaces { get; set; } = new();
}

public class WizardMealsEntryDto
{
    public int ApartmentId { get; set; }
    public MealPlans Meals { get; set; }
}

public class WizardMealsDto
{
    public int Id { get; set; }
    public List<WizardMealsEntryDto> Entries { get; set; } = new();

    /// <summary>Étkezés-felárak: MealPlans flag → Ft/fő/éj (szálláshely-szinten).</summary>
    public Dictionary<int, decimal> Prices { get; set; } = new();
}

public class WizardAmenitiesDto
{
    public int Id { get; set; }
    public List<int> PropertyAmenityIds { get; set; } = new();

    /// <summary>Az elektromos autótöltés díja / kWh (csak bejelölt töltés-szolgáltatás mellett).</summary>
    public decimal? EvChargingPricePerKwh { get; set; }
}

/// <summary>A szálláshely címkéinek teljes listája (a Szálláshelyek oldal címke-szerkesztőjéből).</summary>
public class PropertyTagsDto
{
    public int Id { get; set; }
    public List<PropertyTag> Tags { get; set; } = new();
}

public class WizardConditionsEntryDto
{
    public int ApartmentId { get; set; }
    public BookingConditions Conditions { get; set; }
}

public class WizardConditionsDto
{
    public int Id { get; set; }
    public List<WizardConditionsEntryDto> Entries { get; set; } = new();
    public string? HouseRules { get; set; }

    /// <summary>Feltétel-felárak: BookingConditions flag → a szállásár %-a vagy Ft/fő/éj
    /// (szálláshely-szinten). Ár nélküli feltétel minden kombóban ingyen benne van.</summary>
    public Dictionary<int, ConditionPrice> Prices { get; set; } = new();

    /// <summary>Foglalási mód: jóváhagyásos / kártyás / mindkettő.</summary>
    public BookingMode BookingMode { get; set; }

    /// <summary>Lemondási sávok feltételenként (Teljes / Részleges visszatérítés flag → sávok).</summary>
    public Dictionary<int, List<Services.CancellationTier>> CancellationTiers { get; set; } = new();
}

public class WizardTimesDto
{
    public int Id { get; set; }
    public string? CheckInFrom { get; set; }
    public string? CheckInTo { get; set; }
    public string? CheckOutFrom { get; set; }
    public string? CheckOutTo { get; set; }
}

public class WizardCleaningDto
{
    public int Id { get; set; }
    public int CleaningMinutes { get; set; } = 120;

    /// <summary>0 = a vendég érkezése előtt, 1 = a távozása után (CleaningTiming).</summary>
    public int CleaningTiming { get; set; }

    public int CleaningOffsetMinutes { get; set; }

    /// <summary>Ennyi perccel a takarítás előtt megy ki az emlékeztető (0 = nincs).</summary>
    public int CleanerNotifyMinutesBefore { get; set; } = 120;

    public string? CleanerName { get; set; }
    public string? CleanerPhone { get; set; }
    public string? CleanerEmail { get; set; }
}

public class WizardRatePlanPriceDto
{
    public int GuestCount { get; set; }
    public decimal Price { get; set; }

    /// <summary>Felár % a "rövidebb foglalás engedélyezése" kivétellel foglalt éjszakákra — csak
    /// akkor értelmezett, ha a szabályon az AllowGapFill be van kapcsolva.</summary>
    public decimal? GapFillSurchargePercent { get; set; }
}

/// <summary>
/// Egy árszabály (RatePlan) szerkesztő-DTO-ja — a varázsló Árak lépésének popupja és a
/// naptár "Tömeges árazás" gombja is ugyanezt tölti ki (előbbi JSON-nel, utóbbi form-binddal).
/// </summary>
public class WizardRatePlanDto
{
    public int Id { get; set; }
    public int? ApartmentId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    /// <summary>RuleDays bitmaszk — mely napokra (és ünnep ±1 napra) vonatkozik a szabály.</summary>
    public int Days { get; set; }

    public int MinNights { get; set; } = 1;
    public bool AllowGapFill { get; set; }
    public int? MaxNights { get; set; }
    public int MinLeadDays { get; set; }
    public int? MaxLeadDays { get; set; }

    public int MinOccupancy { get; set; } = 1;
    public int MaxOccupancy { get; set; } = 1;

    /// <summary>A MinOccupancy–MaxOccupancy létszámokhoz tartozó teljes éjszakai árak.</summary>
    public List<WizardRatePlanPriceDto> Prices { get; set; } = new();
}

public class WizardTouristTaxDto
{
    public bool Enabled { get; set; }
    public TouristTaxMode Mode { get; set; }
    public decimal Amount { get; set; }
    public int ExemptionAgeLimit { get; set; } = 18;
    public string? ExemptionReasons { get; set; }
}

public class WizardRatesDto
{
    public int Id { get; set; }
    public Currency Currency { get; set; } = Currency.HUF;
    public List<WizardRatePlanDto> Plans { get; set; } = new();
    public WizardTouristTaxDto? TouristTax { get; set; }

    /// <summary>Ez alatti korú gyermek díjmentes a szállásdíjban — a szálláshely minden
    /// egységére érvényes globális beállítás. Null = nincs ilyen kedvezmény.</summary>
    public int? FreeChildAgeLimit { get; set; }
}

public class WizardStepDto
{
    public int Id { get; set; }
    public int Step { get; set; }
}

public class WizardPhotoOrderDto
{
    public int Id { get; set; }

    /// <summary>"property" | "room:{id}" | "space:{id}"</summary>
    public string Target { get; set; } = "property";

    public List<int> PhotoIds { get; set; } = new();
    public int? CoverPhotoId { get; set; }
}
