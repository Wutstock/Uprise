namespace Uprise.Core;

/// <summary>Rueckgaengig (Strg+Z) und Wiederholen (Strg+Y) fuer Setzen und Loeschen.</summary>
public sealed class Verlauf
{
    public const int MaxSchritte = 500;

    private readonly Bauwerk _bauwerk;
    private readonly LinkedList<Schritt> _zurueck = new();
    private readonly Stack<Schritt> _vor = new();

    public Verlauf(Bauwerk bauwerk) => _bauwerk = bauwerk;

    public bool KannZurueck => _zurueck.Count > 0;
    public bool KannVor => _vor.Count > 0;

    private sealed record Schritt(Bauteil Bauteil, bool WarHinzufuegen);

    /// <summary>Setzt ein Bauteil und merkt sich den Schritt.</summary>
    public Bauteil? Setzen(BauteilArt art, string materialId, Punkt a, Punkt b, out string? grund)
    {
        var bauteil = _bauwerk.Hinzufuegen(art, materialId, a, b, out grund);
        if (bauteil is not null) Merken(new Schritt(bauteil, true));
        return bauteil;
    }

    /// <summary>Loescht ein Bauteil und merkt sich den Schritt.</summary>
    public bool Loeschen(int id, out string? grund)
    {
        var pruefung = _bauwerk.PruefeAbriss(id);
        grund = pruefung.Grund;
        var bauteil = _bauwerk.Finde(id);
        if (!pruefung.Erlaubt || bauteil is null || !_bauwerk.Entfernen(id)) return false;
        Merken(new Schritt(bauteil, false));
        return true;
    }

    public bool Zurueck()
    {
        if (_zurueck.Last is not { } letzter) return false;
        _zurueck.RemoveLast();
        Umkehren(letzter.Value, rueckwaerts: true);
        _vor.Push(letzter.Value);
        return true;
    }

    public bool Vor()
    {
        if (!_vor.TryPop(out var schritt)) return false;
        Umkehren(schritt, rueckwaerts: false);
        _zurueck.AddLast(schritt);
        return true;
    }

    /// <summary>Vergisst alle Schritte (nach dem Laden).</summary>
    public void Leeren()
    {
        _zurueck.Clear();
        _vor.Clear();
    }

    private void Merken(Schritt schritt)
    {
        _zurueck.AddLast(schritt);
        if (_zurueck.Count > MaxSchritte) _zurueck.RemoveFirst();
        _vor.Clear();
    }

    private void Umkehren(Schritt schritt, bool rueckwaerts)
    {
        bool hinzufuegen = schritt.WarHinzufuegen != rueckwaerts;
        if (hinzufuegen) _bauwerk.Einsetzen(schritt.Bauteil);
        else _bauwerk.Entfernen(schritt.Bauteil.Id);
    }
}
