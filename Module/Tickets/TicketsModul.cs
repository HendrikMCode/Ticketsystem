using Microsoft.EntityFrameworkCore;
using Schreibtisch.Kern;
using Schreibtisch.Kern.Modul;
using Schreibtisch.Module.Tickets.Data;
using Schreibtisch.Module.Tickets.Komponenten;
using Schreibtisch.Module.Tickets.Services;

namespace Schreibtisch.Module.Tickets;

public class TicketsModul : IModul
{
    public string Id => "Tickets";
    public string Name => "Tickets";
    public string Symbol => "confirmation_number";
    public string Basisroute => "/tickets";
    public int Reihenfolge => 1;
    public Type? Menue => typeof(TicketMenue);
    public Type? KopfleistenAktion => typeof(ErinnerungsKnopf);
    public Type? StartKachel => typeof(TicketKachel);
    public Type? EinstellungenAbschnitt => typeof(TicketEinstellungen);

    public string? SuchePlatzhalter => "Tickets durchsuchen …";
    public bool SucheAufSeite(string pfad) => pfad is "tickets" or "tickets/board" or "tickets/taskboard";
    public string SuchZiel(string? suche) =>
        suche is null ? "tickets" : "tickets?filter=alle&q=" + Uri.EscapeDataString(suche);

    public void RegistriereDienste(IServiceCollection dienste, IConfiguration konfig)
    {
        dienste.AddDbContextFactory<TicketDbContext>((sp, o) =>
            o.UseSqlite($"Data Source={sp.GetRequiredService<AppPfade>().Datei("tickets.db")}"));
        dienste.AddSingleton<ITicketService, TicketService>();
    }

    public async Task InitialisiereAsync(IServiceProvider dienste)
    {
        var factory = dienste.GetRequiredService<IDbContextFactory<TicketDbContext>>();
        await using var db = await factory.CreateDbContextAsync();
        // legt die Datenbank an bzw. ergänzt neue Tabellen – vorhandene Tickets bleiben erhalten
        DatenbankAktualisierung.Ausfuehren(db, dienste.GetRequiredService<AppPfade>().Daten,
            dienste.GetRequiredService<ILogger<TicketsModul>>());
    }

    public void MappeEndpunkte(IEndpointRouteBuilder app)
    {
        // Bilder: Hochladen (aus dem Browser per Strg+V / Drag & Drop) und Anzeigen
        const int MaxBildBytes = 20 * 1024 * 1024;
        app.MapPost("/api/bilder", async (HttpRequest request, int ticket, string? name, ITicketService service) =>
        {
            var contentType = request.ContentType?.Split(';')[0].Trim() ?? "";
            if (!contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase) || contentType.Contains("svg"))
                return Results.BadRequest("Nur Bilder (PNG, JPG, GIF, WebP) sind erlaubt.");

            using var puffer = new MemoryStream();
            await request.Body.CopyToAsync(puffer);
            if (puffer.Length == 0) return Results.BadRequest("Leere Datei.");
            if (puffer.Length > MaxBildBytes) return Results.BadRequest("Das Bild ist größer als 20 MB.");

            var id = await service.BildSpeichernAsync(ticket, name ?? "Bild", contentType, puffer.ToArray());
            return Results.Ok(new { id, url = $"bilder/{id}" });
        }).DisableAntiforgery();

        app.MapGet("/bilder/{id:int}", async (int id, ITicketService service, HttpResponse response) =>
        {
            var bild = await service.BildLadenAsync(id);
            if (bild is null) return Results.NotFound();
            response.Headers.CacheControl = "private, max-age=31536000, immutable";
            return Results.File(bild.Daten, bild.ContentType, enableRangeProcessing: false);
        });
    }
}
