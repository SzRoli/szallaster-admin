using foglalas.Data;
using foglalas.Middleware;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Stripe;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = 200 * 1024 * 1024);

// --- Adatbázis (SQL Server, connection string az appsettings.json-ból) ---
// Ez a projekt (szallaster_admin) birtokolja a sémát: ő futtatja a migrációkat induláskor.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// --- Naplózás + segéd-szolgáltatások ---
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IActivityLogger, ActivityLogger>();
builder.Services.AddScoped<BookingEngine>();
builder.Services.AddScoped<RoomAssignmentService>();
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<CleaningService>();
builder.Services.AddScoped<BookingMailer>();
builder.Services.AddScoped<StripeConnectService>();
builder.Services.AddScoped<PhotoStorage>();
builder.Services.AddSingleton<PageHtmlBuilder>();
builder.Services.AddScoped<SiteContentService>();
builder.Services.AddScoped<CurrentWorkspaceService>();
builder.Services.AddScoped<foglalas.Services.SubscriptionService>();
builder.Services.AddScoped<SubscriptionChangeService>();
builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection("Admin"));
builder.Services.Configure<AppOptions>(builder.Configuration.GetSection("App"));
builder.Services.Configure<StripeOptions>(builder.Configuration.GetSection("Stripe"));
builder.Services.Configure<GoogleOptions>(builder.Configuration.GetSection("Google"));

// --- AI súgó (beépített chat, OpenAI) ---
// A kézikönyv egyszer olvasódik be (singleton), a lekérdező és az asszisztens kérésenként él,
// mert a DbContexthez kötődnek. Az OpenAI-hívás saját HttpClient-et kap, hosszabb időkorláttal.
builder.Services.Configure<foglalas.Services.Ai.AiOptions>(builder.Configuration.GetSection("OpenAI"));
builder.Services.AddSingleton<foglalas.Services.Ai.AiKnowledgeBase>();
builder.Services.AddScoped<foglalas.Services.Ai.AiQueryRunner>();
builder.Services.AddScoped<foglalas.Services.Ai.AiAssistantService>();
builder.Services.AddScoped<foglalas.Services.Ai.AiEmailTemplateService>();
builder.Services.AddScoped<foglalas.Services.Ai.AiPageEditService>();
builder.Services.AddHttpClient<foglalas.Services.Ai.OpenAiClient>(c => c.Timeout = TimeSpan.FromSeconds(90));

// Időszakosan kiküldi az értékelés-kérő emaileket a lezárult, jóváhagyott foglalásokra.
builder.Services.AddHostedService<ReviewRequestJob>();

// A takarítási emlékeztetőket küldi ki a takarítás kezdete előtt (naptár-szabályonként állítható).
builder.Services.AddHostedService<CleanerNotifyJob>();

// --- Csatorna-szinkron iCal-lal (Booking.com, Szállás.hu, Airbnb...) ---
// A letöltés idegen szervertől jön, ezért kap saját, rövid időkorlátos HttpClient-et:
// egy lassú csatorna ne akassza meg a 12 percenkénti kört.
builder.Services.AddHttpClient<foglalas.Services.Ical.IcalService>(c => c.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHostedService<foglalas.Services.Ical.IcalSyncJob>();

// Jelszó-hash: a Microsoft beépített PBKDF2 alapú hashelője (nem tárolunk nyílt jelszót).
builder.Services.AddSingleton<IPasswordHasher<Partner>, PasswordHasher<Partner>>();

// --- Hitelesítés: cookie alapú, csak regisztrált partner (vagy Admin szerepkör) léphet be ---
var authBuilder = builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });

// --- Bejelentkezés Google-fiókkal (opcionális) ---
// Csak akkor regisztráljuk a sémát, ha van kliens-azonosító ÉS titok: hiányzó adatokkal a
// handler indításkor kivételt dobna, így viszont a rendszer nélküle is elindul, a gomb pedig
// meg sem jelenik. A beállítások helye: Google:ClientId / Google:ClientSecret.
var googleAuth = builder.Configuration.GetSection("Google").Get<foglalas.Services.GoogleOptions>()
                 ?? new foglalas.Services.GoogleOptions();
if (googleAuth.GoogleLoginEnabled)
{
    // Külön, rövid életű "External" cookie fogadja a Google-tól visszakapott identitást.
    // Erre azért van szükség, mert a fő cookie-nkba a SAJÁT partner-igényeinket írjuk
    // (partner Id, szerepkör) — a nyers Google-principal oda nem kerülhet be.
    authBuilder.AddCookie(AuthSchemes.External, o =>
    {
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.ExpireTimeSpan = TimeSpan.FromMinutes(10);
    });

    authBuilder.AddGoogle(o =>
    {
        o.ClientId = googleAuth.ClientId;
        o.ClientSecret = googleAuth.ClientSecret;
        o.SignInScheme = AuthSchemes.External;
        // Ezt az útvonalat kell felvenni a Google Cloud Console-ban engedélyezett
        // átirányítási URI-ként: https://admin.szallaster.hu/signin-google
        o.CallbackPath = "/signin-google";
        // A Google alapból nem képezi le, hogy megerősített-e az email cím; enélkül nem
        // tudnánk ellenőrizni, mielőtt egy meglévő fiókhoz kötjük.
        o.ClaimActions.MapJsonKey(foglalas.Services.AuthSchemes.EmailVerifiedClaim, "email_verified");
        o.SaveTokens = false;
    });
}

// AJAX mentéshez a token fejlécből is olvasható legyen.
builder.Services.AddAntiforgery(o => o.HeaderName = "RequestVerificationToken");

