using System.Text;
using Microsoft.EntityFrameworkCore;
using Schreibtisch.Kern;
using Schreibtisch.Kern.Daten;
using Schreibtisch.Kern.Modul;
using Schreibtisch.Module.Arbeitszeit.Data;
using Schreibtisch.Module.Arbeitszeit.Komponenten;
using Schreibtisch.Module.Arbeitszeit.Models;
using Schreibtisch.Module.Arbeitszeit.Services;

namespace Schreibtisch.Module.Arbeitszeit;

public class ArbeitszeitModul : IModul
{
    public string Id => "Arbeitszeit";
    public string Name => "Arbeitszeit";
    public string Symbol => "schedule";
    public string Basisroute => "/arbeitszeit";
    public int Reihenfolge => 2;
    public Type? StartKachel => typeof(ArbeitszeitKachel);
    public Type? SeitenleistenWidget => typeof(ArbeitszeitWidget);

    public IReadOnlyList<NavigationsEintrag> Navigation =>
    [
        new("Heute", "today", "/arbeitszeit", true),
        new("Woche", "calendar_view_week", "/arbeitszeit/woche"),
        new("Auswertung", "bar_chart", "/arbeitszeit/auswertung"),
        new("Abwesenheiten", "beach_access", "/arbeitszeit/abwesenheiten"),
        new("Überstundenkonto", "account_balance_wallet", "/arbeitszeit/konto"),
        new("Einstellungen", "tune", "/arbeitszeit/einstellungen"),
    ];

    public void RegistriereDienste(IServiceCollection dienste, IConfiguration konfig)
    {
        dienste.AddDbContextFactory<ArbeitszeitDbContext>((sp, o) =>
            o.UseSqlite($"Data Source={sp.GetRequiredService<AppPfade>().Datei("arbeitszeit.db")}"));
        dienste.AddSingleton<ZeiterfassungService>();
        dienste.AddSingleton<EinstellungsService>();
    }

    public async Task InitialisiereAsync(IServiceProvider dienste)
    {
        var factory = dienste.GetRequiredService<IDbContextFactory<ArbeitszeitDbContext>>();
        await using var db = await factory.CreateDbContextAsync();
        DatenbankHilfe.Aktualisieren(db, dienste.GetRequiredService<AppPfade>().Daten, "arbeitszeit",
            dienste.GetRequiredService<ILogger<ArbeitszeitModul>>());

        var verbindung = db.Database.GetDbConnection();
        verbindung.Open();
        DatenbankHilfe.Ausfuehren(verbindung,
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_Zeiteintraege_Offen" ON "Zeiteintraege" (("Ende" IS NULL)) WHERE "Ende" IS NULL""");
        verbindung.Close();

        // Standardwerte beim ersten Start
        if (!await db.Orte.AnyAsync()) db.Orte.AddRange(Standardwerte.Orte());
        if (!await db.Abwesenheitsarten.AnyAsync()) db.Abwesenheitsarten.AddRange(Standardwerte.Arten());
        if (!await db.ZeitEinstellungen.AnyAsync()) db.ZeitEinstellungen.Add(Standardwerte.Modell(DateOnly.FromDateTime(DateTime.Today)));
        await db.SaveChangesAsync();
        if (!await db.Einstellungen.AnyAsync())
        {
            var optionen = new Optionen { StandardOrtId = (await db.Orte.AsNoTracking().OrderBy(o => o.Sortierung).FirstAsync(o => o.Aktiv)).Id };
            db.Einstellungen.AddRange(optionen.Schreiben().Select(x => new Einstellung { Schluessel = x.Key, Wert = x.Value }));
            await db.SaveChangesAsync();
        }
    }

    public void MappeEndpunkte(IEndpointRouteBuilder app) =>
        app.MapGet("/api/arbeitszeit/export", async (DateOnly von, DateOnly bis, string was, ZeiterfassungService service) =>
        {
            var stand = await service.StandAsync();
            IEnumerable<IEnumerable<string?>> zeilen = was switch
            {
                "abwesenheiten" => stand.Abwesenheiten.Where(a => a.Datum >= von && a.Datum <= bis)
                    .Select(a => new[]
                    {
                        a.Datum.ToString("dd.MM.yyyy"), stand.Arten.FirstOrDefault(x => x.Id == a.ArtId)?.Name,
                        (a.Halbtage / 2.0).ToString("0.#"), a.Bezeichnung,
                    })
                    .Prepend(["Datum", "Art", "Tage", "Notiz"]),
                "korrekturen" => stand.Korrekturen.Where(k => k.Datum >= von && k.Datum <= bis)
                    .Select(k => new[] { k.Datum.ToString("dd.MM.yyyy"), k.Minuten.ToString(), k.Notiz })
                    .Prepend(["Datum", "Minuten", "Notiz"]),
                _ => stand.Eintraege
                    .Where(e => DateOnly.FromDateTime(e.Beginn) >= von && DateOnly.FromDateTime(e.Beginn) <= bis)
                    .Select(e => new[]
                    {
                        e.Beginn.ToString("dd.MM.yyyy"), e.Beginn.ToString("HH:mm:ss"), e.Ende?.ToString("dd.MM.yyyy HH:mm:ss"),
                        e.Art.ToString(), e.OrtId is null ? "" : stand.OrtVon(e.OrtId).Name,
                        e.Ende is null ? "" : Format.Dauer(stand.Dauer(e)), e.Notiz,
                    })
                    .Prepend(["Datum", "Beginn", "Ende", "Art", "Ort", "Dauer", "Notiz"]),
            };
            var inhalt = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(Format.Csv(zeilen))).ToArray();
            var name = was is "abwesenheiten" or "korrekturen" ? was : "zeiten";
            return Results.File(inhalt, "text/csv; charset=utf-8", $"{name}_{von:yyyy-MM-dd}_{bis:yyyy-MM-dd}.csv");
        });
}
