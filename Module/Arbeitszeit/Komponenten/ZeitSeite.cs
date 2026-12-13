using Microsoft.AspNetCore.Components;
using Schreibtisch.Module.Arbeitszeit.Services;

namespace Schreibtisch.Module.Arbeitszeit.Komponenten;

/// <summary>Basis aller Ansichten: lädt den Stand, aktualisiert bei Änderungen und tickt, während die Uhr läuft.</summary>
public abstract class ZeitSeite : ComponentBase, IDisposable
{
    [Inject] protected ZeiterfassungService Service { get; set; } = default!;

    protected ZeitStand? Stand;
    protected string? Fehler;
    private Timer? timer;
    private DateTime geladen;

    /// <summary>Anzeigeintervall, während ein Eintrag läuft.</summary>
    protected virtual TimeSpan Takt => TimeSpan.FromSeconds(30);

    protected override async Task OnInitializedAsync()
    {
        Service.Geaendert += OnGeaendert;
        await Laden();
        timer = new Timer(_ =>
        {
            // auch ohne laufenden Eintrag gelegentlich neu laden (Tageswechsel)
            if (Stand?.Offen is not null || DateTime.Now - geladen > TimeSpan.FromMinutes(5)) OnGeaendert();
        }, null, Takt, Takt);
    }

    protected virtual async Task Laden()
    {
        Stand = await Service.StandAsync();
        geladen = DateTime.Now;
    }

    private void OnGeaendert() => _ = InvokeAsync(async () => { await Laden(); StateHasChanged(); });

    /// <summary>Führt eine Änderung aus und zeigt Regelverstöße als Meldung.</summary>
    protected async Task<bool> Versuche(Func<Task> aktion)
    {
        Fehler = null;
        try { await aktion(); return true; }
        catch (InvalidOperationException ex) { Fehler = ex.Message; return false; }
    }

    protected string Dauer(TimeSpan t) => Format.Dauer(t, Stand?.Optionen.RundungSekunden ?? 60);
    protected string Saldo(TimeSpan t) => Format.Saldo(t, Stand?.Optionen.RundungSekunden ?? 60);
    protected static string Klasse(TimeSpan saldo) => saldo.TotalMinutes <= -1 ? "negativ" : saldo.TotalMinutes >= 1 ? "positiv" : "";

    public virtual void Dispose()
    {
        Service.Geaendert -= OnGeaendert;
        timer?.Dispose();
        GC.SuppressFinalize(this);
    }
}
