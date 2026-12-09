using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Ordnet Tasten Befehlen zu, statt sie in einer langen switch-Kette zu verdrahten (Code-Richtlinie 3.1).
/// Ab Bauplan 0.4, Schritt U5, kommen die Tasten aus der Godot-Eingabetabelle (InputMap) und sind umbelegbar.
/// </summary>
internal sealed class Tastenbefehle
{
    private readonly Dictionary<(Key Taste, bool Strg), Action> _befehle = new();

    public void Belegen(Key taste, Action befehl, bool strg = false) => _befehle[(taste, strg)] = befehl;

    /// <summary>Fuehrt den Befehl zur gedrueckten Taste aus; false, wenn die Taste frei ist.</summary>
    public bool Ausfuehren(InputEventKey taste)
    {
        if (!_befehle.TryGetValue((taste.Keycode, taste.CtrlPressed), out var befehl)) return false;
        befehl();
        return true;
    }
}
