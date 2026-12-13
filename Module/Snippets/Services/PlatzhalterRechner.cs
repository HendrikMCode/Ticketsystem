using System.Text.RegularExpressions;

namespace Schreibtisch.Module.Snippets.Services;

public record Platzhalter(string Name, string Vorgabe);

/// <summary>Findet und ersetzt Platzhalter wie {{Name}} oder {{Name:Vorgabe}}. Reine Funktionen.</summary>
public static class PlatzhalterRechner
{
    /// <summary>Muster aus der Schreibweise, z. B. „{{Name}}“, „&lt;&lt;Name&gt;&gt;“ oder „${Name}“.</summary>
    private static Regex Muster(string schreibweise)
    {
        var i = schreibweise.IndexOf("Name", StringComparison.Ordinal);
        if (i <= 0 || i + 4 >= schreibweise.Length) (schreibweise, i) = ("{{Name}}", 2);
        var auf = schreibweise[..i];
        var zu = schreibweise[(i + 4)..];
        // Die Wächter lassen längere Klammerfolgen wie {{{x}}} unangetastet
        return new Regex(
            $@"(?<!{Regex.Escape(auf[..1])}){Regex.Escape(auf)}(?<name>[\p{{L}}\p{{N}}_ ]+)(?::(?<vorgabe>[^\r\n]*?))?{Regex.Escape(zu)}(?!{Regex.Escape(zu[^1..])})",
            RegexOptions.None, TimeSpan.FromSeconds(2));
    }

    /// <summary>Jeder Name einmal, in der Reihenfolge des ersten Vorkommens.</summary>
    public static List<Platzhalter> Finden(string inhalt, string schreibweise)
    {
        var liste = new List<Platzhalter>();
        foreach (Match m in Muster(schreibweise).Matches(inhalt))
        {
            var name = m.Groups["name"].Value.Trim();
            if (name.Length == 0) continue;
            var vorgabe = m.Groups["vorgabe"].Value;
            var i = liste.FindIndex(p => p.Name == name);
            if (i < 0) liste.Add(new(name, vorgabe));
            else if (liste[i].Vorgabe.Length == 0) liste[i] = liste[i] with { Vorgabe = vorgabe };
        }
        return liste;
    }

    public static string Ersetzen(string inhalt, string schreibweise, IReadOnlyDictionary<string, string> werte) =>
        Muster(schreibweise).Replace(inhalt, m =>
            werte.TryGetValue(m.Groups["name"].Value.Trim(), out var wert) ? wert : m.Value);
}
