namespace Uprise.Core.Statik;

/// <summary>Eine Testlast (Sandsaecke) auf einem waagerechten Bauteil (Bauplan 0.2, Abschnitt 2, Punkt 7).</summary>
public sealed record Testlast(int Id, Punkt Ort, double Tonnen);

/// <summary>Was die Rechnung ueber ein Bauteil herausgefunden hat.</summary>
/// <param name="Auslastung">Anteil der Tragkraft, der gebraucht wird (1,0 = 100 %).</param>
/// <param name="NormalkraftKN">Groesste Kraft in Laengsrichtung; negativ = Druck, positiv = Zug.</param>
/// <param name="MomentKNm">Groesste Biegung (Betrag).</param>
/// <param name="DurchbiegungM">Groesste Durchbiegung quer zum Teil, gemessen gegen die Linie zwischen seinen Enden.</param>
/// <param name="Riss">Mauerwerk wird gezogen oder zu stark gebogen (ab Stufe 0.3 mit Folgen).</param>
/// <param name="AufDemBoden">Liegt ganz auf dem Boden und traegt nichts.</param>
public sealed record TeilErgebnis(
    int Id,
    double Auslastung,
    double NormalkraftKN,
    double MomentKNm,
    double DurchbiegungM,
    bool Riss,
    bool AufDemBoden)
{
    /// <summary>
    /// Nur bei Decken und Traegern mit Stuetzen dazwischen: Auslastung je Feld zwischen zwei Auflagern
    /// (Norman 11.12.2026, R14-2: gefaerbt wird und brechen kann nur das ueberlastete Feld). Sonst leer.
    /// </summary>
    public IReadOnlyList<Feld> Felder { get; init; } = Array.Empty<Feld>();

    /// <summary>Das am staerksten belastete Feld; null, wenn das Teil nicht in Felder geteilt ist.</summary>
    public Feld? SchlimmstesFeld => Felder.Count == 0 ? null : Felder.MaxBy(f => f.Auslastung);
}

/// <summary>Ein Feld einer Decke oder eines Traegers zwischen zwei Auflagern (Weltmeter, links nach rechts).</summary>
public sealed record Feld(double VonM, double BisM, double Auslastung)
{
    public double MitteM => (VonM + BisM) / 2;
}

/// <summary>
/// Neigung eines zusammenhaengenden Tragwerks durch ungleiches Einsinken (Stufe 0.3, Bauplan 4.4).
/// <paramref name="NeigungRad"/> gegen den Uhrzeigersinn positiv (linke Seite tiefer).
/// </summary>
public sealed record Gebaeudeneigung(IReadOnlyList<int> TeilIds, double NeigungRad, double XVonM, double XBisM, double HoeheM)
{
    public double Grad => Math.Abs(NeigungRad) * 180 / Math.PI;
}

/// <summary>Kraft, die ein Fusspunkt in den Boden gibt (positiv = nach unten, in kN).</summary>
public sealed record Bodenkraft(Punkt Ort, double KN)
{
    public double Tonnen => KN / Statikrechnung.Erdbeschleunigung;
}

/// <summary>Ein Abschnitt eines Bauteils zwischen zwei Knoten, mit allem, was fuer die Verformungsansicht gebraucht wird.</summary>
internal sealed record Abschnitt(
    double X1, double Y1, double C, double S, double L, double EI,
    double U1, double V1, double T1, double U2, double V2, double T2, double Px, double Py,
    double F0, double F1, double F2)
{
    /// <summary>Laengskraft (Zug positiv) und Biegemoment (Durchhaengen positiv) an der Stelle x.</summary>
    public (double N, double M) Schnitt(double x) => (-F0 - Px * x, -F2 + F1 * x + Py * x * x / 2);

    /// <summary>Quer- und Laengsverschiebung (lokal) an der Stelle x.</summary>
    public (double U, double V) Verschiebung(double x)
    {
        double xi = x / L;
        double h1 = 1 - 3 * xi * xi + 2 * xi * xi * xi;
        double h2 = L * (xi - 2 * xi * xi + xi * xi * xi);
        double h3 = 3 * xi * xi - 2 * xi * xi * xi;
        double h4 = L * (-xi * xi + xi * xi * xi);
        double v = h1 * V1 + h2 * T1 + h3 * V2 + h4 * T2 + Py * x * x * (L - x) * (L - x) / (24 * EI);
        double u = U1 + (U2 - U1) * xi;
        return (u, v);
    }

    /// <summary>Verschiebung in Weltrichtung (x nach rechts, y nach oben).</summary>
    public (double Dx, double Dy) Welt(double x)
    {
        var (u, v) = Verschiebung(x);
        return (C * u - S * v, S * u + C * v);
    }
}

