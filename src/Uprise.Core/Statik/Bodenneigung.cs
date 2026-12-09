namespace Uprise.Core.Statik;

/// <summary>
/// Eingesunkener Boden (Bauplan 0.3, Schritt 3a): Je zusammenhaengendem Tragwerk eine Neigung aus der Ausgleichsgeraden
/// der Setzungen. Fusspunkte bekommen senkrecht −Setzung und diese Drehung vorgegeben; die Schwerkraft wirkt im
/// geneigten Bau schraeg (Schieflast). Starres Einsinken erzeugt so keine Kraefte.
/// </summary>
internal sealed class Bodenneigung
{
    private readonly int[] _gruppe;
    private readonly Dictionary<int, double> _neigungJeGruppe = new();
    private readonly Dictionary<int, (double V, double T)> _vorgabe = new();

    /// <summary>Neigung je Tragwerk fuer das Ergebnis (Schraeglage, Designreferenz 5.6).</summary>
    public List<Gebaeudeneigung> Neigungen { get; } = new();

    /// <summary>true, wenn kein Fusspunkt vorgegeben verschoben ist.</summary>
    public bool OhneVorgabe => _vorgabe.Count == 0;

    private Bodenneigung(int[] gruppe) => _gruppe = gruppe;

    /// <param name="setzung">Setzung in Metern nach unten je X (Viertelmeter); null = Fusspunkte fest wie in Stufe 0.2.</param>
    public static Bodenneigung Bestimmen(Stabwerk w, Func<int, double>? setzung)
    {
        var n = new Bodenneigung(Gruppen(w.AnzahlKnoten, w.Staebe));
        if (setzung is not null) n.AusSetzungen(w, setzung);
        n.SchwerkraftSetzen(w);
        return n;
    }

    /// <summary>Neigung (Bogenmass) des Tragwerks, zu dem der Knoten gehoert.</summary>
    public double NeigungAm(int knoten) => _neigungJeGruppe.GetValueOrDefault(_gruppe[knoten]);

    public bool HatVorgabe(int knoten) => _vorgabe.ContainsKey(knoten);

    /// <summary>Vorgegebene Verschiebung eines festen Knotens: Richtung 0 waagerecht (immer 0), 1 senkrecht, 2 Drehung.</summary>
    public double Vorgabe(int knoten, int richtung) =>
        richtung == 0 || !_vorgabe.TryGetValue(knoten, out var w) ? 0 : richtung == 1 ? w.V : w.T;

    private void AusSetzungen(Stabwerk w, Func<int, double> setzung)
    {
        var fuesseJeGruppe = new Dictionary<int, List<(double X, double V)>>();
        for (int k = 0; k < w.AnzahlKnoten; k++)
        {
            if (!w.Fest[k]) continue;
            double v = -setzung(w.KnotenOrt[k].X);
            if (!fuesseJeGruppe.TryGetValue(_gruppe[k], out var l)) fuesseJeGruppe[_gruppe[k]] = l = new List<(double, double)>();
            l.Add((w.KnotenOrt[k].XMeter, v));
        }
        foreach (var (g, fuesse) in fuesseJeGruppe) _neigungJeGruppe[g] = Ausgleichsneigung(fuesse);
        for (int k = 0; k < w.AnzahlKnoten; k++)
        {
            if (!w.Fest[k]) continue;
            double v = -setzung(w.KnotenOrt[k].X);
            double t = NeigungAm(k);
            if (v != 0 || t != 0) _vorgabe[k] = (v, t);
        }
        NeigungenSammeln(w);
    }

    /// <summary>Steigung der Ausgleichsgeraden durch die Fusspunkte; 0, wenn nichts eingesunken ist.</summary>
    private static double Ausgleichsneigung(List<(double X, double V)> fuesse)
    {
        if (!fuesse.Exists(f => f.V != 0) || fuesse.Select(f => f.X).Distinct().Count() < 2) return 0;
        double mx = fuesse.Average(f => f.X), mv = fuesse.Average(f => f.V);
        double zaehler = fuesse.Sum(f => (f.X - mx) * (f.V - mv));
        double nenner = fuesse.Sum(f => (f.X - mx) * (f.X - mx));
        return zaehler / nenner;
    }

    private void NeigungenSammeln(Stabwerk w)
    {
        var teileJeGruppe = new Dictionary<int, HashSet<int>>();
        foreach (var st in w.Staebe)
        {
            if (!teileJeGruppe.TryGetValue(_gruppe[st.K1], out var h)) teileJeGruppe[_gruppe[st.K1]] = h = new HashSet<int>();
            h.Add(st.Teil.Id);
        }
        foreach (var (g, theta) in _neigungJeGruppe)
        {
            if (!teileJeGruppe.TryGetValue(g, out var ids)) continue;
            var liste = w.Aktiv.Where(b => ids.Contains(b.Id)).ToList();
            Neigungen.Add(new Gebaeudeneigung(ids.OrderBy(i => i).ToList(), theta,
                liste.Min(b => b.Start.XMeter), liste.Max(b => b.Ende.XMeter), liste.Max(b => b.Ende.YMeter)));
        }
    }

    /// <summary>Schwerkraft im (moeglicherweise geneigten) Bau: global (−sin θ, −cos θ) · q, lokal gedreht.</summary>
    private void SchwerkraftSetzen(Stabwerk w)
    {
        foreach (var st in w.Staebe)
        {
            double theta = NeigungAm(st.K1);
            double gx = -Math.Sin(theta), gy = -Math.Cos(theta);
            st.Px = (st.C * gx + st.S * gy) * st.Q_kN;
            st.Py = (-st.S * gx + st.C * gy) * st.Q_kN;
        }
    }

    /// <summary>Zusammenhaengende Tragwerke: Gruppennummer je Knoten (Vereinigungssuche ueber die Staebe).</summary>
    private static int[] Gruppen(int n, List<Stab> staebe)
    {
        var eltern = new int[n];
        for (int i = 0; i < n; i++) eltern[i] = i;
        int Wurzel(int i)
        {
            while (eltern[i] != i) i = eltern[i] = eltern[eltern[i]];
            return i;
        }
        foreach (var s in staebe)
        {
            int a = Wurzel(s.K1), b = Wurzel(s.K2);
            if (a != b) eltern[a] = b;
        }
        var gruppe = new int[n];
        for (int i = 0; i < n; i++) gruppe[i] = Wurzel(i);
        return gruppe;
    }
}
