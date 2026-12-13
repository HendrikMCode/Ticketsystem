using System.ComponentModel.DataAnnotations;

namespace Schreibtisch.Module.Tickets.Models;

/// <summary>Gespeicherte Benutzereinstellung, z. B. die zuletzt gewählten Filter der Übersicht.</summary>
public class Einstellung
{
    [Key, MaxLength(100)] public string Schluessel { get; set; } = "";
    public string Wert { get; set; } = "";
}
