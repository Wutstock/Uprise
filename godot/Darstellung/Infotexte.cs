using static Uprise.Core.Texte.Sprache;
using Uprise.Core;
using Uprise.Core.Welt;
using Uprise.Core.Boden;
using Uprise.Core.Statik;
using Uprise.Core.Versagen;

namespace Uprise.Darstellung;

/// <summary>Zusatzzeilen fuer das Infofenster aus dem Zustand des Bauwerks (reine Funktionen, Code-Richtlinie 3.2).</summary>
internal static class Infotexte
{
    /// <summary>„Hält noch etwa X Std.“ fuer ueberlastete Teile (Bauplan 0.3, Abschnitt 3).</summary>
    public static string? Versagen(Bauwerk bauwerk, Bauteil b, TeilErgebnis? e)
    {
        if (e is null || e.AufDemBoden) return null;
        if (Versagensrechnung.Wirksam(e, bauwerk.Regeln) < bauwerk.Regeln.WarnungAb) return null;
        double h = Versagensrechnung.RestStunden(bauwerk, b, e);
        if (double.IsInfinity(h)) return null;
        return h < 1 ? T("⚠ Hält nur noch weniger als eine Stunde.") : T("⚠ Hält noch etwa {0:0} Std.", Math.Round(h));
    }

    /// <summary>Boden unter dem Fundament oder unter dem Fuss des Teils (Emre E-06).</summary>
    public static string? Gruendung(Bauwerk bauwerk, Bauteil b, bool bodenAufgedeckt)
    {
        var gruendungen = bauwerk.Gruendungen();
        Gruendung? g = b.IstFundament
            ? gruendungen.FirstOrDefault(x => x.FundamentId == b.Id)
            : b.Start.Y == 0 && b.IstSenkrecht ? gruendungen.FirstOrDefault(x => x.Enthaelt(b.Start.X)) : null;
        if (g is null) return b.IstFundament ? T("Trägt gerade nichts.") : null;
        double setzung = g.FundamentId is { } fid
            ? Math.Max(bauwerk.Setzungen.Fundament(fid).Links, bauwerk.Setzungen.Fundament(fid).Rechts)
            : bauwerk.Setzungen.Fuss(b.Start.X);
        bool bekannt = bodenAufgedeckt;
        for (int m = g.XVon / 4; m <= (g.XBis - 1) / 4 && !bekannt; m++) bekannt = bauwerk.Boden.IstGebohrt(m);
        if (g.XVon == g.XBis) bekannt = bekannt || bauwerk.Boden.IstGebohrt(g.XVon / 4);
        return Infofenster.GruendungText(g, bekannt, setzung);
    }

    /// <summary>„Zustand: 60 % (trägt noch 80 %)“; unter 40 % mit Hinweis (Bauplan 0.4, Abschnitt 9).</summary>
    public static string Zustand(double zustand, bool tragend = true) =>
        T("Zustand: {0}", Mass.Prozent(zustand))
        + (tragend && zustand < 0.995 ? T(" (trägt noch {0})", Mass.Prozent(0.5 + 0.5 * zustand)) : "")
        + (zustand < 0.4 ? T(" – dringend reparieren") : "");

    public static string Stockwerk(int stockwerk) => stockwerk == 0 ? T("Erdgeschoss") : T("{0}. Stock", stockwerk);

    /// <summary>Infotext zu einem Raum (Bauplan 0.4, Abschnitt 7).</summary>
    /// <summary>Gaeste-Zeilen fuer ein Zimmer im Motel: Preis, Bad, wer gerade wohnt (Bauplan 0.4, Abschnitt 11).</summary>
    public static string Gaeste(Uprise.Core.Gaeste.Gaestesystem g, Raum r)
    {
        if (g.Regeln.ZimmerVon(r.ArtId) is null || !r.Benutzbar) return "";
        bool mitBad = g.Markt.MitBad().Contains(r.Id);
        string text = "\n" + T("Preis: {0} je Nacht", Mass.Euro(g.Markt.Preis(r, !mitBad)))
            + (mitBad ? "" : T(" ⚠ Kein Bad in Reichweite: nur Tiefstpreis (ein Bad reicht für 4 Zimmer)")) + "\n";
        var gast = g.Gaeste.FirstOrDefault(x => x.ZimmerId == r.Id);
        if (gast is null) return text + T("Frei");
        var klasse = g.Regeln.Klasse(gast.KlasseId);
        return text + T("Gast: {0}, reist an Tag {1} ab · zufrieden zu {2:0} von 100", klasse.Name, gast.AbreiseTag, g.Zufriedenheit(gast, r));
    }

    public static string Raum(Raumplan plan, Raum r)
    {
        var art = plan.Katalog[r.ArtId];
        string lage = Stockwerk(r.Stockwerk);
        return T("{0} (Raum Nr. {1})\n", art.Name, r.Id)
            + T("{0} m breit · {1} · von {2} m bis {3} m\n", r.BreiteM, lage, r.VonM, r.BisM)
            + Zustand(r.Zustand, tragend: false) +(r.Kaputt ? T(" – kaputt, nicht benutzbar") : "") + "\n"
            + T("Last auf dem Boden: {0:0} kg je m²\n", art.NutzlastKgM2)
            + (plan.Erreichbar(r) ? "" : T("⚠ Nicht erreichbar: Es fehlt eine Treppe darunter.\n"))
            + (art.BrauchtFenster && !plan.HatFenster(r) ? T("⚠ Kein Fenster mehr: Beide Seiten sind zugebaut.\n") : "")
            + (plan.Getragen(r) ? "" : T("⚠ Steht auf keiner Decke mehr.\n"))
            + T("Abreißen gibt {0} zurück; das Tragwerk bleibt stehen.", Mass.Euro(plan.Kosten(r.ArtId) * plan.Katalog.AbrissErstattung));
    }
}
