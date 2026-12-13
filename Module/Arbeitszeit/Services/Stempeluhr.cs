using Schreibtisch.Module.Arbeitszeit.Models;

namespace Schreibtisch.Module.Arbeitszeit.Services;

/// <summary>Regeln für Kommen, Gehen, Pause, Ortswechsel und das Speichern von Einträgen. Reine Funktionen.</summary>
public static class Stempeluhr
{
    public static Zeiteintrag Kommen(Zeiteintrag? offen, int ortId, DateTime jetzt)
    {
        if (offen is not null) throw new InvalidOperationException("Es läuft bereits ein Eintrag.");
        return new() { Beginn = jetzt, Art = ZeitArt.Arbeit, OrtId = ortId };
    }

    public static void Gehen(Zeiteintrag? offen, DateTime jetzt) => Schliessen(Laufend(offen), jetzt);

    public static Zeiteintrag PauseStarten(Zeiteintrag? offen, DateTime jetzt)
    {
        var a = Laufend(offen);
        if (a.Art != ZeitArt.Arbeit) throw new InvalidOperationException("Es läuft keine Arbeit.");
        Schliessen(a, jetzt);
        return new() { Beginn = jetzt, Art = ZeitArt.Pause };
    }

    public static Zeiteintrag PauseBeenden(Zeiteintrag? offen, int ortId, DateTime jetzt)
    {
        var p = Laufend(offen);
        if (p.Art != ZeitArt.Pause) throw new InvalidOperationException("Es läuft keine Pause.");
        Schliessen(p, jetzt);
        return new() { Beginn = jetzt, Art = ZeitArt.Arbeit, OrtId = ortId };
    }

    public static Zeiteintrag OrtWechseln(Zeiteintrag? offen, int ortId, DateTime jetzt)
    {
        var a = Laufend(offen);
        if (a.Art != ZeitArt.Arbeit) throw new InvalidOperationException("Der Ort lässt sich nur während der Arbeit wechseln.");
        if (a.OrtId == ortId) throw new InvalidOperationException("Dieser Ort ist schon gewählt.");
        Schliessen(a, jetzt);
        return new() { Beginn = jetzt, Art = ZeitArt.Arbeit, OrtId = ortId };
    }

    private static Zeiteintrag Laufend(Zeiteintrag? offen) =>
        offen ?? throw new InvalidOperationException("Es läuft kein Eintrag.");

    private static void Schliessen(Zeiteintrag e, DateTime jetzt) => e.Ende = jetzt < e.Beginn ? e.Beginn : jetzt;

    /// <summary>Fehlertext oder null, wenn der Eintrag so gespeichert werden darf.</summary>
    public static string? Pruefen(Zeiteintrag neu, IEnumerable<Zeiteintrag> vorhandene, DateTime jetzt)
    {
        if (neu.Ende is { } ende && ende <= neu.Beginn) return "Das Ende muss nach dem Beginn liegen.";
        if (neu.Ende is null && neu.Beginn > jetzt) return "Ein laufender Eintrag kann nicht in der Zukunft beginnen.";
        if (neu.Art == ZeitArt.Arbeit && neu.OrtId is null) return "Bitte einen Ort wählen.";
        var andere = vorhandene.Where(e => e.Id != neu.Id).ToList();
        if (neu.Ende is null && andere.Any(e => e.Ende is null)) return "Es läuft bereits ein Eintrag.";
        var bis = neu.Ende ?? DateTime.MaxValue;
        var kollision = andere.FirstOrDefault(e => neu.Beginn < (e.Ende ?? DateTime.MaxValue) && e.Beginn < bis);
        return kollision is null ? null
            : $"Überschneidet sich mit dem Eintrag ab {kollision.Beginn:dd.MM.yyyy HH:mm}.";
    }
}
