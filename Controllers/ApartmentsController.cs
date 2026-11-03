using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>
/// Apartman-törzs: a partner itt veszi fel és szerkeszti a kiadható egységeit.
/// Minden lekérdezés WorkspaceId-re szűr — más munkaterület adata nem érhető el.
/// </summary>
[Authorize]
public class ApartmentsController : Controller
{
    private static readonly ApartmentType[] RoomBasedTypes =
    {
        ApartmentType.Apartman, ApartmentType.Fahaz, ApartmentType.Vendeghaz, ApartmentType.Nyaralo, ApartmentType.Panzio,
        ApartmentType.Szalloda
    };

    /// <summary>Több, külön foglalható szobatípusból álló szállások — csak ezeknél adhatók meg szobaszámok.</summary>
    public static readonly ApartmentType[] MultiRoomTypes =
    {
        ApartmentType.Vendeghaz, ApartmentType.Panzio, ApartmentType.Szalloda
    };

    private static readonly ApartmentType[] WholeUnitTypes =
    {
        ApartmentType.Apartmanhaz
    };
    private readonly AppDbContext _db;
    private readonly IActivityLogger _log;
    private readonly PhotoStorage _photos;
    private readonly CurrentWorkspaceService _workspace;

    public ApartmentsController(AppDbContext db, IActivityLogger log, PhotoStorage photos, CurrentWorkspaceService workspace)
    {
        _db = db;
        _log = log;
        _photos = photos;
        _workspace = workspace;
    }

    public async Task<IActionResult> Index()
    {
        var workspaceId = await _workspace.GetIdAsync();

        var apartments = await _db.Apartments
            .Where(a => a.WorkspaceId == workspaceId && a.Type != ApartmentType.Apartmanhaz)
            .Include(a => a.Photos.OrderBy(p => p.SortOrder))
            .Include(a => a.Beds).ThenInclude(b => b.BedType)
            .Include(a => a.PriceRule)
            .Include(a => a.AvailabilityRule)
            .OrderBy(a => a.Name)
            .ToListAsync();

        return View(apartments);
    }

