static class Pruefe
{
    public static int Anzahl, Fehler;

    public static void Gleich<T>(T erwartet, T ist, string was)
    {
        Anzahl++;
        if (EqualityComparer<T>.Default.Equals(erwartet, ist)) return;
        Fehler++;
        Console.WriteLine($"FEHLER {was}: erwartet {erwartet}, erhalten {ist}");
    }

    public static void Wirft(Action aktion, string was)
    {
        Anzahl++;
        try { aktion(); Fehler++; Console.WriteLine($"FEHLER {was}: keine Ausnahme"); }
        catch (InvalidOperationException) { }
    }
}
