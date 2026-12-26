using System.Reflection;
using System.Text.Json;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Boden;

/// <summary>Moorlinsen je Karte (Bauplan Welt und Untergrund, Teil A): liegen nie unter dem Motel.</summary>
public sealed record Moorlinsenregel(int AnzahlMin, int AnzahlMax, int BreiteMinM, int BreiteMaxM, int DickeMinM, int DickeMaxM, int AbstandMotelM);

/// <summary>Werte fuer die Bodenerzeugung aus <c>Daten/boden.json</c>.</summary>
public sealed record Bodenregeln(
    int AbschnittBreiteMinM, int AbschnittBreiteMaxM,
    int FelstiefeMinM, int FelstiefeMaxM, int FelstiefeStreuungM,
    int WeicheSchichtenMin, int WeicheSchichtenMax,
    IReadOnlyDictionary<string, int> WeicheArten, string Unten, Moorlinsenregel Moorlinsen,
    int GrundwasserTiefeMinM = 3, int GrundwasserTiefeMaxM = 14)
{
    public static Bodenregeln Standard()
    {
        using var strom = Assembly.GetExecutingAssembly().GetManifestResourceStream("Daten/boden.json")
            ?? throw new InvalidOperationException(T("boden.json fehlt im Kern."));
        using var leser = new StreamReader(strom);
        return AusJson(leser.ReadToEnd());
    }

    public static Bodenregeln AusJson(string json)
    {
        var optionen = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var r = JsonSerializer.Deserialize<Bodenregeln>(json, optionen) ?? throw new FormatException(T("Bodendatei ist leer."));
        if (r.WeicheArten is not { Count: > 0 }) throw new FormatException(T("Bodendatei: weicheArten fehlen."));
        return r;
    }
}

/// <summary>
/// Erzeugt den Boden eines neuen Spiels (Bauplan Welt und Untergrund, Teil A): je Abschnitt (6–14 m) zwei bis vier weiche
/// Schichten aus Lehm, Sand und Kies bis zur Felstiefe (je Karte 4–12 m, je Abschnitt leicht gestreut), darunter Fels.
/// Dazu ein bis zwei Moorlinsen oben, nie unter dem Motel, und der Grundwasserspiegel (Teil G). Alles folgt aus der Startzahl.
/// </summary>
public sealed class Bodenerzeuger
{
    private readonly Bodenregeln _r;

    public Bodenerzeuger(Bodenregeln regeln) => _r = regeln;

    /// <param name="motelVonM">Linke Kante des Motels (Meter).</param>
    /// <param name="motelBisM">Rechte Kante des Motels (Meter); dort und links davon liegt oben kein Moor.</param>
    public Bodenkarte Erzeugen(int breiteM, int motelVonM, int motelBisM, int startzahl)
    {
        var zufall = new Random(startzahl);
        var spalten = new List<Schicht>[breiteM];
        int felsKarte = zufall.Next(_r.FelstiefeMinM, _r.FelstiefeMaxM + 1);
        foreach (var (von, bis) in Abschnitte(breiteM, zufall))
        {
            var schichten = Schichtfolge(felsKarte, zufall);
            for (int m = von; m < bis; m++) spalten[m] = schichten;
        }
        foreach (var (von, bis, dicke) in Moorlinsen(breiteM, motelVonM, motelBisM, zufall))
            for (int m = von; m < bis; m++) spalten[m] = MitMoor(spalten[m], dicke);
        // Teil G (R30): Grundwasserspiegel je Karte, ganze Meter; 3 m = Unterkante von −1, 14 m = in −5.
        int grundwasser = zufall.Next(_r.GrundwasserTiefeMinM, _r.GrundwasserTiefeMaxM + 1);
        return new Bodenkarte(Zusammenfassen(spalten), startzahl, grundwasserTiefeM: grundwasser);
    }

    /// <summary>Boden eines Nachbargrundstücks ab <paramref name="vonM"/>; <paramref name="weich"/> = überall Moor in voller Dicke oben.</summary>
    public IReadOnlyList<Bodenabschnitt> Nachbar(int vonM, int breiteM, int startzahl, int nummer, bool weich)
    {
        int felsKarte = new Random(startzahl).Next(_r.FelstiefeMinM, _r.FelstiefeMaxM + 1); // wie auf dem eigenen Grundstück
        var schichten = Schichtfolge(felsKarte, new Random(unchecked(startzahl * 31 + nummer)));
        return new[] { new Bodenabschnitt(vonM, vonM + breiteM, weich ? MitMoor(schichten, _r.Moorlinsen.DickeMaxM) : schichten) };
    }

