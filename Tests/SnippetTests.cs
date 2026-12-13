using Schreibtisch.Module.Snippets.Models;
using Schreibtisch.Module.Snippets.Services;
using static Pruefe;

static class SnippetTests
{
    public static void Alle()
    {
        const string s = "{{Name}}";
        var text = "SELECT * FROM {{Tabelle}} WHERE M = '{{Mandant:100}}' -- {{Tabelle}}";
        var p = PlatzhalterRechner.Finden(text, s);
        Gleich(2, p.Count, "jeder Name einmal");
        Gleich("100", p[1].Vorgabe, "Vorgabe");
        Gleich("SELECT * FROM T WHERE M = '' -- T",
            PlatzhalterRechner.Ersetzen(text, s, new Dictionary<string, string> { ["Tabelle"] = "T", ["Mandant"] = "" }), "ersetzen, leerer Wert");
        Gleich(1, PlatzhalterRechner.Finden("{{Mein Name}}", s).Count, "Name mit Leerzeichen");
        Gleich(0, PlatzhalterRechner.Finden("{{{x}}} {{ a.b }} {{ }} ${{ matrix.os }}", s).Count, "fremde Klammern bleiben");
        Gleich("A", PlatzhalterRechner.Finden("<<A>>", "<<Name>>")[0].Name, "andere Schreibweise");
        Gleich("x=1", PlatzhalterRechner.Ersetzen("x=${a}", "${Name}", new Dictionary<string, string> { ["a"] = "1" }), "Dollar-Schreibweise");

        static SnippetAnsicht A(string titel, string inhalt, params string[] tags) =>
            new(new Snippet { Titel = titel, Inhalt = inhalt }, tags.ToList());
        var alle = new[] { A("Backup", "docker compose cp", "Docker"), A("Docker aufräumen", "docker system prune"), A("Rabatt", "50% _x_ 'y' \\z", "SQL") };
        List<SnippetAnsicht> Suche(SnippetFilter f) => SnippetSuche.Anwenden(alle, f, SnippetSortierung.Titel);
        Gleich("Docker aufräumen", Suche(new("docker"))[0].Snippet.Titel, "Titeltreffer oben");
        Gleich(1, Suche(new("docker prune")).Count, "mehrere Wörter (UND)");
        foreach (var sonder in new[] { "%", "_", "'", "\\" }) Gleich(1, Suche(new(sonder)).Count, $"Sonderzeichen {sonder}");
        Gleich(1, Suche(new(Tags: ["docker"])).Count, "Tag ohne Groß-/Kleinschreibung");
        Gleich(1, SnippetSuche.Tags(["SQL", "sql", " sql ", ""]).Count, "Tags vereinheitlicht");
        Gleich("1\n2\n…", SnippetSuche.Auszug("1\r\n2\r\n3", 2), "Auszug");

        var e = new ExportSnippet(Guid.NewGuid(), "T", null, "SQL", null, ["a", "B"], "<x> ä\n\ty", true, false, DateTime.Today, DateTime.Today);
        var datei = new ExportDatei(1, [], [], ["a", "B"], [e]);
        var gelesen = SnippetTransfer.Lesen(SnippetTransfer.Schreiben(datei), 1000).Snippets[0];
        Gleich(e.Inhalt, gelesen.Inhalt, "Rundlauf Inhalt");
        Gleich(ImportArt.Gleich, SnippetTransfer.Vergleichen(gelesen, e with { Tags = ["b", "A"] }), "gleich");
        Gleich(ImportArt.Geaendert, SnippetTransfer.Vergleichen(gelesen, e with { Inhalt = "z" }), "geändert");
        Gleich(ImportArt.Neu, SnippetTransfer.Vergleichen(gelesen, null), "neu");
        Wirft(() => SnippetTransfer.Lesen("kaputt", 10), "ungültiges JSON");
        Wirft(() => SnippetTransfer.Lesen("{}", 10), "falsche Datei");
        Wirft(() => SnippetTransfer.Lesen(SnippetTransfer.Schreiben(datei), 3), "zu groß");
    }
}
