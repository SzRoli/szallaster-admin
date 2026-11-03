using System.Text.Json;
using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace foglalas.Controllers;

/// <summary>
/// Szálláshely-törzs és a lépésről lépésre haladó szálláshely-varázsló.
/// A varázsló minden lépése önállóan, automatikusan mentődik (JSON API-k),
/// a lista oldalon pedig bármikor folytatható a kitöltés.
/// </summary>
[Authorize]
public class PropertiesController : Controller
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    private readonly AppDbContext _db;
    private readonly IActivityLogger _log;
    private readonly PhotoStorage _photos;
    private readonly CurrentWorkspaceService _workspace;
    private readonly AppOptions _app;

    public PropertiesController(AppDbContext db, IActivityLogger log, PhotoStorage photos, CurrentWorkspaceService workspace, IOptions<AppOptions> app)
    {
        _app = app.Value;
        _db = db;
        _log = log;
        _photos = photos;
        _workspace = workspace;
    }

    // ---------- Lista ----------

    public async Task<IActionResult> Index()
    {
        var workspaceId = await _workspace.GetIdAsync();

        var properties = await _db.Properties
            .Where(p => p.WorkspaceId == workspaceId)
            .Include(p => p.Photos.OrderBy(x => x.SortOrder))
            .Include(p => p.Rooms.OrderBy(r => r.Name)).ThenInclude(r => r.Beds).ThenInclude(b => b.BedType)
            .Include(p => p.RatePlans)
            .OrderBy(p => p.Name)
            .ToListAsync();

        ViewBag.WorkspaceSlug = await _db.Workspaces.Where(w => w.Id == workspaceId).Select(w => w.Slug).FirstOrDefaultAsync();
        return View(properties);
    }

    /// <summary>Egy szálláshely egyedi URL-azonosítója a partner saját namespace-én belül
    /// (domain/{partnerSlug}/{propertySlug}) — bármikor átírható, a partneren belül egyedi.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSlug(int id, string? slug)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var property = await _db.Properties.FirstOrDefaultAsync(p => p.Id == id && p.WorkspaceId == workspaceId);
        if (property is null) return NotFound();

        if (string.IsNullOrWhiteSpace(slug))
        {
            property.Slug = null;
        }
        else
        {
            var normalized = Slugs.Normalize(slug);
            if (!Slugs.IsValid(normalized))
            {
                TempData["Error"] = "Ez az azonosító nem használható (foglalt szó, vagy túl rövid).";
                return RedirectToAction(nameof(Index));
            }
            if (await _db.Properties.AnyAsync(p => p.WorkspaceId == workspaceId && p.Id != id && p.Slug == normalized))
            {
                TempData["Error"] = $"Ezt az azonosítót ('{normalized}') már használod egy másik szálláshelyednél.";
                return RedirectToAction(nameof(Index));
            }
            property.Slug = normalized;
        }

        await _db.SaveChangesAsync();
        await _log.InfoAsync("PropertiesController.SaveSlug", "Update", $"Szálláshely link-azonosító: '{property.Name}' → '{property.Slug ?? "-"}'.");
        TempData["Message"] = "Link-azonosító elmentve.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>A szálláshely címkéi (felirat + háttér-/betűszín + forma). Legfeljebb egy
    /// aktív — az jelenik meg a vendégoldali kártya képének bal felső sarkában.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveTags([FromBody] PropertyTagsDto dto)
    {
        if (dto is null) return BadRequest();
        var workspaceId = await _workspace.GetIdAsync();
        var property = await _db.Properties.FirstOrDefaultAsync(p => p.Id == dto.Id && p.WorkspaceId == workspaceId);
        if (property is null) return NotFound();

        property.TagsJson = PropertyTag.Serialize(dto.Tags);
        property.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var tags = property.Tags();
        await _log.InfoAsync("PropertiesController.SaveTags", "Update",
            $"Szálláshely címkék: '{property.Name}' → {tags.Count} db, aktív: '{tags.FirstOrDefault(t => t.Active)?.Text ?? "-"}'.");
        return Json(new { ok = true, tags });
    }

    // ---------- Varázsló ----------

    /// <summary>Új szálláshely indítása vagy meglévő folytatása/szerkesztése.</summary>
    public async Task<IActionResult> Wizard(int? id)
    {
        var workspaceId = await _workspace.GetIdAsync();

        Property? property = null;
        if (id is int pid)
        {
            property = await _db.Properties
                .Where(x => x.Id == pid && x.WorkspaceId == workspaceId)
                .Include(x => x.Photos.OrderBy(p => p.SortOrder))
                .Include(x => x.Amenities)
                .Include(x => x.HostUnit)
                .Include(x => x.TouristTax)
                .Include(x => x.RatePlans.OrderBy(r => r.Id)).ThenInclude(r => r.OccupancyPrices)
                .Include(x => x.Rooms.OrderBy(r => r.Id)).ThenInclude(r => r.Beds)
                .Include(x => x.Rooms).ThenInclude(r => r.Photos.OrderBy(p => p.SortOrder))
                .Include(x => x.Rooms).ThenInclude(r => r.Amenities)
                .Include(x => x.Rooms).ThenInclude(r => r.RoomUnits)
                .Include(x => x.Rooms).ThenInclude(r => r.Spaces.OrderBy(s => s.SortOrder)).ThenInclude(s => s.Beds)
                .Include(x => x.Rooms).ThenInclude(r => r.Spaces).ThenInclude(s => s.Photos.OrderBy(p => p.SortOrder))
                .FirstOrDefaultAsync();
            if (property is null) return NotFound();
        }

        var hosts = await _db.HostUnits.AsNoTracking()
            .Where(h => h.WorkspaceId == workspaceId)
            .OrderBy(h => h.OfficialName)
            .ToListAsync();
        var bedTypes = await _db.BedTypes.AsNoTracking()
            .Where(b => b.WorkspaceId == null || b.WorkspaceId == workspaceId)
            .OrderBy(b => b.Id)
            .ToListAsync();
        var amenities = await _db.Amenities.AsNoTracking().OrderBy(a => a.SortOrder).ToListAsync();

        var year = DateTime.Today.Year;
        var holidays = Enumerable.Range(year, 3)
            .SelectMany(y => HungarianHolidays.For(y))
            .OrderBy(d => d)
            .Select(d => d.ToString("yyyy-MM-dd"))
            .ToList();

        var workspace = await _db.Workspaces.FirstAsync(w => w.Id == workspaceId);
        if (!workspace.StripeChargesEnabled && !string.IsNullOrWhiteSpace(workspace.StripeAccountId))
        {
            try { await HttpContext.RequestServices.GetRequiredService<StripeConnectService>().RefreshAsync(workspace); }
            catch (Stripe.StripeException) { /* a varázsló Stripe nélkül is működik — csak a kártyás mód marad tiltva */ }
        }

        var bootstrap = new
        {
            property = property is null ? null : SerializeProperty(property),
            payments = new
            {
                stripeReady = workspace.StripeChargesEnabled && !string.IsNullOrWhiteSpace(workspace.StripeAccountId),
                settingsUrl = Url.Action("Index", "Settings")
            },
            hosts = hosts.Select(h => new
            {
                h.Id, h.OfficialName, h.TaxNumber, h.NtakRegNumber, h.NtakAccommodationType,
                h.NtakCategory, h.OperatorName, h.ContactName, h.Email, h.Phone, h.BankAccount
            }),
            catalogs = new
            {
                bedTypes = bedTypes.Select(b => new { b.Id, b.Name, b.Capacity }),
                amenities = amenities.Select(a => new { a.Id, a.Name, a.Icon, a.Category, scope = (int)a.Scope }),
                evAmenityId = amenities.FirstOrDefault(a => a.IsEvCharging)?.Id,
                spaceTypes = Enum.GetValues<SpaceType>().Select(t => new { value = (int)t, label = Labels.Of(t) }),
                holidays
            }
        };

        ViewBag.Bootstrap = JsonSerializer.Serialize(bootstrap, JsonOpts);
        return View(property);
    }

    /// <summary>A varázsló jobb oldali élő előnézetének címe: a szállás valódi vendégoldali
    /// oldala (szallaster.hu/s/{partner}/apartman/{id}) egy aláírt előnézeti kulccsal, hogy a
    /// még nem élesített szállás is megnyíljon. A kulcs 12 óráig érvényes; a varázsló lejárat
    /// előtt újat kér. Ha nincs beállítva a közös titok, url = null (az előnézet kikapcsol).</summary>
    public async Task<IActionResult> PreviewUrl(int id)
    {
        var property = await OwnedAsync(id);
        if (property is null) return NotFound();
        var baseUrl = (_app.BaseUrl ?? "").TrimEnd('/');
        if (string.IsNullOrWhiteSpace(_app.PreviewSecret) || baseUrl.Length == 0)
            return Json(new { url = (string?)null });

        var token = PreviewTokens.Create(_app.PreviewSecret, property.WorkspaceId, property.Id, DateTimeOffset.UtcNow.AddHours(12));
        return Json(new
        {
            url = $"{baseUrl}/s/{property.WorkspaceId}/apartman/{property.Id}?preview={Uri.EscapeDataString(token)}",
            expiresInMinutes = 12 * 60
        });
    }

    /// <summary>A friss vendéglátó egység-lista a varázsló "Vendéglátó" lépésének — ha a partner
    /// egy másik lapon/oldalon időközben új egységet vett fel, a varázsló induláskori (bootstrap)
    /// listája ezt nem tartalmazná; ezt a "🔄 Frissítés" gomb hívja meg újralekérdezéshez.</summary>
    public async Task<IActionResult> HostUnitsJson()
    {
        var workspaceId = await _workspace.GetIdAsync();
        var hosts = await _db.HostUnits.AsNoTracking()
            .Where(h => h.WorkspaceId == workspaceId)
            .OrderBy(h => h.OfficialName)
            .Select(h => new
            {
                h.Id, h.OfficialName, h.TaxNumber, h.NtakRegNumber, h.NtakAccommodationType,
                h.NtakCategory, h.OperatorName, h.ContactName, h.Email, h.Phone, h.BankAccount
            })
            .ToListAsync();
        return Json(hosts);
    }

    /// <summary>1. lépés: szállástípus. Új szálláshelyet is ez hoz létre.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveType([FromBody] WizardTypeDto dto)
    {
        if (dto is null) return BadRequest();
        var workspaceId = await _workspace.GetIdAsync();

        Property property;
        if (dto.Id == 0)
        {
            property = new Property
            {
                WorkspaceId = workspaceId,
                Name = string.Empty,
                Type = dto.Type,
                IsActive = false, // amíg a varázsló végig nem ér, nem él publikusan
                WizardStep = 1
            };
            _db.Properties.Add(property);
            await _db.SaveChangesAsync();
            await _log.InfoAsync("PropertiesController.SaveType", "Create",
                $"Szálláshely-varázsló indult: {Labels.Of(dto.Type)} (#{property.Id}).");
        }
        else
        {
            var found = await _db.Properties
                .Include(p => p.Rooms)
                .FirstOrDefaultAsync(p => p.Id == dto.Id && p.WorkspaceId == workspaceId);
            if (found is null) return NotFound();
            property = found;
            property.Type = dto.Type;
            foreach (var room in property.Rooms) room.Type = dto.Type;
        }

        await EnsureUnitsForTypeAsync(property);
        property.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Json(new { ok = true, id = property.Id, unitId = property.Rooms.OrderBy(r => r.Id).FirstOrDefault()?.Id });
    }

    /// <summary>2. lépés: alapadatok (név, rövid leírás).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveBasics([FromBody] WizardBasicsDto dto)
    {
        if (dto is null) return BadRequest();
        var property = await OwnedAsync(dto.Id);
        if (property is null) return NotFound();
        if (string.IsNullOrWhiteSpace(dto.Name))
            return Json(new { ok = false, errors = new { name = "A szállás neve kötelező." } });

        property.Name = dto.Name.Trim();
        property.ShortDescription = dto.ShortDescription?.Trim();
        await TouchAsync(property, 2);
        return Json(new { ok = true });
    }

    /// <summary>3. lépés: cím (a térkép-pozíciót a cím alapján határozzuk meg, GPS-t nem kérünk).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAddress([FromBody] WizardAddressDto dto)
    {
        if (dto is null) return BadRequest();
        var property = await OwnedAsync(dto.Id);
        if (property is null) return NotFound();

        var errors = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(dto.City)) errors["city"] = "A település kötelező.";
        if (string.IsNullOrWhiteSpace(dto.Zip)) errors["zip"] = "Az irányítószám kötelező.";
        if (string.IsNullOrWhiteSpace(dto.Street)) errors["street"] = "Az utca kötelező.";
        if (errors.Count > 0) return Json(new { ok = false, errors });

        property.Country = string.IsNullOrWhiteSpace(dto.Country) ? "Magyarország" : dto.Country.Trim();
        property.Zip = dto.Zip?.Trim();
        property.City = dto.City?.Trim();
        property.Street = dto.Street?.Trim();
        property.HouseNumber = dto.HouseNumber?.Trim();
        // A koordinátát érvényes párként vesszük át; ha mindkettő null, a partner törölte a
        // pontos helyet. Fél/hibás értékkel nem nyúlunk a korábban beállított pozícióhoz.
        if (dto.Latitude is >= -90 and <= 90 && dto.Longitude is >= -180 and <= 180)
        {
            property.Latitude = dto.Latitude;
            property.Longitude = dto.Longitude;
        }
        else if (dto.Latitude is null && dto.Longitude is null)
        {
            property.Latitude = null;
            property.Longitude = null;
        }
        await TouchAsync(property, 3);
        return Json(new { ok = true });
    }

    /// <summary>4. lépés: vendéglátó egység (hivatalos adatok, NTAK).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveHost([FromBody] WizardHostDto dto)
    {
        if (dto is null) return BadRequest();
        var workspaceId = await _workspace.GetIdAsync();
        var property = await _db.Properties
            .Include(p => p.HostUnit)
            .FirstOrDefaultAsync(p => p.Id == dto.Id && p.WorkspaceId == workspaceId);
        if (property is null) return NotFound();
        if (string.IsNullOrWhiteSpace(dto.OfficialName))
            return Json(new { ok = false, errors = new { officialName = "A hivatalos név kötelező." } });

        var host = property.HostUnit;
        if (host is null)
        {
            host = new HostUnit { WorkspaceId = workspaceId };
            _db.HostUnits.Add(host);
            property.HostUnit = host;
        }

        host.OfficialName = dto.OfficialName.Trim();
        host.TaxNumber = dto.TaxNumber?.Trim();
        host.NtakRegNumber = dto.NtakRegNumber?.Trim();
        host.NtakAccommodationType = dto.NtakAccommodationType?.Trim();
        host.NtakCategory = dto.NtakCategory?.Trim();
        host.OperatorName = dto.OperatorName?.Trim();
        host.ContactName = dto.ContactName?.Trim();
        host.Email = dto.Email?.Trim();
        host.Phone = dto.Phone?.Trim();
        host.BankAccount = dto.BankAccount?.Trim();

        await TouchAsync(property, 4);
        return Json(new { ok = true, hostId = host.Id, ntakReady = host.NtakReady });
    }

    /// <summary>5. lépés: hosszú leírás + kapcsolattartási adatok.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDescription([FromBody] WizardDescriptionDto dto)
    {
        if (dto is null) return BadRequest();
        var property = await OwnedAsync(dto.Id);
        if (property is null) return NotFound();

        property.Description = dto.Description;
        property.ContactName = dto.ContactName?.Trim();
        property.ContactEmail = dto.ContactEmail?.Trim();
        property.ContactPhone = dto.ContactPhone?.Trim();
        await TouchAsync(property, 5);
        return Json(new { ok = true });
    }

    // ---------- 6. lépés: képek (feltöltés, rendezés, borító, törlés) ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadPhotos(int id, string target, List<IFormFile> files)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var property = await OwnedAsync(id);
        if (property is null) return NotFound();

        var urls = await _photos.SaveAsync(files, $"uploads/workspaces/{workspaceId}/properties/{property.Id}");
        var created = new List<object>();

        if (target == "property")
        {
            var sort = await _db.PropertyPhotos.Where(p => p.PropertyId == id).CountAsync();
            var hasCover = await _db.PropertyPhotos.AnyAsync(p => p.PropertyId == id && p.IsCover);
            foreach (var url in urls)
            {
                var photo = new PropertyPhoto { PropertyId = id, Url = url, SortOrder = sort++, IsCover = !hasCover };
                hasCover = true; // csak az első feltöltött kép legyen automatikus borító
                _db.PropertyPhotos.Add(photo);
                await _db.SaveChangesAsync();
                created.Add(new { photo.Id, photo.Url, photo.IsCover });
            }
        }
        else if (target.StartsWith("room:") && int.TryParse(target[5..], out var roomId))
        {
            var owns = await _db.Apartments.AnyAsync(a => a.Id == roomId && a.PropertyId == id && a.WorkspaceId == workspaceId);
            if (!owns) return NotFound();
            var sort = await _db.ApartmentPhotos.Where(p => p.ApartmentId == roomId).CountAsync();
            foreach (var url in urls)
            {
                var photo = new ApartmentPhoto { ApartmentId = roomId, Url = url, SortOrder = sort++ };
                _db.ApartmentPhotos.Add(photo);
                await _db.SaveChangesAsync();
                created.Add(new { photo.Id, photo.Url, isCover = photo.IsCover });
            }
        }
        else if (target.StartsWith("space:") && int.TryParse(target[6..], out var spaceId))
        {
            var owns = await _db.ApartmentSpaces
                .AnyAsync(s => s.Id == spaceId && s.Apartment!.PropertyId == id && s.Apartment.WorkspaceId == workspaceId);
            if (!owns) return NotFound();
            var sort = await _db.ApartmentSpacePhotos.Where(p => p.ApartmentSpaceId == spaceId).CountAsync();
            foreach (var url in urls)
            {
                var photo = new ApartmentSpacePhoto { ApartmentSpaceId = spaceId, Url = url, SortOrder = sort++ };
                _db.ApartmentSpacePhotos.Add(photo);
                await _db.SaveChangesAsync();
                created.Add(new { photo.Id, photo.Url, isCover = false });
            }
        }
        else return BadRequest();

        await TouchAsync(property, 6);
        return Json(new { ok = true, photos = created });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePhoto([FromBody] WizardPhotoOrderDto dto)
    {
        if (dto is null) return BadRequest();
        var workspaceId = await _workspace.GetIdAsync();
        var property = await OwnedAsync(dto.Id);
        if (property is null) return NotFound();
        var photoId = dto.PhotoIds.FirstOrDefault();

        if (dto.Target == "property")
        {
            var photo = await _db.PropertyPhotos.FirstOrDefaultAsync(p => p.Id == photoId && p.PropertyId == dto.Id);
            if (photo is null) return NotFound();
            _db.PropertyPhotos.Remove(photo);
        }
        else if (dto.Target.StartsWith("room:"))
        {
            var photo = await _db.ApartmentPhotos
                .FirstOrDefaultAsync(p => p.Id == photoId && p.Apartment!.PropertyId == dto.Id && p.Apartment.WorkspaceId == workspaceId);
            if (photo is null) return NotFound();
            _db.ApartmentPhotos.Remove(photo);
        }
        else if (dto.Target.StartsWith("space:"))
        {
            var photo = await _db.ApartmentSpacePhotos
                .FirstOrDefaultAsync(p => p.Id == photoId
                    && p.ApartmentSpace!.Apartment!.PropertyId == dto.Id
                    && p.ApartmentSpace.Apartment.WorkspaceId == workspaceId);
            if (photo is null) return NotFound();
            _db.ApartmentSpacePhotos.Remove(photo);
        }
        else return BadRequest();

        await _db.SaveChangesAsync();
        return Json(new { ok = true });
    }

    /// <summary>Drag &amp; drop utáni sorrend + borítókép mentése.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OrderPhotos([FromBody] WizardPhotoOrderDto dto)
    {
        if (dto is null) return BadRequest();
        var workspaceId = await _workspace.GetIdAsync();
        var property = await OwnedAsync(dto.Id);
        if (property is null) return NotFound();

        if (dto.Target == "property")
        {
            var photos = await _db.PropertyPhotos.Where(p => p.PropertyId == dto.Id).ToListAsync();
            Reorder(photos, dto.PhotoIds, p => p.Id, (p, s) => p.SortOrder = s);
            foreach (var p in photos) p.IsCover = dto.CoverPhotoId == p.Id;
            if (dto.CoverPhotoId is null && photos.Count > 0)
                photos.OrderBy(p => p.SortOrder).First().IsCover = true;
        }
        else if (dto.Target.StartsWith("room:") && int.TryParse(dto.Target[5..], out var roomId))
        {
            var photos = await _db.ApartmentPhotos
                .Where(p => p.ApartmentId == roomId && p.Apartment!.PropertyId == dto.Id && p.Apartment.WorkspaceId == workspaceId)
                .ToListAsync();
            Reorder(photos, dto.PhotoIds, p => p.Id, (p, s) => p.SortOrder = s);
            foreach (var p in photos) p.IsCover = dto.CoverPhotoId == p.Id;
        }
        else if (dto.Target.StartsWith("space:") && int.TryParse(dto.Target[6..], out var spaceId))
        {
            var photos = await _db.ApartmentSpacePhotos
                .Where(p => p.ApartmentSpaceId == spaceId
                    && p.ApartmentSpace!.Apartment!.PropertyId == dto.Id
                    && p.ApartmentSpace.Apartment.WorkspaceId == workspaceId)
                .ToListAsync();
            Reorder(photos, dto.PhotoIds, p => p.Id, (p, s) => p.SortOrder = s);
        }
        else return BadRequest();

        await _db.SaveChangesAsync();
        return Json(new { ok = true });
    }

    /// <summary>7–8. lépés: szobák/helyiségek és ágyak (a szállástípusnak megfelelően).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveRooms([FromBody] WizardRoomsDto dto)
    {
        if (dto is null) return BadRequest();
        var workspaceId = await _workspace.GetIdAsync();
        var property = await _db.Properties
            .Include(p => p.Rooms).ThenInclude(r => r.Beds)
            .Include(p => p.Rooms).ThenInclude(r => r.Amenities)
            .Include(p => p.Rooms).ThenInclude(r => r.Spaces).ThenInclude(s => s.Beds)
            .FirstOrDefaultAsync(p => p.Id == dto.Id && p.WorkspaceId == workspaceId);
        if (property is null) return NotFound();

        if (dto.Rooms.Count == 0)
            return Json(new { ok = false, errors = new { rooms = "Legalább egy foglalható egység szükséges." } });

        // Szobaszámok: szobatípusonként feldolgozva, és a szálláshelyen belül egyedinek kell lenniük.
        var roomNumbers = new List<string>[dto.Rooms.Count];
        var roomNumberErrors = new Dictionary<string, string>();
        var usedNumbers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < dto.Rooms.Count; i++)
        {
            roomNumbers[i] = new();
            if (property.IsSingleUnit) continue;
            roomNumbers[i] = RoomUnits.Parse(dto.Rooms[i].RoomNumbers, out var parseError);
            if (parseError is not null) { roomNumberErrors[$"rooms.{i}.roomNumbers"] = parseError; continue; }
            foreach (var number in roomNumbers[i])
            {
                if (usedNumbers.TryGetValue(number, out var other) && other != i)
                {
                    roomNumberErrors[$"rooms.{i}.roomNumbers"] =
                        $"A(z) „{number}” szobaszám már szerepel itt: {(string.IsNullOrWhiteSpace(dto.Rooms[other].Name) ? $"{other + 1}. szoba" : dto.Rooms[other].Name)}.";
                    break;
                }
                usedNumbers[number] = i;
            }
        }
        if (roomNumberErrors.Count > 0)
            return Json(new { ok = false, errors = roomNumberErrors });

        // --- Szobák (foglalható egységek) upsert + törlés ---
        var keepIds = dto.Rooms.Where(r => r.Id > 0).Select(r => r.Id).ToHashSet();
        foreach (var room in property.Rooms.Where(r => !keepIds.Contains(r.Id)).ToList())
        {
            if (dto.Rooms.Count > 0 && property.IsSingleUnit) break; // egyetlen egységet sosem törlünk itt
            var hasBookings = await _db.Bookings.AnyAsync(b => b.ApartmentId == room.Id);
            if (hasBookings)
            {
                room.IsActive = false; // foglalások miatt megőrizzük, csak kivezetjük
                continue;
            }
            await _db.RatePlans.Where(rp => rp.ApartmentId == room.Id).ExecuteDeleteAsync();
            await _db.ChannelMappings.Where(c => c.ApartmentId == room.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.ApartmentId, (int?)null));
            _db.Apartments.Remove(room);
        }

        var savedRooms = new List<object>();
        foreach (var roomDto in dto.Rooms)
        {
            Apartment room;
            if (roomDto.Id > 0)
            {
                var found = property.Rooms.FirstOrDefault(r => r.Id == roomDto.Id);
                if (found is null) continue;
                room = found;
            }
            else
            {
                // Apartmanháznál a teljes egységet adjuk ki (Ft / éj); minden más típusnál
                // a szállásdíj fő/éj alapú — ahány fő foglal, annyiszorosa az ár.
                room = new Apartment
                {
                    WorkspaceId = workspaceId, Property = property, Type = property.Type,
                    PriceMode = property.Type == ApartmentType.Apartmanhaz ? PriceMode.PerNight : PriceMode.PerPerson
                };
                property.Rooms.Add(room);
            }

            room.Name = string.IsNullOrWhiteSpace(roomDto.Name) ? property.Name : roomDto.Name.Trim();
            room.ShortDescription = roomDto.ShortDescription?.Trim();
            room.Description = roomDto.Description;
            room.SizeSqm = roomDto.SizeSqm;
            room.UnitCount = Math.Max(1, roomDto.UnitCount);
            room.HasPrivateBathroom = roomDto.HasPrivateBathroom;
            room.HasPrivateWc = roomDto.HasPrivateWc;
            room.HasBalcony = roomDto.HasBalcony;
            room.ExtraCotCount = Math.Max(0, roomDto.ExtraCotCount);
            room.OffersBabyCot = roomDto.ExtraCotCount > 0;
            room.ExtraBedAllowed = roomDto.ExtraBedAllowed;
            room.IsActive = true;
            room.UpdatedAtUtc = DateTime.UtcNow;

            // Ágyak: teljes csere a beküldött listára.
            room.Beds.Clear();
            foreach (var bed in roomDto.Beds.Where(b => b.Count > 0))
                room.Beds.Add(new ApartmentBed { BedTypeId = bed.BedTypeId, Count = bed.Count });

            // Szoba-szintű felszereltség (diff — a kapcsolótábla kulcsa miatt nem csere).
            var wantedAmenities = roomDto.AmenityIds.Distinct().ToHashSet();
            foreach (var link in room.Amenities.Where(a => !wantedAmenities.Contains(a.AmenityId)).ToList())
                room.Amenities.Remove(link);
            foreach (var amenityId in wantedAmenities.Where(idw => room.Amenities.All(a => a.AmenityId != idw)))
                room.Amenities.Add(new ApartmentAmenity { AmenityId = amenityId });

            var clientIndex = dto.Rooms.IndexOf(roomDto);
            if (!property.IsSingleUnit)
                await RoomUnits.SyncAsync(_db, room, roomNumbers[clientIndex]);

            await _db.SaveChangesAsync();
            savedRooms.Add(new { clientIndex, id = room.Id, unitCount = room.UnitCount });
        }

        // --- Apartmanház helyiségei (bemutató, nem foglalható) ---
        var unit = property.Rooms.OrderBy(r => r.Id).First();
        if (property.HasSpaces)
        {
            var keepSpaceIds = dto.Spaces.Where(s => s.Id > 0).Select(s => s.Id).ToHashSet();
            foreach (var space in unit.Spaces.Where(s => !keepSpaceIds.Contains(s.Id)).ToList())
                _db.ApartmentSpaces.Remove(space);

            var sort = 0;
            var savedSpaces = new List<object>();
            foreach (var spaceDto in dto.Spaces)
            {
                ApartmentSpace space;
                if (spaceDto.Id > 0)
                {
                    var found = unit.Spaces.FirstOrDefault(s => s.Id == spaceDto.Id);
                    if (found is null) continue;
                    space = found;
                }
                else
                {
                    space = new ApartmentSpace { Apartment = unit };
                    unit.Spaces.Add(space);
                }

                space.Name = string.IsNullOrWhiteSpace(spaceDto.Name) ? Labels.Of(spaceDto.Type) : spaceDto.Name.Trim();
                space.Type = spaceDto.Type;
                space.Count = Math.Max(1, spaceDto.Count);
                space.AreaSqm = spaceDto.AreaSqm;
                space.Description = spaceDto.Description?.Trim();
                space.Capacity = Math.Max(0, spaceDto.Capacity);
                space.SortOrder = sort++;

                space.Beds.Clear();
                foreach (var bed in spaceDto.Beds.Where(b => b.Count > 0))
                    space.Beds.Add(new ApartmentSpaceBed { BedTypeId = bed.BedTypeId, Count = bed.Count });

                await _db.SaveChangesAsync();
                savedSpaces.Add(new { clientIndex = dto.Spaces.IndexOf(spaceDto), id = space.Id });
            }

            await TouchAsync(property, 7);
            return Json(new { ok = true, rooms = savedRooms, spaces = savedSpaces });
        }

        await TouchAsync(property, 7);
        return Json(new { ok = true, rooms = savedRooms, spaces = Array.Empty<object>() });
    }

    /// <summary>Étkezési lehetőségek egységenként + étkezés-felárak (Ft/fő/éj) szálláshely-szinten.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMeals([FromBody] WizardMealsDto dto)
    {
        if (dto is null) return BadRequest();
        var workspaceId = await _workspace.GetIdAsync();
        var property = await _db.Properties
            .Include(p => p.Rooms)
            .FirstOrDefaultAsync(p => p.Id == dto.Id && p.WorkspaceId == workspaceId);
        if (property is null) return NotFound();

        foreach (var entry in dto.Entries)
        {
            var room = property.Rooms.FirstOrDefault(r => r.Id == entry.ApartmentId);
            if (room is null) continue;
            room.MealOptions = entry.Meals;
        }
        property.MealPricesJson = FlagPrices.Serialize(dto.Prices);

        await TouchAsync(property, 8);
        return Json(new { ok = true });
    }

    /// <summary>Szálláshely-szintű szolgáltatások (parkoló, lift, kert, akadálymentesítés...).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAmenities([FromBody] WizardAmenitiesDto dto)
    {
        if (dto is null) return BadRequest();
        var workspaceId = await _workspace.GetIdAsync();
        var property = await _db.Properties
            .Include(p => p.Amenities)
            .FirstOrDefaultAsync(p => p.Id == dto.Id && p.WorkspaceId == workspaceId);
        if (property is null) return NotFound();

        var wanted = dto.PropertyAmenityIds.Distinct().ToHashSet();
        foreach (var link in property.Amenities.Where(a => !wanted.Contains(a.AmenityId)).ToList())
            property.Amenities.Remove(link);
        foreach (var amenityId in wanted.Where(idw => property.Amenities.All(a => a.AmenityId != idw)))
            property.Amenities.Add(new PropertyAmenity { AmenityId = amenityId });

        // A töltési díj csak bejelölt töltés-szolgáltatás mellett értelmes.
        var evAmenityId = await _db.Amenities.Where(a => a.Name == Amenity.EvChargingName)
            .Select(a => (int?)a.Id).FirstOrDefaultAsync();
        property.EvChargingPricePerKwh = evAmenityId is int evId && wanted.Contains(evId)
                                         && dto.EvChargingPricePerKwh is > 0 and <= 1_000_000
            ? Math.Round(dto.EvChargingPricePerKwh.Value, 2)
            : null;

        await TouchAsync(property, 9);
        return Json(new { ok = true });
    }

    /// <summary>Foglalási feltételek egységenként + feltétel-felárak + házirend.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveConditions([FromBody] WizardConditionsDto dto)
    {
        if (dto is null) return BadRequest();
        var workspaceId = await _workspace.GetIdAsync();
        var property = await _db.Properties
            .Include(p => p.Rooms)
            .FirstOrDefaultAsync(p => p.Id == dto.Id && p.WorkspaceId == workspaceId);
        if (property is null) return NotFound();

        foreach (var entry in dto.Entries)
        {
            var room = property.Rooms.FirstOrDefault(r => r.Id == entry.ApartmentId);
            if (room is null) continue;
            room.Conditions = entry.Conditions & ~ConditionPrice.Retired;
        }
        property.HouseRules = dto.HouseRules;
        property.ConditionPricesJson = ConditionPrice.Serialize(dto.Prices);

        // Lemondási sávok: a „0 nap” sor kötelező, a díj az érkezéshez közeledve nem csökkenhet.
        var errors = new Dictionary<string, string>();
        var tiers = CancellationPolicy.ParseMap(property.CancellationTiersJson);
        foreach (var flag in CancellationPolicy.EditableFlags)
        {
            if (!dto.CancellationTiers.TryGetValue(flag, out var sent) || sent is null) continue;
            var normalized = CancellationPolicy.Normalize(sent);
            if (CancellationPolicy.Validate(normalized) is string problem)
                errors[$"tiers{flag}"] = problem;
            else
                tiers[flag] = normalized;
        }
        property.CancellationTiersJson = CancellationPolicy.SerializeMap(tiers);

        // Kártyás fizetés csak összekötött, aktív Stripe-fiókkal kapcsolható be.
        if (Enum.IsDefined(dto.BookingMode))
        {
            var stripeReady = await _db.Workspaces.AnyAsync(w => w.Id == workspaceId && w.StripeChargesEnabled && w.StripeAccountId != null);
            if (dto.BookingMode != BookingMode.ApprovalOnly && !stripeReady)
                errors["bookingMode"] = "A kártyás foglaláshoz előbb kösd össze a Stripe-fiókodat a Beállítások oldalon.";
            else
                property.BookingMode = dto.BookingMode;
        }

        await TouchAsync(property, 10);
        if (errors.Count > 0) return Json(new { ok = false, errors });
        return Json(new { ok = true });
    }

    /// <summary>Check-in / check-out idősávok.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveTimes([FromBody] WizardTimesDto dto)
    {
        if (dto is null) return BadRequest();
        var property = await OwnedAsync(dto.Id);
        if (property is null) return NotFound();

        property.CheckInFrom = ParseTime(dto.CheckInFrom);
        property.CheckInTo = ParseTime(dto.CheckInTo);
        property.CheckOutFrom = ParseTime(dto.CheckOutFrom);
        property.CheckOutTo = ParseTime(dto.CheckOutTo);
        await TouchAsync(property, 11);
        return Json(new { ok = true });
    }

    /// <summary>Takarítás: hossz, időzítés, eltolás, emlékeztető és a takarító elérhetősége.
    /// Ez a takarítás egyetlen beállítási helye — a szálláshely minden egységére érvényes.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCleaning([FromBody] WizardCleaningDto dto)
    {
        if (dto is null) return BadRequest();
        var property = await OwnedAsync(dto.Id);
        if (property is null) return NotFound();

        property.CleaningMinutes = Math.Clamp(dto.CleaningMinutes, 0, 1440);
        property.CleaningTiming = dto.CleaningTiming == 1 ? CleaningTiming.AfterCheckOut : CleaningTiming.BeforeCheckIn;
        property.CleaningOffsetMinutes = Math.Clamp(dto.CleaningOffsetMinutes, 0, 1440);
        property.CleanerNotifyMinutesBefore = Math.Clamp(dto.CleanerNotifyMinutesBefore, 0, 10080);
        property.CleanerName = dto.CleanerName?.Trim();
        property.CleanerPhone = dto.CleanerPhone?.Trim();
        property.CleanerEmail = dto.CleanerEmail?.Trim();
        await TouchAsync(property, 12);
        return Json(new { ok = true });
    }

    /// <summary>Naptáras időszakhoz és létszámhoz kötött árszabályok + idegenforgalmi adó.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveRates([FromBody] WizardRatesDto dto)
    {
        if (dto is null) return BadRequest();
        var workspaceId = await _workspace.GetIdAsync();
        var property = await _db.Properties
            .Include(p => p.RatePlans).ThenInclude(r => r.OccupancyPrices)
            .Include(p => p.TouristTax)
            .Include(p => p.Rooms)
            .FirstOrDefaultAsync(p => p.Id == dto.Id && p.WorkspaceId == workspaceId);
        if (property is null) return NotFound();

        property.Currency = dto.Currency;
        // Globális, minden szállástípusra érvényes: ez alatti korú gyermek díjmentes a szállásdíjban.
        property.FreeChildAgeLimit = dto.FreeChildAgeLimit is int fc ? Math.Clamp(fc, 0, 100) : null;

        var roomIds = property.Rooms.Select(r => r.Id).ToHashSet();
        var errors = new Dictionary<string, string>();
        var parsed = new List<WizardRatePlanDto>();
        for (var i = 0; i < dto.Plans.Count; i++)
        {
            var plan = dto.Plans[i];
            if (plan.EndDate < plan.StartDate)
            { errors[$"plan{i}.endDate"] = "A záró dátum nem lehet a kezdő dátum előtt."; continue; }
            if ((plan.Days & (int)RuleDays.All) == 0)
            { errors[$"plan{i}.days"] = "Legalább egy napot ki kell jelölni."; continue; }
            if (plan.MaxOccupancy < Math.Max(1, plan.MinOccupancy))
            { errors[$"plan{i}.maxOccupancy"] = "A max. létszám nem lehet kisebb a minimumnál."; continue; }
            if (!plan.Prices.Any(x => x.GuestCount >= plan.MinOccupancy && x.GuestCount <= plan.MaxOccupancy))
            { errors[$"plan{i}.prices"] = "Legalább egy létszámhoz meg kell adni árat."; continue; }
            parsed.Add(plan);
        }
        if (errors.Count > 0) return Json(new { ok = false, errors });

        var keepIds = dto.Plans.Where(p => p.Id > 0).Select(p => p.Id).ToHashSet();
        // A naptárból megadott napi felülírások nem a varázsló táblázatához tartoznak — azokat nem törli.
        foreach (var plan in property.RatePlans.Where(p => !p.IsDayOverride && !keepIds.Contains(p.Id)).ToList())
            _db.RatePlans.Remove(plan);

        var saved = new List<object>();
        foreach (var planDto in parsed)
        {
            RatePlan plan;
            if (planDto.Id > 0)
            {
                var found = property.RatePlans.FirstOrDefault(p => p.Id == planDto.Id && !p.IsDayOverride);
                if (found is null) continue;
                plan = found;
            }
            else
            {
                plan = new RatePlan { Property = property };
                property.RatePlans.Add(plan);
            }

            plan.ApartmentId = planDto.ApartmentId is int aid && roomIds.Contains(aid) ? aid : null;
            plan.StartDate = planDto.StartDate;
            plan.EndDate = planDto.EndDate;
            plan.Days = (RuleDays)(planDto.Days & (int)RuleDays.All);
            plan.MinNights = Math.Clamp(planDto.MinNights, 1, 365);
            plan.AllowGapFill = planDto.AllowGapFill;
            plan.MaxNights = planDto.MaxNights is int mn ? Math.Clamp(mn, 1, 365) : null;
            plan.MinLeadDays = Math.Clamp(planDto.MinLeadDays, 0, 365);
            plan.MaxLeadDays = planDto.MaxLeadDays is int ml ? Math.Clamp(ml, 1, 730) : null;
            plan.MinOccupancy = Math.Max(1, planDto.MinOccupancy);
            plan.MaxOccupancy = Math.Max(plan.MinOccupancy, planDto.MaxOccupancy);

            // A létszám szerinti ártábla mindig teljes cserével frissül (kevés sor, egyszerűbb, mint az id-diffelés).
            plan.OccupancyPrices.Clear();
            foreach (var priceDto in planDto.Prices)
            {
                if (priceDto.GuestCount < plan.MinOccupancy || priceDto.GuestCount > plan.MaxOccupancy) continue;
                if (priceDto.Price <= 0) continue;
                plan.OccupancyPrices.Add(new RatePlanOccupancyPrice
                {
                    GuestCount = priceDto.GuestCount,
                    Price = priceDto.Price,
                    GapFillSurchargePercent = plan.AllowGapFill && priceDto.GapFillSurchargePercent > 0
                        ? Math.Clamp(priceDto.GapFillSurchargePercent.Value, 0, 500) : null
                });
            }

            await _db.SaveChangesAsync();
            saved.Add(new { clientIndex = dto.Plans.IndexOf(planDto), id = plan.Id });
        }

        // --- IFA ---
        if (dto.TouristTax is { } taxDto)
        {
            var tax = property.TouristTax;
            if (taxDto.Enabled && taxDto.Amount > 0)
            {
                if (tax is null)
                {
                    tax = new TouristTax { Property = property };
                    _db.TouristTaxes.Add(tax);
                }
                tax.IsActive = true;
                tax.Mode = taxDto.Mode;
                tax.Amount = taxDto.Amount;
                tax.ValidFrom = null;
                tax.ValidTo = null;
                tax.ExemptionAgeLimit = Math.Clamp(taxDto.ExemptionAgeLimit, 0, 100);
                tax.ExemptionReasons = taxDto.ExemptionReasons?.Trim();
            }
            else if (tax is not null)
            {
                tax.IsActive = false;
            }
        }

        await TouchAsync(property, 13);
        return Json(new { ok = true, plans = saved });
    }

    /// <summary>A varázslóban elért lépés követése (vissza/előre navigációnál).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveStepReached([FromBody] WizardStepDto dto)
    {
        if (dto is null) return BadRequest();
        var property = await OwnedAsync(dto.Id);
        if (property is null) return NotFound();
        await TouchAsync(property, dto.Step);
        return Json(new { ok = true });
    }

    /// <summary>Utolsó lépés: összegzés — a szállás élesítése.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete([FromBody] WizardStepDto dto)
    {
        if (dto is null) return BadRequest();
        var workspaceId = await _workspace.GetIdAsync();
        var property = await _db.Properties
            .Include(p => p.Rooms).ThenInclude(r => r.Beds).ThenInclude(b => b.BedType)
            .Include(p => p.RatePlans)
            .Include(p => p.Photos)
            .FirstOrDefaultAsync(p => p.Id == dto.Id && p.WorkspaceId == workspaceId);
        if (property is null) return NotFound();

        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(property.Name)) problems.Add("Hiányzik a szállás neve (2. lépés).");
        if (string.IsNullOrWhiteSpace(property.City)) problems.Add("Hiányzik a cím (3. lépés).");
        if (property.Photos.Count == 0) problems.Add("Tölts fel legalább egy képet (6. lépés).");
        if (property.Rooms.Count == 0 || property.Rooms.All(r => !r.IsActive))
            problems.Add("Legalább egy foglalható egység szükséges (7. lépés).");
        if (property.Rooms.Where(r => r.IsActive).All(r => r.MaxGuests == 0))
            problems.Add("Adj meg ágyakat a szobáknál, hogy legyen férőhely (7. lépés).");
        if (!property.RatePlans.Any(r => !r.IsDayOverride))
            problems.Add("Hozz létre legalább egy árszabályt (13. lépés).");
        if (problems.Count > 0) return Json(new { ok = false, problems });

        property.WizardCompleted = true;
        property.IsActive = true;
        await TouchAsync(property, 14);
        await _log.InfoAsync("PropertiesController.Complete", "Update",
            $"Szálláshely-varázsló befejezve: '{property.Name}' (#{property.Id}).");
        return Json(new { ok = true });
    }

    // ---------- Aktiválás / inaktiválás ----------

    /// <summary>A szállás ki-/bekapcsolása: inaktívan nem jelenik meg a publikus oldalon,
    /// de minden adata, képe és foglalása megmarad — bármikor visszakapcsolható.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var property = await OwnedAsync(id);
        if (property is null) return NotFound();

        property.IsActive = !property.IsActive;
        await _db.SaveChangesAsync();

        await _log.InfoAsync("PropertiesController.ToggleActive", "Update",
            $"Szálláshely {(property.IsActive ? "aktiválva" : "inaktiválva")}: '{property.Name}' (#{property.Id}).");
        TempData["Message"] = property.IsActive
            ? $"A(z) {property.Name} szállás újra látható a foglalási oldalon."
            : $"A(z) {property.Name} szállás inaktiválva — a foglalási oldalon nem jelenik meg.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Törlés ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var property = await _db.Properties
            .Include(p => p.Rooms)
            .FirstOrDefaultAsync(x => x.Id == id && x.WorkspaceId == workspaceId);
        if (property is null) return NotFound();

        var hasBookings = await _db.Bookings.AnyAsync(b => b.Apartment!.PropertyId == id);
        if (hasBookings)
        {
            property.IsActive = false;
            foreach (var room in property.Rooms) room.IsActive = false;
            await _db.SaveChangesAsync();
            TempData["Message"] = $"A(z) {property.Name} szálláson foglalások vannak, ezért nem törölhető — inaktiváltuk.";
            return RedirectToAction(nameof(Index));
        }

        // A szoba-FK a DB-ben NO ACTION — először az egységeket takarítjuk el.
        await _db.RatePlans.Where(rp => rp.PropertyId == id).ExecuteDeleteAsync();
        foreach (var room in property.Rooms.ToList())
            _db.Apartments.Remove(room);
        await _db.SaveChangesAsync();

        _db.Properties.Remove(property);
        await _db.SaveChangesAsync();

        await _log.InfoAsync("PropertiesController.Delete", "Delete", $"Szálláshely törölve: '{property.Name}' (#{property.Id}).");
        TempData["Message"] = $"Szálláshely törölve: {property.Name}.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Segédek ----------

    private async Task<Property?> OwnedAsync(int id)
    {
        var workspaceId = await _workspace.GetIdAsync();
        return await _db.Properties.FirstOrDefaultAsync(p => p.Id == id && p.WorkspaceId == workspaceId);
    }

    private async Task TouchAsync(Property property, int step)
    {
        property.WizardStep = Math.Max(property.WizardStep, step);
        property.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    /// <summary>Egy-egységes típusnál gondoskodik az egyetlen foglalható egységről.</summary>
    private async Task EnsureUnitsForTypeAsync(Property property)
    {
        if (!property.IsSingleUnit) return;
        var hasUnit = property.Id != 0
            ? await _db.Apartments.AnyAsync(a => a.PropertyId == property.Id)
            : property.Rooms.Count > 0;
        if (hasUnit) return;

        property.Rooms.Add(new Apartment
        {
            WorkspaceId = property.WorkspaceId,
            Type = property.Type,
            Name = string.IsNullOrWhiteSpace(property.Name) ? Labels.Of(property.Type) : property.Name,
            // Apartmanháznál a teljes egységet adjuk ki (Ft / éj); minden más egy-egységes
            // típusnál (Apartman, Faház, Nyaraló) a szállásdíj fő/éj alapú.
            PriceMode = property.Type == ApartmentType.Apartmanhaz ? PriceMode.PerNight : PriceMode.PerPerson,
            IsActive = true,
            UpdatedAtUtc = DateTime.UtcNow
        });
    }

    private static TimeOnly? ParseTime(string? value) =>
        TimeOnly.TryParse(value, out var t) ? t : null;

    private static void Reorder<T>(List<T> items, List<int> orderedIds, Func<T, int> idOf, Action<T, int> setSort)
    {
        var sort = 0;
        var seen = new HashSet<int>();
        foreach (var id in orderedIds)
        {
            var item = items.FirstOrDefault(x => idOf(x) == id);
            if (item is null || !seen.Add(id)) continue;
            setSort(item, sort++);
        }
        foreach (var item in items.Where(x => !seen.Contains(idOf(x))).OrderBy(idOf))
            setSort(item, sort++);
    }

    private object SerializeProperty(Property p) => new
    {
        p.Id,
        p.Name,
        type = (int)p.Type,
        p.ShortDescription,
        p.Description,
        p.Country,
        p.Zip,
        p.City,
        p.Street,
        p.HouseNumber,
        p.Latitude,
        p.Longitude,
        p.ContactName,
        p.ContactEmail,
        p.ContactPhone,
        p.HostUnitId,
        checkInFrom = p.CheckInFrom?.ToString("HH:mm"),
        checkInTo = p.CheckInTo?.ToString("HH:mm"),
        checkOutFrom = p.CheckOutFrom?.ToString("HH:mm"),
        checkOutTo = p.CheckOutTo?.ToString("HH:mm"),
        p.CleaningMinutes,
        cleaningTiming = (int)p.CleaningTiming,
        p.CleaningOffsetMinutes,
        p.CleanerNotifyMinutesBefore,
        p.CleanerName,
        p.CleanerPhone,
        p.CleanerEmail,
        p.HouseRules,
        currency = (int)p.Currency,
        p.IsActive,
        p.WizardStep,
        p.WizardCompleted,
        photos = p.Photos.OrderBy(x => x.SortOrder).Select(x => new { x.Id, x.Url, x.Caption, x.IsCover }),
        amenityIds = p.Amenities.Select(a => a.AmenityId),
        p.EvChargingPricePerKwh,
        host = p.HostUnit is null ? null : new
        {
            p.HostUnit.Id, p.HostUnit.OfficialName, p.HostUnit.TaxNumber, p.HostUnit.NtakRegNumber,
            p.HostUnit.NtakAccommodationType, p.HostUnit.NtakCategory, p.HostUnit.OperatorName,
            p.HostUnit.ContactName, p.HostUnit.Email, p.HostUnit.Phone, p.HostUnit.BankAccount,
            p.HostUnit.NtakReady
        },
        touristTax = p.TouristTax is null ? null : new
        {
            enabled = p.TouristTax.IsActive,
            mode = (int)p.TouristTax.Mode,
            p.TouristTax.Amount,
            p.TouristTax.ExemptionAgeLimit,
            p.TouristTax.ExemptionReasons
        },
        mealPrices = p.MealPrices(),
        conditionPrices = p.ConditionPrices(),
        bookingMode = (int)p.BookingMode,
        cancellationTiers = CancellationPolicy.ParseMap(p.CancellationTiersJson),
        p.FreeChildAgeLimit,
        ratePlans = p.RatePlans.Where(r => !r.IsDayOverride).OrderBy(r => r.Id).Select(r => new
        {
            r.Id, r.ApartmentId,
            startDate = r.StartDate.ToString("yyyy-MM-dd"), endDate = r.EndDate.ToString("yyyy-MM-dd"),
            days = (int)r.Days,
            r.MinNights, r.AllowGapFill, r.MaxNights, r.MinLeadDays, r.MaxLeadDays,
            r.MinOccupancy, r.MaxOccupancy,
            prices = r.OccupancyPrices.OrderBy(x => x.GuestCount).Select(x => new { x.GuestCount, x.Price, x.GapFillSurchargePercent })
        }),
        units = p.Rooms.OrderBy(r => r.Id).Select(r => new
        {
            r.Id, r.Name, r.ShortDescription, r.Description, r.SizeSqm, r.UnitCount,
            roomNumbers = RoomUnits.FormatActive(r),
            r.HasPrivateBathroom, r.HasPrivateWc, r.HasBalcony,
            r.ExtraCotCount, r.ExtraBedAllowed, r.IsActive,
            meals = (int)r.MealOptions,
            conditions = (int)r.Conditions,
            beds = r.Beds.Select(b => new { b.BedTypeId, b.Count }),
            amenityIds = r.Amenities.Select(a => a.AmenityId),
            photos = r.Photos.OrderBy(x => x.SortOrder).Select(x => new { x.Id, x.Url, x.Caption, x.IsCover }),
            spaces = r.Spaces.OrderBy(s => s.SortOrder).Select(s => new
            {
                s.Id, s.Name, type = (int)s.Type, s.Count, s.AreaSqm, s.Description, s.Capacity,
                beds = s.Beds.Select(b => new { b.BedTypeId, b.Count }),
                photos = s.Photos.OrderBy(x => x.SortOrder).Select(x => new { x.Id, x.Url, x.Caption })
            })
        })
    };
}
