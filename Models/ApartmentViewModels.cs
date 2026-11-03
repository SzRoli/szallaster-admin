using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace foglalas.Models;

/// <summary>Az önálló szállás létrehozásának első, vezetett lépése.</summary>
public class ApartmentWizardVm
{
    [Required(ErrorMessage = "Adj nevet a szállásnak.")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public ApartmentType Type { get; set; } = ApartmentType.Apartmanhaz;

    [MaxLength(500)]
    public string? ShortDescription { get; set; }

    public string? Description { get; set; }

    [Required(ErrorMessage = "Add meg az országot.")]
    [MaxLength(100)]
    public string Country { get; set; } = "Magyarország";

    [MaxLength(20)]
    public string? Zip { get; set; }

    [MaxLength(120)]
    public string? City { get; set; }

    [MaxLength(200)]
    public string? Street { get; set; }
}

/// <summary>Az apartman létrehozó/szerkesztő űrlap view-modellje.</summary>
public class ApartmentEditVm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Adj nevet az apartmannak.")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public ApartmentType Type { get; set; } = ApartmentType.Apartman;

    /// <summary>Melyik vendégházhoz tartozik a szoba.</summary>
    public int? PropertyId { get; set; }

    [MaxLength(500)]
    public string? ShortDescription { get; set; }

    public string? Description { get; set; }
    public string? LayoutDescription { get; set; }

    [Range(0, 50)]
    public int BedroomCount { get; set; }

    [Range(0, 50)]
    public int BathroomCount { get; set; }

    [Range(0, 50)]
    public int LivingRoomCount { get; set; }

    public string? HouseRules { get; set; }

    [Required(ErrorMessage = "Add meg az országot.")]
    [MaxLength(100)]
    public string Country { get; set; } = "Magyarország";

    [MaxLength(20)]
    public string? Zip { get; set; }

    [MaxLength(120)]
    public string? City { get; set; }

    [MaxLength(200)]
    public string? Street { get; set; }

      public PriceMode PriceMode { get; set; } = PriceMode.PerPerson;

    public int? PriceRuleId { get; set; }
    public int? AvailabilityRuleId { get; set; }

    public bool OpenAllYear { get; set; } = true;
    [Range(1, 12)] public int AvailabilityMonthFrom { get; set; } = 1;
    [Range(1, 12)] public int AvailabilityMonthTo { get; set; } = 12;
    public bool WeekendsOnly { get; set; }
    [Range(1, 365)] public int MinNights { get; set; } = 1;
    [Range(1, 365)] public int MaxNights { get; set; } = 30;

    [Range(0, 1440)]
    public int? CleaningMinutesOverride { get; set; }

    public TimeOnly? CheckInTimeOverride { get; set; }
    public TimeOnly? CheckOutTimeOverride { get; set; }

    /// <summary>Hány ilyen szoba van (készlet) — ennyi adható ki egyszerre.</summary>
    [Range(1, 500)]
    public int UnitCount { get; set; } = 1;

    /// <summary>Szobaszámok szövegesen („101-108, 201”) — megadásuk esetén a darabszám ebből adódik.</summary>
    public string? RoomNumbers { get; set; }

    public bool IsActive { get; set; } = true;
    public bool OffersBabyCot { get; set; }

    public List<PhotoVm> Photos { get; set; } = new();
    public List<BedVm> Beds { get; set; } = new();
    public List<SpaceVm> Spaces { get; set; } = new();
    public List<int> AmenityIds { get; set; } = new();
    public List<OfferVm> Offers { get; set; } = new();

    public List<IFormFile> UploadedPhotos { get; set; } = new();
    public List<int> PhotoOrder { get; set; } = new();
    public List<int> DeletedPhotoIds { get; set; } = new();
    public List<string> PhotoSequence { get; set; } = new();

    // --- Az űrlap kiszolgálásához (nem postolódnak) ---
    public List<BedType> BedTypeOptions { get; set; } = new();
    public List<Amenity> AmenityOptions { get; set; } = new();
    public List<PriceRule> PriceRuleOptions { get; set; } = new();
    public List<AvailabilityRule> AvailabilityRuleOptions { get; set; } = new();
    public List<Property> PropertyOptions { get; set; } = new();
    public List<string> KnownCities { get; set; } = new();
    public List<string> KnownZips { get; set; } = new();
    public List<string> KnownCountries { get; set; } = new();

    public class PhotoVm
    {
        public int Id { get; set; }

        [MaxLength(1000)]
        public string? Url { get; set; }

        [MaxLength(200)]
        public string? Caption { get; set; }
    }

    public class BedVm
    {
        public int BedTypeId { get; set; }

        [Range(1, 100)]
        public int Count { get; set; } = 1;
    }

    public class SpaceVm
    {
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Range(1, 100)]
        public int Count { get; set; } = 1;

        public List<BedVm> Beds { get; set; } = new();
    }

    /// <summary>Foglalási típus sor a szerkesztőben.</summary>
    public class OfferVm
    {
        [MaxLength(150)]
        public string? Name { get; set; }

        public MealPlan Meals { get; set; } = MealPlan.None;

        public bool FlexibleReschedule { get; set; }

        [Range(0, 365)]
        public int? RefundableDaysBefore { get; set; }

          public PriceMode PriceMode { get; set; } = PriceMode.PerPerson;

          [Range(1, 100)]
          public int MinimumGuests { get; set; } = 1;

          [Range(typeof(decimal), "0", "100000000")]
          public decimal? MinimumRoomPricePerNight { get; set; }
          public List<RateVm> Rates { get; set; } = new();
        public List<DiscountVm> OccupancyDiscounts { get; set; } = new();
    }

    public class RateVm
    {
        public int MonthFrom { get; set; } = 1;
        public int MonthTo { get; set; } = 12;
        public decimal? FixedPrice { get; set; }
        public decimal? WeekdayPrice { get; set; }
        public decimal? WeekendPrice { get; set; }
        public decimal? HolidayPrice { get; set; }
        public int HolidayExtendDays { get; set; }
    }

    public class DiscountVm
    {
        public int GuestNumber { get; set; } = 2;
        public decimal DiscountPercent { get; set; }
    }
}
