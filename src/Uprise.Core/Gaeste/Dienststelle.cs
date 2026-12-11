namespace Uprise.Core.Gaeste;

/// <summary>Ein Gast will zu einem Dienst: wann er dort ankommt und wie geduldig er ist (1 = normal, 1,5 = geduldig).</summary>
public sealed record Anfrage(int GastId, double Minute, double Geduld);

/// <summary>Was daraus wurde: Wartezeit in Spielminuten und ob er aufgegeben hat.</summary>
public sealed record Bedienung(int GastId, double Minute, double Wartezeit, bool Aufgegeben);

/// <summary>
/// Plätze und Schlange eines Dienstes (Bauplan 0.7, Teil C): Es werden so viele Gäste gleichzeitig bedient, wie der Dienst
/// Plätze hat; wer keinen Platz bekommt, stellt sich an (wer zuerst kommt, wird zuerst bedient). Müsste ein Gast länger
/// warten, als seine Geduld reicht, gibt er auf und belegt keinen Platz.
/// </summary>
public static class Dienststelle
{
    public static IReadOnlyList<Bedienung> Ablauf(int plaetze, double bedienMinuten, IEnumerable<Anfrage> anfragen, double aufgebenMinuten)
    {
        var frei = Enumerable.Repeat(double.NegativeInfinity, Math.Max(1, plaetze)).ToArray();
        var ergebnis = new List<Bedienung>();
        foreach (var a in anfragen.OrderBy(a => a.Minute).ThenBy(a => a.GastId))
        {
            int platz = 0;
            for (int i = 1; i < frei.Length; i++) if (frei[i] < frei[platz]) platz = i;
            double beginn = Math.Max(a.Minute, frei[platz]);
            double warten = beginn - a.Minute;
            if (warten > aufgebenMinuten * a.Geduld + 1e-9)
            {
                ergebnis.Add(new Bedienung(a.GastId, a.Minute, aufgebenMinuten * a.Geduld, true));
                continue;
            }
            frei[platz] = beginn + bedienMinuten;
            ergebnis.Add(new Bedienung(a.GastId, a.Minute, warten, false));
        }
        return ergebnis;
    }

    /// <summary>Längste Schlange: wie viele gleichzeitig warten (ohne die, die gerade bedient werden).</summary>
    public static int LaengsteSchlange(IReadOnlyList<Bedienung> bedienungen)
    {
        var ereignisse = bedienungen.Where(b => b.Wartezeit > 1e-9)
            .SelectMany(b => new[] { (Zeit: b.Minute, Delta: 1), (Zeit: b.Minute + b.Wartezeit, Delta: -1) })
            .OrderBy(e => e.Zeit).ThenBy(e => e.Delta);
        int jetzt = 0, hoechstens = 0;
        foreach (var e in ereignisse) hoechstens = Math.Max(hoechstens, jetzt += e.Delta);
        return hoechstens;
    }
}
