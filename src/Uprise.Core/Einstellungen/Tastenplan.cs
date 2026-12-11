namespace Uprise.Core.Einstellungen;

/// <summary>Eine Taste mit oder ohne Strg; <paramref name="Code"/> ist der Tastencode der Engine.</summary>
public readonly record struct Tastenwahl(long Code, bool Strg);

/// <summary>
/// Tasten selbst belegen (Norman 11.12.2026, T-109): je Aktion die erste Taste. Wird eine Taste gewählt, die schon eine
/// andere Aktion hat, tauschen beide (so geht keine Aktion verloren). Esc bleibt fest, damit man immer ins Menü kommt.
/// </summary>
public sealed class Tastenplan
{
    private readonly Dictionary<string, Tastenwahl> _standard;
    private readonly Dictionary<string, Tastenwahl> _jetzt;
    private readonly HashSet<string> _fest;

    public Tastenplan(IEnumerable<(string Aktion, Tastenwahl Taste)> standard, IEnumerable<string> fest)
    {
        _standard = new Dictionary<string, Tastenwahl>();
        foreach (var (a, t) in standard) _standard.TryAdd(a, t); // je Aktion die erste Taste
        _jetzt = new Dictionary<string, Tastenwahl>(_standard);
        _fest = fest.ToHashSet();
    }

    public IReadOnlyDictionary<string, Tastenwahl> Jetzt => _jetzt;

    public Tastenwahl Von(string aktion) => _jetzt[aktion];

    public bool Fest(string aktion) => _fest.Contains(aktion);

    /// <summary>Was vom Standard abweicht (nur das wird gespeichert).</summary>
    public IEnumerable<(string Aktion, Tastenwahl Taste)> Abweichungen() =>
        _jetzt.Where(kv => _standard[kv.Key] != kv.Value).Select(kv => (kv.Key, kv.Value));

    /// <summary>
    /// Belegt die Aktion neu. Rückgabe: die Aktion, die dafür die alte Taste bekommen hat (Tausch), sonst null.
    /// Feste Aktionen und ihre Tasten lassen sich nicht nehmen.
    /// </summary>
    public (bool Ok, string? Getauscht) Umbelegen(string aktion, Tastenwahl taste)
    {
        if (!_jetzt.TryGetValue(aktion, out var alt) || Fest(aktion)) return (false, null);
        var andere = _jetzt.FirstOrDefault(kv => kv.Key != aktion && kv.Value == taste).Key;
        if (andere is not null && Fest(andere)) return (false, null);
        _jetzt[aktion] = taste;
        if (andere is null) return (true, null);
        _jetzt[andere] = alt;
        return (true, andere);
    }

    /// <summary>Gespeicherte Abweichungen anwenden (unbekannte Aktionen, feste und doppelte Tasten werden übergangen).</summary>
    public void Uebernehmen(IEnumerable<(string Aktion, Tastenwahl Taste)> gespeichert)
    {
        foreach (var (a, t) in gespeichert) Umbelegen(a, t);
    }

    public void Zuruecksetzen()
    {
        foreach (var kv in _standard) _jetzt[kv.Key] = kv.Value;
    }
}
