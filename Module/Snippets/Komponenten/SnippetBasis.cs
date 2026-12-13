using Microsoft.AspNetCore.Components;
using Schreibtisch.Module.Snippets.Services;

namespace Schreibtisch.Module.Snippets.Komponenten;

/// <summary>Lädt den Bestand und aktualisiert bei Änderungen.</summary>
public abstract class SnippetBasis : ComponentBase, IDisposable
{
    [Inject] protected SnippetService Service { get; set; } = default!;

    protected Bestand? Bestand;
    protected string? Fehler;

    protected override async Task OnInitializedAsync()
    {
        Service.Geaendert += OnGeaendert;
        await Laden();
    }

    protected virtual async Task Laden() => Bestand = await Service.BestandAsync();

    private void OnGeaendert() => _ = InvokeAsync(async () => { await Laden(); StateHasChanged(); });

    protected async Task<bool> Versuche(Func<Task> aktion)
    {
        Fehler = null;
        try { await aktion(); return true; }
        catch (InvalidOperationException ex) { Fehler = ex.Message; return false; }
    }

    public virtual void Dispose()
    {
        Service.Geaendert -= OnGeaendert;
        GC.SuppressFinalize(this);
    }
}
