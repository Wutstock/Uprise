namespace Uprise.Core.Hilfe;

/// <summary>
/// Merkt sich einen teuer berechneten Text (Kurzinfo am Mauszeiger), solange er für dasselbe Ziel gebraucht wird. Neu
/// gerechnet wird bei einem anderen Ziel und sonst höchstens alle halbe Sekunde statt in jedem Bild (Code-Durchsicht
/// 26.12.2026).
/// </summary>
public sealed class Textspeicher
{
    public const double AuffrischenNachSekunden = 0.5;

    private string? _ziel;
    private string _text = "";
    private double _alter;

    /// <param name="ziel">Kennung dessen, worauf der Text sich bezieht (auch die gewählte Ansicht gehört dazu).</param>
    /// <param name="sekunden">Echte Zeit seit dem letzten Aufruf.</param>
    public string Holen(string ziel, double sekunden, Func<string> rechnen)
    {
        _alter += sekunden;
        if (ziel == _ziel && _alter < AuffrischenNachSekunden) return _text;
        _ziel = ziel;
        _alter = 0;
        return _text = rechnen();
    }

    /// <summary>Der Text wird gerade nicht gebraucht: beim nächsten Mal frisch rechnen.</summary>
    public void Vergessen() => _ziel = null;
}
