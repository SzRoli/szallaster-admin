using foglalas.Models;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Partner> Partners => Set<Partner>();
    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<Page> Pages => Set<Page>();
    public DbSet<Site> Sites => Set<Site>();
    public DbSet<LogEntry> LogEntries => Set<LogEntry>();

    // --- Szálláshely-törzs ---
    public DbSet<Property> Properties => Set<Property>();
    public DbSet<PropertyPhoto> PropertyPhotos => Set<PropertyPhoto>();
    public DbSet<PropertyAmenity> PropertyAmenities => Set<PropertyAmenity>();
    public DbSet<HostUnit> HostUnits => Set<HostUnit>();
    public DbSet<RatePlan> RatePlans => Set<RatePlan>();
    public DbSet<RatePlanOccupancyPrice> RatePlanOccupancyPrices => Set<RatePlanOccupancyPrice>();
    public DbSet<TouristTax> TouristTaxes => Set<TouristTax>();
    public DbSet<ChannelMapping> ChannelMappings => Set<ChannelMapping>();
    public DbSet<ApartmentSpacePhoto> ApartmentSpacePhotos => Set<ApartmentSpacePhoto>();
    public DbSet<Apartment> Apartments => Set<Apartment>();
    public DbSet<ApartmentPhoto> ApartmentPhotos => Set<ApartmentPhoto>();
    public DbSet<ApartmentBed> ApartmentBeds => Set<ApartmentBed>();
    public DbSet<ApartmentSpace> ApartmentSpaces => Set<ApartmentSpace>();
    public DbSet<ApartmentSpaceBed> ApartmentSpaceBeds => Set<ApartmentSpaceBed>();
    public DbSet<BedType> BedTypes => Set<BedType>();
    public DbSet<Amenity> Amenities => Set<Amenity>();
    public DbSet<ApartmentAmenity> ApartmentAmenities => Set<ApartmentAmenity>();
    public DbSet<RoomOffer> RoomOffers => Set<RoomOffer>();
    public DbSet<RoomOfferRate> RoomOfferRates => Set<RoomOfferRate>();
    public DbSet<RoomOfferOccupancyDiscount> RoomOfferOccupancyDiscounts => Set<RoomOfferOccupancyDiscount>();

    // --- Árazás és naptár ---
    public DbSet<PriceRule> PriceRules => Set<PriceRule>();
    public DbSet<PriceRuleItem> PriceRuleItems => Set<PriceRuleItem>();
    public DbSet<AvailabilityRule> AvailabilityRules => Set<AvailabilityRule>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingPayment> BookingPayments => Set<BookingPayment>();
    public DbSet<CalendarBlock> CalendarBlocks => Set<CalendarBlock>();
    public DbSet<RoomUnit> RoomUnits => Set<RoomUnit>();
    public DbSet<BookingRoomUnit> BookingRoomUnits => Set<BookingRoomUnit>();
    public DbSet<IcalFeed> IcalFeeds => Set<IcalFeed>();
    public DbSet<DayPrice> DayPrices => Set<DayPrice>();

    // --- Kommunikáció és értékelés ---
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
    public DbSet<ReviewCriterion> ReviewCriteria => Set<ReviewCriterion>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ReviewScore> ReviewScores => Set<ReviewScore>();
    public DbSet<SentEmail> SentEmails => Set<SentEmail>();
    public DbSet<PageView> PageViews => Set<PageView>();

    // --- Előfizetés / számlázás ---
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<QuoteRequest> QuoteRequests => Set<QuoteRequest>();

    // --- Többnyelvűség (publikus portál feliratai) ---
    public DbSet<Translation> Translations => Set<Translation>();

    // --- AI súgó (csevegések és üzeneteik) ---
    public DbSet<ChatConversation> ChatConversations => Set<ChatConversation>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<AiEmailGeneration> AiEmailGenerations => Set<AiEmailGeneration>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Partner>(e =>
        {
            e.HasIndex(p => p.Email).IsUnique();
            // Szűrt egyedi index: egy Google-fiók legfeljebb egy partnerhez tartozhat, de a
            // NULL (nem Google-fiókhoz kötött) sorokból tetszőlegesen sok lehet.
            e.HasIndex(p => p.GoogleSubject)
                .IsUnique()
                .HasFilter("[GoogleSubject] IS NOT NULL");
        });

        b.Entity<Workspace>(e =>
        {
            e.HasIndex(x => x.PartnerId);
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasOne(x => x.Partner)
                .WithMany(p => p.Workspaces)
                .HasForeignKey(x => x.PartnerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Page>(e =>
        {
            // Egy munkaterületen belül a slug egyedi.
            e.HasIndex(p => new { p.WorkspaceId, p.Slug }).IsUnique();
            e.HasOne(p => p.Workspace)
                .WithMany(w => w.Pages)
                .HasForeignKey(p => p.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Site>(e =>
        {
            // Munkaterületenként pontosan egy közös design-beállítás.
            e.HasIndex(x => x.WorkspaceId).IsUnique();
            e.HasOne(x => x.Workspace)
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<LogEntry>(e =>
        {
            e.HasIndex(l => l.TimestampUtc);
            e.HasIndex(l => l.PartnerId);
            e.Property(l => l.Level).HasConversion<int>();
        });

        b.Entity<Property>(e =>
        {
            e.HasIndex(x => x.WorkspaceId);
            // Egy munkaterületen belül a slug egyedi (a domain/{workspaceSlug}/{propertySlug}
            // útvonal a munkaterület namespace-én belül azonosítja a szálláshelyet).
            e.HasIndex(x => new { x.WorkspaceId, x.Slug }).IsUnique();
            e.HasOne(x => x.Workspace)
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
            // Vendéglátó egység törlésekor a szálláshely megmarad, csak a hozzárendelés ürül
            // (ClientSetNull a Partners felőli többszörös cascade útvonal miatt).
            e.HasOne(x => x.HostUnit)
                .WithMany()
                .HasForeignKey(x => x.HostUnitId)
                .OnDelete(DeleteBehavior.ClientSetNull);
            e.Ignore(x => x.IsSingleUnit);
            e.Ignore(x => x.HasSpaces);
            e.Property(x => x.Currency).HasConversion<int>();
            e.Property(x => x.EvChargingPricePerKwh).HasPrecision(12, 2);
        });

        b.Entity<PropertyAmenity>(e =>
        {
            e.HasKey(x => new { x.PropertyId, x.AmenityId });
            e.HasOne(x => x.Property)
                .WithMany(p => p.Amenities)
                .HasForeignKey(x => x.PropertyId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Amenity)
                .WithMany()
                .HasForeignKey(x => x.AmenityId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<HostUnit>(e =>
        {
            e.HasIndex(x => x.WorkspaceId);
            e.HasOne(x => x.Workspace)
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Ignore(x => x.NtakReady);
        });

        b.Entity<RatePlan>(e =>
        {
            e.HasIndex(x => x.PropertyId);
            e.HasIndex(x => x.ApartmentId);
            e.Property(x => x.Days).HasConversion<int>();
            e.Ignore(x => x.RangeDays);
            e.HasOne(x => x.Property)
                .WithMany(p => p.RatePlans)
                .HasForeignKey(x => x.PropertyId)
                .OnDelete(DeleteBehavior.Cascade);
            // Szoba törlésekor a szoba-specifikus szabályt a törlő kód takarítja el
            // (ClientSetNull a többszörös cascade útvonal miatt).
            e.HasOne(x => x.Apartment)
                .WithMany()
                .HasForeignKey(x => x.ApartmentId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        b.Entity<RatePlanOccupancyPrice>(e =>
        {
            e.HasIndex(x => x.RatePlanId);
            e.Property(x => x.Price).HasPrecision(12, 2);
            e.Property(x => x.GapFillSurchargePercent).HasPrecision(6, 2);
            e.HasOne(x => x.RatePlan)
                .WithMany(p => p.OccupancyPrices)
                .HasForeignKey(x => x.RatePlanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<TouristTax>(e =>
        {
            // Szálláshelyenként egy IFA-beállítás.
            e.HasIndex(x => x.PropertyId).IsUnique();
            e.Property(x => x.Amount).HasPrecision(12, 2);
            e.Property(x => x.Mode).HasConversion<int>();
            e.HasOne(x => x.Property)
                .WithOne(p => p.TouristTax)
                .HasForeignKey<TouristTax>(x => x.PropertyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ChannelMapping>(e =>
        {
            e.HasIndex(x => x.PropertyId);
            e.Property(x => x.Channel).HasConversion<int>();
            e.HasOne(x => x.Property)
                .WithMany(p => p.ChannelMappings)
                .HasForeignKey(x => x.PropertyId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Apartment)
                .WithMany()
                .HasForeignKey(x => x.ApartmentId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        b.Entity<PropertyPhoto>(e =>
        {
            e.HasIndex(x => x.PropertyId);
            e.HasOne(x => x.Property)
                .WithMany(p => p.Photos)
                .HasForeignKey(x => x.PropertyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Apartment>(e =>
        {
            e.HasIndex(a => a.WorkspaceId);
            // Az iCal export címe ebből a tokenből áll — egyedinek kell lennie, de a
            // régi/új sorokban lehet üres, ezért szűrt (csak a kitöltöttekre vonatkozó) index.
            e.HasIndex(a => a.IcalToken).IsUnique().HasFilter("[IcalToken] IS NOT NULL");
            // A takarító naptárának címe — ugyanaz a szűrt egyedi index logika.
            e.HasIndex(a => a.CleanerToken).IsUnique().HasFilter("[CleanerToken] IS NOT NULL");
            e.HasOne(a => a.Workspace)
                .WithMany()
                .HasForeignKey(a => a.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
            // Apartman (épület) törlésekor a szoba megmarad, csak leválik.
            // ClientSetNull a többszörös cascade útvonal miatt (mint a szabályoknál).
            e.HasOne(a => a.Property)
                .WithMany(p => p.Rooms)
                .HasForeignKey(a => a.PropertyId)
                .OnDelete(DeleteBehavior.ClientSetNull);
            // Szabály törlésekor az apartman megmarad, csak a hozzárendelés ürül.
            // ClientSetNull (DB-ben NO ACTION): SQL Server nem enged többszörös cascade
            // útvonalat a Partners felől — a hozzárendelést a törlő kód üríti ki.
            e.HasOne(a => a.PriceRule)
                .WithMany()
                .HasForeignKey(a => a.PriceRuleId)
                .OnDelete(DeleteBehavior.ClientSetNull);
            e.HasOne(a => a.AvailabilityRule)
                .WithMany()
                .HasForeignKey(a => a.AvailabilityRuleId)
                .OnDelete(DeleteBehavior.ClientSetNull);
            e.Property(a => a.SizeSqm).HasPrecision(8, 2);
            e.Property(a => a.MealOptions).HasConversion<int>();
            e.Property(a => a.Conditions).HasConversion<int>();
            e.Ignore(a => a.MaxGuests);
        });

        b.Entity<ApartmentPhoto>(e =>
        {
            e.HasOne(p => p.Apartment)
                .WithMany(a => a.Photos)
                .HasForeignKey(p => p.ApartmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ApartmentBed>(e =>
        {
            e.HasOne(x => x.Apartment)
                .WithMany(a => a.Beds)
                .HasForeignKey(x => x.ApartmentId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.BedType)
                .WithMany()
                .HasForeignKey(x => x.BedTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<ApartmentSpace>(e =>
        {
            e.HasIndex(x => new { x.ApartmentId, x.SortOrder });
            e.Property(x => x.Type).HasConversion<int>();
            e.Property(x => x.AreaSqm).HasPrecision(8, 2);
            e.Ignore(x => x.EffectiveCapacity);
            e.HasOne(x => x.Apartment)
                .WithMany(a => a.Spaces)
                .HasForeignKey(x => x.ApartmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ApartmentSpacePhoto>(e =>
        {
            e.HasIndex(x => x.ApartmentSpaceId);
            e.HasOne(x => x.ApartmentSpace)
                .WithMany(s => s.Photos)
                .HasForeignKey(x => x.ApartmentSpaceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ApartmentSpaceBed>(e =>
        {
            e.HasOne(x => x.ApartmentSpace)
                .WithMany(s => s.Beds)
                .HasForeignKey(x => x.ApartmentSpaceId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.BedType)
                .WithMany()
                .HasForeignKey(x => x.BedTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<BedType>(e =>
        {
            e.HasIndex(x => x.WorkspaceId);
            // Globális ágytípusok — az oldal ezekkel indul, a munkaterület sajátokat is felvehet.
            e.HasData(
                new BedType { Id = 1, Name = "Franciaágy", Capacity = 2 },
                new BedType { Id = 2, Name = "Egyszemélyes ágy", Capacity = 1 },
                new BedType { Id = 3, Name = "Emeletes ágy", Capacity = 2 },
                new BedType { Id = 4, Name = "Kanapéágy", Capacity = 2 },
                new BedType { Id = 5, Name = "Pótágy", Capacity = 1 },
                new BedType { Id = 6, Name = "Babaágy", Capacity = 0 }
                // A további globális típusokat (Queen, King, kihúzható kanapé) a DataUpgrade
                // szúrja be név alapján — a fix Id ütközne a partnerek saját típusaival.
            );
        });

        b.Entity<RoomOffer>(e =>
        {
            e.HasIndex(x => x.ApartmentId);
            e.Property(x => x.Meals).HasConversion<int>();
            e.Property(x => x.MinimumRoomPricePerNight).HasPrecision(12, 2);
            e.Property(x => x.MinimumGuests).HasDefaultValue(1);
            e.Property(x => x.PriceMode).HasConversion<int>();
            e.Ignore(x => x.DisplayLabel);
            e.HasOne(x => x.Apartment)
                .WithMany(a => a.Offers)
                .HasForeignKey(x => x.ApartmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<RoomOfferRate>(e =>
        {
            e.HasIndex(x => x.RoomOfferId);
            e.Property(x => x.FixedPrice).HasPrecision(12, 2);
            e.Property(x => x.WeekdayPrice).HasPrecision(12, 2);
            e.Property(x => x.WeekendPrice).HasPrecision(12, 2);
            e.Property(x => x.HolidayPrice).HasPrecision(12, 2);
            e.HasOne(x => x.RoomOffer)
                .WithMany(o => o.Rates)
                .HasForeignKey(x => x.RoomOfferId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<RoomOfferOccupancyDiscount>(e =>
        {
            e.HasIndex(x => x.RoomOfferId);
            e.Property(x => x.DiscountPercent).HasPrecision(5, 2);
            e.HasOne(x => x.RoomOffer)
                .WithMany(o => o.OccupancyDiscounts)
                .HasForeignKey(x => x.RoomOfferId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ApartmentAmenity>(e =>
        {
            e.HasKey(x => new { x.ApartmentId, x.AmenityId });
            e.HasOne(x => x.Apartment)
                .WithMany(a => a.Amenities)
                .HasForeignKey(x => x.ApartmentId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Amenity)
                .WithMany()
                .HasForeignKey(x => x.AmenityId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Amenity>(e =>
        {
            e.Property(x => x.Scope).HasConversion<int>();
            e.Ignore(x => x.IsEvCharging);
            // Booking-szerű, kategorizált szolgáltatás-katalógus.
            // Scope: hol értelmezhető — a szálláshelyen (Property), a szobában (Room), vagy mindkettőn (Both).
            e.HasData(
                new Amenity { Id = 1, Name = "WiFi", Icon = "wifi", Category = "Általános", SortOrder = 1, Scope = AmenityScope.Both },
                new Amenity { Id = 2, Name = "Légkondicionáló", Icon = "❄️", Category = "Általános", SortOrder = 2, Scope = AmenityScope.Room },
                new Amenity { Id = 3, Name = "TV", Icon = "📺", Category = "Szórakozás", SortOrder = 3, Scope = AmenityScope.Room },
                new Amenity { Id = 4, Name = "Hűtő", Icon = "fridge", Category = "Konyha", SortOrder = 4, Scope = AmenityScope.Room },
                new Amenity { Id = 5, Name = "Mikrohullámú sütő", Icon = "♨️", Category = "Konyha", SortOrder = 5, Scope = AmenityScope.Room },
                new Amenity { Id = 6, Name = "Vasaló", Icon = "iron", Category = "Általános", SortOrder = 6, Scope = AmenityScope.Room },
                new Amenity { Id = 7, Name = "Mosógép", Icon = "🧺", Category = "Általános", SortOrder = 7 },
                new Amenity { Id = 8, Name = "Konyha", Icon = "🍳", Category = "Konyha", SortOrder = 8, Scope = AmenityScope.Both },
                new Amenity { Id = 9, Name = "Kávéfőző", Icon = "☕", Category = "Konyha", SortOrder = 9, Scope = AmenityScope.Room },
                new Amenity { Id = 10, Name = "Hajszárító", Icon = "hairdryer", Category = "Fürdőszoba", SortOrder = 10, Scope = AmenityScope.Room },
                new Amenity { Id = 11, Name = "Törölköző", Icon = "towel", Category = "Fürdőszoba", SortOrder = 11, Scope = AmenityScope.Room },
                new Amenity { Id = 12, Name = "Ágynemű", Icon = "🛏️", Category = "Általános", SortOrder = 12, Scope = AmenityScope.Room },
                new Amenity { Id = 13, Name = "Parkoló", Icon = "🅿️", Category = "Általános", SortOrder = 13 },
                new Amenity { Id = 14, Name = "Terasz", Icon = "🌅", Category = "Kültér", SortOrder = 14 },
                new Amenity { Id = 15, Name = "Kert", Icon = "🌳", Category = "Kültér", SortOrder = 15 },
                new Amenity { Id = 16, Name = "Grill", Icon = "🍖", Category = "Kültér", SortOrder = 16 },
                new Amenity { Id = 17, Name = "Medence", Icon = "🏊", Category = "Kültér", SortOrder = 17 },
                new Amenity { Id = 18, Name = "Szauna", Icon = "🧖", Category = "Kültér", SortOrder = 18 },
                new Amenity { Id = 19, Name = "Jakuzzi", Icon = "🛀", Category = "Kültér", SortOrder = 19 },
                new Amenity { Id = 20, Name = "Kandalló", Icon = "fireplace", Category = "Általános", SortOrder = 20, Scope = AmenityScope.Room },
                new Amenity { Id = 21, Name = "Háziállat engedélyezett", Icon = "🐾", Category = "Általános", SortOrder = 21 },
                new Amenity { Id = 22, Name = "Akadálymentes bejárat", Icon = "♿", Category = "Akadálymentesség", SortOrder = 22 },
                new Amenity { Id = 23, Name = "Nemdohányzó", Icon = "🚭", Category = "Általános", SortOrder = 23, Scope = AmenityScope.Both },
                new Amenity { Id = 24, Name = "Széf", Icon = "🔒", Category = "Általános", SortOrder = 24, Scope = AmenityScope.Room },
                new Amenity { Id = 25, Name = "Lift", Icon = "🛗", Category = "Általános", SortOrder = 25 },
                new Amenity { Id = 26, Name = "Fűtés", Icon = "🌡️", Category = "Általános", SortOrder = 26, Scope = AmenityScope.Room },
                new Amenity { Id = 27, Name = "Zuhany", Icon = "🚿", Category = "Fürdőszoba", SortOrder = 27, Scope = AmenityScope.Room },
                new Amenity { Id = 28, Name = "Kád", Icon = "🛁", Category = "Fürdőszoba", SortOrder = 28, Scope = AmenityScope.Room },
                new Amenity { Id = 29, Name = "Mosogatógép", Icon = "dishwasher", Category = "Konyha", SortOrder = 29, Scope = AmenityScope.Room },
                new Amenity { Id = 30, Name = "Vízforraló", Icon = "kettle", Category = "Konyha", SortOrder = 30, Scope = AmenityScope.Room },
                new Amenity { Id = 31, Name = "Tűzhely", Icon = "stove", Category = "Konyha", SortOrder = 31, Scope = AmenityScope.Room },
                new Amenity { Id = 32, Name = "Sütő", Icon = "oven", Category = "Konyha", SortOrder = 32, Scope = AmenityScope.Room },
                new Amenity { Id = 35, Name = "Etetőszék", Icon = "🪑", Category = "Gyermekek", SortOrder = 35 },
                new Amenity { Id = 36, Name = "Kiságy", Icon = "👶", Category = "Gyermekek", SortOrder = 36 },
                new Amenity { Id = 37, Name = "Játszótér", Icon = "🛝", Category = "Gyermekek", SortOrder = 37 },
                new Amenity { Id = 38, Name = "Akadálymentes lift", Icon = "♿", Category = "Akadálymentesség", SortOrder = 38 },
                new Amenity { Id = 39, Name = "Mozgássérült parkoló", Icon = "♿", Category = "Akadálymentesség", SortOrder = 39 }
            );
        });

        b.Entity<PriceRule>(e =>
        {
            e.HasIndex(x => x.WorkspaceId);
            e.HasOne(x => x.Workspace)
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<PriceRuleItem>(e =>
        {
            e.HasOne(x => x.PriceRule)
                .WithMany(r => r.Items)
                .HasForeignKey(x => x.PriceRuleId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.FixedPrice).HasPrecision(12, 2);
            e.Property(x => x.WeekdayPrice).HasPrecision(12, 2);
            e.Property(x => x.WeekendPrice).HasPrecision(12, 2);
            e.Property(x => x.HolidayPrice).HasPrecision(12, 2);
        });

        b.Entity<AvailabilityRule>(e =>
        {
            e.HasIndex(x => x.WorkspaceId);
            e.HasOne(x => x.Workspace)
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Booking>(e =>
        {
            e.Property(x => x.BookingNumber).HasMaxLength(6).IsUnicode(false);
            e.HasIndex(x => x.BookingNumber).IsUnique().HasFilter("[BookingNumber] IS NOT NULL");
            e.HasIndex(x => new { x.ApartmentId, x.StartDate });
            e.HasIndex(x => x.WorkspaceId);
            e.HasIndex(x => x.ReviewToken).IsUnique();
            e.Property(x => x.TotalPrice).HasPrecision(12, 2);
            e.Property(x => x.TouristTaxAmount).HasPrecision(12, 2);
            e.Property(x => x.PaidAmount).HasPrecision(12, 2);
            e.Property(x => x.RefundedAmount).HasPrecision(12, 2);
            e.Property(x => x.CancellationFee).HasPrecision(12, 2);
            e.Property(x => x.PaymentChoice).HasConversion<int>();
            e.Property(x => x.Conditions).HasConversion<int>();
            e.HasIndex(x => x.CancelToken).IsUnique();
            e.HasIndex(x => new { x.Status, x.HoldExpiresAtUtc });
            e.Property(x => x.Status).HasConversion<int>();
            e.Property(x => x.CleaningTiming).HasConversion<int>();
            e.Property(x => x.Source).HasConversion<int>();
            e.HasOne(x => x.Workspace)
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Apartment)
                .WithMany(a => a.Bookings)
                .HasForeignKey(x => x.ApartmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<RoomUnit>(e =>
        {
            e.HasIndex(x => new { x.ApartmentId, x.SortOrder });
            e.HasOne(x => x.Apartment)
                .WithMany(a => a.RoomUnits)
                .HasForeignKey(x => x.ApartmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<BookingRoomUnit>(e =>
        {
            e.HasKey(x => new { x.BookingId, x.RoomUnitId });
            e.HasIndex(x => x.RoomUnitId);
            e.HasOne(x => x.Booking)
                .WithMany(bk => bk.RoomUnits)
                .HasForeignKey(x => x.BookingId)
                .OnDelete(DeleteBehavior.Cascade);
            // ClientCascade (DB-ben NO ACTION): az Apartments felől a Bookings és a RoomUnits is
            // cascade-el, két útvonalat az SQL Server nem enged. Szoba/szobatípus törlése előtt a
            // hozzárendeléseket a kód takarítja (RoomUnits.DeleteAssignmentsAsync).
            e.HasOne(x => x.RoomUnit)
                .WithMany(r => r.Bookings)
                .HasForeignKey(x => x.RoomUnitId)
                .OnDelete(DeleteBehavior.ClientCascade);
        });

        b.Entity<BookingPayment>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(12, 2);
            e.Property(x => x.RefundedAmount).HasPrecision(12, 2);
            e.Property(x => x.Provider).HasConversion<int>();
            e.Property(x => x.Status).HasConversion<int>();
            e.Property(x => x.Currency).HasConversion<int>();
            e.HasIndex(x => x.ProviderSessionId);
            e.HasIndex(x => x.BookingGroupId);
            e.HasOne(x => x.Booking)
                .WithMany()
                .HasForeignKey(x => x.BookingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<CalendarBlock>(e =>
        {
            e.HasIndex(x => new { x.ApartmentId, x.StartDate });
            e.HasOne(x => x.Workspace)
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Apartment)
                .WithMany()
                .HasForeignKey(x => x.ApartmentId)
                .OnDelete(DeleteBehavior.Cascade);
            // Az iCal címhez tartozó importált zárolások a cím törlésével együtt tűnnek el.
            // ClientSetNull (DB-ben NO ACTION): a CalendarBlocks már cascade-el az Apartments
            // felől, két cascade útvonalat pedig az SQL Server nem enged — a takarítást a
            // törlő kód (IcalService) végzi.
            e.HasOne(x => x.IcalFeed)
                .WithMany(f => f.Blocks)
                .HasForeignKey(x => x.IcalFeedId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        b.Entity<IcalFeed>(e =>
        {
            e.HasIndex(x => x.ApartmentId);
            e.HasIndex(x => x.WorkspaceId);
            e.Property(x => x.Channel).HasConversion<int>();
            e.Property(x => x.LastStatus).HasConversion<int>();
            e.HasOne(x => x.Workspace)
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Apartment)
                .WithMany(a => a.IcalFeeds)
                .HasForeignKey(x => x.ApartmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<DayPrice>(e =>
        {
            // Apartmanonként naponta legfeljebb egy egyedi ár.
            e.HasIndex(x => new { x.ApartmentId, x.Date }).IsUnique();
            e.Property(x => x.Price).HasPrecision(12, 2);
            e.HasOne(x => x.Workspace)
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Apartment)
                .WithMany()
                .HasForeignKey(x => x.ApartmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<EmailTemplate>(e =>
        {
            // Munkaterületenként típusonként egy sablon.
            e.HasIndex(x => new { x.WorkspaceId, x.Type }).IsUnique();
            e.Property(x => x.Type).HasConversion<int>();
            e.HasOne(x => x.Workspace)
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ReviewCriterion>(e =>
        {
            e.HasIndex(x => x.WorkspaceId);
            e.HasOne(x => x.Workspace)
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Review>(e =>
        {
            e.HasIndex(x => x.WorkspaceId);
            e.HasIndex(x => x.PropertyId);
            e.HasIndex(x => x.ApartmentId);
            // Egy foglaláshoz legfeljebb egy értékelés — a null-okat a SQL Server nem
            // ütközteti, tehát a foglalás nélküli (régi) sorok is elférnek mellette.
            e.HasIndex(x => x.BookingId).IsUnique();
            e.HasOne(x => x.Workspace)
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Property)
                .WithMany()
                .HasForeignKey(x => x.PropertyId)
                .OnDelete(DeleteBehavior.ClientSetNull);
            e.HasOne(x => x.Apartment)
                .WithMany()
                .HasForeignKey(x => x.ApartmentId)
                .OnDelete(DeleteBehavior.ClientSetNull);
            e.HasOne(x => x.Booking)
                .WithMany()
                .HasForeignKey(x => x.BookingId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        b.Entity<ReviewScore>(e =>
        {
            e.HasOne(x => x.Review)
                .WithMany(r => r.Scores)
                .HasForeignKey(x => x.ReviewId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Criterion)
                .WithMany()
                .HasForeignKey(x => x.CriterionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<SubscriptionPlan>(e =>
        {
            e.Property(x => x.CommissionPercent).HasPrecision(5, 2);
            e.HasData(
                new SubscriptionPlan
                {
                    Id = 1, Name = "Alap csomag", MonthlyFee = 0, CommissionPercent = 3, Kind = PlanKind.Free,
                    SortOrder = 1, Description = "Ingyenes, korlátlan ideig — a foglalások árbevételéből 3% jutalékkal."
                },
                new SubscriptionPlan
                {
                    Id = 2, Name = "Prémium csomag", MonthlyFee = 9990, CommissionPercent = 1.5m, Kind = PlanKind.Paid,
                    SortOrder = 2, Description = "Alacsonyabb, 1,5%-os jutalék — havidíj bankkártyás előfizetéssel."
                },
                new SubscriptionPlan
                {
                    Id = 3, Name = "Egyedi ajánlat", MonthlyFee = 0, CommissionPercent = 0, Kind = PlanKind.Custom,
                    SortOrder = 3, Description = "Nagyobb szálláshelyeknek, egyedi igényekre — kérj személyre szabott ajánlatot."
                }
            );
        });

        b.Entity<Subscription>(e =>
        {
            e.HasIndex(x => x.PartnerId);
            e.HasIndex(x => x.StripeSubscriptionId);
            e.Property(x => x.Cycle).HasConversion<int>();
            e.Property(x => x.Provider).HasConversion<int>();
            e.Property(x => x.Status).HasConversion<int>();
            e.HasOne(x => x.Partner)
                .WithMany()
                .HasForeignKey(x => x.PartnerId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Plan)
                .WithMany()
                .HasForeignKey(x => x.PlanId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Translation>(e =>
        {
            // Egy kulcs nyelvenként pontosan egyszer szerepelhet.
            e.HasIndex(x => new { x.Key, x.Lang }).IsUnique();
            e.HasIndex(x => x.Lang);
        });

        b.Entity<QuoteRequest>(e =>
        {
            e.HasIndex(x => x.PartnerId);
            e.HasOne(x => x.Partner)
                .WithMany()
                .HasForeignKey(x => x.PartnerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<SentEmail>(e =>
        {
            e.HasIndex(x => x.CreatedAtUtc);
            e.Property(x => x.Status).HasConversion<int>();
        });

        b.Entity<ChatConversation>(e =>
        {
            // Az előzmény-lista partnerenként, utolsó üzenet szerint csökkenő sorrendben kell.
            e.HasIndex(x => new { x.PartnerId, x.UpdatedAtUtc });
            e.HasOne(x => x.Partner)
                .WithMany()
                .HasForeignKey(x => x.PartnerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ChatMessage>(e =>
        {
            e.HasIndex(x => new { x.ConversationId, x.Id });
            // A napi limit ezen az indexen számol (partnerenként a mai user-üzenetek).
            e.HasIndex(x => x.CreatedAtUtc);
            e.Property(x => x.Role).HasConversion<int>();
            e.HasOne(x => x.Conversation)
                .WithMany(c => c.Messages)
                .HasForeignKey(x => x.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<AiEmailGeneration>(e =>
        {
            // A napi keret partnerenként a mai generálásokat számolja.
            e.HasIndex(x => new { x.PartnerId, x.CreatedAtUtc });
            e.Property(x => x.Type).HasConversion<int>();
            e.HasOne(x => x.Partner)
                .WithMany()
                .HasForeignKey(x => x.PartnerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<PageView>(e =>
        {
            e.HasIndex(x => x.TimestampUtc);
            e.HasIndex(x => x.PartnerId);
            e.HasIndex(x => x.VisitorId);
            e.HasIndex(x => x.TargetPartnerId);
            e.Property(x => x.VisitorKind).HasConversion<int>();
            e.Property(x => x.Kind).HasConversion<int>();
        });

        base.OnModelCreating(b);
    }

    // ---------- Foglalási azonosító kiosztása mentéskor ----------
    // Minden új foglalás (bármelyik kódútról jön) mentés előtt megkapja a 6 jegyű egyedi
    // azonosítóját (BookingNumber) — így egyetlen létrehozási hely sem felejtheti el.

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        AssignBookingNumbersAsync(CancellationToken.None).GetAwaiter().GetResult();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        await AssignBookingNumbersAsync(cancellationToken);
        return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private async Task AssignBookingNumbersAsync(CancellationToken ct)
    {
        var pending = ChangeTracker.Entries<Booking>()
            .Where(e => e.State == EntityState.Added && string.IsNullOrEmpty(e.Entity.BookingNumber))
            .Select(e => e.Entity)
            .ToList();
        if (pending.Count > 0) await foglalas.Services.BookingNumbers.AssignAsync(this, pending, ct);
    }
}
