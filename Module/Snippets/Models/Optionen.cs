namespace Schreibtisch.Module.Snippets.Models;

public enum SnippetSortierung { ZuletztBenutzt, ZuletztGeaendert, Titel, AmHaeufigsten }

public class Optionen
{
    public int StandardSpracheId { get; set; }
    public bool AlsListe { get; set; }
    public SnippetSortierung Sortierung { get; set; } = SnippetSortierung.ZuletztBenutzt;
    public bool Zeilennummern { get; set; } = true;
    public bool Zeilenumbruch { get; set; }
    public int Tabbreite { get; set; } = 4;
    public int FavoritenInKachel { get; set; } = 5;
    public string Platzhalter { get; set; } = "{{Name}}";

    private static IEnumerable<System.Reflection.PropertyInfo> Felder => typeof(Optionen).GetProperties().Where(p => p.CanWrite);

    public static Optionen Lesen(IReadOnlyDictionary<string, string> werte)
    {
        var o = new Optionen();
        foreach (var p in Felder)
        {
            if (!werte.TryGetValue(p.Name, out var text)) continue;
            if (p.PropertyType == typeof(string)) p.SetValue(o, text);
            else if (p.PropertyType == typeof(int) && int.TryParse(text, out var i)) p.SetValue(o, i);
            else if (p.PropertyType == typeof(bool) && bool.TryParse(text, out var b)) p.SetValue(o, b);
            else if (p.PropertyType.IsEnum && Enum.TryParse(p.PropertyType, text, out var e)) p.SetValue(o, e);
        }
        return o;
    }

    public Dictionary<string, string> Schreiben() => Felder.ToDictionary(p => p.Name, p => p.GetValue(this)?.ToString() ?? "");
}
