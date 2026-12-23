using Uprise.Core.Gaeste;
using Uprise.Core.Welt;

namespace Uprise.Core.Wetter;

/// <summary>Eine Wetterphase: von Stunde bis Stunde (seit Tag 1, 0 Uhr) dieselbe Wetterlage.</summary>
public sealed record Wetterphase(double VonStunde, double BisStunde, Wetterlage Lage);

/// <summary>
/// Das Wetter des Spiels (Paket Wetter, Teil A/B; DR 11.1): Phasen mit zufälliger Länge, die nächste Lage gewichtet nach
/// Jahreszeit, nie zweimal Sturm hintereinander. Alles folgt aus der Startzahl der Karte; deshalb muss das Wetter nicht
/// gespeichert werden. Temperatur = Grundwert je Jahreszeit + Tageskurve + Zuschlag je Wetter; Schnee über der
/// Schneegrenze fällt als Regen.
/// </summary>
public sealed class Wetterdienst
{
    private readonly Wetterregeln _regeln;
    private readonly Func<int> _startzahl;
    private readonly List<Wetterphase> _phasen = new();
    private int _gemerkteStartzahl;

    public Wetterdienst(Wetterregeln regeln, Func<int> startzahl)
    {
        _regeln = regeln;
        _startzahl = startzahl;
    }

    public Wetterregeln Regeln => _regeln;

    public static string Name(Wetterlage l) => l switch
    {
        Wetterlage.Sonne => Texte.Sprache.T("Sonne"),
        Wetterlage.Regen => Texte.Sprache.T("Regen"),
        Wetterlage.Schnee => Texte.Sprache.T("Schnee"),
        _ => Texte.Sprache.T("Sturm"),
    };

    /// <summary>Die gezogene Phase zu dieser Spielstunde.</summary>
    public Wetterphase Phase(double stunde)
    {
        if (_startzahl() != _gemerkteStartzahl || _phasen.Count == 0)
        {
            _phasen.Clear();
            _mittel.Clear();
            _gemerkteStartzahl = _startzahl();
        }
        stunde = Math.Max(0, stunde);
        while (_phasen.Count == 0 || _phasen[^1].BisStunde <= stunde) _phasen.Add(Naechste());
        int lo = 0, hi = _phasen.Count - 1;
        while (lo < hi)
        {
            int mitte = (lo + hi) / 2;
            if (_phasen[mitte].BisStunde <= stunde) lo = mitte + 1; else hi = mitte;
        }
        return _phasen[lo];
    }

    /// <summary>Wetterlage, die man sieht: Schnee über der Schneegrenze fällt als Regen.</summary>
    public Wetterlage Lage(double stunde)
    {
        var gezogen = Phase(stunde).Lage;
        return gezogen == Wetterlage.Schnee && Temperatur(stunde) > _regeln.SchneeHoechstens ? Wetterlage.Regen : gezogen;
    }

    /// <summary>Lufttemperatur in °C zu dieser Spielstunde.</summary>
    public double Temperatur(double stunde)
    {
        var jz = new Kalender(stunde * 60).Jahreszeit;
        return _regeln.Grund(jz) + _regeln.TagesSchwankung * Tageskurve(stunde % 24) + _regeln.Zuschlag(Phase(stunde).Lage);
    }

    /// <summary>Mittel über die 24 Stunden eines Tags (Tag ab 1): Temperatur und Anreise-Faktor (Teil E).</summary>
    public double Tagesmittel(int tag)
    {
        if (_startzahl() != _gemerkteStartzahl) Phase(0); // neue Karte: Phasen und Merkliste neu
        if (_mittel.TryGetValue(tag, out double m)) return m;
        return _mittel[tag] = Enumerable.Range(0, 24).Average(h => Temperatur((tag - 1) * 24 + h + 0.5));
    }

    private readonly Dictionary<int, double> _mittel = new();

    public double AnreiseFaktor(int tag) => Enumerable.Range(0, 24).Average(h => _regeln.Anreise(Lage((tag - 1) * 24 + h + 0.5)));

    /// <summary>−1 zur kühlsten Stunde, +1 zur wärmsten, dazwischen weich (Kosinus).</summary>
    public double Tageskurve(double stundeImTag)
    {
        double k = _regeln.KuehlsteStunde, w = _regeln.WaermsteStunde;
        double h = (stundeImTag - k + 24) % 24; // Stunden seit dem kühlsten Punkt
        double steigen = w - k;
        return h <= steigen ? -Math.Cos(Math.PI * h / steigen) : Math.Cos(Math.PI * (h - steigen) / (24 - steigen));
    }

    private Wetterphase Naechste()
    {
        double von = _phasen.Count == 0 ? 0 : _phasen[^1].BisStunde;
        var vorher = _phasen.Count == 0 ? (Wetterlage?)null : _phasen[^1].Lage;
        var zufall = Zufall.Fuer(_gemerkteStartzahl, _phasen.Count, -71);
        var anteile = _regeln.Anteile(new Kalender(von * 60).Jahreszeit).ToArray();
        if (vorher == Wetterlage.Sturm) anteile[(int)Wetterlage.Sturm] = 0;
        double summe = anteile.Sum(), wurf = zufall.NextDouble() * summe;
        var lage = Wetterlage.Sonne;
        for (int i = 0; i < anteile.Length; i++)
        {
            if (anteile[i] <= 0) continue;
            lage = (Wetterlage)i;
            if (wurf < anteile[i]) break;
            wurf -= anteile[i];
        }
        var (min, max) = _regeln.Phase(lage);
        return new Wetterphase(von, von + zufall.Next(min, max + 1), lage);
    }
}