var app = builder.Build();

// Stripe SDK globális API-kulcs (üresen is elindul — a Stripe-hoz kötött funkciók akkor jelzik hibával).
StripeConfiguration.ApiKey = builder.Configuration["Stripe:SecretKey"];

// Adatbázis-séma alkalmazása induláskor (migrációk) + egyszeri adat-átalakítások.
// Ez a projekt birtokolja a sémát — a publikus (foglalas) projekt nem futtat migrációt.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    await DataUpgrade.RunAsync(db);

    // Ez egy induláskor futó, opcionális kényelmi lépés (Stripe-katalógus szinkron) — ha a Stripe
    // API bármiért nem elérhető (hálózati hiba, proxy, átmeneti Stripe-kiesés), az NE dönthesse le
    // az egész alkalmazást; a Stripe-hoz kötött funkciók enélkül is jeleznek majd hibával, ha
    // valóban szükség lenne rájuk.
    try
    {
        var stripeOptions = scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<StripeOptions>>().Value;
        await StripeCatalogSync.EnsureAsync(db, stripeOptions);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"StripeCatalogSync: kihagyva, hiba történt: {ex.Message}");
    }
}

// Az oldalszerkesztő korábban a saját (admin) wwwroot/uploads mappájába mentette a képeket a
// publikus (foglalas) projekttel közös uploads mappa helyett — a korábban feltöltött fájlokat
// egyszer át kell másolni oda, különben a régen mentett oldalak törött képekkel jelennek meg.
LegacyUploadsMigration.Run(app.Environment, builder.Configuration);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Saját statikus fájlok (admin.css, editor.js stb.).
app.UseStaticFiles();

// A partnerek által feltöltött fájlok (szállás fotók stb.) egy, a publikus (foglalas)
// projekttel KÖZÖS fizikai mappában élnek (Uploads:RootPath), hogy mindkét app ugyanazt
// a tartalmat lássa fájlduplikálás nélkül. Lásd appsettings.json "Uploads" szekció.
var uploadsRoot = builder.Configuration["Uploads:RootPath"];
if (!string.IsNullOrWhiteSpace(uploadsRoot) && Directory.Exists(uploadsRoot))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(uploadsRoot),
        RequestPath = "/uploads"
    });
}

app.UseRouting();

// Minden kezeletlen hiba a DB naplóba kerül (routing után, hogy legyen útvonal-infó).
app.UseMiddleware<ExceptionLoggingMiddleware>();

app.UseMiddleware<PageViewTrackingMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

// Lejárt próbaidő + nincs aktív előfizetés esetén a csomagválasztóra tereli a partnert.
app.UseMiddleware<SubscriptionGateMiddleware>();

app.MapStaticAssets();

// --- Publikus (bejelentkezés előtti, keresőnek szánt) oldalak ---
// Beszédes, magyar URL-en élnek (/funkciok, /arak), mert a Google a URL-ben szereplő
// kulcsszót is figyelembe veszi. A gyökér is ide megy: belépve a HomeController átirányít
// a vezérlőpultra, kijelentkezve (így a Googlebotnak is) a marketing kezdőlapot adja.
// Ezeknek a konvencionális útvonalak ELŐTT kell állniuk, különben a {controller}/{action}
// minta nyelné le őket. A lista forrása a Services/PublicPages.
// A foglalható egységek iCal exportja: ezt a címet másolja be a partner a csatornák
// extranetjébe, és a Booking.com / Szállás.hu SZERVERE kéri le — bejelentkezés nélkül,
// a titkos tokennel. Rövid, beszédes cím kell, ezért saját útvonalon él.
app.MapControllerRoute(name: "ical-export", pattern: "ical/{token}.ics",
    defaults: new { controller = "Ical", action = "Export" });

// A TAKARÍTÓ naptára: a partner ezt a rövid, tokenes címet küldi tovább a takarítójának.
// Bejelentkezés nélkül nyílik (a takarítónak nincs és ne is legyen fiókja nálunk), és
// csak a takarítási időpontokat mutatja — vendégadatot nem.
app.MapControllerRoute(name: "cleaning-board", pattern: "takaritas/{token}",
    defaults: new { controller = "Cleaning", action = "Board" });

app.MapControllerRoute(name: "public-home", pattern: "", defaults: new { controller = "Home", action = "Index" });
app.MapControllerRoute(name: "public-funkciok", pattern: "funkciok", defaults: new { controller = "Home", action = "Funkciok" });
app.MapControllerRoute(name: "public-arak", pattern: "arak", defaults: new { controller = "Home", action = "Arak" });
// Hirdetési landing oldal: a fizetett forgalom ide érkezik (noindex, nincs a PublicPages-ben).
app.MapControllerRoute(name: "public-foglalasi-oldal", pattern: "foglalasi-oldal", defaults: new { controller = "Home", action = "FoglalasiOldal" });

// A controllernek SZÁNDÉKOSAN nincs alapértelmezése. Ha lenne (pl. controller=Dashboard),
// akkor a RedirectToAction("Index", "Dashboard") URL-generálásakor a controller és az action
// is egyezne a route alapértelmezéseivel, az URL-építő mindkét szegmenst elhagyná, és "/"-t
// adna vissza /Dashboard helyett. A "/" viszont a fenti public-home route-on a marketing
// kezdőlapra megy, ami bejelentkezve visszairányít a Dashboardra — végtelen átirányítási
// hurok minden belépés után (ERR_TOO_MANY_REDIRECTS).
app.MapControllerRoute(
        name: "default",
        pattern: "{controller}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
