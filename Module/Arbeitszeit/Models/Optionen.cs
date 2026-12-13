using System.Globalization;

namespace Schreibtisch.Module.Arbeitszeit.Models;

/// <summary>Alle fachlichen Einstellungen ohne Gültig-ab. Die Werte hier sind die Standardwerte.</summary>
public class Optionen
{
    public DateOnly Startdatum { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public int StartsaldoMinuten { get; set; }
    /// <summary>Kürzel wie „NW“, leer = nur bundesweite Feiertage.</summary>
    public string Bundesland { get; set; } = "";
    public int StandardOrtId { get; set; }
    public DayOfWeek Wochenstart { get; set; } = DayOfWeek.Monday;
    public int QuoteFenster { get; set; } = 30;
    public bool KontoLaufend { get; set; }
    /// <summary>Anzeige auf so viele Sekunden runden (1, 60, 300).</summary>
    public int RundungSekunden { get; set; } = 60;
    public bool RundenBeimErfassen { get; set; }

    public bool Pausenabzug { get; set; }
    public int PauseAbStunden { get; set; } = 6;
    public int PauseMinuten { get; set; } = 30;
    public int LangePauseAbStunden { get; set; } = 9;
    public int LangePauseMinuten { get; set; } = 45;

    public bool HinweisPause { get; set; } = true;
    public bool HinweisTagLang { get; set; } = true;
    public int MaxStundenProTag { get; set; } = 10;
    public bool HinweisRuhezeit { get; set; } = true;
    public int RuhezeitStunden { get; set; } = 11;
    public bool HinweisFehlenderTag { get; set; } = true;

    private static IEnumerable<System.Reflection.PropertyInfo> Felder =>
        typeof(Optionen).GetProperties().Where(p => p.CanWrite);

    public static Optionen Lesen(IReadOnlyDictionary<string, string> werte)
    {
        var o = new Optionen();
        foreach (var p in Felder)
        {
            if (!werte.TryGetValue(p.Name, out var text)) continue;
            var t = p.PropertyType;
            if (t == typeof(string)) p.SetValue(o, text);
            else if (t == typeof(int) && int.TryParse(text, CultureInfo.InvariantCulture, out var i)) p.SetValue(o, i);
            else if (t == typeof(bool) && bool.TryParse(text, out var b)) p.SetValue(o, b);
            else if (t == typeof(DateOnly) && DateOnly.TryParseExact(text, "yyyy-MM-dd", out var d)) p.SetValue(o, d);
            else if (t.IsEnum && Enum.TryParse(t, text, out var e)) p.SetValue(o, e);
        }
        return o;
    }

    public Dictionary<string, string> Schreiben() => Felder.ToDictionary(p => p.Name, p => p.GetValue(this) switch
    {
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        var w => Convert.ToString(w, CultureInfo.InvariantCulture) ?? "",
    });
}
