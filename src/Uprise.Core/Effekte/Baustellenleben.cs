using Uprise.Core.Welt;

namespace Uprise.Core.Effekte;

/// <summary>Wo ein Bauarbeiter steht: Fußpunkt in Metern, ob er hämmert (sonst trägt er und läuft hin und her), Blickrichtung, Nummer fürs Bild.</summary>
public readonly record struct Arbeiterplatz(double XM, double BodenM, bool Haemmert, bool NachLinks, int Nummer);

/// <summary>
/// Paket „Lebendige Baustelle und Klangwelt“ (Norman 25.12.2026, OF-041 „Bauarbeiter, Gerüstaufbau“): rechnet ohne Godot, wo die
/// Bauarbeiter der laufenden Aufträge stehen und wie hoch das Gerüst eines Raums schon ist. Je Trupp arbeiten zwei Leute:
/// einer hämmert am Bauteil, einer trägt Material heran. Das Bild malt die Darstellung.
/// </summary>
public sealed class Baustellenleben
{
    public Baustellenleben(Baustellenregeln regeln) => Regeln = regeln;

    public Baustellenregeln Regeln { get; }

    /// <summary>Anteil der Raumhöhe, den das Gerüst schon einnimmt (wächst mit dem Fortschritt des Auftrags).</summary>
    public double Geruestanteil(double fortschritt) => Math.Clamp(Regeln.GeruestStart + (1 - Regeln.GeruestStart) * fortschritt, 0, 1);

    /// <summary>Arbeiter aller Aufträge, an denen gerade gearbeitet wird.</summary>
    public IReadOnlyList<Arbeiterplatz> Plaetze(IEnumerable<Bauauftrag> inArbeit, Func<int, Raum?> raum, int raumhoeheM)
    {
        var liste = new List<Arbeiterplatz>();
        foreach (var a in inArbeit)
        {
            if (Ort(a, raum, raumhoeheM) is not (double x, double boden)) continue;
            for (int i = 0; i < Regeln.ArbeiterJeTrupp; i++)
            {
                bool haemmert = i % 2 == 0;
                double dx = haemmert ? -Regeln.AbstandM : -Regeln.AbstandM - Regeln.LaufweiteM * (1 + i / 2);
                liste.Add(new Arbeiterplatz(Math.Max(0.3, x + dx), boden, haemmert, false, a.Id * 7 + i));
            }
        }
        return liste;
    }

    /// <summary>Wo am Auftrag gearbeitet wird: am aktuellen Bauteil (senkrecht am Fuß, waagrecht auf dem Boden darunter),
    /// sonst im Raum (Ausbau, Leitungen). Null, wenn der Ort unbekannt ist.</summary>
    internal static (double X, double Boden)? Ort(Bauauftrag a, Func<int, Raum?> raum, int raumhoeheM)
    {
        if (a.Aktuell?.Teil is { } t)
        {
            double unten = Math.Min(t.Start.YMeter, t.Ende.YMeter);
            if (t.IstSenkrecht) return (t.Start.XMeter, Math.Max(0, unten));
            double boden = unten <= 0 ? 0 : Math.Max(0, (Math.Ceiling(unten / raumhoeheM - 1e-9) - 1) * raumhoeheM);
            return ((t.Start.XMeter + t.Ende.XMeter) / 2, boden);
        }
        if (a.RaumId is int id && raum(id) is { } r) return ((r.VonM + r.BisM) / 2, r.BodenM(raumhoeheM));
        return null;
    }
}
