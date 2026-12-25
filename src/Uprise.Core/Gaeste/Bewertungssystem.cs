namespace Uprise.Core.Gaeste;

/// <summary>Eine Bewertung bei der Abreise: Tag und Zufriedenheit 0–100.</summary>
public sealed record Stimme(int Tag, double Zufriedenheit);

/// <summary>
/// Bewertung und Ruf (Bauplan 0.4, Abschnitt 11.3; Zahlenpaket 9.3): Bewertung = Durchschnitt der Zufriedenheit der letzten 3 Tage
/// als Sterne 1,0–5,0 (30 → 2, 50 → 3, 65 → 4, 80 → 5, dazwischen gleitend). Ohne Abreisen bleibt sie. Der Ruf wandert jeden Tag
/// um 5 % des Abstands zur Bewertung.
/// </summary>
public sealed class Bewertungssystem
{
    private readonly Gaesteregeln _regeln;
    private readonly List<Stimme> _stimmen = new();

    public Bewertungssystem(Gaesteregeln regeln)
    {
        _regeln = regeln;
        Bewertung = regeln.Bewertung.Start;
        Ruf = regeln.Bewertung.Start;
    }

    public double Bewertung { get; private set; }

    public double Ruf { get; private set; }

    /// <summary>Zuschlag auf den Ruf, solange etwas steht (Vitrinen, Paket Welt und Untergrund W2); setzt die Spielwelt.</summary>
    public Func<double> Zusatz { get; set; } = () => 0;

    /// <summary>Ruf mit Zuschlag: wirkt auf Anreise und Zahlungsbereitschaft und steht in der Anzeige.</summary>
    public double RufWirksam => Math.Clamp(Ruf + Zusatz(), 0, 5);

    public IReadOnlyList<Stimme> Stimmen => _stimmen;

    /// <summary>Ruf auf eine Stelle gerundet (fuer Schwellen).</summary>
    public double RufGerundet => Math.Round(Ruf, 1);

    /// <summary>Bewertung in halben Sternen (Anzeige).</summary>
    public double HalbeSterne => Math.Round(Bewertung * 2) / 2;

    public event Action? Geaendert;

    public void Eintragen(int tag, double zufriedenheit) => _stimmen.Add(new Stimme(tag, zufriedenheit));

    /// <summary>Um 0:00 fuer den Tag, der zu Ende ging.</summary>
    public void Tagesabschluss(int gestern)
    {
        int tage = _regeln.Bewertung.Tage;
        var letzte = _stimmen.Where(s => s.Tag > gestern - tage && s.Tag <= gestern).ToList();
        if (letzte.Count > 0) Bewertung = Sterne(letzte.Average(s => s.Zufriedenheit));
        Ruf += _regeln.RufJeTag * (Bewertung - Ruf);
        // Stimmen bleiben so lange wie die Buchungen, fuer die Grafik „Zufriedenheit je Tag“ (T-92).
        _stimmen.RemoveAll(s => s.Tag < gestern - Geld.Kasse.AufbewahrenTage);
        Geaendert?.Invoke();
    }

    /// <summary>Zufriedenheit in Sterne, stueckweise gerade zwischen den Eckwerten.</summary>
    public double Sterne(double zufriedenheit)
    {
        var x = _regeln.Bewertung.Zufriedenheit;
        var y = _regeln.Bewertung.Sterne;
        if (zufriedenheit <= x[0]) return y[0];
        for (int i = 1; i < x.Count; i++)
            if (zufriedenheit <= x[i]) return y[i - 1] + (y[i] - y[i - 1]) * (zufriedenheit - x[i - 1]) / (x[i] - x[i - 1]);
        return y[^1];
    }

    public void Setzen(double bewertung, double ruf, IEnumerable<Stimme> stimmen)
    {
        Bewertung = bewertung;
        Ruf = ruf;
        _stimmen.Clear();
        _stimmen.AddRange(stimmen);
        Geaendert?.Invoke();
    }

    /// <summary>Ruf um einen Betrag ändern, z. B. durch die Presse nach einem VIP-Besuch (Bauplan Gästeklassen, Teil E).</summary>
    public void RufAendern(double um)
    {
        Ruf = Math.Clamp(Ruf + um, 0, 5);
        Geaendert?.Invoke();
    }

    /// <summary>Ruf direkt setzen (Pruefhilfen, Tests).</summary>
    public void RufSetzen(double ruf)
    {
        Ruf = ruf;
        Geaendert?.Invoke();
    }

    public void Leeren() => Setzen(_regeln.Bewertung.Start, _regeln.Bewertung.Start, Array.Empty<Stimme>());
}
