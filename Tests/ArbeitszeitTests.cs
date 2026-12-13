using Schreibtisch.Kern;
using Schreibtisch.Module.Arbeitszeit.Models;
using Schreibtisch.Module.Arbeitszeit.Services;
using static Pruefe;

static class ArbeitszeitTests
{
    const int Buero = 1, Home = 2, Urlaub = 1, Krank = 2, Feier = 3, Frei = 4;
    static DateOnly D(int m, int t, int j = 2026) => new(j, m, t);
    static DateTime Z(int m, int t, int h, int min = 0) => new(2026, m, t, h, min, 0);
    static TimeSpan H(double h) => TimeSpan.FromHours(h);
    static Zeiteintrag A(DateTime von, DateTime? bis, int ort = Buero) => new() { Beginn = von, Ende = bis, OrtId = ort };
    static Zeiteintrag P(DateTime von, DateTime bis) => new() { Beginn = von, Ende = bis, Art = ZeitArt.Pause };

    static ZeitStand Stand(DateTime jetzt, Action<ZeitStand>? fuellen = null, Optionen? o = null)
    {
        var s = new ZeitStand
        {
            Jetzt = jetzt,
            Optionen = o ?? new Optionen { Startdatum = D(6, 1), Bundesland = "NW" },
            Modelle = [new() { GueltigAb = D(1, 1, 2020) }],
            Orte = [new() { Id = Buero }, new() { Id = Home }],
            Arten =
            [
                new() { Id = Urlaub, Wirkung = AbwesenheitsWirkung.Gutschrift, ZaehltAlsUrlaub = true },
                new() { Id = Krank, Wirkung = AbwesenheitsWirkung.Gutschrift, ZaehltAlsKrank = true },
                new() { Id = Feier, Wirkung = AbwesenheitsWirkung.SollEntfaellt },
                new() { Id = Frei, Wirkung = AbwesenheitsWirkung.NurMarkierung },
            ],
        };
        fuellen?.Invoke(s);
        return s;
    }

    public static void Alle()
    {
        Feiertage(); Stempeln(); Tagesrechnung(); Konto(); Quote(); Urlaubskonto(); Sonstiges();
    }

    static void Feiertage()
    {
        Gleich(D(3, 31, 2024), FeiertagsRechner.Ostersonntag(2024), "Ostern 2024");
        Gleich(D(4, 20, 2025), FeiertagsRechner.Ostersonntag(2025), "Ostern 2025");
        Gleich(D(4, 5), FeiertagsRechner.Ostersonntag(2026), "Ostern 2026");
        var nw = FeiertagsRechner.Feiertage(2026, "NW").Select(f => f.Datum).ToList();
        foreach (var d in new[] { D(4, 3), D(4, 6), D(5, 14), D(5, 25), D(6, 4), D(11, 1) })
            Gleich(true, nw.Contains(d), $"Feiertag NW {d}");
        var sn = FeiertagsRechner.Feiertage(2026, "SN").Select(f => f.Datum).ToList();
        Gleich(true, sn.Contains(D(11, 18)), "Buß- und Bettag");
        Gleich(false, sn.Contains(D(6, 4)), "kein Fronleichnam in Sachsen");
        Gleich(9, FeiertagsRechner.Feiertage(2026, "").Count, "nur bundesweite ohne Bundesland");
        Gleich(false, FeiertagsRechner.Feiertage(2026, "NW", new HashSet<string> { "fronleichnam" })
            .Any(f => f.Datum == D(6, 4)), "abgeschalteter Feiertag");
        var s = Stand(Z(12, 31, 12), x => x.FreieTage.Add(new() { Datum = D(12, 24, 2025), Halbtage = 1, Jaehrlich = true, Bezeichnung = "Heiligabend" }));
        Gleich(H(4), s.Tag(D(12, 24)).Soll, "jährlich wiederkehrender halber Tag");
    }

