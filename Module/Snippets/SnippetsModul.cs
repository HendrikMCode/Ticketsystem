using System.Text;
using Microsoft.EntityFrameworkCore;
using Schreibtisch.Kern;
using Schreibtisch.Kern.Daten;
using Schreibtisch.Kern.Modul;
using Schreibtisch.Module.Snippets.Data;
using Schreibtisch.Module.Snippets.Komponenten;
using Schreibtisch.Module.Snippets.Models;
using Schreibtisch.Module.Snippets.Services;

namespace Schreibtisch.Module.Snippets;

public class SnippetsModul : IModul
{
    public string Id => "Snippets";
    public string Name => "Snippets";
    public string Symbol => "data_object";
    public string Basisroute => "/snippets";
    public int Reihenfolge => 3;
    public Type? StartKachel => typeof(SnippetKachel);

    public IReadOnlyList<NavigationsEintrag> Navigation =>
    [
        new("Alle Snippets", "data_object", "/snippets", true),
        new("Favoriten", "star", "/snippets?fav=true"),
        new("Einstellungen", "tune", "/snippets/einstellungen"),
    ];

    public string? SuchePlatzhalter => "Snippets durchsuchen …";
    public bool SucheAufSeite(string pfad) => pfad == "snippets";
    public string SuchZiel(string? suche) => suche is null ? "snippets" : "snippets?q=" + Uri.EscapeDataString(suche);

    public void RegistriereDienste(IServiceCollection dienste, IConfiguration konfig)
    {
        dienste.AddDbContextFactory<SnippetsDbContext>((sp, o) =>
            o.UseSqlite($"Data Source={sp.GetRequiredService<AppPfade>().Datei("snippets.db")}"));
        dienste.AddSingleton<SnippetService>();
        dienste.AddSingleton<SnippetEinstellungsService>();
        dienste.AddScoped<Entwurf>();
    }

    public async Task InitialisiereAsync(IServiceProvider dienste)
    {
        var factory = dienste.GetRequiredService<IDbContextFactory<SnippetsDbContext>>();
        await using var db = await factory.CreateDbContextAsync();
        DatenbankHilfe.Aktualisieren(db, dienste.GetRequiredService<AppPfade>().Daten, "snippets",
            dienste.GetRequiredService<ILogger<SnippetsModul>>());

        if (!await db.Sprachen.AnyAsync())
        {
            db.Sprachen.AddRange(Standardwerte.Sprachen());
            await db.SaveChangesAsync();
        }
        if (!await db.Einstellungen.AnyAsync())
        {
            var text = await db.Sprachen.AsNoTracking().OrderBy(s => s.Sortierung).FirstAsync();
            var optionen = new Optionen { StandardSpracheId = text.Id };
            db.Einstellungen.AddRange(optionen.Schreiben().Select(x => new Einstellung { Schluessel = x.Key, Wert = x.Value }));
            await db.SaveChangesAsync();
        }
    }

    public void MappeEndpunkte(IEndpointRouteBuilder app) =>
        app.MapGet("/api/snippets/export", async (HttpRequest request, SnippetService service) =>
        {
            var q = request.Query;
            var filter = new SnippetFilter(q["q"], Zahl(q["sammlung"]), Zahl(q["sprache"]),
                q["tag"].OfType<string>().ToList(), q["fav"] == "true");
            var bestand = await service.BestandAsync();
            var auswahl = SnippetSuche.Anwenden(bestand.Snippets, filter, SnippetSortierung.Titel);
            var datei = SnippetService.Exportieren(bestand, auswahl);
            return Results.File(Encoding.UTF8.GetBytes(SnippetTransfer.Schreiben(datei)), "application/json",
                $"snippets_{DateTime.Now:yyyy-MM-dd}.json");

            static int? Zahl(string? s) => int.TryParse(s, out var i) ? i : null;
        });
}

/// <summary>Inhalt aus der Zwischenablage, den die Bearbeiten-Seite beim nächsten Öffnen übernimmt.</summary>
public class Entwurf
{
    public string? Inhalt { get; set; }
}
