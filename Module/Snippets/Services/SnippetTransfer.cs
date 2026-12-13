using System.Text.Encodings.Web;
using System.Text.Json;
using Schreibtisch.Module.Snippets.Models;

namespace Schreibtisch.Module.Snippets.Services;

public record ExportSnippet(Guid Kennung, string Titel, string? Beschreibung, string Sprache, string? Sammlung,
    List<string> Tags, string Inhalt, bool MitPlatzhaltern, bool Favorit, DateTime Angelegt, DateTime Geaendert);
public record ExportSprache(string Anzeigename, string FarbKennung, string? Endung);
public record ExportDatei(int Version, List<ExportSprache> Sprachen, List<string> Sammlungen, List<string> Tags, List<ExportSnippet> Snippets);

public enum ImportArt { Neu, Gleich, Geaendert }

/// <summary>Export und Import als JSON. Unbekannte Felder werden ignoriert.</summary>
public static class SnippetTransfer
{
    public const int MaxBytes = 20 * 1024 * 1024;

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,   // Datei bleibt lesbar (Umlaute, <, >)
    };

    public static string Schreiben(ExportDatei datei) => JsonSerializer.Serialize(datei, Json);

    public static ExportDatei Lesen(string json, int maxInhaltZeichen)
    {
        ExportDatei? d;
        try { d = JsonSerializer.Deserialize<ExportDatei>(json, Json); }
        catch (JsonException) { throw new InvalidOperationException("Die Datei ist kein gültiges JSON."); }
        if (d is not { Version: 1, Snippets: not null })
            throw new InvalidOperationException("Das ist keine Snippet-Exportdatei.");
        if (d.Snippets.Any(s => s is null || s.Kennung == Guid.Empty || string.IsNullOrWhiteSpace(s.Titel) || string.IsNullOrEmpty(s.Inhalt)))
            throw new InvalidOperationException("Mindestens einem Snippet fehlen Kennung, Titel oder Inhalt.");
        if (d.Snippets.Any(s => s.Inhalt.Length > maxInhaltZeichen))
            throw new InvalidOperationException("Mindestens ein Snippet ist zu groß.");
        if (d.Snippets.GroupBy(s => s.Kennung).Any(g => g.Count() > 1))
            throw new InvalidOperationException("Eine Kennung kommt doppelt vor.");
        return d with
        {
            Sprachen = d.Sprachen ?? [], Sammlungen = d.Sammlungen ?? [], Tags = d.Tags ?? [],
            Snippets = d.Snippets.Select(s => s with { Tags = SnippetSuche.Tags(s.Tags ?? []), Sprache = s.Sprache ?? "Text" }).ToList(),
        };
    }

    public static ImportArt Vergleichen(ExportSnippet neu, ExportSnippet? vorhanden) =>
        vorhanden is null ? ImportArt.Neu
        : neu.Titel == vorhanden.Titel && neu.Beschreibung == vorhanden.Beschreibung && neu.Inhalt == vorhanden.Inhalt
          && neu.Sprache == vorhanden.Sprache && neu.Sammlung == vorhanden.Sammlung && neu.MitPlatzhaltern == vorhanden.MitPlatzhaltern
          && neu.Favorit == vorhanden.Favorit
          && neu.Tags.Order(StringComparer.OrdinalIgnoreCase).SequenceEqual(vorhanden.Tags.Order(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase)
            ? ImportArt.Gleich : ImportArt.Geaendert;
}