    static void Stempeln()
    {
        var offen = Stempeluhr.Kommen(null, Buero, Z(6, 8, 8));
        Wirft(() => Stempeluhr.Kommen(offen, Buero, Z(6, 8, 9)), "zweites Kommen");
        var pause = Stempeluhr.PauseStarten(offen, Z(6, 8, 12));
        Gleich(Z(6, 8, 12), offen.Ende!.Value, "Pause schließt Arbeit");
        Wirft(() => Stempeluhr.PauseStarten(pause, Z(6, 8, 12)), "Pause in der Pause");
        var weiter = Stempeluhr.PauseBeenden(pause, Buero, Z(6, 8, 13));
        var home = Stempeluhr.OrtWechseln(weiter, Home, Z(6, 8, 15));
        Stempeluhr.Gehen(home, Z(6, 8, 17));
        var s = Stand(Z(6, 8, 18), x => x.Eintraege.AddRange([offen, pause, weiter, home]));
        Gleich(H(8), s.Tag(D(6, 8)).Netto, "Netto mit Pause und Ortswechsel");
        Gleich(H(1), s.Tag(D(6, 8)).Pause, "Pausenzeit");

        var alt = new Zeiteintrag { Id = 1, Beginn = Z(6, 8, 8), Ende = Z(6, 8, 12), OrtId = Buero };
        string? P2(DateTime von, DateTime? bis) =>
            Stempeluhr.Pruefen(new() { Beginn = von, Ende = bis, OrtId = Buero }, [alt], Z(6, 8, 18));
        Gleich(true, P2(Z(6, 8, 11), Z(6, 8, 13)) is not null, "Überlappung");
        Gleich(true, P2(Z(6, 8, 13), Z(6, 8, 13)) is not null, "Ende nicht nach Beginn");
        Gleich(null, P2(Z(6, 8, 12), Z(6, 8, 13)), "direkt anschließend ist erlaubt");
        Gleich(true, P2(Z(6, 8, 7), null) is not null, "offen vor vorhandenem Eintrag");
    }

    static void Tagesrechnung()
    {
        var s = Stand(Z(6, 30, 12), x =>
        {
            x.Abwesenheiten.AddRange(
            [
                new() { Datum = D(6, 8), ArtId = Urlaub }, new() { Datum = D(6, 9), ArtId = Krank },
                new() { Datum = D(6, 10), ArtId = Frei }, new() { Datum = D(6, 11), ArtId = Urlaub, Halbtage = 1 },
                new() { Datum = D(6, 12), ArtId = Feier },
            ]);
            x.Eintraege.Add(A(Z(6, 11, 8), Z(6, 11, 12)));
            x.Eintraege.Add(A(Z(6, 4, 8), Z(6, 4, 10)));                     // Fronleichnam
            x.Eintraege.Add(A(Z(6, 15, 22), Z(6, 16, 2)));                   // über Mitternacht
        });
        Gleich(TimeSpan.Zero, s.Tag(D(6, 8)).Saldo, "Urlaub");
        Gleich(TimeSpan.Zero, s.Tag(D(6, 9)).Saldo, "Krank");
        Gleich(H(-8), s.Tag(D(6, 10)).Saldo, "Überstundenfrei");
        Gleich(TimeSpan.Zero, s.Tag(D(6, 11)).Saldo, "halber Urlaubstag + halber Arbeitstag");
        Gleich(TimeSpan.Zero, s.Tag(D(6, 12)).Saldo, "Soll entfällt");
        Gleich(H(2), s.Tag(D(6, 4)).Saldo, "Arbeit am Feiertag");
        Gleich(H(4), s.Tag(D(6, 15)).Netto, "Zuordnung zum Beginn-Tag");
        Gleich(TimeSpan.Zero, s.Tag(D(6, 16)).Netto, "Folgetag leer");
        Gleich(TimeSpan.Zero, s.Tag(D(6, 13)).Soll, "Wochenende");

        var teilzeit = Stand(Z(8, 1, 12), x => x.Modelle.Add(new() { GueltigAb = D(7, 1), WochenSollMinuten = 32 * 60 }));
        Gleich(H(8), teilzeit.Tagessoll(D(6, 30)), "altes Soll");
        Gleich(H(6.4), teilzeit.Tagessoll(D(7, 1)), "neues Soll");
        var je = Stand(Z(8, 1, 12), x => x.Modelle[0].TagesSollJeWochentag = "0,510,510,510,510,360,0");
        Gleich(H(6), je.Tagessoll(D(6, 12)), "eigenes Soll am Freitag");

        // Zeitumstellung: gerechnet wird mit den gespeicherten Uhrzeiten
        var dst = Stand(Z(12, 1, 12), x => x.Eintraege.Add(A(Z(3, 29, 1), Z(3, 29, 4))));
        Gleich(H(3), dst.Tag(D(3, 29)).Netto, "Zeitumstellung");

        var abzug = Stand(Z(6, 9, 12), x => x.Eintraege.Add(A(Z(6, 8, 8), Z(6, 8, 15))),
            new Optionen { Startdatum = D(6, 1), Pausenabzug = true });
        Gleich(H(6.5), abzug.Tag(D(6, 8)).Netto, "automatischer Pausenabzug");
    }

