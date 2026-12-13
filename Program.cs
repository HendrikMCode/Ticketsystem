using System.Diagnostics;
using System.Globalization;
using Microsoft.AspNetCore.DataProtection;
using Schreibtisch.Kern;
using Schreibtisch.Kern.Modul;
using Schreibtisch.Module.Arbeitszeit;
using Schreibtisch.Module.Snippets;
using Schreibtisch.Module.Tickets;

var kultur = new CultureInfo("de-DE");
CultureInfo.DefaultThreadCurrentCulture = kultur;
CultureInfo.DefaultThreadCurrentUICulture = kultur;

var builder = WebApplication.CreateBuilder(args);

// ── Daten: eine SQLite-Datei je Modul im Ordner "Daten" neben der App ──
var datenOrdner = Path.Combine(builder.Environment.ContentRootPath, "Daten");
Directory.CreateDirectory(datenOrdner);
builder.Services.AddSingleton(new AppPfade(datenOrdner));

// Schlüssel für Formulare/Sitzungen dauerhaft speichern (wichtig im Docker-Container,
// sonst sind nach jedem Neustart offene Browser-Tabs ungültig)
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(datenOrdner, "Schluessel")));

// ── Module (abschaltbar über "Module:<Name>:Aktiv") ────────────────────
builder.Services.AddModul<TicketsModul>(builder.Configuration);
builder.Services.AddModul<ArbeitszeitModul>(builder.Configuration);
builder.Services.AddModul<SnippetsModul>(builder.Configuration);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    // Snippets schicken ihren ganzen Inhalt bei Eingaben an den Server (Standard wären nur 32 KB)
    .AddHubOptions(o => o.MaximumReceiveMessageSize = 2 * 1024 * 1024);

var app = builder.Build();
var registry = app.Services.GetRequiredService<ModulRegistry>();

// Datenbanken beim Start anlegen bzw. aktualisieren
foreach (var modul in registry.Module)
    await modul.InitialisiereAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

// Alte Ticket-Adressen (Lesezeichen) leiten auf die neuen um, die Filter bleiben erhalten
app.Use(async (context, next) =>
{
    if (registry.IstAktiv("Tickets") && HttpMethods.IsGet(context.Request.Method)
        && AlteAdressen.Ziel(context.Request.Path.Value, context.Request.Query.Keys) is { } ziel)
    {
        context.Response.Redirect(ziel + context.Request.QueryString);
        return;
    }
    await next();
});

app.UseAntiforgery();

foreach (var modul in registry.Module)
    modul.MappeEndpunkte(app);

app.MapStaticAssets();
app.MapRazorComponents<Schreibtisch.Kern.App>()
    .AddInteractiveServerRenderMode();

// Browser automatisch öffnen (abschaltbar in appsettings.json: "BrowserOeffnen": false)
if (app.Configuration.GetValue("BrowserOeffnen", true))
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        var url = app.Urls.FirstOrDefault() ?? "http://localhost:5080";
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch { /* kein Browser verfügbar – egal */ }
        Console.WriteLine($"\n  Schreibtisch läuft auf {url}  (Beenden mit Strg+C)\n  Daten: {datenOrdner}\n");
    });
}

app.Run();
