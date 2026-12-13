using Microsoft.EntityFrameworkCore;
using Schreibtisch.Kern;
using Schreibtisch.Kern.Daten;
using Schreibtisch.Module.Snippets.Data;
using Schreibtisch.Module.Snippets.Models;

namespace Schreibtisch.Module.Snippets.Services;

public record Bestand(List<SnippetAnsicht> Snippets, List<Sammlung> Sammlungen, List<Sprache> Sprachen, List<string> Tags, Optionen Optionen)
{
    public Sprache SpracheVon(int id) => Sprachen.FirstOrDefault(s => s.Id == id) ?? new Sprache { Anzeigename = "Text" };
    public string? SammlungVon(int? id) => Sammlungen.FirstOrDefault(s => s.Id == id)?.Name;
}

/// <summary>Snippets, Sammlungen und Tags. Kurzlebiger DbContext je Aufruf.</summary>
public class SnippetService(IDbContextFactory<SnippetsDbContext> factory, IConfiguration konfig, AppPfade pfade,
    ILogger<SnippetService> logger)
{
    private readonly SemaphoreSlim sperre = new(1, 1);

    public event Action? Geaendert;
    public void Melden() => Geaendert?.Invoke();

    public int MaxZeichen => Math.Max(1, konfig.GetValue("Snippets:MaxInhaltKb", 200)) * 1024;

    public async Task<Bestand> BestandAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        var snippets = await db.Snippets.AsNoTracking().ToListAsync();
        var tags = await db.Tags.AsNoTracking().ToListAsync();
        var namen = tags.ToDictionary(t => t.Id, t => t.Name);
        var zuordnung = (await db.SnippetTags.AsNoTracking().ToListAsync()).ToLookup(x => x.SnippetId, x => x.TagId);
        var werte = await db.Einstellungen.AsNoTracking().ToListAsync();
        return new Bestand(
            snippets.Select(s => new SnippetAnsicht(s,
                zuordnung[s.Id].Where(namen.ContainsKey).Select(id => namen[id]).Order(StringComparer.CurrentCultureIgnoreCase).ToList())).ToList(),
            await db.Sammlungen.AsNoTracking().OrderBy(s => s.Sortierung).ThenBy(s => s.Name).ToListAsync(),
            await db.Sprachen.AsNoTracking().OrderBy(s => s.Sortierung).ToListAsync(),
            tags.Select(t => t.Name).Order(StringComparer.CurrentCultureIgnoreCase).ToList(),
            Optionen.Lesen(werte.ToDictionary(e => e.Schluessel, e => e.Wert)));
    }

    public async Task<SnippetAnsicht?> GetAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        var s = await db.Snippets.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (s is null) return null;
        var ids = await db.SnippetTags.Where(x => x.SnippetId == id).Select(x => x.TagId).ToListAsync();
        var tags = await db.Tags.Where(t => ids.Contains(t.Id)).Select(t => t.Name).ToListAsync();
        return new(s, tags.Order(StringComparer.CurrentCultureIgnoreCase).ToList());
    }

    /// <summary>Neu (Id 0) oder ändern. Zähler und „zuletzt benutzt“ bleiben unberührt. Liefert die Id.</summary>
    public async Task<int> SpeichernAsync(Snippet eingabe, IEnumerable<string> tags)
    {
        if (string.IsNullOrWhiteSpace(eingabe.Titel)) throw new InvalidOperationException("Der Titel fehlt.");
        if (string.IsNullOrEmpty(eingabe.Inhalt)) throw new InvalidOperationException("Der Inhalt fehlt.");
        if (eingabe.Inhalt.Length > MaxZeichen)
            throw new InvalidOperationException($"Der Inhalt ist größer als {MaxZeichen / 1024} KB.");

        var id = 0;
        await Aendern(async db =>
        {
            Snippet ziel;
            if (eingabe.Id == 0)
            {
                ziel = new Snippet { Angelegt = DateTime.Now };
                db.Snippets.Add(ziel);
            }
            else
            {
                ziel = await db.Snippets.FirstOrDefaultAsync(x => x.Id == eingabe.Id)
                    ?? throw new InvalidOperationException("Das Snippet wurde inzwischen gelöscht.");
            }
            ziel.Titel = eingabe.Titel.Trim();
            ziel.Beschreibung = string.IsNullOrWhiteSpace(eingabe.Beschreibung) ? null : eingabe.Beschreibung.Trim();
            ziel.Inhalt = eingabe.Inhalt;
            ziel.SpracheId = eingabe.SpracheId;
            ziel.SammlungId = eingabe.SammlungId;
            ziel.MitPlatzhaltern = eingabe.MitPlatzhaltern;
            ziel.Favorit = eingabe.Favorit;
            ziel.Geaendert = DateTime.Now;
            await db.SaveChangesAsync();
            id = ziel.Id;
            await TagsSetzen(db, id, tags);
            await TagsAufraeumen(db);
        });
        return id;
    }

    public async Task LoeschenAsync(int id) => await Aendern(async db =>
    {
        db.SnippetTags.RemoveRange(await db.SnippetTags.Where(x => x.SnippetId == id).ToListAsync());
        db.Snippets.RemoveRange(await db.Snippets.Where(x => x.Id == id).ToListAsync());
        await db.SaveChangesAsync();
        await TagsAufraeumen(db);
    });

    public async Task<int> DuplizierenAsync(int id)
    {
        var a = await GetAsync(id) ?? throw new InvalidOperationException("Das Snippet wurde inzwischen gelöscht.");
        var s = a.Snippet;
        return await SpeichernAsync(new Snippet
        {
            Titel = s.Titel + " (Kopie)", Beschreibung = s.Beschreibung, Inhalt = s.Inhalt, SpracheId = s.SpracheId,
            SammlungId = s.SammlungId, MitPlatzhaltern = s.MitPlatzhaltern,
        }, a.Tags);
    }

    public async Task FavoritSetzenAsync(int id, bool wert) => await Aendern(async db =>
    {
        var s = await db.Snippets.FirstAsync(x => x.Id == id);
        s.Favorit = wert;
        await db.SaveChangesAsync();
    });

    public async Task KopiertAsync(int id) => await Aendern(async db =>
    {
        var s = await db.Snippets.FirstOrDefaultAsync(x => x.Id == id);
        if (s is null) return;
        s.KopierAnzahl++;
        s.ZuletztBenutzt = DateTime.Now;
        await db.SaveChangesAsync();
    });

    // ── Sammlungen und Tags ────────────────────────────────────
    public async Task SammlungSpeichernAsync(Sammlung sammlung) => await Aendern(async db =>
    {
        if (string.IsNullOrWhiteSpace(sammlung.Name)) throw new InvalidOperationException("Der Name fehlt.");
        sammlung.Name = sammlung.Name.Trim();
        if (sammlung.Id == 0) db.Sammlungen.Add(sammlung);
        else
        {
            var vorhanden = await db.Sammlungen.FirstAsync(x => x.Id == sammlung.Id);
            db.Entry(vorhanden).CurrentValues.SetValues(sammlung);
        }
        await db.SaveChangesAsync();
    });

    /// <summary>Die Snippets bleiben erhalten, nur ohne Sammlung.</summary>
    public async Task SammlungLoeschenAsync(int id) => await Aendern(async db =>
    {
        foreach (var s in await db.Snippets.Where(x => x.SammlungId == id).ToListAsync()) s.SammlungId = null;
        db.Sammlungen.RemoveRange(await db.Sammlungen.Where(x => x.Id == id).ToListAsync());
        await db.SaveChangesAsync();
    });

    /// <summary>Benennt um; gibt es den neuen Namen schon, werden beide Tags zusammengeführt.</summary>
    public async Task TagUmbenennenAsync(string alt, string neu) => await Aendern(async db =>
    {
        neu = neu.Trim();
        if (neu.Length == 0) throw new InvalidOperationException("Der Name fehlt.");
        var alle = await db.Tags.ToListAsync();
        var quelle = alle.FirstOrDefault(t => t.Name.Equals(alt, StringComparison.OrdinalIgnoreCase));
        if (quelle is null) return;
        var ziel = alle.FirstOrDefault(t => t.Id != quelle.Id && t.Name.Equals(neu, StringComparison.OrdinalIgnoreCase));
        if (ziel is null) quelle.Name = neu;
        else
        {
            var links = await db.SnippetTags.Where(x => x.TagId == quelle.Id || x.TagId == ziel.Id).ToListAsync();
            var schon = links.Where(x => x.TagId == ziel.Id).Select(x => x.SnippetId).ToHashSet();
            foreach (var l in links.Where(x => x.TagId == quelle.Id))
            {
                db.SnippetTags.RemoveRange(new[] { l });
                if (schon.Add(l.SnippetId)) db.SnippetTags.Add(new SnippetTag { SnippetId = l.SnippetId, TagId = ziel.Id });
            }
            db.Tags.RemoveRange(new[] { quelle });
        }
        await db.SaveChangesAsync();
    });

    private static async Task TagsSetzen(SnippetsDbContext db, int snippetId, IEnumerable<string> namen)
    {
        var alle = await db.Tags.ToListAsync();
        var gewuenscht = new List<Tag>();
        foreach (var name in SnippetSuche.Tags(namen))
        {
            var tag = alle.FirstOrDefault(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (tag is null)
            {
                tag = new Tag { Name = name };
                db.Tags.Add(tag);
                alle.Add(tag);
            }
            gewuenscht.Add(tag);
        }
        await db.SaveChangesAsync();
        var vorhanden = await db.SnippetTags.Where(x => x.SnippetId == snippetId).ToListAsync();
        var ids = gewuenscht.Select(t => t.Id).ToHashSet();
        db.SnippetTags.RemoveRange(vorhanden.Where(x => !ids.Contains(x.TagId)));
        db.SnippetTags.AddRange(ids.Where(id => vorhanden.All(x => x.TagId != id)).Select(id => new SnippetTag { SnippetId = snippetId, TagId = id }));
        await db.SaveChangesAsync();
    }

    private static async Task TagsAufraeumen(SnippetsDbContext db)
    {
        var benutzt = (await db.SnippetTags.Select(x => x.TagId).ToListAsync()).ToHashSet();
        db.Tags.RemoveRange((await db.Tags.ToListAsync()).Where(t => !benutzt.Contains(t.Id)));
        await db.SaveChangesAsync();
    }

    // ── Export und Import ──────────────────────────────────────
    public static ExportDatei Exportieren(Bestand b, IReadOnlyList<SnippetAnsicht> auswahl) => new(1,
        b.Sprachen.Select(s => new ExportSprache(s.Anzeigename, s.FarbKennung, s.Endung)).ToList(),
        b.Sammlungen.Select(s => s.Name).ToList(),
        b.Tags,
        auswahl.Select(a => AlsExport(b, a)).ToList());

    public static ExportSnippet AlsExport(Bestand b, SnippetAnsicht a) => new(a.Snippet.Kennung, a.Snippet.Titel,
        a.Snippet.Beschreibung, b.SpracheVon(a.Snippet.SpracheId).Anzeigename, b.SammlungVon(a.Snippet.SammlungId), a.Tags,
        a.Snippet.Inhalt, a.Snippet.MitPlatzhaltern, a.Snippet.Favorit, a.Snippet.Angelegt, a.Snippet.Geaendert);

    /// <summary>Übernimmt neue Snippets und, wenn gewünscht, geänderte. Vorher wird die Datenbank gesichert.</summary>
    public async Task<(int Neu, int Ueberschrieben)> ImportierenAsync(ExportDatei datei, bool geaenderteUeberschreiben)
    {
        var bestand = await BestandAsync();
        var vorhanden = bestand.Snippets.ToDictionary(a => a.Snippet.Kennung);
        int neu = 0, ueber = 0;
        await Aendern(async db =>
        {
            var verbindung = db.Database.GetDbConnection();
            verbindung.Open();
            DatenbankHilfe.Sichern(verbindung, pfade.Daten, "snippets-vor-import", logger);
            verbindung.Close();

            var sprachen = await db.Sprachen.ToListAsync();
            var sammlungen = await db.Sammlungen.ToListAsync();
            foreach (var name in datei.Sammlungen.Concat(datei.Snippets.Select(s => s.Sammlung ?? "")).Select(n => n.Trim()).Where(n => n.Length > 0))
            {
                if (sammlungen.Any(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) continue;
                var sammlung = new Sammlung { Name = name, Sortierung = sammlungen.Count + 1 };
                db.Sammlungen.Add(sammlung);
                sammlungen.Add(sammlung);
            }
            foreach (var name in datei.Snippets.Select(s => s.Sprache).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (sprachen.Any(s => s.Anzeigename.Equals(name, StringComparison.OrdinalIgnoreCase))) continue;
                var vorlage = datei.Sprachen.FirstOrDefault(s => s.Anzeigename == name);
                var sprache = new Sprache
                {
                    Anzeigename = name, FarbKennung = vorlage?.FarbKennung ?? "", Endung = vorlage?.Endung,
                    Sortierung = sprachen.Count + 1,
                };
                db.Sprachen.Add(sprache);
                sprachen.Add(sprache);
            }
            await db.SaveChangesAsync();

            foreach (var s in datei.Snippets)
            {
                var alt = vorhanden.GetValueOrDefault(s.Kennung);
                var art = SnippetTransfer.Vergleichen(s, alt is null ? null : AlsExport(bestand, alt));
                if (art == ImportArt.Gleich || (art == ImportArt.Geaendert && !geaenderteUeberschreiben)) continue;

                Snippet ziel;
                if (alt is null)
                {
                    ziel = new Snippet { Kennung = s.Kennung, Angelegt = s.Angelegt };
                    db.Snippets.Add(ziel);
                    neu++;
                }
                else
                {
                    ziel = await db.Snippets.FirstAsync(x => x.Id == alt.Snippet.Id);
                    ueber++;
                }
                ziel.Titel = s.Titel;
                ziel.Beschreibung = s.Beschreibung;
                ziel.Inhalt = s.Inhalt;
                ziel.SpracheId = sprachen.First(x => x.Anzeigename.Equals(s.Sprache, StringComparison.OrdinalIgnoreCase)).Id;
                ziel.SammlungId = string.IsNullOrWhiteSpace(s.Sammlung) ? null
                    : sammlungen.First(x => x.Name.Equals(s.Sammlung.Trim(), StringComparison.OrdinalIgnoreCase)).Id;
                ziel.MitPlatzhaltern = s.MitPlatzhaltern;
                ziel.Favorit = s.Favorit;
                ziel.Geaendert = s.Geaendert;
                await db.SaveChangesAsync();
                await TagsSetzen(db, ziel.Id, s.Tags);
            }
            await TagsAufraeumen(db);
        });
        return (neu, ueber);
    }

    private async Task Aendern(Func<SnippetsDbContext, Task> aktion)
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
