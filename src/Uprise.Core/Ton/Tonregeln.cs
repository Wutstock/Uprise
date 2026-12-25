using Uprise.Core.Einstellungen;
using Uprise.Core.Welt;

namespace Uprise.Core.Ton;

/// <summary>Ein Geräusch aus <c>Daten/toene.json</c>: Grundlautstärke in dB und kleinster Abstand zwischen zwei
/// Wiedergaben (damit z. B. viele Buchungen nicht zu Dauergeklingel werden).</summary>
public sealed record Effektregel(double LautDb, double AbstandSek);

public sealed record Windregel(Dictionary<string, double> Jahreszeit, double JeStockwerk, double Hoechstens);

public sealed record Stimmenregel(double JeGast, double Hoechstens, double NachtFaktor, int NachtVon, int NachtBis);

/// <summary>Paket Wetter: Regen je Wetterlage (Pegel 0–1), Sturm macht Wind lauter und bringt ab und zu Donner.</summary>
public sealed record Sturmregel(double WindDazu, double DonnerJeMinute);

public sealed record Umgebungsregeln(Windregel Wind, Stimmenregel Stimmen, Dictionary<string, double>? Regen = null, Sturmregel? Sturm = null);

public sealed record Startlautstaerke(int Gesamt, int Effekte, int Umgebung, int Musik = 60);

/// <summary>
/// Ton-Grundpaket (Norman 22.12.2026): Effekte (Klick, Bauen, Fertig, Geld, Meldung, Fehler, Warnung, Einsturz, Fund) und
/// leise Umgebung (Wind, Stimmen). Werte in <c>Daten/toene.json</c>; die Töne selbst erzeugt <c>werkzeuge/ton/toene.py</c>.
/// </summary>
public sealed record Tonregeln(Startlautstaerke Lautstaerke, Dictionary<string, Effektregel> Effekte, Umgebungsregeln Umgebung, Musikregeln? Musik = null)
{
    public static Tonregeln Standard() => Datenquelle.Json<Tonregeln>(Datenquelle.Text("toene.json"));

    /// <summary>Regler 0–100 % in 5-%-Schritten für Gesamt, Effekte und Umgebung.</summary>
    public static readonly Prozentregler Regler = new(0, 100, 80);

    /// <summary>Lautstärke in dB aus einem Regler in Prozent; 0 % = stumm (null).</summary>
    public static double? Dezibel(int prozent)
    {
        int p = Regler.Gueltig(prozent);
        return p == 0 ? null : 20 * Math.Log10(p / 100.0);
    }

    /// <summary>Wind: je Jahreszeit, oben am Turm etwas mehr (0 … höchstens).</summary>
    public double Wind(Jahreszeit jahreszeit, int hoechstesStockwerk)
    {
        double basis = Umgebung.Wind.Jahreszeit.GetValueOrDefault(jahreszeit.ToString().ToLowerInvariant(), 0);
        return Math.Clamp(basis + Umgebung.Wind.JeStockwerk * Math.Max(0, hoechstesStockwerk), 0, Umgebung.Wind.Hoechstens);
    }

    /// <summary>Wind mit Wetter (Paket Wetter): bei Sturm deutlich lauter.</summary>
    public double Wind(Jahreszeit jahreszeit, int hoechstesStockwerk, Wetter.Wetterlage lage) =>
        Math.Clamp(Wind(jahreszeit, hoechstesStockwerk) + (lage == Wetter.Wetterlage.Sturm ? Umgebung.Sturm?.WindDazu ?? 0 : 0), 0, Umgebung.Wind.Hoechstens);

    /// <summary>Regen-Schleife: Pegel je Wetterlage (0 bei Sonne).</summary>
    public double Regen(Wetter.Wetterlage lage) => Umgebung.Regen?.GetValueOrDefault(lage.ToString().ToLowerInvariant()) ?? 0;

    /// <summary>Kommt in diesem Zeitabschnitt ein Donner? Nur bei Sturm; <paramref name="wurf"/> gleichverteilt 0–1.</summary>
    public bool Donner(Wetter.Wetterlage lage, double sekunden, double wurf) =>
        lage == Wetter.Wetterlage.Sturm && wurf < (Umgebung.Sturm?.DonnerJeMinute ?? 0) * sekunden / 60;

    /// <summary>Stimmen: mehr Gäste im Haus, lauteres Gemurmel; nachts leiser.</summary>
    public double Stimmen(int gaesteImHaus, int stunde)
    {
        var s = Umgebung.Stimmen;
        double laut = Math.Min(s.Hoechstens, s.JeGast * Math.Max(0, gaesteImHaus));
        bool nacht = s.NachtVon > s.NachtBis ? stunde >= s.NachtVon || stunde < s.NachtBis : stunde >= s.NachtVon && stunde < s.NachtBis;
        return nacht ? laut * s.NachtFaktor : laut;
    }
}

/// <summary>Merkt sich, wann ein Geräusch zuletzt lief, und lässt es erst nach seinem Abstand wieder zu.</summary>
public sealed class Taktsperre
{
    private readonly Tonregeln _regeln;
    private readonly Dictionary<string, double> _zuletzt = new();

    public Taktsperre(Tonregeln regeln) => _regeln = regeln;

    /// <summary>Darf <paramref name="name"/> zur Zeit <paramref name="sekunde"/> (Echtzeit) spielen? Unbekannte Namen nie.</summary>
    public bool Darf(string name, double sekunde)
    {
        if (!_regeln.Effekte.TryGetValue(name, out var regel)) return false;
        if (_zuletzt.TryGetValue(name, out double z) && sekunde - z < regel.AbstandSek) return false;
        _zuletzt[name] = sekunde;
        return true;
    }
}
