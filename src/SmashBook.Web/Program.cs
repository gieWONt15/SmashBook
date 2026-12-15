using System.Globalization;
using Microsoft.AspNetCore.Localization;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// MVC: kontrolery + widoki Razor, polskie komunikaty wiązania modelu
// ---------------------------------------------------------------------------
builder.Services.AddControllersWithViews(options =>
{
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
app.UseAuthorization();

// ---------------------------------------------------------------------------
// Routing: API (atrybuty), panel admina (Area), przyjazne adresy, trasa domyślna
// ---------------------------------------------------------------------------

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

