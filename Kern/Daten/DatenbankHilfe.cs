using System.Data.Common;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace Schreibtisch.Kern.Daten;

/// <summary>Datenbankdateien anlegen, ergänzen und vorher sichern – für alle Module.</summary>
public static partial class DatenbankHilfe
{
    /// <summary>
    /// Legt die Datei an bzw. ergänzt fehlende Tabellen. Vor einer Ergänzung wird eine Sicherung geschrieben.
    /// Neue Spalten in vorhandenen Tabellen ergänzt das Modul selbst.
    /// </summary>
    /// <returns>true, wenn die Datenbank neu angelegt wurde.</returns>
    public static bool Aktualisieren(DbContext db, string datenOrdner, string name, ILogger logger)
    {
        if (db.Database.EnsureCreated()) return true;

        var verbindung = db.Database.GetDbConnection();
        verbindung.Open();
        try
        {
            var fehlend = db.Database.GenerateCreateScript()
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(sql => (sql, treffer: ErzeugteTabelle().Match(sql)))
                .Where(x => x.treffer.Success && !TabelleVorhanden(verbindung, x.treffer.Groups["t"].Value))
                .ToList();
            if (fehlend.Count == 0) return false;

            Sichern(verbindung, datenOrdner, $"{name}-vor-erweiterung", logger);
            var neueTabellen = fehlend.Select(f => f.treffer.Groups["t"].Value).ToHashSet();
            foreach (var (sql, _) in fehlend) Ausfuehren(verbindung, sql);
            // Indizes der neuen Tabellen
            foreach (var sql in db.Database.GenerateCreateScript()
                         .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var index = ErzeugterIndex().Match(sql);
                if (index.Success && neueTabellen.Contains(index.Groups["t"].Value)) Ausfuehren(verbindung, sql);
            }
            return false;
        }
        finally
        {
            verbindung.Close();
        }
    }

    [GeneratedRegex("^CREATE TABLE \"(?<t>[^\"]+)\"")]
    private static partial Regex ErzeugteTabelle();

    [GeneratedRegex("^CREATE (UNIQUE )?INDEX \"[^\"]+\" ON \"(?<t>[^\"]+)\"")]
    private static partial Regex ErzeugterIndex();

    public static bool TabelleVorhanden(DbConnection verbindung, string name)
    {
        using var cmd = verbindung.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name";
        Parameter(cmd, "$name", name);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public static bool SpalteVorhanden(DbConnection verbindung, string tabelle, string spalte)
    {
        using var cmd = verbindung.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM pragma_table_info($tabelle) WHERE name = $spalte";
        Parameter(cmd, "$tabelle", tabelle);
        Parameter(cmd, "$spalte", spalte);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    private static void Parameter(DbCommand cmd, string name, string wert)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = wert;
        cmd.Parameters.Add(p);
    }

    /// <summary>Konsistente Kopie der Datenbank (SQLite „VACUUM INTO“) nach Daten/Backups.</summary>
    public static void Sichern(DbConnection verbindung, string datenOrdner, string anlass, ILogger logger)
    {
        var ordner = Path.Combine(datenOrdner, "Backups");
        Directory.CreateDirectory(ordner);
        var ziel = Path.Combine(ordner, $"{anlass}-{DateTime.Now:yyyy-MM-dd_HH-mm-ss-fff}.db");
        Ausfuehren(verbindung, $"VACUUM INTO '{ziel.Replace("'", "''")}'");
        logger.LogInformation("Sicherungskopie angelegt: {Ziel}", ziel);
    }

    public static void Ausfuehren(DbConnection verbindung, string sql)
    {
        using var cmd = verbindung.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }
}
