using static Uprise.Core.Texte.Sprache;
using Uprise.Core;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Texte der kleinen Karte am Mauszeiger (T-13, Norman 09.12.2026): kurz und passend zur Ansicht. Normal: Belegung, Gast,
/// Zufriedenheit, Zustand. Geld: was der Raum am Tag bringt und kostet, mit Grund. Statik: wie stark sein Tragwerk belastet ist.
/// Ausführlich steht alles im Infofenster (Klick).
/// </summary>
internal static class Kurzinfotexte
{
    public static string Raum(Spielwelt w, Raum r, Ansicht ansicht)
    {
        var plan = w.Raumplan;
        string kopf = T("{0} · {1}", plan.Katalog[r.ArtId].Name, Infotexte.Stockwerk(r.Stockwerk));
        string inhalt = ansicht switch
        {
            Ansicht.Geld => Geld(w, r),
            Ansicht.Statik => Statik(w.Bauwerk, plan, r),
            Ansicht.Zustand => ZustandText(w, r),
            _ => Normal(w, r),
        };
        return kopf + "\n" + inhalt;
    }

    public static string Bauteil(Spielwelt w, Bauteil b)
    {
        var bw = w.Bauwerk;
        string text = T("{0} aus {1}", Uprise.Core.Bauteil.ArtName(b.Art), bw.Katalog[b.MaterialId].Name);
        if (bw.Statik.Fuer(b.Id) is { AufDemBoden: false } e) text += "\n" + T("Belastet zu {0}", Mass.Prozent(e.Auslastung))
            + (bw.ImWind && bw.StatikBeiSturm.Fuer(b.Id) is { } s ? T(", bei Sturm zu {0}", Mass.Prozent(s.Auslastung)) : "");
        text += "\n" + Infotexte.Zustand(bw.ZustandVon(b.Id));
        double euro = w.Instandhaltung.ReparaturEuro(b);
        return euro > 0.5 ? text + "\n" + T("Reparieren kostet {0}", Mass.Euro(euro)) : text;
    }

    private static string Sauberkeit(Spielwelt w, Raum r) =>
        w.Art == Spielart.Motel && Infotexte.Sauberkeit(w.Sauberkeit, r) is { Length: > 0 } s ? "\n" + s : "";

    /// <summary>Ansicht „Zustand“ (T-21): wie gut der Raum noch ist und was die Reparatur kostet.</summary>
    private static string ZustandText(Spielwelt w, Raum r)
    {
        string text = Infotexte.Zustand(r.Zustand, tragend: false) + (r.Kaputt ? T(" – kaputt") : "") + Sauberkeit(w, r);
        double euro = w.Instandhaltung.ReparaturEuro(r);
        return euro > 0.5 ? text + "\n" + T("Reparieren kostet {0} (Rechtsklick → Info → Reparieren)", Mass.Euro(euro)) : text + "\n" + T("Wie neu.");
    }

    private static string Normal(Spielwelt w, Raum r)
    {
        var plan = w.Raumplan;
        if (r.ImBau) return T("Baustelle: wird gerade gebaut");
        string text = Infotexte.Zustand(r.Zustand, tragend: false) + (r.Kaputt ? T(" – kaputt") : "") + Sauberkeit(w, r);
        if (w.Gaeste.Regeln.ZimmerVon(r.ArtId) is not null && r.Benutzbar)
        {
            var gast = w.Gaeste.Gaeste.FirstOrDefault(g => g.ZimmerId == r.Id);
            text += "\n" + (gast is null
                ? T("Frei – kein Gast")
                : T("Bewohnt: {0}, zufrieden zu {1:0} von 100", w.Gaeste.Regeln.Klasse(gast.KlasseId).Name, w.Gaeste.Zufriedenheit(gast, r))
                    + (Uprise.Core.Gaeste.Zufriedenheit.Dringendstes(w.Gaeste.Beduerfnisse(r, gast)) is { } d
                        ? "\n" + T("Fehlt am meisten: {0}", d.Name) : ""));
        }
        if (plan.Wegproblem(r) is { } weg) text += "\n⚠ " + weg;
        // Gewinn oder Verlust auch in der normalen Ansicht (Norman 09.12.2026, T-50).
        if (w.Art == Spielart.Motel && !r.ImBau)
        {
            double heute = Uprise.Core.Geld.Raumbilanz.Heute(w).GetValueOrDefault(r.Id);
            text += "\n" + T("Heute hochgerechnet: {0} am Tag", Mass.EuroVorzeichen(heute));
        }
        return text;
    }

