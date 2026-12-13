using Microsoft.EntityFrameworkCore;
using Schreibtisch.Module.Arbeitszeit.Data;
using Schreibtisch.Module.Arbeitszeit.Models;

namespace Schreibtisch.Module.Arbeitszeit.Services;

/// <summary>Optionen, Soll, Orte, Abwesenheitsarten, freie Tage und Urlaubsjahre.</summary>
public class EinstellungsService(IDbContextFactory<ArbeitszeitDbContext> factory, ZeiterfassungService zeit)
{
    public async Task OptionenSpeichernAsync(Optionen o) => await Aendern(async db =>
    {
        var vorhanden = await db.Einstellungen.ToListAsync();
        foreach (var (schluessel, wert) in o.Schreiben())
        {
            var e = vorhanden.FirstOrDefault(x => x.Schluessel == schluessel);
            if (e is null) db.Einstellungen.Add(new Einstellung { Schluessel = schluessel, Wert = wert });
            else e.Wert = wert;
        }
    });

    public async Task ModellSpeichernAsync(ZeitModell m) => await Aendern(async db =>
    {
        if (m.WochenSollMinuten is < 0 or > 7 * 24 * 60) throw new InvalidOperationException("Ungültiges Wochensoll.");
        if (m.ArbeitstageMaske == 0) throw new InvalidOperationException("Mindestens ein Arbeitstag ist nötig.");
        var gleich = await db.ZeitEinstellungen.FirstOrDefaultAsync(x => x.GueltigAb == m.GueltigAb);
        if (gleich is null) { m.Id = 0; db.ZeitEinstellungen.Add(m); }
        else
        {
            m.Id = gleich.Id;
            db.Entry(gleich).CurrentValues.SetValues(m);
        }
    });

    public async Task ModellLoeschenAsync(int id) => await Aendern(async db =>
    {
        if (await db.ZeitEinstellungen.CountAsync() <= 1) throw new InvalidOperationException("Ein Soll muss bleiben.");
        db.ZeitEinstellungen.RemoveRange(await db.ZeitEinstellungen.Where(m => m.Id == id).ToListAsync());
    });

    public async Task OrtSpeichernAsync(Ort ort) => await Aendern(async db =>
    {
        ort.Name = ort.Name.Trim();
        if (ort.Name.Length == 0) throw new InvalidOperationException("Der Name fehlt.");
        if (ort.Id == 0) db.Orte.Add(ort);
        else
        {
            var vorhanden = await db.Orte.FirstAsync(x => x.Id == ort.Id);
            db.Entry(vorhanden).CurrentValues.SetValues(ort);
        }
    });

    /// <summary>Benutzte Orte werden nur ausgeblendet.</summary>
    public async Task OrtEntfernenAsync(int id) => await Aendern(async db =>
    {
        var ort = await db.Orte.FirstAsync(o => o.Id == id);
        if (await db.Orte.CountAsync(o => o.Aktiv && o.Id != id) == 0)
            throw new InvalidOperationException("Ein aktiver Ort muss bleiben.");
        if (await db.Zeiteintraege.AnyAsync(e => e.OrtId == id)) ort.Aktiv = false;
        else db.Orte.RemoveRange(new[] { ort });
    });

    public async Task ArtSpeichernAsync(Abwesenheitsart art) => await Aendern(async db =>
    {
        art.Name = art.Name.Trim();
        if (art.Name.Length == 0) throw new InvalidOperationException("Der Name fehlt.");
        if (art.Id == 0) db.Abwesenheitsarten.Add(art);
        else
        {
            var vorhanden = await db.Abwesenheitsarten.FirstAsync(x => x.Id == art.Id);
            db.Entry(vorhanden).CurrentValues.SetValues(art);
        }
    });

    public async Task ArtEntfernenAsync(int id) => await Aendern(async db =>
    {
        var art = await db.Abwesenheitsarten.FirstAsync(a => a.Id == id);
        if (await db.Abwesenheiten.AnyAsync(a => a.ArtId == id)) art.Aktiv = false;
        else db.Abwesenheitsarten.RemoveRange(new[] { art });
    });

    public async Task FeiertagSchaltenAsync(string bundesland, string kennung, bool aktiv) => await Aendern(async db =>
    {
        var vorhanden = await db.DeaktivierteFeiertage.Where(d => d.Bundesland == bundesland && d.Kennung == kennung).ToListAsync();
        if (aktiv) db.DeaktivierteFeiertage.RemoveRange(vorhanden);
        else if (vorhanden.Count == 0) db.DeaktivierteFeiertage.Add(new() { Bundesland = bundesland, Kennung = kennung });
    });

    public async Task FreienTagSpeichernAsync(FreierTag tag) => await Aendern(db =>
    {
        if (string.IsNullOrWhiteSpace(tag.Bezeichnung)) throw new InvalidOperationException("Die Bezeichnung fehlt.");
        db.FreieTage.Add(tag);
        return Task.CompletedTask;
    });

    public async Task FreienTagLoeschenAsync(int id) => await Aendern(async db =>
        db.FreieTage.RemoveRange(await db.FreieTage.Where(t => t.Id == id).ToListAsync()));

    public async Task UrlaubsjahrSpeichernAsync(Urlaubsjahr jahr) => await Aendern(async db =>
    {
        var vorhanden = await db.Urlaubsjahre.FirstOrDefaultAsync(u => u.Jahr == jahr.Jahr);
        if (vorhanden is null) db.Urlaubsjahre.Add(jahr);
        else db.Entry(vorhanden).CurrentValues.SetValues(jahr);
    });

    // ── Zurücksetzen: nur Einstellungen, keine erfassten Zeiten ────
    public async Task OrteZuruecksetzenAsync() => await Aendern(async db =>
    {
        var vorhanden = await db.Orte.ToListAsync();
        var standard = Standardwerte.Orte();
        foreach (var o in vorhanden) o.Aktiv = false;
        foreach (var s in standard)
        {
            var o = vorhanden.FirstOrDefault(x => x.Name == s.Name);
            if (o is null) db.Orte.Add(s);
            else (o.Farbe, o.Symbol, o.Sortierung, o.Aktiv) = (s.Farbe, s.Symbol, s.Sortierung, true);
        }
    });

    public async Task ArtenZuruecksetzenAsync() => await Aendern(async db =>
    {
        var vorhanden = await db.Abwesenheitsarten.ToListAsync();
        foreach (var a in vorhanden) a.Aktiv = false;
        foreach (var s in Standardwerte.Arten())
        {
            var a = vorhanden.FirstOrDefault(x => x.Name == s.Name);
            if (a is null) db.Abwesenheitsarten.Add(s);
            else (a.Wirkung, a.ZaehltAlsUrlaub, a.ZaehltAlsKrank, a.Farbe, a.Symbol, a.Sortierung, a.Aktiv) =
                (s.Wirkung, s.ZaehltAlsUrlaub, s.ZaehltAlsKrank, s.Farbe, s.Symbol, s.Sortierung, true);
        }
    });

    private async Task Aendern(Func<ArbeitszeitDbContext, Task> aktion)
    {
        await using var db = await factory.CreateDbContextAsync();
        await aktion(db);
        await db.SaveChangesAsync();
        zeit.Melden();
    }
}
