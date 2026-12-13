using System.Globalization;
using System.Text;

namespace Schreibtisch.Module.Arbeitszeit.Services;

public static class Format
{
    /// <summary>„7:45“. Gerundet wird nur die Anzeige.</summary>
    public static string Dauer(TimeSpan t, int rundungSekunden = 60)
    {
        var s = (long)Math.Round(Math.Abs(t.TotalSeconds) / Math.Max(1, rundungSekunden), MidpointRounding.AwayFromZero)
                * Math.Max(1, rundungSekunden);
        var text = $"{s / 3600}:{s / 60 % 60:00}";
        return rundungSekunden < 60 ? $"{text}:{s % 60:00}" : text;
    }

    /// <summary>Immer mit Vorzeichen: „+1:30“, „−8:00“, „±0:00“.</summary>
    public static string Saldo(TimeSpan t, int rundungSekunden = 60)
    {
        var text = Dauer(t, rundungSekunden);
        var zeichen = text.All(c => c is '0' or ':') ? "±" : t < TimeSpan.Zero ? "−" : "+";
        return zeichen + text;
    }

    /// <summary>Liest „8“, „8:30“, „-1:15“, „1,5“ als Minuten.</summary>
    public static int? Minuten(string? eingabe)
    {
        var s = eingabe?.Trim().Replace('−', '-') ?? "";
        var vorzeichen = s.StartsWith('-') ? -1 : 1;
        s = s.TrimStart('+', '-');
        var teile = s.Split(':');
        if (teile.Length == 2 && int.TryParse(teile[0], out var h) && int.TryParse(teile[1], out var m) && h >= 0 && m is >= 0 and < 60)
            return vorzeichen * (h * 60 + m);
        if (teile.Length == 1 && decimal.TryParse(s.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var std)
            && std <= 100_000)
            return vorzeichen * (int)Math.Round(std * 60);
        return null;
    }

    /// <summary>CSV für Excel (Semikolon). Zellen, die wie Formeln beginnen, werden entschärft.</summary>
    public static string Csv(IEnumerable<IEnumerable<string?>> zeilen)
    {
        var sb = new StringBuilder();
        foreach (var z in zeilen)
            sb.AppendJoin(';', z.Select(wert =>
            {
                var w = wert ?? "";
                if (w.Length > 0 && w[0] is '=' or '+' or '-' or '@') w = "'" + w;
                return w.IndexOfAny([';', '"', '\n', '\r']) < 0 ? w : "\"" + w.Replace("\"", "\"\"") + "\"";
            })).Append("\r\n");
        return sb.ToString();
    }
}
