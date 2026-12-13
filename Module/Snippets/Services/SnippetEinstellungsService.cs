using Microsoft.EntityFrameworkCore;
using Schreibtisch.Module.Snippets.Data;
using Schreibtisch.Module.Snippets.Models;

namespace Schreibtisch.Module.Snippets.Services;

/// <summary>Optionen und Sprachen.</summary>
public class SnippetEinstellungsService(IDbContextFactory<SnippetsDbContext> factory, SnippetService snippets)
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

    public async Task SpracheSpeichernAsync(Sprache sprache) => await Aendern(async db =>
    {
        sprache.Anzeigename = sprache.Anzeigename.Trim();
        sprache.FarbKennung = sprache.FarbKennung?.Trim() ?? "";
        if (sprache.Anzeigename.Length == 0) throw new InvalidOperationException("Der Name fehlt.");
        if (sprache.Id == 0) db.Sprachen.Add(sprache);
        else
        {
            var vorhanden = await db.Sprachen.FirstAsync(x => x.Id == sprache.Id);
            db.Entry(vorhanden).CurrentValues.SetValues(sprache);
        }
    });

    /// <summary>Benutzte Sprachen werden nur ausgeblendet.</summary>
    public async Task SpracheEntfernenAsync(int id) => await Aendern(async db =>
    {
        var sprache = await db.Sprachen.FirstAsync(x => x.Id == id);
        if (await db.Sprachen.CountAsync(x => x.Aktiv && x.Id != id) == 0)
            throw new InvalidOperationException("Eine aktive Sprache muss bleiben.");
        if (await db.Snippets.AnyAsync(x => x.SpracheId == id)) sprache.Aktiv = false;
        else db.Sprachen.RemoveRange(new[] { sprache });
    });

    public async Task SprachenZuruecksetzenAsync() => await Aendern(async db =>
    {
        var vorhanden = await db.Sprachen.ToListAsync();
        foreach (var s in vorhanden) s.Aktiv = false;
        foreach (var s in Standardwerte.Sprachen())
        {
            var alt = vorhanden.FirstOrDefault(x => x.Anzeigename == s.Anzeigename);
            if (alt is null) db.Sprachen.Add(s);
            else (alt.FarbKennung, alt.Endung, alt.Sortierung, alt.Aktiv) = (s.FarbKennung, s.Endung, s.Sortierung, true);
        }
    });

    private async Task Aendern(Func<SnippetsDbContext, Task> aktion)
    {
        await using var db = await factory.CreateDbContextAsync();
        await aktion(db);
        await db.SaveChangesAsync();
        snippets.Melden();
    }
}
