using foglalas.Models;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Data;

/// <summary>
/// Egyszeri, idempotens adat-átalakítások induláskor (a séma-migráció után).
/// A szálláshely-varázsló átállása: minden önálló (PropertyId nélküli) foglalható
/// egység köré Property (szálláshely) rekordot csomagolunk, hogy az új, egységes
/// Property-gyökerű modellben minden adat elérhető legyen.
/// </summary>
public static class DataUpgrade
{
    public static async Task RunAsync(AppDbContext db)
    {
        await EnsureGlobalBedTypesAsync(db);
        await WrapOrphanUnitsAsync(db);
        await EnsureAmenitiesAsync(db);
    }

    /// <summary>Új szolgáltatás-katalógus tételek név alapján (mint a globális ágytípusoknál) —
    /// a publikus kereső (D fázis) szolgáltatás/szoba-felszereltség/akadálymentesítés szűrőihez.
    /// A meglévő, átfedő tételeket (WiFi, Parkoló, Medence stb.) nem duplikáljuk.</summary>
    private static async Task EnsureAmenitiesAsync(AppDbContext db)
    {
        // A töltőpont-tétel új nevet kapott (mellé díj adható meg) — a meglévő tételt
        // nevezzük át, hogy a szálláshelyek bejelölései megmaradjanak.
        var legacyEv = await db.Amenities.FirstOrDefaultAsync(a => a.Name == Amenity.LegacyEvChargingName);
        if (legacyEv is not null && !await db.Amenities.AnyAsync(a => a.Name == Amenity.EvChargingName))
        {
            legacyEv.Name = Amenity.EvChargingName;
            await db.SaveChangesAsync();
        }

        var wanted = new (string Name, string? Icon, string Category, AmenityScope Scope)[]
        {
            // --- Szolgáltatások (szálláshely-szintű) ---
            ("Étterem", "🍽️", "Szolgáltatások", AmenityScope.Property),
            ("Szobaszerviz", "🛎️", "Szolgáltatások", AmenityScope.Property),
            ("Éjjel-nappali recepció", "🕐", "Szolgáltatások", AmenityScope.Property),
            ("Fitneszközpont", "🏋️", "Szolgáltatások", AmenityScope.Property),
            ("Reptéri transzfer", "🚐", "Szolgáltatások", AmenityScope.Property),
            ("Wellness részleg", "💆", "Szolgáltatások", AmenityScope.Property),
            ("Masszázs", "💆‍♀️", "Szolgáltatások", AmenityScope.Property),
            (Amenity.EvChargingName, "🔌", "Szolgáltatások", AmenityScope.Property),
            ("Kerekesszékkel megközelíthető", "♿", "Szolgáltatások", AmenityScope.Property),

            // --- Szoba felszereltsége ---
            ("Kilátás", "🌄", "Szoba felszereltsége", AmenityScope.Room),
            ("Hangszigetelés", "🔇", "Szoba felszereltsége", AmenityScope.Room),
            ("Íróasztal", "🖊️", "Szoba felszereltsége", AmenityScope.Room),
            ("Konyhasarok", "🍳", "Szoba felszereltsége", AmenityScope.Room),

            // --- Akadálymentesített szoba ---
            ("A teljes egység a földszinten", "♿", "Akadálymentesített szoba", AmenityScope.Room),
            ("A felső szintek megközelíthetők lifttel", "🛗", "Akadálymentesített szoba", AmenityScope.Room),
            ("A teljes egység bejárható kerekesszékkel", "♿", "Akadálymentesített szoba", AmenityScope.Room),
            ("Kapaszkodós WC", "🚽", "Akadálymentesített szoba", AmenityScope.Room),
            ("Akadálymentesített kád", "🛁", "Akadálymentesített szoba", AmenityScope.Room),
            ("Tolószékes zuhany", "🚿", "Akadálymentesített szoba", AmenityScope.Room),
            ("Küszöb nélküli zuhany", "🚿", "Akadálymentesített szoba", AmenityScope.Room),
            ("Magasított WC", "🚽", "Akadálymentesített szoba", AmenityScope.Room),
            ("Alacsony mosdókagyló", "🚰", "Akadálymentesített szoba", AmenityScope.Room),
            ("Vészjelző a fürdőszobában", "🆘", "Akadálymentesített szoba", AmenityScope.Room),
            ("Zuhanyszék", "🪑", "Akadálymentesített szoba", AmenityScope.Room),
        };

        var existing = await db.Amenities.Select(a => a.Name).ToListAsync();
        var missing = wanted.Where(w => !existing.Contains(w.Name)).ToList();
        if (missing.Count == 0) return;

        var nextSortOrder = (await db.Amenities.Select(a => (int?)a.SortOrder).MaxAsync() ?? 0) + 1;
        foreach (var (name, icon, category, scope) in missing)
        {
            db.Amenities.Add(new Amenity
            {
                Name = name,
                Icon = icon,
                Category = category,
                Scope = scope,
                SortOrder = nextSortOrder++
            });
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Új globális ágytípusok név alapján — fix Id-s seed helyett, mert a
    /// munkaterületek saját típusai már foglalhatnak azonosítókat.</summary>
    private static async Task EnsureGlobalBedTypesAsync(AppDbContext db)
    {
        var wanted = new (string Name, int Capacity)[]
        {
            ("Queen ágy", 2), ("King ágy", 2), ("Kihúzható kanapé", 2)
        };
        var existing = await db.BedTypes
            .Where(b => b.WorkspaceId == null)
            .Select(b => b.Name)
            .ToListAsync();
        var missing = wanted.Where(w => !existing.Contains(w.Name)).ToList();
        if (missing.Count == 0) return;

        foreach (var (name, capacity) in missing)
            db.BedTypes.Add(new BedType { Name = name, Capacity = capacity });
        await db.SaveChangesAsync();
    }

    private static async Task WrapOrphanUnitsAsync(AppDbContext db)
    {
        var orphans = await db.Apartments
            .Where(a => a.PropertyId == null)
            .Include(a => a.AvailabilityRule)
            .ToListAsync();
        if (orphans.Count == 0) return;

        foreach (var unit in orphans)
        {
            var property = new Property
            {
                WorkspaceId = unit.WorkspaceId,
                Name = unit.Name,
                Type = unit.Type,
                ShortDescription = unit.ShortDescription,
                Description = unit.Description,
                Country = unit.Country,
                Zip = unit.Zip,
                City = unit.City,
                Street = unit.Street,
                HouseRules = unit.HouseRules,
                IsActive = unit.IsActive,
                OffersBabyCot = unit.OffersBabyCot,
                CleaningMinutes = unit.CleaningMinutesOverride ?? 120,
                CheckInFrom = unit.CheckInTimeOverride,
                CheckOutTo = unit.CheckOutTimeOverride,
                // Meglévő, működő szállás — a varázslóban bármikor tovább finomítható.
                WizardStep = 15,
                WizardCompleted = true,
                CreatedAtUtc = unit.CreatedAtUtc
            };
            property.Rooms.Add(unit);
            db.Properties.Add(property);
        }

        await db.SaveChangesAsync();
    }
}
