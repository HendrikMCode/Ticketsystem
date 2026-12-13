namespace Schreibtisch.Kern;

/// <summary>Weiterleitungen von den Adressen vor dem Umbau zur Rahmen-App.</summary>
public static class AlteAdressen
{
    private static readonly string[] UebersichtParameter =
        ["filter", "q", "status", "sort", "erhalten", "faellig", "erinnerung", "erledigt", "geaendert"];

    /// <returns>Neuer Pfad oder null, wenn nicht umgeleitet wird. „/“ ohne Filter ist die Startseite.</returns>
    public static string? Ziel(string? pfad, IEnumerable<string> parameter) => pfad?.TrimEnd('/').ToLowerInvariant() switch
    {
        "/board" => "/tickets/board",
        "/taskboard" => "/tickets/taskboard",
        "/statistik" => "/tickets/statistik",
        "" when parameter.Any(p => UebersichtParameter.Contains(p, StringComparer.OrdinalIgnoreCase)) => "/tickets",
        _ => null,
    };
}
