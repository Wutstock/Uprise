using System.Numerics;

namespace Uprise.Core.Statik;

/// <summary>
/// Symmetrische, duenn besetzte Matrix im Profilformat („Skyline“) mit LDLᵀ-Zerlegung (Bauplan 0.2, Abschnitt 10).
/// Je Spalte j werden die Zeilen von <c>erste[j]</c> bis j (Diagonale) zusammenhaengend gespeichert.
/// </summary>
public sealed class Skyline
{
    private readonly int[] _erste;
    private readonly int[] _zeiger; // Index der Zeile erste[j] von Spalte j; Diagonale liegt bei _zeiger[j] + j - erste[j]
    private readonly double[] _werte;
    private double[]? _ursprungsDiagonale;

    public Skyline(int[] ersteZeile)
    {
        N = ersteZeile.Length;
        _erste = ersteZeile;
        _zeiger = new int[N + 1];
        for (int j = 0; j < N; j++)
            _zeiger[j + 1] = _zeiger[j] + (j - _erste[j] + 1);
        _werte = new double[_zeiger[N]];
    }

    public int N { get; }

    /// <summary>Gespeicherte Eintraege (Groesse des Profils).</summary>
    public long Profil => _werte.Length;

    private int Index(int zeile, int spalte) => _zeiger[spalte] + zeile - _erste[spalte];

    /// <summary>Addiert einen Wert an (i, j); nur die obere Haelfte wird gespeichert.</summary>
    public void Addiere(int i, int j, double wert)
    {
        if (i > j) (i, j) = (j, i);
        if (i < _erste[j]) throw new InvalidOperationException("Eintrag ausserhalb des Profils.");
        _werte[Index(i, j)] += wert;
    }

    /// <summary>
    /// Zerlegt die Matrix an Ort und Stelle in L·D·Lᵀ. Gibt false zurueck, wenn sie nicht positiv definit ist
    /// (bewegliches Bauwerk); dann steht in <paramref name="spalte"/> der erste betroffene Freiheitsgrad.
    /// </summary>
    public bool Zerlege(out int spalte)
    {
        _ursprungsDiagonale = new double[N];
        for (int j = 0; j < N; j++) _ursprungsDiagonale[j] = _werte[Index(j, j)];

        for (int j = 0; j < N; j++)
        {
            int mj = _erste[j];
            int pj = _zeiger[j] - mj; // _werte[pj + r] = Eintrag (r, j)
            // g_ij = k_ij - Summe l_ri * g_rj
            for (int i = mj + 1; i < j; i++)
            {
                int mi = _erste[i];
                int pi = _zeiger[i] - mi;
                int m = Math.Max(mi, mj);
                _werte[pj + i] -= Skalarprodukt(_werte.AsSpan(pi + m, i - m), _werte.AsSpan(pj + m, i - m));
            }
            double diagonale = _werte[pj + j];
            for (int r = mj; r < j; r++)
            {
                double g = _werte[pj + r];
                double l = g / _werte[_zeiger[r] - _erste[r] + r];
                _werte[pj + r] = l;
                diagonale -= g * l;
            }
            _werte[pj + j] = diagonale;
            double bezug = Math.Abs(_ursprungsDiagonale[j]);
            if (!double.IsFinite(diagonale) || diagonale <= 1e-10 * Math.Max(bezug, 1e-30))
            {
                spalte = j;
                return false;
            }
        }
        spalte = -1;
        return true;
    }

    private static double Skalarprodukt(ReadOnlySpan<double> a, ReadOnlySpan<double> b)
    {
        double summe = 0;
        int i = 0;
        if (Vector.IsHardwareAccelerated && a.Length >= Vector<double>.Count * 2)
        {
            var v = Vector<double>.Zero;
            int breite = Vector<double>.Count;
            for (; i <= a.Length - breite; i += breite)
                v += new Vector<double>(a.Slice(i, breite)) * new Vector<double>(b.Slice(i, breite));
            summe = Vector.Dot(v, Vector<double>.One);
        }
        for (; i < a.Length; i++) summe += a[i] * b[i];
        return summe;
    }

    /// <summary>Loest L·D·Lᵀ·x = b nach einer erfolgreichen Zerlegung; b wird durch x ersetzt.</summary>
    public void Loese(double[] b)
    {
        for (int j = 0; j < N; j++)
        {
            int mj = _erste[j];
            int pj = _zeiger[j] - mj;
            double summe = 0;
            for (int r = mj; r < j; r++) summe += _werte[pj + r] * b[r];
            b[j] -= summe;
        }
        for (int j = 0; j < N; j++) b[j] /= _werte[_zeiger[j] - _erste[j] + j];
        for (int j = N - 1; j >= 0; j--)
        {
            int mj = _erste[j];
            int pj = _zeiger[j] - mj;
            double x = b[j];
            for (int r = mj; r < j; r++) b[r] -= _werte[pj + r] * x;
        }
    }
}
