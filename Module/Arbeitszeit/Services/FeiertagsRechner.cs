namespace Schreibtisch.Module.Arbeitszeit.Services;

public record Feiertag(string Kennung, DateOnly Datum, string Name);

/// <summary>Gesetzliche Feiertage, berechnet ohne Internet. Reine Funktionen.</summary>
public static class FeiertagsRechner
{
    public static readonly IReadOnlyDictionary<string, string> Bundeslaender = new Dictionary<string, string>
    {
        ["BW"] = "Baden-Württemberg", ["BY"] = "Bayern", ["BE"] = "Berlin", ["BB"] = "Brandenburg",
        ["HB"] = "Bremen", ["HH"] = "Hamburg", ["HE"] = "Hessen", ["MV"] = "Mecklenburg-Vorpommern",
        ["NI"] = "Niedersachsen", ["NW"] = "Nordrhein-Westfalen", ["RP"] = "Rheinland-Pfalz", ["SL"] = "Saarland",
        ["SN"] = "Sachsen", ["ST"] = "Sachsen-Anhalt", ["SH"] = "Schleswig-Holstein", ["TH"] = "Thüringen",
    };

    /// <summary>Gaußsche Osterformel (gregorianisch, Fassung nach Meeus).</summary>
    public static DateOnly Ostersonntag(int jahr)
    {
        int a = jahr % 19, b = jahr / 100, c = jahr % 100;
        int d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
        int h = (19 * a + b - d - g + 15) % 30;
        int i = c / 4, k = c % 4;
        int l = (32 + 2 * e + 2 * i - h - k) % 7;
        int m = (a + 11 * h + 22 * l) / 451;
        return new DateOnly(jahr, (h + l - 7 * m + 114) / 31, (h + l - 7 * m + 114) % 31 + 1);
    }

    public static List<Feiertag> Feiertage(int jahr, string bundesland, IReadOnlySet<string>? abgeschaltet = null)
    {
        var ostern = Ostersonntag(jahr);
        var liste = new List<Feiertag>();
        void F(string kennung, DateOnly datum, string name, string? nur = null)
        {
            if (nur is null || nur.Split(' ').Contains(bundesland))
                liste.Add(new(kennung, datum, name));
        }
        DateOnly D(int monat, int tag) => new(jahr, monat, tag);

        F("neujahr", D(1, 1), "Neujahr");
        F("dreikoenige", D(1, 6), "Heilige Drei Könige", "BW BY ST");
        if (jahr >= 2019) F("frauentag", D(3, 8), "Internationaler Frauentag", jahr >= 2023 ? "BE MV" : "BE");
        F("karfreitag", ostern.AddDays(-2), "Karfreitag");
        F("ostermontag", ostern.AddDays(1), "Ostermontag");
        F("arbeit", D(5, 1), "Tag der Arbeit");
        F("himmelfahrt", ostern.AddDays(39), "Christi Himmelfahrt");
        F("pfingstmontag", ostern.AddDays(50), "Pfingstmontag");
        F("fronleichnam", ostern.AddDays(60), "Fronleichnam", "BW BY HE NW RP SL");
        F("mariae", D(8, 15), "Mariä Himmelfahrt", "BY SL");
        if (jahr >= 2019) F("weltkindertag", D(9, 20), "Weltkindertag", "TH");
        F("einheit", D(10, 3), "Tag der Deutschen Einheit");
        F("reformation", D(10, 31), "Reformationstag",
            jahr >= 2018 ? "BB HB HH MV NI SN ST SH TH" : "BB MV SN ST TH");
        F("allerheiligen", D(11, 1), "Allerheiligen", "BW BY NW RP SL");
        // Buß- und Bettag: der Mittwoch vor dem 23. November
        var bettag = D(11, 22);
        while (bettag.DayOfWeek != DayOfWeek.Wednesday) bettag = bettag.AddDays(-1);
        F("bettag", bettag, "Buß- und Bettag", "SN");
        F("weihnacht1", D(12, 25), "1. Weihnachtstag");
        F("weihnacht2", D(12, 26), "2. Weihnachtstag");

        return liste.Where(x => abgeschaltet?.Contains(x.Kennung) != true).OrderBy(x => x.Datum).ToList();
    }
}