    public async Task<IActionResult> Create(int? propertyId)
    {
        var workspaceId = await _workspace.GetIdAsync();

        if (!propertyId.HasValue)
        {
            return RedirectToAction("Wizard", "Properties");
        }

        var vm = new ApartmentEditVm();

        if (propertyId.HasValue
            && !await _db.Properties.AnyAsync(p => p.Id == propertyId && p.WorkspaceId == workspaceId))
        {
            TempData["Error"] = "A kiválasztott vendégház nem található.";
            return RedirectToAction(nameof(Index));
        }

        vm.PropertyId = propertyId;
        vm.Type = propertyId.HasValue
            ? await _db.Properties.Where(p => p.Id == propertyId && p.WorkspaceId == workspaceId).Select(p => p.Type).FirstAsync()
            : ApartmentType.Apartmanhaz;

        // Az oldal "megjegyzi" a korábban megadottakat: az utolsó apartman címét előtöltjük.
        var last = await _db.Apartments
            .Where(a => a.WorkspaceId == workspaceId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .FirstOrDefaultAsync();
        if (last is not null)
        {
            vm.Country = last.Country;
            vm.Zip = last.Zip;
            vm.City = last.City;
        }

        vm.Beds.Add(new ApartmentEditVm.BedVm { BedTypeId = 1, Count = 1 });
        vm.Photos.Add(new ApartmentEditVm.PhotoVm());
        vm.Offers.Add(new ApartmentEditVm.OfferVm
        {
            Name = "Alapár",
            PriceMode = PriceMode.PerPerson,
            Rates = { new ApartmentEditVm.RateVm() }
        });

        await FillOptionsAsync(vm, workspaceId);
        return View("Edit", vm);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var a = await _db.Apartments
            .Where(x => x.Id == id && x.WorkspaceId == workspaceId)
            .Include(x => x.Photos.OrderBy(p => p.SortOrder))
            .Include(x => x.Beds)
            .Include(x => x.Spaces.OrderBy(s => s.SortOrder)).ThenInclude(s => s.Beds).ThenInclude(b => b.BedType)
            .Include(x => x.Amenities)
            .Include(x => x.Property)
            .Include(x => x.PriceRule).ThenInclude(r => r!.Items)
            .Include(x => x.Offers.OrderBy(o => o.SortOrder)).ThenInclude(o => o.Rates)
            .Include(x => x.Offers).ThenInclude(o => o.OccupancyDiscounts)
            .Include(x => x.RoomUnits)
            .FirstOrDefaultAsync();
        if (a is null) return NotFound();

        var vm = new ApartmentEditVm
        {
            Id = a.Id,
            Name = a.Name,
            Type = a.Type,
            PropertyId = a.PropertyId,
            ShortDescription = a.ShortDescription,
            Description = a.Description,
            LayoutDescription = a.LayoutDescription,
            BedroomCount = a.BedroomCount,
            BathroomCount = a.BathroomCount,
            LivingRoomCount = a.LivingRoomCount,
            HouseRules = a.HouseRules,
            Country = a.Country,
            Zip = a.Zip,
            City = a.City,
            Street = a.Street,
            PriceMode = a.PriceMode,
            PriceRuleId = a.PriceRuleId,
            AvailabilityRuleId = a.AvailabilityRuleId,
            OpenAllYear = a.AvailabilityRule?.OpenAllYear ?? true,
            AvailabilityMonthFrom = a.AvailabilityRule?.MonthFrom ?? 1,
            AvailabilityMonthTo = a.AvailabilityRule?.MonthTo ?? 12,
            WeekendsOnly = a.AvailabilityRule?.WeekendsOnly ?? false,
            MinNights = a.AvailabilityRule?.MinNights ?? 1,
            MaxNights = a.AvailabilityRule?.MaxNights ?? 30,
            CleaningMinutesOverride = a.CleaningMinutesOverride,
            CheckInTimeOverride = a.CheckInTimeOverride,
            CheckOutTimeOverride = a.CheckOutTimeOverride,
            UnitCount = a.UnitCount,
            RoomNumbers = RoomUnits.FormatActive(a),
            IsActive = a.IsActive,
            OffersBabyCot = a.OffersBabyCot,
            Photos = a.Photos.Select(p => new ApartmentEditVm.PhotoVm { Id = p.Id, Url = p.Url, Caption = p.Caption }).ToList(),
            Beds = a.Beds.Select(b => new ApartmentEditVm.BedVm { BedTypeId = b.BedTypeId, Count = b.Count }).ToList(),
            Spaces = a.Spaces.OrderBy(s => s.SortOrder).Select(s => new ApartmentEditVm.SpaceVm
            {
                Name = s.Name,
                Count = s.Count,
                Beds = s.Beds.Select(b => new ApartmentEditVm.BedVm { BedTypeId = b.BedTypeId, Count = b.Count }).ToList()
            }).ToList(),
            AmenityIds = a.Amenities.Select(x => x.AmenityId).ToList(),
            Offers = a.Offers.Select(o => new ApartmentEditVm.OfferVm
            {
                Name = o.Name,
                Meals = o.Meals,
                FlexibleReschedule = o.FlexibleReschedule,
                RefundableDaysBefore = o.RefundableDaysBefore,
                PriceMode = o.PriceMode,
                MinimumGuests = Math.Max(1, o.MinimumGuests),
                MinimumRoomPricePerNight = o.MinimumRoomPricePerNight,
                Rates = o.Rates.Select(r => new ApartmentEditVm.RateVm
                {
                    MonthFrom = r.MonthFrom,
                    MonthTo = r.MonthTo,
                    FixedPrice = r.FixedPrice,
                    WeekdayPrice = r.WeekdayPrice,
                    WeekendPrice = r.WeekendPrice,
                    HolidayPrice = r.HolidayPrice,
                    HolidayExtendDays = r.HolidayExtendDays
                }).ToList(),
                OccupancyDiscounts = o.OccupancyDiscounts.Select(d => new ApartmentEditVm.DiscountVm
                {
                    GuestNumber = d.GuestNumber,
                    DiscountPercent = d.DiscountPercent
                }).ToList()
            }).ToList()
        };

        if (vm.Offers.Count == 0)
        {
            vm.Offers.Add(new ApartmentEditVm.OfferVm
            {
                Name = "Alapár",
                PriceMode = a.PriceMode,
                Rates = a.PriceRule?.Items.Select(r => new ApartmentEditVm.RateVm
                {
                    MonthFrom = r.MonthFrom,
                    MonthTo = r.MonthTo,
                    FixedPrice = r.FixedPrice,
                    WeekdayPrice = r.WeekdayPrice,
                    WeekendPrice = r.WeekendPrice,
                    HolidayPrice = r.HolidayPrice,
                    HolidayExtendDays = r.HolidayExtendDays
                }).ToList() ?? new List<ApartmentEditVm.RateVm> { new() }
            });
        }

        if (vm.Photos.Count == 0) vm.Photos.Add(new ApartmentEditVm.PhotoVm());
        if (vm.Beds.Count == 0) vm.Beds.Add(new ApartmentEditVm.BedVm { BedTypeId = 1, Count = 1 });

        // A Property alá rendelt régi rekordok is az apartman szobás működést kapják.
        if (a.PropertyId.HasValue) vm.Type = a.Property?.Type ?? ApartmentType.Apartman;

        await FillOptionsAsync(vm, workspaceId);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ApartmentEditVm vm)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var validPropertyId = vm.PropertyId.HasValue
            && await _db.Properties.AnyAsync(p => p.Id == vm.PropertyId && p.WorkspaceId == workspaceId);
        if (!RoomBasedTypes.Contains(vm.Type) && !WholeUnitTypes.Contains(vm.Type))
        {
            ModelState.AddModelError(nameof(vm.Type), "Válassz érvényes szállástípust.");
        }
        if (RoomBasedTypes.Contains(vm.Type) && !validPropertyId)
        {
            ModelState.AddModelError(nameof(vm.PropertyId), "Ehhez a szállástípushoz válassz szálláshelyet, amelyhez a szobát hozzárendeled.");
        }

        if (RoomBasedTypes.Contains(vm.Type) && validPropertyId)
        {
            var parentType = await _db.Properties.Where(p => p.Id == vm.PropertyId).Select(p => p.Type).FirstAsync();
            if (parentType != vm.Type)
                ModelState.AddModelError(nameof(vm.Type), "A szoba típusa egyezzen a hozzá tartozó szálláshely típusával.");
        }

        // Szobaszámok: csak több szobás szálláshelynél, és a szálláshelyen belül egyedinek kell lenniük.
        var roomNumbers = new List<string>();
        if (validPropertyId && MultiRoomTypes.Contains(vm.Type))
        {
            roomNumbers = RoomUnits.Parse(vm.RoomNumbers, out var parseError);
            if (parseError is not null)
            {
                ModelState.AddModelError(nameof(vm.RoomNumbers), parseError);
            }
            else if (roomNumbers.Count > 0)
            {
                var taken = await _db.RoomUnits
                    .Where(r => r.IsActive && r.ApartmentId != vm.Id && r.Apartment!.PropertyId == vm.PropertyId)
                    .Select(r => new { r.Name, Type = r.Apartment!.Name })
                    .ToListAsync();
                var clash = taken.FirstOrDefault(t => roomNumbers.Contains(t.Name, StringComparer.OrdinalIgnoreCase));
                if (clash is not null)
                    ModelState.AddModelError(nameof(vm.RoomNumbers), $"A(z) „{clash.Name}” szobaszám már szerepel itt: {clash.Type}.");
            }
        }

        if (!ModelState.IsValid)
        {
            await FillOptionsAsync(vm, workspaceId);
            return View("Edit", vm);
        }

        Apartment a;
        var isNew = vm.Id == 0;
        if (isNew)
        {
            a = new Apartment { WorkspaceId = workspaceId };
            _db.Apartments.Add(a);
        }
        else
        {
            var found = await _db.Apartments
                .Where(x => x.Id == vm.Id && x.WorkspaceId == workspaceId)
                .Include(x => x.Photos)
                .Include(x => x.Beds)
                .Include(x => x.Spaces).ThenInclude(s => s.Beds)
                .Include(x => x.Amenities)
                .Include(x => x.Offers)
                .FirstOrDefaultAsync();
            if (found is null) return NotFound();
            a = found;
        }

        a.Name = vm.Name.Trim();
        a.Type = vm.Type;
        a.ShortDescription = vm.ShortDescription?.Trim();
        a.Description = vm.Description;
        a.LayoutDescription = vm.LayoutDescription;
        a.BedroomCount = Math.Clamp(vm.BedroomCount, 0, 50);
        a.BathroomCount = Math.Clamp(vm.BathroomCount, 0, 50);
        a.LivingRoomCount = Math.Clamp(vm.LivingRoomCount, 0, 50);
        a.HouseRules = vm.HouseRules;
        // A címet a közös szállás-wizardban adjuk meg; a szoba szerkesztése
        // ezt nem írhatja felül.
        a.PriceMode = vm.Type == ApartmentType.Apartmanhaz ? PriceMode.PerNight : vm.PriceMode;
        a.CleaningMinutesOverride = vm.CleaningMinutesOverride;
        a.CheckInTimeOverride = vm.CheckInTimeOverride;
        a.CheckOutTimeOverride = vm.CheckOutTimeOverride;
        a.UnitCount = Math.Clamp(vm.UnitCount, 1, 500);
        a.IsActive = vm.IsActive;
        a.OffersBabyCot = vm.OffersBabyCot;
        a.UpdatedAtUtc = DateTime.UtcNow;

        // Apartman-hozzárendelés: csak a partner saját apartmanja választható.
        a.PropertyId = RoomBasedTypes.Contains(vm.Type) && validPropertyId ? vm.PropertyId : null;

        // Szabály-hozzárendelés: csak a partner saját szabálya rendelhető hozzá.
        a.PriceRuleId = vm.PriceRuleId.HasValue
            && await _db.PriceRules.AnyAsync(r => r.Id == vm.PriceRuleId && r.WorkspaceId == workspaceId)
            ? vm.PriceRuleId : null;
        a.AvailabilityRuleId = vm.AvailabilityRuleId.HasValue
            && await _db.AvailabilityRules.AnyAsync(r => r.Id == vm.AvailabilityRuleId && r.WorkspaceId == workspaceId)
            ? vm.AvailabilityRuleId : null;

        var availability = a.AvailabilityRuleId.HasValue
            ? await _db.AvailabilityRules.FirstOrDefaultAsync(r => r.Id == a.AvailabilityRuleId && r.WorkspaceId == workspaceId)
            : null;
        if (availability is null)
        {
            availability = new AvailabilityRule { WorkspaceId = workspaceId };
            _db.AvailabilityRules.Add(availability);
        }
        availability.Name = $"{a.Name} – foglalhatóság";
        availability.OpenAllYear = vm.OpenAllYear;
        availability.MonthFrom = Math.Clamp(vm.AvailabilityMonthFrom, 1, 12);
        availability.MonthTo = Math.Clamp(vm.AvailabilityMonthTo, 1, 12);
        availability.WeekendsOnly = vm.WeekendsOnly;
        availability.MinNights = Math.Clamp(vm.MinNights, 1, 365);
        availability.MaxNights = Math.Max(availability.MinNights, Math.Clamp(vm.MaxNights, 1, 365));
        availability.CheckInTime = vm.CheckInTimeOverride ?? new TimeOnly(14, 0);
        availability.CheckOutTime = vm.CheckOutTimeOverride ?? new TimeOnly(10, 0);
        a.AvailabilityRule = availability;

        // Képek: a beküldött lista a teljes új állapot (üres URL-ek kiszűrve).
        // Ágyak: csak a partner számára látható (globális vagy saját) ágytípus fogadható el.
        var validBedTypeIds = await _db.BedTypes
            .Where(t => t.WorkspaceId == null || t.WorkspaceId == workspaceId)
            .Select(t => t.Id)
            .ToListAsync();
        a.Beds.Clear();
        foreach (var bed in vm.Beds.Where(b => b.Count > 0 && validBedTypeIds.Contains(b.BedTypeId))
                     .GroupBy(b => b.BedTypeId))
        {
            a.Beds.Add(new ApartmentBed { BedTypeId = bed.Key, Count = bed.Sum(x => x.Count) });
        }

        a.Spaces.Clear();
        if (vm.Type == ApartmentType.Apartmanhaz)
        {
            var spaceOrder = 0;
            var validSpaceBeds = new List<(int BedTypeId, int Count)>();
            foreach (var space in vm.Spaces.Where(s => !string.IsNullOrWhiteSpace(s.Name) && s.Count > 0))
            {
                var entity = new ApartmentSpace
                {
                    Name = space.Name.Trim(),
                    Count = Math.Clamp(space.Count, 1, 100),
                    SortOrder = spaceOrder++
                };
                foreach (var bed in space.Beds.Where(b => b.Count > 0 && validBedTypeIds.Contains(b.BedTypeId)))
                {
                    entity.Beds.Add(new ApartmentSpaceBed
                    {
                        BedTypeId = bed.BedTypeId,
                        Count = Math.Clamp(bed.Count, 1, 100)
                    });
                    validSpaceBeds.Add((bed.BedTypeId, bed.Count * entity.Count));
                }
                a.Spaces.Add(entity);
            }

            // Az Apartmanház teljes férőhelye a helyiségekben megadott ágyak összege.
            a.Beds.Clear();
            foreach (var bed in validSpaceBeds.GroupBy(x => x.BedTypeId))
            {
                a.Beds.Add(new ApartmentBed { BedTypeId = bed.Key, Count = bed.Sum(x => x.Count) });
            }
        }

        // Szolgáltatások.
        a.Amenities.Clear();
        var validAmenityIds = await _db.Amenities.Select(x => x.Id).ToListAsync();
        foreach (var amenityId in vm.AmenityIds.Distinct().Where(validAmenityIds.Contains))
        {
            a.Amenities.Add(new ApartmentAmenity { AmenityId = amenityId });
        }

        // Foglalási típusok: a beküldött lista a teljes új állapot.
        // (A foglalások a típus nevét pillanatképként tárolják, így a csere biztonságos.)
        a.Offers.Clear();
        var offerOrder = 0;
        foreach (var o in vm.Offers)
        {
            var offer = new RoomOffer
            {
                Name = string.IsNullOrWhiteSpace(o.Name) ? null : o.Name.Trim(),
                Meals = o.Meals,
                FlexibleReschedule = o.FlexibleReschedule,
                RefundableDaysBefore = o.RefundableDaysBefore is >= 0 ? o.RefundableDaysBefore : null,
                SortOrder = offerOrder++,
                IsActive = true,
                PriceMode = vm.Type == ApartmentType.Apartmanhaz ? PriceMode.PerNight : o.PriceMode,
                MinimumGuests = Math.Clamp(o.MinimumGuests, 1, 100),
                MinimumRoomPricePerNight = o.MinimumRoomPricePerNight is >= 0 ? o.MinimumRoomPricePerNight : null
            };
            offer.Rates = o.Rates
                .Where(r => r.MonthFrom is >= 1 and <= 12 && r.MonthTo is >= 1 and <= 12
                            && (r.FixedPrice.HasValue || r.WeekdayPrice.HasValue || r.WeekendPrice.HasValue || r.HolidayPrice.HasValue))
                .Select(r => new RoomOfferRate
                {
                    MonthFrom = r.MonthFrom,
                    MonthTo = r.MonthTo,
                    FixedPrice = r.FixedPrice,
                    WeekdayPrice = r.WeekdayPrice,
                    WeekendPrice = r.WeekendPrice,
                    HolidayPrice = r.HolidayPrice,
                    HolidayExtendDays = Math.Clamp(r.HolidayExtendDays, 0, 14)
                }).ToList();
            offer.OccupancyDiscounts = (vm.Type == ApartmentType.Apartmanhaz ? o.OccupancyDiscounts : new List<ApartmentEditVm.DiscountVm>())
                .Where(d => d.GuestNumber is >= 1 and <= 100)
                .Select(d => new RoomOfferOccupancyDiscount
                {
                    GuestNumber = d.GuestNumber,
                    DiscountPercent = Math.Clamp(d.DiscountPercent, 0, 100)
                }).ToList();
            a.Offers.Add(offer);
        }

        if (a.PropertyId.HasValue)
            await RoomUnits.SyncAsync(_db, a, roomNumbers);

        await _db.SaveChangesAsync();
        await ApplyPhotosAsync(a, vm);
        await _db.SaveChangesAsync();
        await _log.InfoAsync("ApartmentsController.Save", isNew ? "Create" : "Update",
            $"Apartman {(isNew ? "létrehozva" : "mentve")}: '{a.Name}' (#{a.Id}).");

        TempData["Message"] = $"Apartman elmentve: {a.Name}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var a = await _db.Apartments.FirstOrDefaultAsync(x => x.Id == id && x.WorkspaceId == workspaceId);
        if (a is null) return NotFound();

        await RoomUnits.DeleteAssignmentsAsync(_db, new[] { a.Id });
        _db.Apartments.Remove(a);
        await _db.SaveChangesAsync();

        await _log.InfoAsync("ApartmentsController.Delete", "Delete", $"Apartman törölve: '{a.Name}' (#{a.Id}).");
        TempData["Message"] = $"Apartman törölve: {a.Name}.";
        return RedirectToAction(nameof(Index));
    }

