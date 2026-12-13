using Schreibtisch.Module.Snippets.Models;

namespace Schreibtisch.Module.Snippets.Services;

public record SnippetAnsicht(Snippet Snippet, List<string> Tags);

public record SnippetFilter(string? Text = null, int? SammlungId = null, int? SpracheId = null,
    IReadOnlyList<string>? Tags = null, bool NurFavoriten = false)
{
    public bool Aktiv => !string.IsNullOrWhiteSpace(Text) || SammlungId is not null || SpracheId is not null
        || Tags is { Count: > 0 } || NurFavoriten;
}

/// <summary>Suchen, Filtern, Sortieren. Die Suche behandelt jede Eingabe als reinen Text.</summary>
public static class SnippetSuche
{
    public static List<SnippetAnsicht> Anwenden(IEnumerable<SnippetAnsicht> alle, SnippetFilter f, SnippetSortierung sortierung)
    {
        var woerter = (f.Text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        bool Enthaelt(string? s, string wort) => s?.Contains(wort, StringComparison.CurrentCultureIgnoreCase) == true;

        var treffer = alle.Where(a =>
            (f.SammlungId is null || a.Snippet.SammlungId == f.SammlungId)
            && (f.SpracheId is null || a.Snippet.SpracheId == f.SpracheId)
            && (!f.NurFavoriten || a.Snippet.Favorit)
            && (f.Tags ?? []).All(t => a.Tags.Contains(t, StringComparer.OrdinalIgnoreCase))
            && woerter.All(w => Enthaelt(a.Snippet.Titel, w) || Enthaelt(a.Snippet.Beschreibung, w)
                || a.Tags.Any(t => Enthaelt(t, w)) || Enthaelt(a.Snippet.Inhalt, w)));

        // Treffer im Titel stehen oben
        var geordnet = treffer.OrderByDescending(a => woerter.Length > 0 && woerter.All(w => Enthaelt(a.Snippet.Titel, w)));
        return (sortierung switch
        {
            SnippetSortierung.Titel => geordnet.ThenBy(a => a.Snippet.Titel, StringComparer.CurrentCultureIgnoreCase),
            SnippetSortierung.ZuletztGeaendert => geordnet.ThenByDescending(a => a.Snippet.Geaendert),
            SnippetSortierung.AmHaeufigsten => geordnet.ThenByDescending(a => a.Snippet.KopierAnzahl).ThenByDescending(a => a.Snippet.Geaendert),
            _ => geordnet.ThenByDescending(a => a.Snippet.ZuletztBenutzt ?? DateTime.MinValue).ThenByDescending(a => a.Snippet.Geaendert),
        }).ToList();
    }

    /// <summary>Tags vereinheitlichen: ohne Randleerzeichen, Groß-/Kleinschreibung egal.</summary>
    public static List<string> Tags(IEnumerable<string> tags) => tags.Select(t => t.Trim()).Where(t => t.Length > 0)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    public static string Auszug(string inhalt, int zeilen = 6)
    {
        var teile = inhalt.Replace("\r\n", "\n").Split('\n');
        var text = string.Join("\n", teile.Take(zeilen).Select(z => z.Length > 200 ? z[..200] + " …" : z));
        return teile.Length > zeilen ? text + "\n…" : text;
    }
}
