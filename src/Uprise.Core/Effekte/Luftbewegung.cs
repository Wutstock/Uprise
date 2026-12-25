using Uprise.Core.Welt;

namespace Uprise.Core.Effekte;

/// <summary>
/// Ofenrauch (Paket „Lebendige Baustelle und Klangwelt“, Norman 25.12.2026): Wölkchen steigen aus dem Schornstein über dem
/// Dach, ziehen mit dem Wind zur Seite, werden größer und blasser. Rein aus der Uhrzeit gerechnet, ohne gespeicherten Zustand.
/// </summary>
public sealed class Rauchfahne
{
    public Rauchfahne(Rauchregeln regeln) => Regeln = regeln;

    public Rauchregeln Regeln { get; }

    /// <summary>Schornstein eines Ofenraums: rechts im Raum, oben auf dem höchsten Raum darüber (der Rauch kommt aus dem Dach).</summary>
    public static (double XM, double YM) Schornstein(Raum ofen, IEnumerable<Raum> raeume, int raumhoeheM)
    {
        double x = ofen.BisM - 0.6;
        int oben = raeume.Where(r => !r.ImBau && r.VonM <= x && x < r.BisM && r.Stockwerk >= ofen.Stockwerk)
            .Select(r => r.Stockwerk).DefaultIfEmpty(ofen.Stockwerk).Max();
        return (x, (oben + 1) * raumhoeheM);
    }

    /// <summary>Die Wölkchen zur Zeit <paramref name="sekunden"/>; <paramref name="wind"/> −1 … 1 (Richtung und Stärke).</summary>
    public IEnumerable<Teilchen> Wolken(double xM, double yM, double sekunden, double wind = 0.5, int versatz = 0)
    {
        var r = Regeln;
        for (int i = 0; i < r.Puffs; i++)
        {
            double phase = ((sekunden / r.DauerSek + (double)i / r.Puffs + versatz * 0.37) % 1 + 1) % 1;
            double wackeln = 0.15 * Math.Sin((sekunden + i) * 1.7);
            yield return new Teilchen(xM + r.DriftM * wind * phase + wackeln * phase, yM + r.SteigtM * phase,
                r.RadiusM + r.WachstumM * phase, r.Deckkraft * (1 - phase) * Math.Min(1, phase * 6));
        }
    }
}

/// <summary>
/// Funken an einem überlasteten Stromkabel: alle paar Sekunden ein kurzer Schauer, die Funken
/// fliegen im Bogen und fallen. Rein aus der Uhrzeit gerechnet.
/// </summary>
public sealed class Funkenschlag
{
    public Funkenschlag(Funkenregeln regeln) => Regeln = regeln;

    public Funkenregeln Regeln { get; }

    public IEnumerable<Teilchen> Funken(double xM, double yM, double sekunden, int nummer = 0)
    {
        var r = Regeln;
        double imZyklus = ((sekunden + nummer * 0.53) % r.AbstandSek + r.AbstandSek) % r.AbstandSek;
        if (imZyklus > r.DauerSek) yield break;
        var z = new Random(nummer * 7919 + (int)Math.Floor((sekunden + nummer * 0.53) / r.AbstandSek));
        for (int i = 0; i < r.Anzahl; i++)
        {
            double winkel = z.NextDouble() * Math.PI, tempo = r.TempoM * (0.5 + z.NextDouble());
            double t = imZyklus;
            yield return new Teilchen(xM + Math.Cos(winkel) * tempo * t, yM + Math.Sin(winkel) * tempo * t - r.SchwereM * t * t / 2,
                0.05, 1 - imZyklus / r.DauerSek);
        }
    }
}

/// <summary>
/// Staub beim Einsturz: Ein Haufen Teilchen quillt an der Einsturzstelle auf, breitet sich aus, steigt etwas und verblasst.
/// Mehr Trümmer, mehr Staub. Hält Zustand, weil eine Wolke einmal ausgelöst wird und dann abklingt.
/// </summary>
public sealed class Staubwolken
{
    private readonly List<(double X, double Y, double Vx, double Vy, double Alter)> _teilchen = new();
    private readonly Random _zufall;

    public Staubwolken(Staubregeln regeln, int startzahl = 25122026)
    {
        Regeln = regeln;
        _zufall = new Random(startzahl);
    }

    public Staubregeln Regeln { get; }

    public int Anzahl => _teilchen.Count;

    /// <summary>Staub an einer Einsturzstelle (von–bis in Metern, Höhe in Metern) aus so vielen Tonnen Trümmern.</summary>
    public void Ausloesen(double vonM, double bisM, double yM, double tonnen)
    {
        int n = (int)Math.Min(Regeln.Hoechstens, Math.Max(4, Math.Round(tonnen * Regeln.JeTonne)));
        for (int i = 0; i < n && _teilchen.Count < Regeln.Hoechstens * 3; i++)
        {
            double x = vonM + (bisM - vonM) * _zufall.NextDouble();
            double richtung = _zufall.NextDouble() * 2 - 1;
            _teilchen.Add((x, yM + _zufall.NextDouble() * 0.5, richtung * Regeln.TempoM, Regeln.SteigtM * (0.3 + 0.7 * _zufall.NextDouble()), 0));
        }
    }

    /// <summary>Die Zeit läuft (echte Sekunden): Teilchen bewegen sich, werden langsamer und verschwinden nach der Dauer.</summary>
    public void Fortschreiten(double sekunden)
    {
        for (int i = _teilchen.Count - 1; i >= 0; i--)
        {
            var t = _teilchen[i];
            double alter = t.Alter + sekunden;
            if (alter >= Regeln.DauerSek) { _teilchen.RemoveAt(i); continue; }
            double bremse = Math.Exp(-sekunden * 1.5);
            _teilchen[i] = (t.X + t.Vx * sekunden, t.Y + t.Vy * sekunden, t.Vx * bremse, t.Vy * bremse, alter);
        }
    }

    public IEnumerable<Teilchen> Alle => _teilchen.Select(t =>
    {
        double anteil = t.Alter / Regeln.DauerSek;
        return new Teilchen(t.X, t.Y, Regeln.RadiusM + Regeln.WachstumM * anteil, Regeln.Deckkraft * (1 - anteil));
    });
}