    private IEnumerable<(int Von, int Bis)> Abschnitte(int breiteM, Random zufall)
    {
        int x = 0;
        while (x < breiteM)
        {
            int bis = Math.Min(breiteM, x + zufall.Next(_r.AbschnittBreiteMinM, _r.AbschnittBreiteMaxM + 1));
            if (breiteM - bis < _r.AbschnittBreiteMinM) bis = breiteM; // kein Rest unter der Mindestbreite
            yield return (x, bis);
            x = bis;
        }
    }

    /// <summary>Weiche Schichten bis zur Felstiefe (ganze Meter, jede mindestens 1 m), nie zweimal dieselbe Art uebereinander.</summary>
    private List<Schicht> Schichtfolge(int felsKarte, Random zufall)
    {
        int streu = _r.FelstiefeStreuungM;
        int fels = Math.Clamp(felsKarte + zufall.Next(-streu, streu + 1), _r.FelstiefeMinM, _r.FelstiefeMaxM);
        int anzahl = Math.Min(fels, zufall.Next(_r.WeicheSchichtenMin, _r.WeicheSchichtenMax + 1));
        var grenzen = Enumerable.Range(1, fels - 1).OrderBy(_ => zufall.Next()).Take(anzahl - 1).Append(fels).OrderBy(g => g);
        var schichten = new List<Schicht>();
        string? vorher = null;
        foreach (int bis in grenzen)
        {
            vorher = Art(zufall, vorher);
            schichten.Add(new Schicht(vorher, bis));
        }
        schichten.Add(new Schicht(_r.Unten, Schicht.Endlos));
        return schichten;
    }

    private string Art(Random zufall, string? nichtDiese)
    {
        var arten = _r.WeicheArten.Where(a => a.Key != nichtDiese && a.Value > 0).ToList();
        if (arten.Count == 0) return nichtDiese ?? _r.Unten;
        int wurf = zufall.Next(arten.Sum(a => a.Value));
        foreach (var (id, gewicht) in arten)
        {
            if (wurf < gewicht) return id;
            wurf -= gewicht;
        }
        return arten[^1].Key;
    }

    private IEnumerable<(int Von, int Bis, int Dicke)> Moorlinsen(int breiteM, int motelVonM, int motelBisM, Random zufall)
    {
        var l = _r.Moorlinsen;
        int anzahl = zufall.Next(l.AnzahlMin, l.AnzahlMax + 1);
        int frei = motelBisM + l.AbstandMotelM; // erste freie Stelle rechts vom Motel
        var linsen = new List<(int, int, int)>();
        for (int i = 0; i < anzahl; i++)
        {
            int breite = zufall.Next(l.BreiteMinM, l.BreiteMaxM + 1);
            if (frei + breite > breiteM) break; // kein Platz mehr
            int von = zufall.Next(frei, breiteM - breite + 1);
            if (i + 1 < anzahl) von = Math.Min(von, Math.Max(frei, breiteM - breite - l.BreiteMinM - 1));
            linsen.Add((von, von + breite, zufall.Next(l.DickeMinM, l.DickeMaxM + 1)));
            frei = von + breite + 1;
        }
        return linsen;
    }

    /// <summary>Moor ersetzt die obersten <paramref name="dicke"/> Meter; darunter bleibt die Schichtfolge.</summary>
    private static List<Schicht> MitMoor(List<Schicht> schichten, int dicke)
    {
        var neu = new List<Schicht> { new("moor", dicke) };
        neu.AddRange(schichten.Where(s => s.BisTiefeM > dicke));
        return neu;
    }

    private static List<Bodenabschnitt> Zusammenfassen(List<Schicht>[] spalten)
    {
        var abschnitte = new List<Bodenabschnitt>();
        int von = 0;
        for (int m = 1; m <= spalten.Length; m++)
        {
            if (m < spalten.Length && spalten[m].SequenceEqual(spalten[von])) continue;
            abschnitte.Add(new Bodenabschnitt(von, m, spalten[von]));
            von = m;
        }
        return abschnitte;
    }
}
