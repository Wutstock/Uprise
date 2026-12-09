namespace Uprise.Core.Statik;

/// <summary>
/// Stab mit Gelenk an einem oder beiden Enden: Die Drehung dort wird aus der Steifigkeit herausgerechnet
/// (statische Kondensation). So entsteht am Gelenk kein Moment.
/// </summary>
internal sealed class Gelenkmatrizen
{
    private readonly double[,] _k = new double[6, 6];
    private readonly double[] _f0 = new double[6]; // Festeinspannkraefte (lokal)
    private readonly double[] _zeile2 = new double[6], _zeile5 = new double[6];
    private double _f02, _f05;
    private bool _g1, _g2;

    public void Berechne(Stab s)
    {
        Stabmatrizen.LokaleSteifigkeit(s, _k);
        var peq = new double[6];
        Stabmatrizen.AequivalenteLasten(s, peq, global: false);
        for (int i = 0; i < 6; i++) _f0[i] = -peq[i];
        _g1 = s.Gelenk1;
        _g2 = s.Gelenk2;
        if (_g1) Verdichte(2, _zeile2, out _f02);
        if (_g2) Verdichte(5, _zeile5, out _f05);
    }

    private void Verdichte(int r, double[] zeile, out double f0r)
    {
        double krr = _k[r, r];
        for (int j = 0; j < 6; j++) zeile[j] = _k[r, j];
        f0r = _f0[r];
        for (int i = 0; i < 6; i++)
        {
            if (i == r) continue;
            double faktor = _k[i, r] / krr;
            for (int j = 0; j < 6; j++)
                if (j != r) _k[i, j] -= faktor * zeile[j];
            _f0[i] -= faktor * f0r;
        }
        for (int j = 0; j < 6; j++) { _k[r, j] = 0; _k[j, r] = 0; }
        _f0[r] = 0;
    }

    /// <summary>Steifigkeit und Ersatzlasten in Weltrichtung.</summary>
    public void Global(Stab s, double[,] kg, double[] peq)
    {
        // kg = Tᵀ k T blockweise; R = [c s 0; -s c 0; 0 0 1]
        double c = s.C, sn = s.S;
        double R(int a, int b) => (a % 3, b % 3) switch
        {
            (0, 0) => c, (0, 1) => sn, (1, 0) => -sn, (1, 1) => c, (2, 2) => 1, _ => 0,
        };
        for (int i = 0; i < 6; i++)
            for (int j = 0; j < 6; j++)
            {
                double summe = 0;
                int bi = i / 3 * 3, bj = j / 3 * 3;
                for (int a = bi; a < bi + 3; a++)
                    for (int b = bj; b < bj + 3; b++)
                        summe += R(a, i) * _k[a, b] * R(b, j);
                kg[i, j] = summe;
            }
        for (int o = 0; o < 6; o += 3)
        {
            double u = -_f0[o], v = -_f0[o + 1];
            peq[o] = c * u - sn * v;
            peq[o + 1] = sn * u + c * v;
            peq[o + 2] = -_f0[o + 2];
        }
    }

    /// <summary>Endkraefte lokal; ersetzt in <paramref name="lokal"/> die Drehung am Gelenk durch die des Stabs.</summary>
    public void Endkraefte(double[] lokal, double[] kraefte)
    {
        for (int a = 0; a < 6; a++)
        {
            double summe = _f0[a];
            for (int b = 0; b < 6; b++) summe += _k[a, b] * lokal[b];
            kraefte[a] = summe;
        }
        // Drehung am Gelenk zurueckrechnen (umgekehrte Reihenfolge der Verdichtung).
        if (_g2) lokal[5] = Drehung(5, _zeile5, _f05, lokal);
        if (_g1) lokal[2] = Drehung(2, _zeile2, _f02, lokal);
    }

    private static double Drehung(int r, double[] zeile, double f0r, double[] lokal)
    {
        double summe = f0r;
        for (int j = 0; j < 6; j++) if (j != r) summe += zeile[j] * lokal[j];
        return -summe / zeile[r];
    }
}