    private static string Geld(Spielwelt w, Raum r)
    {
        double bilanz = Uprise.Core.Geld.Raumbilanz.JeTag(w.Kasse, w.Betriebskosten, new[] { r }, w.Kalender.Tag).GetValueOrDefault(r.Id);
        double heute = Uprise.Core.Geld.Raumbilanz.Heute(w).GetValueOrDefault(r.Id);
        string text = T("Heute hochgerechnet: {0} am Tag", Mass.EuroVorzeichen(heute)) + "\n"
            + T("Im Schnitt am Tag: {0}{1}", bilanz >= 0 ? "+" : "", Mass.Euro(bilanz)) + "\n"
            + T("Laufende Kosten: {0} am Tag", Mass.Euro(w.Betriebskosten.Raumkosten(r))) + "\n";
        return text + Grund(w, r, bilanz);
    }

    /// <summary>Warum der Raum Geld bringt oder nicht – in einem Satz.</summary>
    private static string Grund(Spielwelt w, Raum r, double bilanz)
    {
        if (r.ImBau) return T("Bringt noch nichts: wird gerade gebaut.");
        if (w.Raumplan.Eingestuerzt(r)) return T("Bringt nichts: eingestürzt. Erst eine neue Decke darunter bauen, dann reparieren.");
        if (r.Kaputt) return T("Bringt nichts: kaputt, erst reparieren.");
        if (!w.Raumplan.Erreichbar(r)) return T("Bringt nichts: kein Weg hierher.");
        if (w.Gaeste.Regeln.ZimmerVon(r.ArtId) is null) return T("Kein Zimmer: bringt selbst kein Geld, kostet Wartung und Strom, hilft aber den Gästen.");
        if (w.Gaeste.Gaeste.All(g => g.ZimmerId != r.Id)) return T("Bringt gerade nichts: kein Gast. Wartung, Reinigung und Strom kosten trotzdem.");
        // Gaeste zahlen erst bei der Abreise (T-30): bis dahin zaehlen nur die Kosten, der Schnitt kann also noch im Minus sein.
        if (bilanz < 0) return T("Ein Gast wohnt hier und zahlt bei der Abreise. Bis dahin zählen nur die Kosten, darum steht der Schnitt noch im Minus.");
        return w.Gaeste.Markt.MitBad().Contains(r.Id)
            ? T("Bringt Geld: Ein Gast wohnt hier.")
            : T("Bringt wenig: Kein Bad in Reichweite, nur Tiefstpreis.");
    }

    private static string Statik(Bauwerk bw, Raumplan plan, Raum r)
    {
        int h = plan.Katalog.RaumhoeheM;
        double boden = r.BodenM(h), decke = boden + h;
        var teile = bw.Bauteile.Where(b => !b.IstFundament
            && Math.Max(b.Start.XMeter, b.Ende.XMeter) >= r.VonM && Math.Min(b.Start.XMeter, b.Ende.XMeter) <= r.BisM
            && Math.Max(b.Start.YMeter, b.Ende.YMeter) >= boden && Math.Min(b.Start.YMeter, b.Ende.YMeter) <= decke).ToList();
        if (teile.Count == 0) return T("Kein Tragwerk gefunden.");
        var hoechste = teile.Select(b => bw.Statik.Fuer(b.Id)).Where(e => e is { AufDemBoden: false }).Max(e => e?.Auslastung);
        return (hoechste is { } a ? T("Tragwerk belastet bis {0}", Mass.Prozent(a)) : T("Tragwerk liegt auf dem Boden")) + "\n"
            + T("Schlechtester Zustand im Tragwerk: {0}", Mass.Prozent(teile.Min(b => bw.ZustandVon(b.Id))));
    }
}
