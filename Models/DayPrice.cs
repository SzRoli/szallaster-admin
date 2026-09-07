namespace foglalas.Models;

/// <summary>
/// Egyetlen napra (éjszakára) beállított egyedi ár — a partner a naptárból
/// napra kattintva adhatja meg. Erősebb, mint az árszabály: ha egy napra
/// létezik DayPrice, az felülírja a PriceRule-ból számolt árat.
/// </summary>
public class DayPrice
{
    public int Id { get; set; }

    public int WorkspaceId { get; set; }
    public Workspace? Workspace { get; set; }

    public int ApartmentId { get; set; }
    public Apartment? Apartment { get; set; }

    /// <summary>A nap (éjszaka), amelyre az egyedi ár vonatkozik.</summary>
    public DateOnly Date { get; set; }

    public decimal Price { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
