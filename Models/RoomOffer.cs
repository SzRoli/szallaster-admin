using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>Ellátás a foglalási típushoz.</summary>
public enum MealPlan
{
    None = 0,
    Breakfast = 1,
    HalfBoard = 2,
    FullBoard = 3
}

/// <summary>
/// Foglalási típus (ajánlat) egy szobához — Booking-szerű "rate plan".
/// Ugyanaz a szoba több típussal is meghirdethető (pl. reggelivel,
/// rugalmas átütemezéssel, visszatéríthetően), mindegyik saját árral.
/// A típusok a szoba KÖZÖS készletét (UnitCount) fogyasztják.
/// </summary>
public class RoomOffer
{
    public int Id { get; set; }

    public int ApartmentId { get; set; }
    public Apartment? Apartment { get; set; }

    /// <summary>Egyéni megnevezés; üresen a tulajdonságokból generálódik.</summary>
    [MaxLength(150)]
    public string? Name { get; set; }

    public MealPlan Meals { get; set; } = MealPlan.None;

    /// <summary>Az ajánlat ára szobánként vagy személyenként értendő.</summary>
    public PriceMode PriceMode { get; set; } = PriceMode.PerPerson;

    /// <summary>Legalább ennyi vendégnek kell ezt az ajánlatot választó szobákban elférnie.</summary>
    public int MinimumGuests { get; set; } = 1;

    /// <summary>Opcionális minimum összeg egy szobára és éjszakára.</summary>
    public decimal? MinimumRoomPricePerNight { get; set; }

    /// <summary>Rugalmas átütemezés lehetséges.</summary>
    public bool FlexibleReschedule { get; set; }

    /// <summary>
    /// Teljes mértékben visszatéríthető az érkezés előtt ennyi napig.
    /// null = nem visszatéríthető.
    /// </summary>
    public int? RefundableDaysBefore { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<RoomOfferRate> Rates { get; set; } = new List<RoomOfferRate>();
    public ICollection<RoomOfferOccupancyDiscount> OccupancyDiscounts { get; set; } = new List<RoomOfferOccupancyDiscount>();

    /// <summary>Megjelenítendő név: egyéni név, vagy a tulajdonságokból összerakva.</summary>
    public string DisplayLabel
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Name)) return Name;
            var parts = new List<string>();
            if (Meals != MealPlan.None) parts.Add(Services.Labels.Of(Meals));
            if (FlexibleReschedule) parts.Add("Rugalmas átütemezés");
            if (RefundableDaysBefore.HasValue) parts.Add("Teljes mértékben visszatéríthető");
            return parts.Count > 0 ? string.Join(" · ", parts) : "Alap ár";
        }
    }
}
