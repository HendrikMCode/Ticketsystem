namespace Schreibtisch.Module.Snippets.Models;

public class Snippet
{
    public int Id { get; set; }
    /// <summary>Stabile Kennung für Export und Import.</summary>
    public Guid Kennung { get; set; } = Guid.NewGuid();
    public string Titel { get; set; } = "";
    public string? Beschreibung { get; set; }
    public int SpracheId { get; set; }
    public string Inhalt { get; set; } = "";
    public bool MitPlatzhaltern { get; set; }
    public bool Favorit { get; set; }
    public int? SammlungId { get; set; }
    public int KopierAnzahl { get; set; }
    public DateTime? ZuletztBenutzt { get; set; }
    public DateTime Angelegt { get; set; }
    public DateTime Geaendert { get; set; }
}

public class Sammlung
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Symbol { get; set; } = "folder";
    public int Sortierung { get; set; }
}

public class Tag
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class SnippetTag
{
    public int SnippetId { get; set; }
    public int TagId { get; set; }
}

public class Sprache
{
    public int Id { get; set; }
    public string Anzeigename { get; set; } = "";
    /// <summary>Name für highlight.js, leer = ohne Farbgebung.</summary>
    public string FarbKennung { get; set; } = "";
    public string? Endung { get; set; }
    public bool Aktiv { get; set; } = true;
    public int Sortierung { get; set; }
}

public class Einstellung
{
    public string Schluessel { get; set; } = "";
    public string Wert { get; set; } = "";
}
