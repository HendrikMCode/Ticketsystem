using Schreibtisch.Module.Snippets.Models;

namespace Schreibtisch.Module.Snippets.Data;

public static class Standardwerte
{
    public static List<Sprache> Sprachen() => new (string Name, string Farbe, string? Endung)[]
    {
        ("Text", "", "txt"), ("SQL", "sql", "sql"), ("C#", "csharp", "cs"), ("Razor/HTML", "xml", "razor"),
        ("JavaScript", "javascript", "js"), ("TypeScript", "typescript", "ts"), ("JSON", "json", "json"),
        ("XML", "xml", "xml"), ("YAML", "yaml", "yml"), ("Bash", "bash", "sh"), ("PowerShell", "powershell", "ps1"),
        ("CSS", "css", "css"), ("Markdown", "markdown", "md"), ("Dockerfile", "dockerfile", null), ("Diff", "diff", "diff"),
    }
    .Select((s, i) => new Sprache { Anzeigename = s.Name, FarbKennung = s.Farbe, Endung = s.Endung, Sortierung = i + 1 })
    .ToList();
}
