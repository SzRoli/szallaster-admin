namespace foglalas.Models;

/// <summary>Egy foglalható egység sora a partneri iCal oldalon.</summary>
public class IcalUnitVm
{
    public int ApartmentId { get; set; }
    public string UnitName { get; set; } = string.Empty;

    /// <summary>A szálláshely neve — több szálláshelynél ez alatt csoportosítunk.</summary>
    public string PropertyName { get; set; } = string.Empty;

    /// <summary>A MI naptárunk publikus címe (ezt másolja be a partner a csatornákba).</summary>
    public string ExportUrl { get; set; } = string.Empty;

    /// <summary>Hány szoba van ebből a típusból — 1 felett az iCal csak a teljesen telt napokat tudja átadni.</summary>
    public int UnitCount { get; set; } = 1;

    public bool IsActive { get; set; } = true;

    /// <summary>A partner által rögzített külső naptárak.</summary>
    public List<IcalFeed> Feeds { get; set; } = new();
}

/// <summary>A partneri "Csatorna-szinkron (iCal)" oldal adatai.</summary>
public class IcalPageVm
{
    public List<IcalUnitVm> Units { get; set; } = new();

    public int FeedCount => Units.Sum(u => u.Feeds.Count);
    public int FailingCount => Units.Sum(u => u.Feeds.Count(f => f.LastStatus == IcalSyncStatus.Failed));
}

/// <summary>Egy sor az admin (üzemeltetői) iCal áttekintőn — minden partner minden egysége.</summary>
public class AdminIcalRow
{
    public int PartnerId { get; set; }
    public string PartnerName { get; set; } = string.Empty;
    public string WorkspaceName { get; set; } = string.Empty;
    public string PropertyName { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public int ApartmentId { get; set; }
    public bool UnitActive { get; set; } = true;
    public string ExportUrl { get; set; } = string.Empty;
    public List<IcalFeed> Feeds { get; set; } = new();
}

/// <summary>Az admin iCal áttekintő teljes nézete.</summary>
public class AdminIcalVm
{
    public List<AdminIcalRow> Rows { get; set; } = new();

    /// <summary>Szűrő: csak az a partner, vagy mindenki (null).</summary>
    public int? PartnerId { get; set; }

    public List<(int Id, string Name)> Partners { get; set; } = new();

    /// <summary>Csak azok az egységek, ahol van kitöltött külső cím.</summary>
    public bool OnlyLinked { get; set; }

    public int TotalFeeds => Rows.Sum(r => r.Feeds.Count);
    public int FailingFeeds => Rows.Sum(r => r.Feeds.Count(f => f.LastStatus == IcalSyncStatus.Failed));
    public int LinkedUnits => Rows.Count(r => r.Feeds.Count > 0);
}
