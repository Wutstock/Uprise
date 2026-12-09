using Uprise.Core.Boden;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Versagen;

/// <summary>
/// Die Uhr des Spiels mit Tempo (Designreferenz 1.7). Treibt alle Spielsysteme im selben Takt an
/// (<see cref="ISpielsystem"/>: Versagen, Einsinken; ab Stufe 0.4 mehr) und bremst bei Warnungen auf 1× (OF-050).
/// </summary>
public sealed class Zeitlauf
{
    public static readonly int[] Tempi = { 0, 1, 2, 4 };

    /// <summary>Laengster Rechenschritt (Spielstunden), damit die Haltezeit fein genug zaehlt.</summary>
    private const double SchrittStunden = 0.1;

    private readonly Bauwerk _bw;
    private readonly Versagenssystem _versagen;
    private readonly List<ISpielsystem> _systeme;
    private int _letztesTempo = 1;

    public Zeitlauf(Bauwerk bauwerk)
    {
        _bw = bauwerk;
        _versagen = new Versagenssystem(bauwerk);
        _systeme = new List<ISpielsystem> { _versagen, new Setzungssystem(bauwerk) };
    }

    /// <summary>Weiteres Spielsystem anhaengen (ab Stufe 0.4: Bau, Kasse, Gaeste).</summary>
    public void Anmelden(ISpielsystem system) => _systeme.Add(system);

    /// <summary>0 = Pause, 1, 2 oder 4.</summary>
    public int Tempo { get; private set; } = 1;

    public bool Pausiert => Tempo == 0;

    public void SetzeTempo(int tempo)
    {
        if (!Tempi.Contains(tempo)) throw new ArgumentOutOfRangeException(nameof(tempo));
        if (tempo > 0) _letztesTempo = tempo;
        Tempo = tempo;
    }

    /// <summary>Pause an oder aus (danach das letzte Tempo).</summary>
    public void PauseUmschalten() => SetzeTempo(Pausiert ? _letztesTempo : 0);

    /// <summary>Ist das Tempo bei der letzten Meldung auf 1× gebremst worden?</summary>
    public bool Gebremst { get; private set; }

    /// <summary>Teile ueber der Warnschwelle (Knarzen), nach dem letzten Takt.</summary>
    public IReadOnlySet<int> Gewarnt => _versagen.Gewarnt;

    public int Tag => (int)(_bw.Spielminuten / (24 * 60)) + 1;

    public string Uhrzeit
    {
        get
        {
            int minuten = (int)(_bw.Spielminuten % (24 * 60));
            return T("Tag {0} · {1:00}:{2:00}", Tag, minuten / 60, minuten % 60);
        }
    }

    /// <summary>Echte Zeit vergeht (ein Bildschirmtakt). Rechnet mit dem eingestellten Tempo.</summary>
    public IReadOnlyList<Meldung> Takt(double echteSekunden) =>
        Tempo == 0 || echteSekunden <= 0
            ? Array.Empty<Meldung>()
            : Voranschreiten(echteSekunden * Tempo * _bw.Regeln.SpielminutenJeSekunde / 60.0);

    /// <summary>Spielzeit vergeht, unabhaengig vom Tempo (fuer Tests und den Takt).</summary>
    public IReadOnlyList<Meldung> Voranschreiten(double spielstunden)
    {
        var meldungen = new List<Meldung>();
        Gebremst = false;
        double rest = spielstunden;
        while (rest > 1e-12)
        {
            double schritt = Math.Min(Math.Min(rest, SchrittStunden), _systeme.Min(s => s.StundenBisZumNaechstenTermin));
            if (schritt <= 1e-12) schritt = Math.Min(rest, SchrittStunden);
            _bw.Spielminuten += schritt * 60;
            foreach (var s in _systeme) s.Fortschreiten(schritt, meldungen);
            rest -= schritt;
        }
        if (meldungen.Any(m => m.Bremst) && Tempo > 1)
        {
            Tempo = 1;
            Gebremst = true;
        }
        return meldungen;
    }

    /// <summary>Ein anderes Spiel beginnt (neu, Laden, Beispiel): alle Systeme vergessen ihren Zustand; das Tempo bleibt.</summary>
    public void Zuruecksetzen()
    {
        Gebremst = false;
        foreach (var s in _systeme) s.Zuruecksetzen();
    }

    /// <summary>Nach einer Aenderung durch den Spieler: Warnliste auffrischen, ohne Meldung fuer schon bekannte Teile.</summary>
    public IReadOnlyList<Meldung> NachAenderung()
    {
        var meldungen = new List<Meldung>();
        foreach (var s in _systeme) s.NachAenderung(meldungen);
        return meldungen;
    }
}
