namespace Schreibtisch.Kern.Modul;

/// <summary>Alle aktiven Module. Layout, Startseite und Einstellungen lesen nur diese Liste.</summary>
public class ModulRegistry
{
    private readonly List<IModul> aktiv = new();
    private readonly HashSet<string> ids = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> inaktiveNamensraeume = new();

    public IReadOnlyList<IModul> Module => aktiv;

    public void Anmelden(IModul modul, bool istAktiv)
    {
        if (!ids.Add(modul.Id))
            throw new InvalidOperationException($"Modul „{modul.Id}“ ist doppelt angemeldet.");
        if (istAktiv)
        {
            aktiv.Add(modul);
            aktiv.Sort((a, b) => a.Reihenfolge.CompareTo(b.Reihenfolge));
        }
        else inaktiveNamensraeume.Add(modul.GetType().Namespace + ".");
    }

    public bool IstAktiv(string id) => aktiv.Any(m => m.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    /// <summary>Seiten abgeschalteter Module gibt es nicht.</summary>
    public bool SeiteErlaubt(Type seite) =>
        !inaktiveNamensraeume.Any(n => seite.FullName?.StartsWith(n, StringComparison.Ordinal) == true);

    /// <summary>Das Modul, zu dem der Pfad (ohne führenden Schrägstrich) gehört.</summary>
    public IModul? FuerPfad(string pfad)
    {
        var p = "/" + pfad;
        return aktiv.FirstOrDefault(m => p == m.Basisroute || p.StartsWith(m.Basisroute + "/", StringComparison.OrdinalIgnoreCase));
    }
}

public static class ModulErweiterungen
{
    public static IServiceCollection AddModul<T>(this IServiceCollection dienste, IConfiguration konfig) where T : IModul, new()
    {
        var registry = dienste.FirstOrDefault(d => d.ServiceType == typeof(ModulRegistry))?.ImplementationInstance as ModulRegistry;
        if (registry is null)
        {
            registry = new ModulRegistry();
            dienste.AddSingleton(registry);
        }

        var modul = new T();
        var istAktiv = konfig.GetValue($"Module:{modul.Id}:Aktiv", true);
        registry.Anmelden(modul, istAktiv);
        if (istAktiv) modul.RegistriereDienste(dienste, konfig);
        return dienste;
    }
}