/// <summary>Ergebnis einer Statikrechnung. Nie eine Ausnahme bis in die Oberflaeche (Leitplanke L8).</summary>
public sealed class Statikergebnis
{
    internal Statikergebnis(
        string? fehler,
        IReadOnlyCollection<int> fehlerTeile,
        IReadOnlyDictionary<int, TeilErgebnis> teile,
        IReadOnlyList<Bodenkraft> bodenkraefte,
        IReadOnlyDictionary<int, List<Abschnitt>> abschnitte,
        int knoten,
        int staebe,
        double rechenzeitMs)
    {
        Fehler = fehler;
        FehlerTeile = fehlerTeile;
        Teile = teile;
        Bodenkraefte = bodenkraefte;
        _abschnitte = abschnitte;
        Knoten = knoten;
        Staebe = staebe;
        RechenzeitMs = rechenzeitMs;
    }

    private readonly IReadOnlyDictionary<int, List<Abschnitt>> _abschnitte;

    /// <summary>null, wenn gerechnet werden konnte; sonst ein Satz in Alltagssprache.</summary>
    public string? Fehler { get; }

    public bool Berechnet => Fehler is null;

    /// <summary>Bauteile, an denen die Rechnung scheiterte (bewegliches Bauwerk).</summary>
    public IReadOnlyCollection<int> FehlerTeile { get; }

    /// <summary>Ergebnis je Bauteil-ID; haengende Teile fehlen (sie werden nicht gerechnet).</summary>
    public IReadOnlyDictionary<int, TeilErgebnis> Teile { get; }

    public IReadOnlyList<Bodenkraft> Bodenkraefte { get; }

    /// <summary>Neigung je zusammenhaengendem Tragwerk; leer, solange nichts eingesunken ist.</summary>
    public IReadOnlyList<Gebaeudeneigung> Neigungen { get; init; } = Array.Empty<Gebaeudeneigung>();

    public double GroessteNeigungGrad => Neigungen.Count == 0 ? 0 : Neigungen.Max(n => n.Grad);

    /// <summary>Verschiebung (Meter, Weltrichtung) am Anfang und Ende eines Bauteils; null, wenn es nicht gerechnet wurde.</summary>
    public ((double Dx, double Dy) Start, (double Dx, double Dy) Ende)? EndVerschiebung(int id)
    {
        if (!_abschnitte.TryGetValue(id, out var liste) || liste.Count == 0) return null;
        return (liste[0].Welt(0), liste[^1].Welt(liste[^1].L));
    }

    public int Knoten { get; }
    public int Staebe { get; }
    public double RechenzeitMs { get; }

    public TeilErgebnis? Fuer(int id) => Teile.GetValueOrDefault(id);

    /// <summary>
    /// Laengskraft (kN, Zug positiv), Biegemoment (kNm, Durchhaengen positiv) und Querverschiebung (m) im Abstand
    /// <paramref name="abstandM"/> vom Anfang (links bzw. unten) des Bauteils. null, wenn das Teil nicht gerechnet wurde.
    /// </summary>
    public (double N, double M, double V)? Schnitt(int id, double abstandM)
    {
        if (!_abschnitte.TryGetValue(id, out var liste)) return null;
        double weg = 0;
        for (int i = 0; i < liste.Count; i++)
        {
            var a = liste[i];
            if (abstandM <= weg + a.L + 1e-9 || i == liste.Count - 1)
            {
                double x = Math.Clamp(abstandM - weg, 0, a.L);
                var (n, m) = a.Schnitt(x);
                return (n, m, a.Verschiebung(x).V);
            }
            weg += a.L;
        }
        return null;
    }

    /// <summary>Groesste Verschiebung eines Punkts im ganzen Bau in Metern (fuer die Ueberhoehung der Verformungsansicht).</summary>
    public double GroessteVerschiebungM()
    {
        double max = 0;
        foreach (var liste in _abschnitte.Values)
            foreach (var a in liste)
                for (int k = 0; k <= 4; k++)
                {
                    var (dx, dy) = a.Welt(a.L * k / 4);
                    max = Math.Max(max, Math.Sqrt(dx * dx + dy * dy));
                }
        return max;
    }

    /// <summary>Punkte (in Metern) der verformten Mittellinie eines Bauteils, Verschiebungen mal <paramref name="faktor"/>.</summary>
    public IReadOnlyList<(double X, double Y)> VerformteLinie(int id, double faktor, int punkteJeAbschnitt = 6)
    {
        var punkte = new List<(double, double)>();
        if (!_abschnitte.TryGetValue(id, out var liste)) return punkte;
        foreach (var a in liste)
        {
            for (int k = punkte.Count == 0 ? 0 : 1; k <= punkteJeAbschnitt; k++)
            {
                double x = a.L * k / punkteJeAbschnitt;
                var (dx, dy) = a.Welt(x);
                punkte.Add((a.X1 + a.C * x + faktor * dx, a.Y1 + a.S * x + faktor * dy));
            }
        }
        return punkte;
    }

    internal static Statikergebnis MitFehler(string fehler, IReadOnlyCollection<int> teile, double ms) =>
        new(fehler, teile, new Dictionary<int, TeilErgebnis>(), Array.Empty<Bodenkraft>(),
            new Dictionary<int, List<Abschnitt>>(), 0, 0, ms);

    public static readonly Statikergebnis Leer = new(null, Array.Empty<int>(), new Dictionary<int, TeilErgebnis>(),
        Array.Empty<Bodenkraft>(), new Dictionary<int, List<Abschnitt>>(), 0, 0, 0);
}
