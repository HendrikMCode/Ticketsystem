using Schreibtisch.Module.Arbeitszeit.Models;

namespace Schreibtisch.Module.Arbeitszeit.Services;

public record TagesAbwesenheit(Abwesenheit Eintrag, Abwesenheitsart Art);

public record Tag(
    DateOnly Datum,
    List<Zeiteintrag> Eintraege,
    TimeSpan Netto,
    Dictionary<int, TimeSpan> NettoJeOrt,
    TimeSpan Pause,
    TimeSpan Soll,
    TimeSpan Gutschrift,
    bool Arbeitstag,
    string? FreiName,
    int FreiHalbtage,
    List<TagesAbwesenheit> Abwesenheiten)
{
    public TimeSpan Ist => Netto + Gutschrift;
    public TimeSpan Saldo => Ist - Soll;
}

public record OrtAnteil(int OrtId, double Tage, int Prozent, TimeSpan Zeit);
public record Quote(int Arbeitstage, List<OrtAnteil> Anteile);
public record Konto(TimeSpan Startsaldo, TimeSpan AusZeiten, TimeSpan Korrekturen, DateOnly Bis)
{
    public TimeSpan Gesamt => Startsaldo + AusZeiten + Korrekturen;
}
public record Urlaubskonto(double Anspruch, double Uebertrag, double Genommen, double Geplant)
{
    public double Rest => Anspruch + Uebertrag - Genommen - Geplant;
}

/// <summary>
/// Momentaufnahme aller Daten mit allen Berechnungen (Tag, Saldo, Konto, Quote, Urlaub, Hinweise).
/// Liest keine Datenbank und keine Uhr – „Jetzt“ wird mitgegeben. Seiten rechnen nicht selbst.
/// </summary>
public class ZeitStand
{
    public required DateTime Jetzt { get; init; }
    public required Optionen Optionen { get; init; }
    public List<Zeiteintrag> Eintraege { get; init; } = [];
    public List<Ort> Orte { get; init; } = [];
    public List<Abwesenheitsart> Arten { get; init; } = [];
    public List<Abwesenheit> Abwesenheiten { get; init; } = [];
    public List<FreierTag> FreieTage { get; init; } = [];
    public List<DeaktivierterFeiertag> Deaktiviert { get; init; } = [];
    public List<ZeitModell> Modelle { get; init; } = [];
    public List<Urlaubsjahr> Urlaubsjahre { get; init; } = [];
    public List<SaldoKorrektur> Korrekturen { get; init; } = [];

    public DateOnly Heute => DateOnly.FromDateTime(Jetzt);
    public Zeiteintrag? Offen => Eintraege.FirstOrDefault(e => e.Ende is null);
    public IEnumerable<Ort> AktiveOrte => Orte.Where(o => o.Aktiv).OrderBy(o => o.Sortierung);
    public Ort OrtVon(int? id) => Orte.FirstOrDefault(o => o.Id == id) ?? new Ort { Name = "?", Symbol = "help", Farbe = "grau" };

    private Dictionary<DateOnly, List<Zeiteintrag>>? jeTag;
    private readonly Dictionary<int, Dictionary<DateOnly, Feiertag>> feiertage = new();
    private readonly Dictionary<DateOnly, Tag> cache = new();

    // ── Feiertage und Soll ─────────────────────────────────────
    public Dictionary<DateOnly, Feiertag> Feiertage(int jahr)
    {
        if (feiertage.TryGetValue(jahr, out var f)) return f;
        var aus = Deaktiviert.Where(d => d.Bundesland == Optionen.Bundesland).Select(d => d.Kennung).ToHashSet();
        f = FeiertagsRechner.Feiertage(jahr, Optionen.Bundesland, aus).GroupBy(x => x.Datum)
            .ToDictionary(g => g.Key, g => g.First());
        return feiertage[jahr] = f;
    }

