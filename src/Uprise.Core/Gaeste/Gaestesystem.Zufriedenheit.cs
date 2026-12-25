using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>Gästesystem: Zufriedenheit und Bedürfnisse (ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public sealed partial class Gaestesystem
{
    /// <summary>Zufriedenheit dieses Gasts, wenn er jetzt abreisen wuerde (auch fuer das Infofenster).</summary>
    public double Zufriedenheit(Gast g, Raum raum) => Math.Max(0, Math.Min(100,
        _zufriedenheit.Wert(_regeln.Klasse(g.KlasseId), Erfuellung(raum, g.PreisJeNacht, g.Bereitschaft), g.Mangelhaft, Ansprueche)
        * (1 + Freundlichkeit())) - Zufriedenheitsabzug(raum) - (LebenWirkt ? g.WarteabzugJeNacht : 0));

    /// <summary>Punkte, die direkt von der Zufriedenheit abgehen (Stufe 0.6: Gestank einer vollen Sammelstelle, −10).</summary>
    public Func<Raum, double> Zufriedenheitsabzug { get; set; } = _ => 0;

    /// <summary>Aufschlag auf die Zufriedenheit durch freundliches Rezeptionspersonal (R10-1, z. B. 0,05 = +5 %).</summary>
    public Func<double> Freundlichkeit { get; set; } = () => 0;

    /// <summary>Beduerfnisse einzeln (T-47): mit Gast nach seinen Gewichten, ohne Gast was das Zimmer bietet (ohne Preis-Leistung).</summary>
    public IReadOnlyList<Beduerfnisstand> Beduerfnisse(Raum raum, Gast? g)
    {
        if (g is not null)
            return Uprise.Core.Gaeste.Zufriedenheit.Punkte(Erfuellung(raum, g.PreisJeNacht, g.Bereitschaft), _regeln.Klasse(g.KlasseId));
        return Uprise.Core.Gaeste.Zufriedenheit.Punkte(Erfuellung(raum, 0, 0), mitPreisLeistung: false);
    }

    /// <summary>Gesundheit aus Sauberkeit, Gestank und Raumklima (Stufe 0.6, Teil I); null = noch neutral.</summary>
    public Func<Raum, double?> Gesundheit { get; set; } = _ => null;

    /// <summary>Freizeit-Zuschlag, z. B. eine Vitrine mit Fund in der Nähe (Paket Welt und Untergrund, W2).</summary>
    public Func<Raum, double> Freizeitbonus { get; set; } = _ => 0;

    /// <summary>Internet im Zimmer (R39-2): 100 mit Router, 0 ohne; null = neutral (Sandkasten).</summary>
    public Func<Raum, double?> Internet { get; set; } = _ => null;

    /// <summary>Ruhe im Zimmer aus dem Lärm (Stufe 0.6, Teil G); null = noch neutral.</summary>
    public Func<Raum, double?> Ruhe { get; set; } = _ => null;

    /// <summary>Komfortpunkte, die einem Gast im Zimmer abgehen (Schmutz, kühl) oder dazukommen (negativ: Fenster), Stufe 0.6.</summary>
    public Func<Raum, double> Komfortabzug { get; set; } = _ => 0;

    private Erfuellung Erfuellung(Raum raum, double preis, double bereitschaft)
    {
        var e = _zufriedenheit.Erfuellung(raum, Math.Max(0, raum.BreiteM - _plan.Katalog[raum.ArtId].MinBreiteM), preis,
            bereitschaft, _aussen.HaltestelleStufe, Stellplaetze, Imbisse.Fuer(raum) is not null,
            Imbisse.Fuer(raum)?.ArtId == Imbissreichweite.Restaurant, TiefgaragePlaetze() > 0);
        // Stufe 0.7 (M5): Nähe zu Imbiss und Bad gibt einen kleinen Bonus, nie einen Abzug.
        if (LebenWirkt && Imbisse.Fuer(raum) is { } essen && Imbisse.NaeheFuer(raum, Imbisse.Offene()) is double imbissNah)
            e = e with { Soziales = Math.Min(100, e.Soziales + Naehe.Bonus(essen.ArtId) * imbissNah) };
        if (LebenWirkt && _markt.BadZuteilung().TryGetValue(raum.Id, out int badId) && _plan.Finde(badId) is { } bad && Naehe.Wert(bad, raum) is double badNah)
            e = e with { Komfort = Math.Min(100, e.Komfort + Naehe.Bonus(bad.ArtId) * badNah) };
        double abzug = Komfortabzug(raum);
        if (abzug != 0) e = e with { Komfort = Math.Clamp(e.Komfort - abzug, 0, 100) };
        if (Freizeitbonus(raum) is > 0 and var freizeit) e = e with { Freizeit = Math.Min(100, e.Freizeit + freizeit) };
        if (Ruhe(raum) is double ruhe) e = e with { Ruhe = ruhe, RuheBerechnet = true };
        if (Internet(raum) is double netz) e = e with { Internet = netz };
        if (Gesundheit(raum) is double gesund) e = e with { Gesundheit = gesund, GesundheitBerechnet = true };
        return e;
    }
}
