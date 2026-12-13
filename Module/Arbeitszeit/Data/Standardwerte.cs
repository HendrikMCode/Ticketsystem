using Schreibtisch.Module.Arbeitszeit.Models;

namespace Schreibtisch.Module.Arbeitszeit.Data;

/// <summary>Werte beim ersten Start und für „Auf Standard zurücksetzen“.</summary>
public static class Standardwerte
{
    public static List<Ort> Orte() =>
    [
        new() { Name = "Büro", Farbe = "blau", Symbol = "apartment", Sortierung = 1 },
        new() { Name = "Homeoffice", Farbe = "orange", Symbol = "home", Sortierung = 2 },
    ];

    public static List<Abwesenheitsart> Arten() =>
    [
        new() { Name = "Urlaub", Wirkung = AbwesenheitsWirkung.Gutschrift, ZaehltAlsUrlaub = true, Farbe = "tuerkis", Symbol = "wb_sunny", Sortierung = 1 },
        new() { Name = "Krank", Wirkung = AbwesenheitsWirkung.Gutschrift, ZaehltAlsKrank = true, Farbe = "bernstein", Symbol = "medical_services", Sortierung = 2 },
        new() { Name = "Feiertag", Wirkung = AbwesenheitsWirkung.SollEntfaellt, Farbe = "violett", Symbol = "flag", Sortierung = 3 },
        new() { Name = "Überstundenfrei", Wirkung = AbwesenheitsWirkung.NurMarkierung, Farbe = "rosa", Symbol = "timer_off", Sortierung = 4 },
    ];

    public static ZeitModell Modell(DateOnly ab) => new() { GueltigAb = ab };

    public static readonly string[] Farben = ["blau", "orange", "tuerkis", "bernstein", "violett", "rosa", "gruen", "grau"];
}