    private async Task FillOptionsAsync(ApartmentEditVm vm, int workspaceId)
    {
        vm.BedTypeOptions = await _db.BedTypes
            .Where(t => t.WorkspaceId == null || t.WorkspaceId == workspaceId)
            .OrderBy(t => t.WorkspaceId == null ? 0 : 1).ThenBy(t => t.Id)
            .ToListAsync();
        vm.AmenityOptions = await _db.Amenities.OrderBy(x => x.SortOrder).ToListAsync();
        vm.PriceRuleOptions = await _db.PriceRules
            .Where(r => r.WorkspaceId == workspaceId).OrderBy(r => r.Name).ToListAsync();
        vm.AvailabilityRuleOptions = await _db.AvailabilityRules
            .Where(r => r.WorkspaceId == workspaceId).OrderBy(r => r.Name).ToListAsync();
        vm.PropertyOptions = await _db.Properties
            .Where(p => p.WorkspaceId == workspaceId && p.IsActive)
            .OrderBy(p => p.Name)
            .ToListAsync();
        // Korábban megadott értékek datalist-ekhez.
        var mine = _db.Apartments.Where(a => a.WorkspaceId == workspaceId);
        vm.KnownCities = await mine.Where(a => a.City != null).Select(a => a.City!).Distinct().ToListAsync();
        vm.KnownZips = await mine.Where(a => a.Zip != null).Select(a => a.Zip!).Distinct().ToListAsync();
        vm.KnownCountries = await mine.Select(a => a.Country).Distinct().ToListAsync();
    }

