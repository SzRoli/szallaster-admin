using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>
/// Elnevezett árszabály. A partner szabályokat hoz létre (akár többet), elnevezi őket,
/// majd apartmanokhoz rendeli. A napi árak ezekből a tételekből generálódnak.
/// </summary>
public class PriceRule
{
    public int Id { get; set; }

    public int WorkspaceId { get; set; }
    public Workspace? Workspace { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<PriceRuleItem> Items { get; set; } = new List<PriceRuleItem>();
}

/// <summary>
/// Egy árszabály-tétel: hónap-tartományra ("halmazosan") adja meg az árakat.
/// Vagy fix ár minden napra, vagy hétköznap/hétvége/ünnepnap bontásban.
/// Az ünnepnap-ár kiterjeszthető az ünnep körüli ±N napra is.
/// </summary>
public class PriceRuleItem
{
    public int Id { get; set; }

    public int PriceRuleId { get; set; }
    public PriceRule? PriceRule { get; set; }

    /// <summary>Kezdő hónap (1–12).</summary>
    [Range(1, 12)]
    public int MonthFrom { get; set; } = 1;

    /// <summary>Záró hónap (1–12), lehet átfordulós is (pl. 11 → 2 = novembertől februárig).</summary>
    [Range(1, 12)]
    public int MonthTo { get; set; } = 12;

    /// <summary>Ha meg van adva, minden napra ez az ár (a hétköznap/hétvége mezők nem élnek).</summary>
    public decimal? FixedPrice { get; set; }

    public decimal? WeekdayPrice { get; set; }

    /// <summary>Szombat és vasárnap éjszakák ára.</summary>
    public decimal? WeekendPrice { get; set; }

    public decimal? HolidayPrice { get; set; }

    /// <summary>Az ünnepnap-ár az ünnep előtti/utáni ennyi napra is érvényes (± napok).</summary>
    [Range(0, 14)]
    public int HolidayExtendDays { get; set; }
}