    private (string? Name, int Halbtage) Frei(DateOnly d)
    {
        if (Feiertage(d.Year).TryGetValue(d, out var f)) return (f.Name, 2);
        var eigen = FreieTage
            .Where(t => t.Datum == d || (t.Jaehrlich && t.Datum <= d && t.Datum.Month == d.Month && t.Datum.Day == d.Day))
            .OrderByDescending(t => t.Halbtage).FirstOrDefault();
        return eigen is null ? (null, 0) : (eigen.Bezeichnung, eigen.Halbtage);
    }

    private ZeitModell Modell(DateOnly d) =>
        Modelle.Where(m => m.GueltigAb <= d).MaxBy(m => m.GueltigAb) ?? Modelle.MinBy(m => m.GueltigAb) ?? new ZeitModell();

    public bool IstArbeitstag(DateOnly d) => (Modell(d).ArbeitstageMaske & (1 << (int)d.DayOfWeek)) != 0;

    /// <summary>Tagessoll ohne Feiertage und Abwesenheiten.</summary>
    public TimeSpan Tagessoll(DateOnly d)
    {
        var m = Modell(d);
        if (!IstArbeitstag(d)) return TimeSpan.Zero;
        var teile = m.TagesSollJeWochentag?.Split(',');
        if (teile is { Length: 7 } && int.TryParse(teile[(int)d.DayOfWeek], out var min)) return TimeSpan.FromMinutes(min);
        var anzahl = System.Numerics.BitOperations.PopCount((uint)m.ArbeitstageMaske);
        return TimeSpan.FromMinutes((double)m.WochenSollMinuten / anzahl);
    }

