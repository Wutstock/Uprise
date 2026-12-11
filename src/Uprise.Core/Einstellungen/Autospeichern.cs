namespace Uprise.Core.Einstellungen;

/// <summary>
/// Automatisch speichern alle paar Spielstunden (Norman 11.12.2026, T-117): Standard alle 12 Stunden, in den Optionen
/// einstellbar oder aus. Im Fundament-Modus (T-118) speichert das Spiel immer selbst; „aus“ gilt dort als Standard.
/// </summary>
public sealed class Autospeichern
{
    /// <summary>Wahl in den Optionen, in Spielstunden; 0 = aus.</summary>
    public static readonly IReadOnlyList<int> Stufen = new[] { 0, 6, 12, 24 };

    public const int Standard = 12;

    private int _stunden = Standard;
    private double? _letzte;

    public int Stunden
    {
        get => _stunden;
        set => _stunden = Stufen.Contains(value) ? value : Standard;
    }

    /// <summary>Nach Neues Spiel, Laden oder Speichern: ab jetzt neu zaehlen.</summary>
    public void Beginnen(double spielminuten) => _letzte = spielminuten;

    /// <summary>Wie oft wirklich gespeichert wird (Fundament-Modus nie „aus“).</summary>
    public int WirksameStunden(bool fundament) => fundament && _stunden == 0 ? Standard : _stunden;

    /// <summary>Ist es Zeit zu speichern? Merkt sich dann den Zeitpunkt.</summary>
    public bool Faellig(double spielminuten, bool fundament)
    {
        int h = WirksameStunden(fundament);
        if (h <= 0) return false;
        if (_letzte is not { } letzte || spielminuten < letzte)
        {
            _letzte = spielminuten;
            return false;
        }
        if (spielminuten - letzte < h * 60) return false;
        _letzte = spielminuten;
        return true;
    }
}
