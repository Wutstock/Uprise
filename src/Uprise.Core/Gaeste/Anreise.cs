using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>Gäste einer Klasse, die aus angebundenen Orten der Umgebung kommen (R43-2): Mittelwert je Tag und Zeitraum.</summary>
public sealed record Ortsgaeste(string KlasseId, double JeTag, int VonStunde, int BisStunde);

/// <summary>
/// Wer an einem Tag kommt (Bauplan 0.4, Abschnitt 11.1; Zahlenpaket 8.2): Zufallsgaeste, Busse zu festen Zeiten, Autos je freiem
/// Stellplatz. Alles × Bewertung (1★ ×0,6 … 5★ ×1,5) × Jahreszeit. Wiederholbar aus Startzahl und Tag.
/// </summary>
public sealed class Anreise
{
    private readonly Gaesteregeln _regeln;

    public Anreise(Gaesteregeln regeln) => _regeln = regeln;

    /// <summary>Faktor aus Bewertung (gleitend zwischen den ganzen Sternen) und Jahreszeit.</summary>
    public double Faktor(double bewertung, Jahreszeit jahreszeit)
    {
        var b = _regeln.Anreise.Bewertung;
        double s = Math.Clamp(bewertung, 1, b.Count) - 1;
        int i = Math.Min(b.Count - 2, (int)Math.Floor(s));
        double fb = b[i] + (b[i + 1] - b[i]) * (s - i);
        return fb * _regeln.Anreise.Jahreszeit[(int)jahreszeit];
    }

    /// <summary>Plan fuer einen Tag, nach Uhrzeit sortiert. <paramref name="freieStellplaetze"/> zaehlt zu Tagesbeginn.</summary>
    /// <param name="ruf">Ruf des Hauses (Stufe 0.6, Teil J); null = wirkt nicht.</param>
    /// <param name="reklame">Zusätzliche Zufallsgäste durch Schilder am Haus (Paket Fassade, R38).</param>
    /// <param name="hoechstesStockwerk">Oberstes fertiges Stockwerk: ab dem 2. kommen mehr Zufallsgäste (Stufe 0.9b).</param>
    public List<Ankunft> Plan(int startzahl, int tag, Jahreszeit jahreszeit, double bewertung, int haltestelleStufe, int freieStellplaetze,
        double? ruf = null, int hoechstesStockwerk = 0, double wetter = 1, double busFaktor = 1, Func<string, double>? klassenfaktor = null, double reklame = 0,
        IReadOnlyList<Gaesteklasse>? anspruchsvolle = null, IReadOnlyList<Ortsgaeste>? orte = null)
    {
        var a = _regeln.Anreise;
        var z = Zufall.Fuer(startzahl, tag);
        double f = Faktor(bewertung, jahreszeit) * (ruf is double r ? _regeln.Ruf.Gaeste(r) : 1) * wetter; // wetter: Paket Wetter, Teil E
        var plan = new List<Ankunft>();
        string Klasse(double rucksackAnteil) => z.NextDouble() < rucksackAnteil ? "rucksack" : "standard";
        // Spezialisierung (R34-2): die andere Gästeklasse kommt etwas seltener. Zufall nur, wenn ein Nachteil wirkt.
        bool Kommt(string klasse) => klassenfaktor is null || klassenfaktor(klasse) >= 1 || z.NextDouble() < klassenfaktor(klasse);

        for (int i = Zufall.Poisson(z, (a.ZufallsgaesteJeTag + a.Turmgaeste(hoechstesStockwerk) + reklame) * f); i > 0; i--)
        {
            var ankunft = new Ankunft(z.Next(0, 24 * 60), Klasse(a.ZufallsRucksackAnteil), Anreiseart.Zufall);
            if (Kommt(ankunft.KlasseId)) plan.Add(ankunft);
        }
        if (haltestelleStufe > 0)
        {
            var busse = haltestelleStufe >= 2 ? a.BusseStufe2 : a.Busse;
            double jeBus = a.JeBus * f * (haltestelleStufe >= 2 ? 1 + a.Stufe2Mehr : 1) * busFaktor; // Herberge: mehr Gäste je Bus (S-3)
            foreach (int stunde in busse)
                for (int i = Zufall.Poisson(z, jeBus); i > 0; i--)
                {
                    var ankunft = new Ankunft(stunde * 60 + i, Klasse(a.BusRucksackAnteil), Anreiseart.Bus);
                    if (Kommt(ankunft.KlasseId)) plan.Add(ankunft);
                }
        }
        for (int i = Math.Min(freieStellplaetze, Zufall.Poisson(z, a.JeStellplatzUndTag * freieStellplaetze * f)); i > 0; i--)
            plan.Add(new Ankunft(z.Next(9 * 60, 21 * 60), "standard", Anreiseart.Auto));
        // Neue Gästeklassen (R39-1): freigeschaltete Klassen kommen zusätzlich, mit Taxi oder Limousine (Annahme G-1).
        // Ohne freie Klasse wird kein Zufall gezogen, der Plan bleibt genau wie vorher.
        foreach (var k in anspruchsvolle ?? Array.Empty<Gaesteklasse>())
            if (k.Anreise is { } an)
                for (int i = Zufall.Poisson(z, an.JeTag * f); i > 0; i--)
                {
                    var ankunft = new Ankunft(z.Next(an.VonStunde * 60, an.BisStunde * 60), k.Id, Anreiseart.Zufall);
                    if (Kommt(ankunft.KlasseId)) plan.Add(ankunft);
                }
        // Umgebungskarte (R43-2): Gäste aus angebundenen Orten. Wie oben ändert sich ohne Anbindung nichts am Zufall.
        foreach (var o in orte ?? Array.Empty<Ortsgaeste>())
            for (int i = Zufall.Poisson(z, o.JeTag * f); i > 0; i--)
            {
                var ankunft = new Ankunft(z.Next(o.VonStunde * 60, o.BisStunde * 60), o.KlasseId, Anreiseart.Zufall);
                if (Kommt(ankunft.KlasseId)) plan.Add(ankunft);
            }
        return plan.OrderBy(x => x.Minute).ToList();
    }
}