    public DateOnly Wochenanfang(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek - (int)Optionen.Wochenstart + 7) % 7));

    // ── Tagesrechnung ──────────────────────────────────────────
    public TimeSpan Dauer(Zeiteintrag e)
    {
        var dauer = (e.Ende ?? Jetzt) - e.Beginn;
        return dauer < TimeSpan.Zero ? TimeSpan.Zero : dauer;
    }

    public Tag Tag(DateOnly d)
    {
        if (cache.TryGetValue(d, out var vorhanden)) return vorhanden;
        jeTag ??= Eintraege.GroupBy(e => DateOnly.FromDateTime(e.Beginn))
            .ToDictionary(g => g.Key, g => g.OrderBy(e => e.Beginn).ToList());
        var eintraege = jeTag.GetValueOrDefault(d) ?? [];

        var jeOrt = eintraege.Where(e => e.Art == ZeitArt.Arbeit)
            .GroupBy(e => e.OrtId ?? 0)
            .ToDictionary(g => g.Key, g => g.Aggregate(TimeSpan.Zero, (s, e) => s + Dauer(e)));
        var netto = jeOrt.Values.Aggregate(TimeSpan.Zero, (s, x) => s + x);
        var pause = eintraege.Where(e => e.Art == ZeitArt.Pause).Aggregate(TimeSpan.Zero, (s, e) => s + Dauer(e));

        // Automatischer Abzug nur, wenn weder ein Pause-Eintrag noch eine Lücke vorliegt
        if (Optionen.Pausenabzug && pause == TimeSpan.Zero && !HatLuecke(eintraege))
        {
            var minuten = netto.TotalHours > Optionen.LangePauseAbStunden ? Optionen.LangePauseMinuten
                : netto.TotalHours > Optionen.PauseAbStunden ? Optionen.PauseMinuten : 0;
            if (minuten > 0)
            {
                pause = TimeSpan.FromMinutes(minuten);
                var faktor = (netto - pause) / netto;
                jeOrt = jeOrt.ToDictionary(x => x.Key, x => x.Value * faktor);
                netto -= pause;
            }
        }

        var tagessoll = Tagessoll(d);
        var (freiName, freiHalbtage) = Frei(d);
        var abwesend = Abwesenheiten.Where(a => a.Datum == d)
            .Join(Arten, a => a.ArtId, art => art.Id, (a, art) => new TagesAbwesenheit(a, art)).ToList();

        var entfaellt = freiHalbtage
            + abwesend.Where(a => a.Art.Wirkung == AbwesenheitsWirkung.SollEntfaellt).Sum(a => a.Eintrag.Halbtage);
        var soll = tagessoll * (Math.Max(0, 2 - entfaellt) / 2.0);
        var gutschrift = tagessoll * (abwesend.Where(a => a.Art.Wirkung == AbwesenheitsWirkung.Gutschrift)
            .Sum(a => a.Eintrag.Halbtage) / 2.0);
        if (gutschrift > soll) gutschrift = soll;

        return cache[d] = new Tag(d, eintraege, netto, jeOrt, pause, soll, gutschrift,
            IstArbeitstag(d), freiName, freiHalbtage, abwesend);
    }

    private static bool HatLuecke(List<Zeiteintrag> e) =>
        e.Zip(e.Skip(1)).Any(p => p.First.Ende is { } ende && p.Second.Beginn > ende);

    public List<Tag> Tage(DateOnly von, DateOnly bis)
    {
        var liste = new List<Tag>();
        for (var d = von; d <= bis; d = d.AddDays(1)) liste.Add(Tag(d));
        return liste;
    }

    // ── Saldo und Konto ────────────────────────────────────────
    /// <summary>Zählt heute schon? „Laufend“ immer, sonst erst, wenn gegangen wurde.</summary>
    public bool HeuteZaehlt => Optionen.KontoLaufend || (Offen is null && Tag(Heute).Eintraege.Count > 0);

    public DateOnly AbgeschlossenBis => HeuteZaehlt ? Heute : Heute.AddDays(-1);

    /// <summary>Ist − Soll der abgeschlossenen Tage ab Startdatum. Ohne Korrekturen.</summary>
    public TimeSpan Saldo(DateOnly von, DateOnly bis)
    {
        if (von < Optionen.Startdatum) von = Optionen.Startdatum;
        if (bis > AbgeschlossenBis) bis = AbgeschlossenBis;
        return von > bis ? TimeSpan.Zero : Tage(von, bis).Aggregate(TimeSpan.Zero, (s, t) => s + t.Saldo);
    }

    /// <summary>Gesamtsaldo. Nur hier fließen Korrekturen ein.</summary>
    public Konto Konto() => new(
        TimeSpan.FromMinutes(Optionen.StartsaldoMinuten),
        Saldo(Optionen.Startdatum, AbgeschlossenBis),
        TimeSpan.FromMinutes(Korrekturen.Sum(k => k.Minuten)),
        AbgeschlossenBis);

    // ── Quote nach Orten ───────────────────────────────────────
    /// <summary>Jeder Tag mit Arbeit zählt 1, gemischte Tage anteilig. Prozente ergeben zusammen 100.</summary>
    public static Quote QuoteAus(IEnumerable<Tag> tage)
    {
        var mitArbeit = tage.Where(t => t.Netto > TimeSpan.Zero).ToList();
        var anteile = mitArbeit.SelectMany(t => t.NettoJeOrt.Select(o => (o.Key, Tage: o.Value / t.Netto, Zeit: o.Value)))
            .GroupBy(x => x.Key)
            .Select(g => (Ort: g.Key, Tage: g.Sum(x => x.Tage), Zeit: g.Aggregate(TimeSpan.Zero, (s, x) => s + x.Zeit)))
            .OrderBy(x => x.Ort).ToList();
        if (mitArbeit.Count == 0) return new(0, []);

        // Verfahren der größten Reste
        var exakt = anteile.Select(a => a.Tage * 100 / mitArbeit.Count).ToList();
        var prozent = exakt.Select(x => (int)Math.Floor(x + 1e-9)).ToList();
        foreach (var i in Enumerable.Range(0, exakt.Count).OrderByDescending(i => exakt[i] - prozent[i]).Take(100 - prozent.Sum()))
            prozent[i]++;
        return new(mitArbeit.Count, anteile.Select((a, i) => new OrtAnteil(a.Ort, a.Tage, prozent[i], a.Zeit)).ToList());
    }

    public Quote Quote(DateOnly von, DateOnly bis) => QuoteAus(Tage(von, bis));

    /// <summary>Die letzten N Tage mit tatsächlicher Arbeit bis einschließlich heute.</summary>
    public Quote QuoteLetzteArbeitstage(int? anzahl = null) => QuoteAus(Eintraege
        .Where(e => e.Art == ZeitArt.Arbeit)
        .Select(e => DateOnly.FromDateTime(e.Beginn)).Where(d => d <= Heute)
        .Distinct().OrderByDescending(d => d)
        .Select(Tag).Where(t => t.Netto > TimeSpan.Zero)
        .Take(anzahl ?? Optionen.QuoteFenster));

    // ── Abwesenheiten und Urlaub ───────────────────────────────
    /// <summary>Tage eines Zeitraums, die einen Eintrag bekommen: ohne Wochenenden und ganze Feiertage.</summary>
    public List<DateOnly> AbwesenheitsTage(DateOnly von, DateOnly bis)
    {
        var liste = new List<DateOnly>();
        for (var d = von; d <= bis; d = d.AddDays(1))
            if (IstArbeitstag(d) && Frei(d).Halbtage < 2) liste.Add(d);
        return liste;
    }

    public Urlaubskonto Urlaubskonto(int jahr)
    {
        var j = Urlaubsjahre.FirstOrDefault(u => u.Jahr == jahr);
        var urlaub = Arten.Where(a => a.ZaehltAlsUrlaub).Select(a => a.Id).ToHashSet();
        var tage = Abwesenheiten.Where(a => a.Datum.Year == jahr && urlaub.Contains(a.ArtId)).ToList();
        return new((j?.AnspruchHalbtage ?? 0) / 2.0, (j?.UebertragHalbtage ?? 0) / 2.0,
            tage.Where(a => a.Datum <= Heute).Sum(a => a.Halbtage) / 2.0,
            tage.Where(a => a.Datum > Heute).Sum(a => a.Halbtage) / 2.0);
    }

    public double Krankheitstage(int jahr)
    {
        var krank = Arten.Where(a => a.ZaehltAlsKrank).Select(a => a.Id).ToHashSet();
        return Abwesenheiten.Where(a => a.Datum.Year == jahr && krank.Contains(a.ArtId)).Sum(a => a.Halbtage) / 2.0;
    }

    // ── Hinweise (blockieren nichts) ───────────────────────────
    public List<string> Hinweise(DateOnly d)
    {
        var t = Tag(d);
        var liste = new List<string>();
        var o = Optionen;
        if (o.HinweisPause)
        {
            var pause = t.Pause + t.Eintraege.Where(e => e.Art == ZeitArt.Arbeit).Zip(t.Eintraege.Skip(1))
                .Aggregate(TimeSpan.Zero, (s, p) => p.First.Ende is { } x && p.Second.Beginn > x ? s + (p.Second.Beginn - x) : s);
            var noetig = t.Netto.TotalHours > o.LangePauseAbStunden ? o.LangePauseMinuten
                : t.Netto.TotalHours > o.PauseAbStunden ? o.PauseMinuten : 0;
            if (pause.TotalMinutes < noetig) liste.Add($"Pause fehlt: {noetig} Minuten sind vorgesehen.");
        }
        if (o.HinweisTagLang && t.Netto.TotalHours > o.MaxStundenProTag)
            liste.Add($"Der Tag ist länger als {o.MaxStundenProTag} Stunden.");
        if (o.HinweisRuhezeit && t.Eintraege.FirstOrDefault(e => e.Art == ZeitArt.Arbeit) is { } erster)
        {
            var davor = Eintraege.Where(e => e.Art == ZeitArt.Arbeit && e.Ende is not null && DateOnly.FromDateTime(e.Beginn) < d)
                .MaxBy(e => e.Ende);
            if (davor?.Ende is { } ende && (erster.Beginn - ende).TotalHours < o.RuhezeitStunden)
                liste.Add($"Weniger als {o.RuhezeitStunden} Stunden Ruhezeit seit dem letzten Gehen.");
        }
        if (o.HinweisFehlenderTag && d < Heute && d >= o.Startdatum && t.Soll > TimeSpan.Zero
            && t.Eintraege.Count == 0 && t.Abwesenheiten.Count == 0)
            liste.Add("Arbeitstag ohne Eintrag und ohne Abwesenheit.");
        return liste;
    }
}
