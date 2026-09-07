namespace foglalas.Services;

/// <summary>
/// Magyar ünnepnapok — az árszabályok "ünnepnap" árához.
/// A mozgó ünnepek (húsvét, pünkösd) Gauss-képlettel számolódnak.
/// </summary>
public static class HungarianHolidays
{
    private static readonly Dictionary<int, HashSet<DateOnly>> Cache = new();

    public static bool IsHoliday(DateOnly date) => For(date.Year).Contains(date);

    /// <summary>Igaz, ha a nap ünnepnap, vagy egy ünnepnap ±extendDays környezetébe esik.</summary>
    public static bool IsHolidayOrNear(DateOnly date, int extendDays)
    {
        if (extendDays <= 0) return IsHoliday(date);
        for (var d = -extendDays; d <= extendDays; d++)
        {
            if (IsHoliday(date.AddDays(d))) return true;
        }
        return false;
    }

    public static IReadOnlySet<DateOnly> For(int year)
    {
        if (Cache.TryGetValue(year, out var cached)) return cached;

        var easter = EasterSunday(year);
        var set = new HashSet<DateOnly>
        {
            new(year, 1, 1),   // Újév
            new(year, 3, 15),  // Nemzeti ünnep
            easter.AddDays(-2), // Nagypéntek
            easter,             // Húsvét vasárnap
            easter.AddDays(1),  // Húsvét hétfő
            new(year, 5, 1),   // Munka ünnepe
            easter.AddDays(49), // Pünkösd vasárnap
            easter.AddDays(50), // Pünkösd hétfő
            new(year, 8, 20),  // Államalapítás
            new(year, 10, 23), // Nemzeti ünnep
            new(year, 11, 1),  // Mindenszentek
            new(year, 12, 24), // Szenteste
            new(year, 12, 25), // Karácsony
            new(year, 12, 26), // Karácsony másnapja
        };

        lock (Cache) Cache[year] = set;
        return set;
    }

    /// <summary>Húsvétvasárnap (anonim Gergely-naptári algoritmus).</summary>
    private static DateOnly EasterSunday(int year)
    {
        var a = year % 19;
        var b = year / 100;
        var c = year % 100;
        var d = b / 4;
        var e = b % 4;
        var f = (b + 8) / 25;
        var g = (b - f + 1) / 3;
        var h = (19 * a + b - d - g + 15) % 30;
        var i = c / 4;
        var k = c % 4;
        var l = (32 + 2 * e + 2 * i - h - k) % 7;
        var m = (a + 11 * h + 22 * l) / 451;
        var month = (h + l - 7 * m + 114) / 31;
        var day = (h + l - 7 * m + 114) % 31 + 1;
        return new DateOnly(year, month, day);
    }
}
