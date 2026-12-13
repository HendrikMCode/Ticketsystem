namespace Schreibtisch.Kern;

/// <summary>Ordner „Daten“ neben der App: eine SQLite-Datei je Modul, Sicherungen unter „Backups“.</summary>
public record AppPfade(string Daten)
{
    public string Datei(string name) => Path.Combine(Daten, name);
}