    private async Task ApplyPhotosAsync(Apartment apartment, ApartmentEditVm vm)
    {
        var deleted = vm.DeletedPhotoIds.ToHashSet();
        foreach (var photo in apartment.Photos.Where(p => deleted.Contains(p.Id)).ToList())
            _db.ApartmentPhotos.Remove(photo);

        var urls = await _photos.SaveAsync(vm.UploadedPhotos,
            $"uploads/workspaces/{apartment.WorkspaceId}/rooms/{apartment.Id}");
        var existing = apartment.Photos.Where(p => !deleted.Contains(p.Id)).ToDictionary(p => p.Id);
        var sort = 0;
        var usedExisting = new HashSet<int>();
        var usedNew = new HashSet<int>();
        foreach (var token in vm.PhotoSequence)
        {
            if (token.StartsWith("existing:") && int.TryParse(token[9..], out var id) && existing.TryGetValue(id, out var photo))
            {
                photo.SortOrder = sort++;
                usedExisting.Add(id);
            }
            else if (token.StartsWith("new:") && int.TryParse(token[4..], out var index)
                     && index >= 0 && index < urls.Count && usedNew.Add(index))
            {
                apartment.Photos.Add(new ApartmentPhoto { Url = urls[index], SortOrder = sort++ });
            }
        }

        foreach (var photo in existing.Values.Where(photo => !usedExisting.Contains(photo.Id)))
            photo.SortOrder = sort++;
        for (var i = 0; i < urls.Count; i++)
            if (!usedNew.Contains(i)) apartment.Photos.Add(new ApartmentPhoto { Url = urls[i], SortOrder = sort++ });
    }
}
