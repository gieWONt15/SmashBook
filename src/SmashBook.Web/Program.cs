using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SmashBook.Web.Data;
using SmashBook.Web.Infrastructure;
using SmashBook.Web.Models;
using SmashBook.Web.Services;
using SmashBook.Web.Services.Email;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Baza danych: EF Core + SQLite (plik w App_Data, tworzony automatycznie)
// ---------------------------------------------------------------------------
var connectionString = ResolveSqliteConnectionString(
    builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=App_Data/smashbook.db",
    builder.Environment.ContentRootPath);

builder.Services.AddDbContext<AppDbContext>(options => options
    .UseSqlite(connectionString)
    .ConfigureWarnings(warnings => warnings.Log(RelationalEventId.PendingModelChangesWarning)));

// ---------------------------------------------------------------------------
// ASP.NET Core Identity: konta, hasła, role Admin/User
// ---------------------------------------------------------------------------
builder.Services
    .AddIdentity<AppUser, IdentityRole>(options =>
    {
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version1;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddErrorDescriber<PolishIdentityErrorDescriber>()
    .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "SmashBook.Auth";
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
    // Endpointy /api zwracają 401/403 zamiast przekierowania na stronę logowania.
    options.Events.OnRedirectToLogin = context => RedirectOrStatusCode(context, StatusCodes.Status401Unauthorized);
    options.Events.OnRedirectToAccessDenied = context => RedirectOrStatusCode(context, StatusCodes.Status403Forbidden);
});

// ---------------------------------------------------------------------------
// MVC: kontrolery + widoki Razor, polskie komunikaty wiązania modelu
// ---------------------------------------------------------------------------
builder.Services.AddControllersWithViews(options =>
{
    options.ModelBinderProviders.Insert(0, new InvariantDecimalModelBinderProvider());

    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "To pole jest wymagane.");
    messages.SetMissingBindRequiredValueAccessor(field => $"Brak wartości pola {field}.");
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"Wartość „{value}” jest nieprawidłowa dla pola {field}.");
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Wartość „{value}” jest nieprawidłowa.");
    messages.SetUnknownValueIsInvalidAccessor(field => $"Podana wartość pola {field} jest nieprawidłowa.");
    messages.SetValueIsInvalidAccessor(value => $"Wartość „{value}” jest nieprawidłowa.");
    messages.SetValueMustBeANumberAccessor(field => $"Pole {field} musi być liczbą.");
});

var polish = new CultureInfo("pl-PL");
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture(polish);
    options.SupportedCultures = new List<CultureInfo> { polish };
    options.SupportedUICultures = new List<CultureInfo> { polish };
});

// ---------------------------------------------------------------------------
// Warstwa usług (logika biznesowa) i powiadomienia e-mail
// ---------------------------------------------------------------------------
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<IReservationService, ReservationService>();
builder.Services.AddScoped<ITimeSlotService, TimeSlotService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IReservationNotifier, ReservationNotifier>();

builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.SectionName));
if (string.Equals(builder.Configuration[$"{EmailOptions.SectionName}:Provider"], "Smtp", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<IEmailService, SmtpEmailService>();
}
else
{
    builder.Services.AddScoped<IEmailService, FileEmailService>();
}

builder.Services.AddHealthChecks();

var app = builder.Build();

// ---------------------------------------------------------------------------
// Potok HTTP
// ---------------------------------------------------------------------------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/HttpStatus", "?code={0}");
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRequestLocalization();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// ---------------------------------------------------------------------------
// Routing: API (atrybuty), panel admina (Area), przyjazne adresy, trasa domyślna
// ---------------------------------------------------------------------------
app.MapHealthChecks("/health");
app.MapControllers();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "booking",
    pattern: "rezerwuj/{serviceId:int?}",
    defaults: new { controller = "Reservations", action = "Create" });

app.MapControllerRoute(
    name: "service-details",
    pattern: "uslugi/{id:int}",
    defaults: new { controller = "Services", action = "Details" });

app.MapControllerRoute(
    name: "services",
    pattern: "uslugi",
    defaults: new { controller = "Services", action = "Index" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Migracje + seed (role, konto administratora, dane demonstracyjne)
await using (var scope = app.Services.CreateAsyncScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

app.Run();

static string ResolveSqliteConnectionString(string connectionString, string contentRoot)
{
    var sqlite = new SqliteConnectionStringBuilder(connectionString);
    if (!string.IsNullOrWhiteSpace(sqlite.DataSource)
        && sqlite.DataSource != ":memory:"
        && !Path.IsPathRooted(sqlite.DataSource))
    {
        sqlite.DataSource = Path.Combine(contentRoot, sqlite.DataSource);
    }

    var directory = Path.GetDirectoryName(sqlite.DataSource);
    if (!string.IsNullOrEmpty(directory))
    {
        Directory.CreateDirectory(directory);
    }

    return sqlite.ToString();
}

static Task RedirectOrStatusCode(RedirectContext<CookieAuthenticationOptions> context, int statusCode)
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.StatusCode = statusCode;
        return Task.CompletedTask;
    }

    context.Response.Redirect(context.RedirectUri);
    return Task.CompletedTask;
}
