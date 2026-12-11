using Uprise.Core.Welt;

namespace Uprise.Core.Komfort;

public enum Waermestufe { Warm, Kuehl, Kalt }

/// <summary>Wärme eines Zimmers mit Grund: Punkte, Außenwände, Fenster, beheizte und kalte Nachbarn.</summary>
public sealed record Waerme(Waermestufe Stufe, double Punkte, int Aussenwaende, bool Fenster, int NachbarnWarm, int NachbarnKalt);

/// <summary>Werte für die Wärme aus <c>komfort.json</c> (Bauplan 0.6, Abschnitt 8b).</summary>
public sealed class Waermeregeln
{
    public double Aussenwand { get; set; } = 1;
    public double AussenwandMassiv { get; set; } = 0.5;
    public List<string> Massiv { get; set; } = new() { "mauerwerk", "stahlbeton" };
    public double Fenster { get; set; } = 0.5;
    public double NachbarWarm { get; set; } = 0.5;
    public double NachbarKalt { get; set; } = 0.5;
    public double WarmAb { get; set; } = -1;
    public double KuehlAb { get; set; } = -3;
    public double KuehlKomfortAbzug { get; set; } = 10;
    public double HolzJeAussenwand { get; set; } = 0.5;
    public double HolzInnen { get; set; } = -0.25;

    public static Waermeregeln Standard() => AusJson(Datenquelle.Text("komfort.json"));

    public static Waermeregeln AusJson(string json) => Datenquelle.Json<DateiDto>(json).Waerme ?? new Waermeregeln();

    private sealed class DateiDto
    {
        public Waermeregeln? Waerme { get; set; }
    }
}

/// <summary>
/// Wärme mit Ausbreitung (Bauplan 0.6, Teil H; Annahme B7): nur Herbst und Winter, nur Räume mit Wärme-Pflicht. Ofen an =
/// 0 Punkte; jede Außenwand −1 (Mauerwerk/Stahlbeton −0,5), ein Fenster −0,5, beheizter Nachbar +0,5, unbeheizter −0,5.
/// Ab −1 warm, ab −3 kühl (Pflicht erfüllt, Komfort −10), sonst oder ohne brennenden Ofen kalt. Holz: +50 % je Außenwand,
/// Innenzimmer −25 %. Nichts davon wird gespeichert.
/// </summary>
public sealed class Waermekarte
{
    private readonly Bauwerk _bw;
    private readonly Raumplan _plan;
    private readonly Func<Raum, bool> _brauchtWaerme;
    private readonly Func<Raum, bool> _beheizt;
    private readonly Func<Raum, bool> _ofenBereit;

    /// <param name="brauchtWaerme">Raum mit Wärme-Pflicht (Gästezimmer).</param>
    /// <param name="beheizt">Brennt heute der Ofen eines Nachbarn?</param>
    /// <param name="ofenBereit">Hat der Raum selbst einen Ofen, der brennt, sobald ein Gast da ist (nicht kalt eingeteilt)?</param>
    public Waermekarte(Waermeregeln regeln, Bauwerk bauwerk, Raumplan plan, Func<Raum, bool> brauchtWaerme, Func<Raum, bool> beheizt,
        Func<Raum, bool>? ofenBereit = null)
    {
        _ofenBereit = ofenBereit ?? beheizt;
        Regeln = regeln;
        _bw = bauwerk;
        _plan = plan;
        _brauchtWaerme = brauchtWaerme;
        _beheizt = beheizt;
    }

    public Waermeregeln Regeln { get; }

    /// <summary>Wärme des Raums in dieser Jahreszeit; null außerhalb der Heizzeit oder ohne Wärme-Pflicht.</summary>
    public Waerme? Stand(Raum r, Jahreszeit j)
    {
        if (!Versorgung.Heizung.Heizzeit(j) || !_brauchtWaerme(r)) return null;
        var (links, rechts) = Nachbarn(r);
        double punkte = 0;
        int aussen = 0, warm = 0, kalt = 0;
        foreach (var (nachbar, x) in new[] { (links, r.VonM), (rechts, r.BisM) })
        {
            if (nachbar is null)
            {
                aussen++;
                punkte -= Massiv(r, x) ? Regeln.AussenwandMassiv : Regeln.Aussenwand;
            }
            else if (_beheizt(nachbar))
            {
                warm++;
                punkte += Regeln.NachbarWarm;
            }
            else
            {
                kalt++;
                punkte -= Regeln.NachbarKalt;
            }
        }
        bool fenster = aussen > 0; // Annahme B8: an einer Außenwand hat ein Zimmer ein Fenster
        if (fenster) punkte -= Regeln.Fenster;
        var stufe = !_ofenBereit(r) ? Waermestufe.Kalt : punkte >= Regeln.WarmAb ? Waermestufe.Warm : punkte >= Regeln.KuehlAb ? Waermestufe.Kuehl : Waermestufe.Kalt;
        return new Waerme(stufe, punkte, aussen, fenster, warm, kalt);
    }

    /// <summary>Komfortabzug: kühl −10.</summary>
    public double Komfortabzug(Raum r, Jahreszeit j) => Stand(r, j)?.Stufe == Waermestufe.Kuehl ? Regeln.KuehlKomfortAbzug : 0;

    /// <summary>Holz-Faktor des Ofens: 1 + 50 % je Außenwand (massiv halb so viel), Innenzimmer 0,75.</summary>
    public double Holzfaktor(Raum r)
    {
        var (links, rechts) = Nachbarn(r);
        double f = 1;
        if (links is null) f += Regeln.HolzJeAussenwand * (Massiv(r, r.VonM) ? Regeln.AussenwandMassiv / Regeln.Aussenwand : 1);
        if (rechts is null) f += Regeln.HolzJeAussenwand * (Massiv(r, r.BisM) ? Regeln.AussenwandMassiv / Regeln.Aussenwand : 1);
        return links is not null && rechts is not null ? 1 + Regeln.HolzInnen : f;
    }

    private (Raum? Links, Raum? Rechts) Nachbarn(Raum r) => (
        _plan.Raeume.FirstOrDefault(n => n.Id != r.Id && n.Stockwerk == r.Stockwerk && n.BisM == r.VonM),
        _plan.Raeume.FirstOrDefault(n => n.Id != r.Id && n.Stockwerk == r.Stockwerk && n.VonM == r.BisM));

    /// <summary>Steht an dieser Raumkante eine Wand aus Mauerwerk oder Stahlbeton?</summary>
    private bool Massiv(Raum r, int xM)
    {
        int h = _plan.Katalog.RaumhoeheM;
        int mitte = (r.BodenM(h) * 2 + h) * Punkt.ViertelJeMeter / 2, x = xM * Punkt.ViertelJeMeter;
        return _bw.Bauteile.Any(t => t.Art is BauteilArt.Wand or BauteilArt.Installationswand && t.Start.X == t.Ende.X
            && Math.Abs(t.Start.X - x) <= 2 && t.Start.Y <= mitte && t.Ende.Y >= mitte && Regeln.Massiv.Contains(t.MaterialId));
    }
}