    static void Konto()
    {
        var o = new Optionen { Startdatum = D(6, 8), StartsaldoMinuten = 60 };
        void Fuellen(ZeitStand x)
        {
            x.Eintraege.Add(A(Z(6, 8, 8), Z(6, 8, 17)));       // +1
            x.Eintraege.Add(A(Z(6, 9, 8), null));              // läuft heute
            x.Korrekturen.Add(new() { Minuten = -30 });
        }
        var s = Stand(Z(6, 9, 9), Fuellen, o);
        Gleich(H(1.5), s.Konto().Gesamt, "Start + Tage + Korrektur, heute noch nicht");
        Gleich(H(1), s.Saldo(D(6, 8), D(6, 14)), "Korrektur nicht im Zeitraumsaldo");
        o = new Optionen { Startdatum = D(6, 8), StartsaldoMinuten = 60, KontoLaufend = true };
        Gleich(H(1.5 - 7), Stand(Z(6, 9, 9), Fuellen, o).Konto().Gesamt, "laufend");
    }

    static void Quote()
    {
        var s = Stand(Z(6, 30, 18), x =>
        {
            x.Eintraege.Add(A(Z(6, 8, 8), Z(6, 8, 16), Buero));
            x.Eintraege.Add(A(Z(6, 9, 8), Z(6, 9, 16), Home));
            x.Eintraege.Add(A(Z(6, 10, 8), Z(6, 10, 14), Buero));
            x.Eintraege.Add(A(Z(6, 10, 14), Z(6, 10, 16), Home));
            x.Abwesenheiten.Add(new() { Datum = D(6, 11), ArtId = Urlaub });
        });
        var q = s.Quote(D(6, 8), D(6, 14));
        Gleich(3, q.Arbeitstage, "Urlaub zählt nicht");
        Gleich(1.75, q.Anteile[0].Tage, "gemischter Tag anteilig (Büro)");
        Gleich(100, q.Anteile.Sum(a => a.Prozent), "Summe 100");
        Gleich(2, s.QuoteLetzteArbeitstage(2).Arbeitstage, "Fenster");
        Gleich(3, s.QuoteLetzteArbeitstage().Arbeitstage, "weniger Tage als Fenster");
        var drei = Stand(Z(6, 30, 18), x =>
        {
            for (var i = 0; i < 3; i++) x.Eintraege.Add(A(Z(6, 8 + i, 8), Z(6, 8 + i, 16), i + 1));
        });
        Gleich(100, drei.Quote(D(6, 8), D(6, 14)).Anteile.Sum(a => a.Prozent), "drei Orte");
    }

    static void Urlaubskonto()
    {
        var s = Stand(Z(12, 23, 12), x => x.Urlaubsjahre.Add(new() { Jahr = 2026, AnspruchHalbtage = 4 }));
        var tage = s.AbwesenheitsTage(D(12, 21), D(12, 28));
        Gleich(5, tage.Count, "Wochenende und Feiertag übersprungen");
        s.Abwesenheiten.AddRange(tage.Select(d => new Abwesenheit { Datum = d, ArtId = Urlaub }));
        var k = s.Urlaubskonto(2026);
        Gleich(3.0, k.Genommen, "genommen");
        Gleich(2.0, k.Geplant, "geplant");
        Gleich(-3.0, k.Rest, "negativer Rest");
        foreach (var a in s.Abwesenheiten) a.ArtId = Krank;
        Gleich(0.0, s.Urlaubskonto(2026).Genommen, "Krank bucht Urlaub zurück");
        Gleich(5.0, s.Krankheitstage(2026), "Krankheitstage");
    }

    static void Sonstiges()
    {
        Gleich("−8:00", Format.Saldo(H(-8)), "Saldoformat");
        Gleich("±0:00", Format.Saldo(TimeSpan.FromSeconds(-10)), "Null ohne Vorzeichen");
        Gleich(-75, Format.Minuten("-1:15"), "Eingabe h:mm");
        Gleich(90, Format.Minuten("1,5"), "Eingabe Dezimal");
        Gleich(null, Format.Minuten("abc"), "Eingabe ungültig");
        Gleich("'=1+1;\"a;b\"\r\n", Format.Csv([["=1+1", "a;b"]]), "CSV");
        var o = new Optionen { Bundesland = "SN", QuoteFenster = 20, Startdatum = D(2, 3) };
        var gelesen = Optionen.Lesen(o.Schreiben());
        Gleich((o.Bundesland, o.QuoteFenster, o.Startdatum), (gelesen.Bundesland, gelesen.QuoteFenster, gelesen.Startdatum), "Optionen Rundlauf");
        Gleich("/tickets/board", AlteAdressen.Ziel("/board", []), "alte Board-Adresse");
        Gleich("/tickets", AlteAdressen.Ziel("/", ["faellig"]), "alte Filter-Adresse");
        Gleich(null, AlteAdressen.Ziel("/", []), "Startseite");
    }
}
