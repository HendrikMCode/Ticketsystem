using Microsoft.EntityFrameworkCore;
using Schreibtisch.Module.Arbeitszeit.Data;
using Schreibtisch.Module.Arbeitszeit.Models;

namespace Schreibtisch.Module.Arbeitszeit.Services;

/// <summary>Stempeln, Einträge, Abwesenheiten und Korrekturen. Kurzlebiger DbContext je Aufruf.</summary>
public class ZeiterfassungService(IDbContextFactory<ArbeitszeitDbContext> factory)
{
    // Blazor Server: mehrere Tabs können gleichzeitig stempeln
    private readonly SemaphoreSlim sperre = new(1, 1);

    public event Action? Geaendert;
    public void Melden() => Geaendert?.Invoke();

    public async Task<ZeitStand> StandAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        var werte = await db.Einstellungen.AsNoTracking().ToListAsync();
        return new ZeitStand
        {
            Jetzt = DateTime.Now,
            Optionen = Optionen.Lesen(werte.ToDictionary(e => e.Schluessel, e => e.Wert)),
            Eintraege = await db.Zeiteintraege.AsNoTracking().OrderBy(e => e.Beginn).ToListAsync(),
            Orte = await db.Orte.AsNoTracking().OrderBy(o => o.Sortierung).ToListAsync(),
            Arten = await db.Abwesenheitsarten.AsNoTracking().OrderBy(a => a.Sortierung).ToListAsync(),
            Abwesenheiten = await db.Abwesenheiten.AsNoTracking().OrderBy(a => a.Datum).ToListAsync(),
            FreieTage = await db.FreieTage.AsNoTracking().OrderBy(t => t.Datum).ToListAsync(),
            Deaktiviert = await db.DeaktivierteFeiertage.AsNoTracking().ToListAsync(),
            Modelle = await db.ZeitEinstellungen.AsNoTracking().OrderBy(m => m.GueltigAb).ToListAsync(),
            Urlaubsjahre = await db.Urlaubsjahre.AsNoTracking().ToListAsync(),
            Korrekturen = await db.SaldoKorrekturen.AsNoTracking().OrderByDescending(k => k.Datum).ToListAsync(),
        };
    }

    // ── Stempeln ───────────────────────────────────────────────
    public Task KommenAsync(int ortId) => Stempeln((offen, jetzt, _) => Stempeluhr.Kommen(offen, ortId, jetzt));
    public Task GehenAsync() => Stempeln((offen, jetzt, _) => { Stempeluhr.Gehen(offen, jetzt); return null; });
    public Task PauseStartenAsync() => Stempeln((offen, jetzt, _) => Stempeluhr.PauseStarten(offen, jetzt));
    public Task PauseBeendenAsync() => Stempeln((offen, jetzt, letzterOrt) => Stempeluhr.PauseBeenden(offen, letzterOrt, jetzt));
    public Task OrtWechselnAsync(int ortId) => Stempeln((offen, jetzt, _) => Stempeluhr.OrtWechseln(offen, ortId, jetzt));

    private async Task Stempeln(Func<Zeiteintrag?, DateTime, int, Zeiteintrag?> aktion)
    {
        await sperre.WaitAsync();
        try
        {
            var stand = await StandAsync();
            var jetzt = DateTime.Now;
            if (stand.Optionen.RundenBeimErfassen) jetzt = Runden(jetzt, stand.Optionen.RundungSekunden);
            var letzterOrt = stand.Eintraege.LastOrDefault(e => e.Art == ZeitArt.Arbeit)?.OrtId ?? stand.Optionen.StandardOrtId;

            await using var db = await factory.CreateDbContextAsync();
            var offen = await db.Zeiteintraege.FirstOrDefaultAsync(e => e.Ende == null);
            var neu = aktion(offen, jetzt, letzterOrt);
            // Erst schließen, dann anlegen – es darf nie zwei offene Zeilen geben
            await db.SaveChangesAsync();
            if (neu is not null)
            {
                db.Zeiteintraege.Add(neu);
                await db.SaveChangesAsync();
            }
        }
        finally
        {
            sperre.Release();
        }
        Melden();
    }

    private static DateTime Runden(DateTime d, int sekunden)
    {
        var schritt = TimeSpan.FromSeconds(Math.Max(1, sekunden)).Ticks;
        return new DateTime((d.Ticks + schritt / 2) / schritt * schritt);
    }

    // ── Einträge ───────────────────────────────────────────────
    /// <summary>Speichert einen oder mehrere neue bzw. geänderte Einträge – alle oder keinen.</summary>
    public async Task EintraegeSpeichernAsync(params Zeiteintrag[] eintraege)
    {
        await sperre.WaitAsync();
        try
        {
            await using var db = await factory.CreateDbContextAsync();
            var alle = await db.Zeiteintraege.AsNoTracking().ToListAsync();
            var pruefliste = alle.ToList();
            foreach (var e in eintraege)
            {
                if (e.Art == ZeitArt.Pause) e.OrtId = null;
                if (Stempeluhr.Pruefen(e, pruefliste, DateTime.Now) is { } fehler)
                    throw new InvalidOperationException(fehler);
                pruefliste.RemoveAll(x => e.Id != 0 && x.Id == e.Id);
                pruefliste.Add(e);
            }
            foreach (var e in eintraege)
            {
                if (e.Id == 0) db.Zeiteintraege.Add(e);
                else
                {
                    var vorhanden = await db.Zeiteintraege.FirstOrDefaultAsync(x => x.Id == e.Id)
                        ?? throw new InvalidOperationException("Der Eintrag wurde inzwischen gelöscht.");
                    db.Entry(vorhanden).CurrentValues.SetValues(e);
                }
            }
            await db.SaveChangesAsync();
        }
        finally
        {
            sperre.Release();
        }
        Melden();
    }

    public async Task EintragLoeschenAsync(int id) =>
        await Aendern(db => db.Zeiteintraege.Where(e => e.Id == id).ExecuteDeleteAsync());

    // ── Abwesenheiten ──────────────────────────────────────────
    /// <summary>Legt je Arbeitstag einen Eintrag an. Mit <paramref name="ersetzt"/> wird ein Zeitraum geändert.</summary>
    public async Task<int> AbwesenheitSpeichernAsync(DateOnly von, DateOnly bis, int artId, int halbtage, string? bezeichnung,
        IReadOnlyList<int>? ersetzt = null)
    {
        if (bis < von) throw new InvalidOperationException("„Bis“ liegt vor „Von“.");
        if (bis.DayNumber - von.DayNumber > 366) throw new InvalidOperationException("Höchstens ein Jahr auf einmal.");
        var stand = await StandAsync();
        var tage = stand.AbwesenheitsTage(von, bis);
        if (tage.Count == 0) throw new InvalidOperationException("Im Zeitraum liegt kein Arbeitstag (nur Wochenende oder Feiertage).");
        var alt = ersetzt?.ToHashSet() ?? [];
        foreach (var d in tage)
        {
            var andere = stand.Abwesenheiten.Where(a => a.Datum == d && !alt.Contains(a.Id)).ToList();
            if (andere.Any(a => a.ArtId == artId) || andere.Sum(a => a.Halbtage) + halbtage > 2)
                throw new InvalidOperationException($"Am {d:dd.MM.yyyy} ist schon eine Abwesenheit eingetragen.");
        }

        var zeitraum = Guid.NewGuid();
        await Aendern(async db =>
        {
            var weg = await db.Abwesenheiten.Where(a => alt.Contains(a.Id)).ToListAsync();
            db.Abwesenheiten.RemoveRange(weg);
            await db.SaveChangesAsync();
            db.Abwesenheiten.AddRange(tage.Select(d => new Abwesenheit
            {
                Datum = d, ArtId = artId, Halbtage = halbtage, ZeitraumId = zeitraum,
                Bezeichnung = string.IsNullOrWhiteSpace(bezeichnung) ? null : bezeichnung.Trim(),
            }));
            await db.SaveChangesAsync();
        });
        return tage.Count;
    }

    public async Task AbwesenheitLoeschenAsync(IReadOnlyList<int> ids) =>
        await Aendern(async db =>
        {
            db.Abwesenheiten.RemoveRange(await db.Abwesenheiten.Where(a => ids.Contains(a.Id)).ToListAsync());
            await db.SaveChangesAsync();
        });

    // ── Korrekturen ────────────────────────────────────────────
    public async Task KorrekturSpeichernAsync(SaldoKorrektur k) =>
        await Aendern(async db =>
        {
            if (k.Id == 0)
            {
                k.Angelegt = DateTime.Now;
                db.SaldoKorrekturen.Add(k);
            }
            else
            {
                var vorhanden = await db.SaldoKorrekturen.FirstAsync(x => x.Id == k.Id);
                db.Entry(vorhanden).CurrentValues.SetValues(k);
            }
            await db.SaveChangesAsync();
        });

    public async Task KorrekturLoeschenAsync(int id) =>
        await Aendern(db => db.SaldoKorrekturen.Where(k => k.Id == id).ExecuteDeleteAsync());

    private async Task Aendern(Func<ArbeitszeitDbContext, Task> aktion)
    {
        await sperre.WaitAsync();
        try
        {
            await using var db = await factory.CreateDbContextAsync();
            await aktion(db);
        }
        finally
        {
            sperre.Release();
        }
        Melden();
    }
}
