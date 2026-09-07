using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>Az ajánlathoz tartozó havi, hétköznapi, hétvégi és ünnepnapi ár.</summary>
public class RoomOfferRate
{
    public int Id { get; set; }

    public int RoomOfferId { get; set; }
    public RoomOffer? RoomOffer { get; set; }

    [Range(1, 12)]
    public int MonthFrom { get; set; } = 1;

    [Range(1, 12)]
    public int MonthTo { get; set; } = 12;

    public decimal? FixedPrice { get; set; }
    public decimal? WeekdayPrice { get; set; }
    public decimal? WeekendPrice { get; set; }
    public decimal? HolidayPrice { get; set; }

    [Range(0, 14)]
    public int HolidayExtendDays { get; set; }
}

/// <summary>Férőhelyenkénti kedvezmény, pl. a 2. fő -5%, a 3. fő -10%.</summary>
public class RoomOfferOccupancyDiscount
{
    public int Id { get; set; }

    public int RoomOfferId { get; set; }
    public RoomOffer? RoomOffer { get; set; }

    [Range(1, 100)]
    public int GuestNumber { get; set; }

    [Range(0, 100)]
    public decimal DiscountPercent { get; set; }
}
