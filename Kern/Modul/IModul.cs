namespace Schreibtisch.Kern.Modul;

/// <summary>
/// Ein Modul der Rahmen-App. Angemeldet wird es ausdrücklich in Program.cs mit <c>AddModul&lt;…&gt;()</c>.
/// Module kennen den Kern, aber nicht einander.
/// </summary>
public interface IModul
{
    string Id { get; }
    string Name { get; }
    /// <summary>Material-Symbol für die Modulleiste.</summary>
    string Symbol { get; }
    string Basisroute { get; }
    int Reihenfolge { get; }

    /// <summary>Feste Menüeinträge. Module mit eigenem Menü (Zähler o. Ä.) liefern zusätzlich <see cref="Menue"/>.</summary>
    IReadOnlyList<NavigationsEintrag> Navigation => [];
    Type? Menue => null;

    /// <summary>null = keine Suche in der Kopfleiste.</summary>
    string? SuchePlatzhalter => null;
    /// <summary>Filtert die Seite (Pfad ohne führenden Schrägstrich) selbst über „?q=“?</summary>
    bool SucheAufSeite(string pfad) => false;
    /// <summary>Ziel der Suche, wenn die aktuelle Seite nicht selbst filtert.</summary>
    string SuchZiel(string? suche) => suche is null ? Basisroute : $"{Basisroute}?q={Uri.EscapeDataString(suche)}";

    Type? KopfleistenAktion => null;
    Type? StartKachel => null;
    Type? SeitenleistenWidget => null;
    Type? EinstellungenAbschnitt => null;

    void RegistriereDienste(IServiceCollection dienste, IConfiguration konfig);
    /// <summary>Datenbank anlegen bzw. aktualisieren.</summary>
    Task InitialisiereAsync(IServiceProvider dienste);
    void MappeEndpunkte(IEndpointRouteBuilder app) { }
}

public record NavigationsEintrag(string Titel, string Symbol, string Route, bool NurExakt = false);
