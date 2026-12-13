namespace Schreibtisch.Module.Arbeitszeit.Models;

public enum ZeitArt { Arbeit, Pause }

public enum AbwesenheitsWirkung
{
    /// <summary>Soll bleibt, das Tagessoll wird gutgeschrieben (Urlaub, Krank).</summary>
    Gutschrift,
    /// <summary>Soll des Tages ist 0 (Feiertag).</summary>
    SollEntfaellt,
    /// <summary>Nur Kennzeichnung, das Soll bleibt stehen (Überstundenfrei).</summary>
    NurMarkierung,
}

/// <summary>Zusammenhängender Zeitraum. Ende = null heißt „läuft gerade“.</summary>
public class Zeiteintrag
{
    public int Id { get; set; }
    public DateTime Beginn { get; set; }
    public DateTime? Ende { get; set; }
    public ZeitArt Art { get; set; }
    public int? OrtId { get; set; }
    public string? Notiz { get; set; }

    public Zeiteintrag Kopie() => (Zeiteintrag)MemberwiseClone();
}

public class Ort
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Farbrolle aus app.css (z. B. „blau“).</summary>
    public string Farbe { get; set; } = "blau";
    public string Symbol { get; set; } = "apartment";
    public bool Aktiv { get; set; } = true;
    public int Sortierung { get; set; }
}

public class Abwesenheitsart
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public AbwesenheitsWirkung Wirkung { get; set; }
    public bool ZaehltAlsUrlaub { get; set; }
    /// <summary>Eigener Zähler „Krankheitstage“.</summary>
    public bool ZaehltAlsKrank { get; set; }
    public string Farbe { get; set; } = "tuerkis";
    public string Symbol { get; set; } = "event";
    public bool Aktiv { get; set; } = true;
    public int Sortierung { get; set; }
}

/// <summary>Eine Zeile pro Tag. Halbtage: 1 = halber Tag, 2 = ganzer Tag.</summary>
public class Abwesenheit
{
    public int Id { get; set; }
    public DateOnly Datum { get; set; }
    public int ArtId { get; set; }
    public int Halbtage { get; set; } = 2;
    public string? Bezeichnung { get; set; }
    public Guid? ZeitraumId { get; set; }
}

/// <summary>Eigener freier Tag (Brückentag, Betriebsferien).</summary>
public class FreierTag
{
    public int Id { get; set; }
    public DateOnly Datum { get; set; }
    public string Bezeichnung { get; set; } = "";
    public int Halbtage { get; set; } = 2;
    public bool Jaehrlich { get; set; }
}

public class DeaktivierterFeiertag
{
    public int Id { get; set; }
    public string Bundesland { get; set; } = "";
    public string Kennung { get; set; } = "";
}

public class Urlaubsjahr
{
    public int Jahr { get; set; }
    public int AnspruchHalbtage { get; set; }
    public int UebertragHalbtage { get; set; }
}

/// <summary>Korrektur nur am Gesamtsaldo, nie an Tagen oder Wochen.</summary>
public class SaldoKorrektur
{
    public int Id { get; set; }
    public DateOnly Datum { get; set; }
    public int Minuten { get; set; }
    public string? Notiz { get; set; }
    public DateTime Angelegt { get; set; }
}

/// <summary>Soll ab einem Gültig-ab-Datum, damit spätere Änderungen die Vergangenheit nicht verfälschen.</summary>
public class ZeitModell
{
    public int Id { get; set; }
    public DateOnly GueltigAb { get; set; }
    public int WochenSollMinuten { get; set; } = 40 * 60;
    /// <summary>Bit je Wochentag (Bit 0 = Sonntag, wie <see cref="DayOfWeek"/>). Standard Mo–Fr.</summary>
    public int ArbeitstageMaske { get; set; } = 0b0111110;
    /// <summary>Optional eigenes Soll je Wochentag: 7 Minutenwerte ab Sonntag, mit Komma getrennt.</summary>
    public string? TagesSollJeWochentag { get; set; }
}

public class Einstellung
{
    public string Schluessel { get; set; } = "";
    public string Wert { get; set; } = "";
}
