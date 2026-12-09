using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Ordnet Aktionen der Eingabetabelle (<see cref="Tastenbelegung"/>) Befehle zu, statt Tasten in einer
/// switch-Kette zu verdrahten (Code-Richtlinie 3.1).
/// </summary>
internal sealed class Tastenbefehle
{
    private readonly List<(string Aktion, Action Befehl)> _befehle = new();

    public void Belegen(string aktion, Action befehl) => _befehle.Add((aktion, befehl));

    /// <summary>Fuehrt den Befehl zur gedrueckten Taste aus; false, wenn die Taste frei ist.
    /// Genauer Vergleich, damit Strg+S nicht auch „S“ ausloest.</summary>
    public bool Ausfuehren(InputEvent taste)
    {
        foreach (var (aktion, befehl) in _befehle)
        {
            if (!taste.IsActionPressed(aktion, exactMatch: true)) continue;
            befehl();
            return true;
        }
        return false;
    }
}
