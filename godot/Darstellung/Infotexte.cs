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
        for (int m = g.XVon / 4; m <= (g.XBis - 1) / 4 && !bekannt; m++) bekannt = bauwerk.Boden.IstAufgedeckt(m, 0);
        if (g.XVon == g.XBis) bekannt = bekannt || bauwerk.Boden.IstAufgedeckt(g.XVon / 4, 0);
        return Infofenster.GruendungText(g, bekannt, setzung);
    }

    /// <summary>„Zustand: 60 % (trägt noch 80 %)“; unter 40 % mit Hinweis (Bauplan 0.4, Abschnitt 9).</summary>
    public static string Zustand(double zustand, bool tragend = true) =>
        T("Zustand: {0}", Mass.Prozent(zustand))
        + (tragend && zustand < 0.995 ? T(" (trägt noch {0})", Mass.Prozent(0.5 + 0.5 * zustand)) : "")
        + (zustand < 0.4 ? T(" – dringend reparieren") : "");

    /// <summary>„Sauberkeit: 40 % – mäßig, Komfort −15“ (Stufe 0.6, Teil A); leer für Räume, die nicht schmutzig werden.</summary>
    public static string Sauberkeit(Uprise.Core.Betrieb.Sauberkeit s, Raum r)
    {
        if (!s.Betroffen(r)) return "";
        string text = T("Sauberkeit: {0}", Mass.Prozent(s.Wert(r.Id)));
        return s.Stufe(r.Id) switch
        {
            Uprise.Core.Betrieb.Sauberkeitsstufe.Schmutzig => text + T(" – schmutzig, Komfort −{0:0}", s.Abzug(r.Id)),
            Uprise.Core.Betrieb.Sauberkeitsstufe.Maessig => text + T(" – mäßig, Komfort −{0:0}", s.Abzug(r.Id)),
            _ => text,
        };
    }

    /// <summary>Sammelstelle: „Müll: 14 von 16 Säcken · Müllabfuhr am Tag 5“ (Stufe 0.6, Teil C); sonst leer.</summary>
    public static string Muell(Uprise.Core.Betrieb.Muellsammelstelle m, Raum r, Kalender k)
    {
        if (r.ArtId != m.Regeln.Sammelstelle || !r.Benutzbar) return "";
        double platz = m.Platz(k.Jahreszeit);
        string text = "\n" + T("Müll: {0:0} von {1:0} Säcken (alle Abstellräume zusammen){2}", Math.Ceiling(m.Saecke - 1e-9), platz,
            Uprise.Core.Betrieb.Muellsammelstelle.Kalt(k.Jahreszeit) ? T(", halber Platz wegen Holz") : "");
        text += "\n" + (m.NaechsteAbfuhrTag <= k.Tag + 1 ? T("Müllabfuhr kommt morgen früh.") : T("Müllabfuhr kommt in {0} Tagen.", m.NaechsteAbfuhrTag - k.Tag));
        return m.Ueberlauf(k.Jahreszeit) > 0 ? text + "\n" + T("⚠ Voll: Die übrigen Säcke stehen daneben und stinken.") : text;
    }

    public static string Stockwerk(int stockwerk) => stockwerk == -1 ? T("Keller") : stockwerk < 0 ? T("Keller −{0}", -stockwerk)
        : stockwerk == 0 ? T("Erdgeschoss") : T("{0}. Stock", stockwerk);

    /// <summary>Infotext zu einem Raum (Bauplan 0.4, Abschnitt 7).</summary>
    /// <summary>Gaeste-Zeilen fuer ein Zimmer im Motel: Preis, Bad, wer gerade wohnt (Bauplan 0.4, Abschnitt 11).</summary>
    public static string Gaeste(Uprise.Core.Gaeste.Gaestesystem g, Raum r)
    {
        if (g.Regeln.ZimmerVon(r.ArtId) is null || !r.Benutzbar) return "";
        bool mitBad = g.Markt.MitBad().Contains(r.Id);
        string text = "\n" + T("Preis: {0} je Nacht", Mass.Euro(g.Markt.Preis(r, !mitBad)))
            + (mitBad ? "" : T(" ⚠ Kein Bad in Reichweite: nur Tiefstpreis (ein Bad reicht für 4 Zimmer)")) + "\n";
        double aussicht = g.Regeln.Aussicht.Euro(r);
        if (aussicht > 0) // Bauplan 0.9 Teil D: Aussicht sichtbar machen
            text += T("Aussicht: +{0}, Komfort +{1:0} (Gäste zahlen gern mehr)", Mass.Euro(aussicht), g.Regeln.Aussicht.Komfort(r)) + "\n";
        var gast = g.Gaeste.FirstOrDefault(x => x.ZimmerId == r.Id);
        if (gast is null) return text + T("Frei");
        var klasse = g.Regeln.Klasse(gast.KlasseId);
        return text + T("Gast: {0}, reist an Tag {1} ab · zufrieden zu {2:0} von 100", klasse.Name, gast.AbreiseTag, g.Zufriedenheit(gast, r));
    }

    /// <summary>
    /// Warnzeile, wenn dem Raum Strom, Wasser oder Waerme fehlt (Norman 10.12.2026, T-60): steht im Ueberblick und im Reiter
    /// Zufriedenheit ganz oben. Im Gaestezimmer mit der Folge (Bauplan 0.5, 6.1). null = alles da.
    /// </summary>
    public static string? Mangel(IReadOnlyList<string> fehlt, bool gaestezimmer, double hoechstens) =>
        fehlt.Count == 0 ? null
        : gaestezimmer ? T("⚠ Fehlt: {0} – Gäste höchstens {1:0} zufrieden, nur Tiefstpreis.", string.Join(", ", fehlt), hoechstens)
        : T("⚠ Fehlt: {0} – der Raum arbeitet nicht richtig (Reiter Versorgung).", string.Join(", ", fehlt));

    /// <summary>
    /// Reiter „Zufriedenheit“ eines Zimmers (Norman 09.12.2026, T-47): jedes Beduerfnis gruen (passt) oder rot (fehlt),
    /// das wichtigste fuer diesen Gast zuerst, dazu was am meisten fehlt und was dagegen hilft. null = kein Gaestezimmer.
    /// </summary>
    public static Bilanz? Zufriedenheit(Uprise.Core.Gaeste.Gaestesystem g, Raum r, string? mangel = null)
    {
        if (g.Regeln.ZimmerVon(r.ArtId) is null || !r.Benutzbar) return null;
        var gast = g.Gaeste.FirstOrDefault(x => x.ZimmerId == r.Id);
        var punkte = g.Beduerfnisse(r, gast);
        // T-169: links was passt (grün), rechts was fehlt (rot), unten wie zufrieden der Gast ist.
        string Zeile(Uprise.Core.Gaeste.Beduerfnisstand p) => $"{p.Name}: {p.Wert:0}"
            + (gast is null ? "" : p.Gewicht >= 20 ? T(" · sehr wichtig") : p.Gewicht >= 12 ? T(" · wichtig") : "");
        var plus = punkte.Where(p => p.ImSpiel && !p.Fehlt).Select(Zeile).ToList();
        var minus = punkte.Where(p => p.ImSpiel && p.Fehlt).Select(Zeile).ToList();
        string kopf = (mangel is null ? "" : mangel + "\n") + (gast is null
            ? T("Frei. Das bietet dieses Zimmer dem nächsten Gast:")
            : T("{0} · Gast im Zimmer", g.Regeln.Klasse(gast.KlasseId).Name));
        double wert = gast is null ? punkte.Where(p => p.ImSpiel).Select(p => p.Wert).DefaultIfEmpty(0).Average() : g.Zufriedenheit(gast, r);
        string ergebnis = gast is null ? T("Im Schnitt {0:0} von 100", wert) : T("Zufrieden zu {0:0} von 100", wert);
        var fuss = new List<string>();
        if (Uprise.Core.Gaeste.Zufriedenheit.Dringendstes(punkte) is { } d) fuss.Add(T("Fehlt am meisten: {0}. {1}", d.Name, Tipp(d.Id)));
        var spaeter = punkte.Where(p => !p.ImSpiel).Select(p => p.Name).ToList();
        if (spaeter.Count > 0) fuss.Add(T("Kommt später (zählt jetzt neutral): {0}", string.Join(", ", spaeter)));
        return new Bilanz(kopf, plus, minus, ergebnis, wert >= 50, string.Join("\n", fuss));
    }

    private static string Tipp(string id) => id switch
    {
        "komfort" => T("Hilft: reparieren, breiter bauen oder bessere Zimmerstufe."),
        "anbindung" => T("Hilft: Bushaltestelle oder Parkplatz."),
        "soziales" => T("Hilft: Imbiss öffnen."),
        "preisleistung" => T("Hilft: Preis senken oder Zimmer verbessern."),
        _ => "",
    };

    /// <summary>Reiter „Bau“ eines Raums (UI-Konzept 5): das Tragwerk im Raum und unter ihm, Material, Gewicht, Auslastung.</summary>
    public static string RaumBau(Bauwerk bw, Raumplan plan, Raum r)
    {
        int h = plan.Katalog.RaumhoeheM;
        double boden = r.BodenM(h), decke = boden + h;
        var teile = bw.Bauteile.Where(b => !b.IstFundament
            && Math.Max(b.Start.XMeter, b.Ende.XMeter) >= r.VonM && Math.Min(b.Start.XMeter, b.Ende.XMeter) <= r.BisM
            && Math.Max(b.Start.YMeter, b.Ende.YMeter) >= boden && Math.Min(b.Start.YMeter, b.Ende.YMeter) <= decke).ToList();
        if (teile.Count == 0) return T("Kein Tragwerk gefunden.");
        var sb = new System.Text.StringBuilder(T("Tragwerk dieses Raums:\n"));
        foreach (var g in teile.GroupBy(b => (b.Art, b.MaterialId)).OrderBy(g => g.Key.Art))
            sb.Append(T("· {0}× {1} aus {2}", g.Count(), Bauteil.ArtName(g.Key.Art), bw.Katalog[g.Key.MaterialId].Name)).Append('\n');
        sb.Append(T("Gewicht zusammen: {0}", Mass.Gewicht(teile.Sum(b => bw.Katalog.Berechne(b).GewichtKg)))).Append('\n');
        var statik = bw.Statik;
        var hoechste = teile.Select(b => (Teil: b, E: statik.Fuer(b.Id))).Where(x => x.E is { AufDemBoden: false })
            .OrderByDescending(x => x.E!.Auslastung).FirstOrDefault();
        if (hoechste.E is { } e)
            sb.Append(T("Am stärksten belastet: {0} Nr. {1} mit {2}", Bauteil.ArtName(hoechste.Teil.Art), hoechste.Teil.Id, Mass.Prozent(e.Auslastung))).Append('\n');
        double schlechtester = teile.Min(b => bw.ZustandVon(b.Id));
        sb.Append(T("Schlechtester Zustand im Tragwerk: {0}", Mass.Prozent(schlechtester)));
        sb.Append(T("\nEinzelne Teile: Rechtsklick → Info."));
        return sb.ToString();
    }

    /// <summary>Reiter „Geld“ eines Raums (UI-Konzept 5): was er die letzten 7 Tage gebracht und gekostet hat, was er heute kostet.</summary>
    public static Bilanz RaumGeld(Spielwelt w, Raum r)
    {
        int heute = w.Kalender.Tag, von = Math.Max(1, heute - Uprise.Core.Geld.Raumbilanz.Tage);
        var buchungen = w.Kasse.Buchungen.Where(b => b.RaumId == r.Id).ToList();
        double ein = buchungen.Where(b => b.Tag >= von && b.Tag < heute && b.Betrag > 0).Sum(b => b.Betrag);
        double aus = buchungen.Where(b => b.Tag >= von && b.Tag < heute && b.Betrag < 0 && b.Gruppe != Uprise.Core.Geld.Buchungsgruppe.Bau).Sum(b => b.Betrag);
        double bau = buchungen.Where(b => b.Gruppe == Uprise.Core.Geld.Buchungsgruppe.Bau).Sum(b => b.Betrag);
        double einHeute = buchungen.Where(b => b.Tag == heute && b.Betrag > 0).Sum(b => b.Betrag);
        double bilanz = Uprise.Core.Geld.Raumbilanz.JeTag(w.Kasse, w.Betriebskosten, new[] { r }, heute).GetValueOrDefault(r.Id);
        double hoch = Uprise.Core.Geld.Raumbilanz.Heute(w).GetValueOrDefault(r.Id);
        // T-169: links Einnahmen (grün), rechts Kosten (rot), unten das Ergebnis je Tag.
        var plus = new List<string>
        {
            T("Einnahmen heute: {0}", Mass.Euro(einHeute)),
            T("Letzte {0} Tage: {1}", heute - von, Mass.Euro(ein)),
        };
        var minus = new List<string>
        {
            T("Laufend heute (Wartung, Strom, Wasser): {0}", Mass.Euro(w.Betriebskosten.Raumkosten(r))),
            T("Letzte {0} Tage: {1}", heute - von, Mass.Euro(-aus)),
            T("Bau und Reparaturen bisher: {0}", Mass.Euro(Math.Abs(bau))),
        };
        return new Bilanz(null, plus, minus, T("Im Schnitt am Tag: {0}{1} · heute hochgerechnet {2}", bilanz >= 0 ? "+" : "", Mass.Euro(bilanz), Mass.EuroVorzeichen(hoch)),
            bilanz >= 0, w.Forschung.Erforscht("buchhaltung1") ? null : T("Genauere Zahlen gibt es mit der Forschung „Buchhaltung 1“."));
    }

    /// <summary>Name im Kopf des Infofensters (T-60): „Zimmer Komfort“.</summary>
    public static string Raumname(Raumplan plan, Raum r) => plan.Katalog[r.ArtId].Name;

    /// <summary>T-75: wie viele Gästezimmer dieser Raum versorgt (Bad, Imbiss); leer für andere Räume.</summary>
    public static string Wirkbereich(Uprise.Core.Gaeste.Gaestesystem g, Raum r)
    {
        if (r.ArtId is not ("gemeinschaftsbad" or "imbiss" or "restaurant")) return "";
        int n = g.Wirkbereich(r).Count;
        // Stufe 0.7 (R16-1): Reichweite als Weg über Gang und Treppe; eine Treppe in der Nähe macht Wege kurz.
        string reichweite = T(" Reichweite {0:0} m Weg über Gang und Treppe (ein Stockwerk zählt 6 m); breiter gebaut reicht weiter.",
            g.Naehe.Reichweite(r));
        return (n == 0 ? T("\nVersorgt gerade kein Gästezimmer.")
            : r.ArtId is "imbiss" or "restaurant" ? T("\nVersorgt {0} Gästezimmer in der Nähe (hell umrandet).", n)
            : T("\nVersorgt {0} von höchstens {1} Gästezimmern (hell umrandet).", n, g.Regeln.ZimmerFuerBad(r.BreiteM))
                + T(" Breiter gebaut versorgt es mehr (je Meter +1, höchstens {0}).", g.Regeln.ZimmerJeBadHoechstens)) + reichweite
            + Andrang(g, r);
    }

    /// <summary>Stufe 0.9 Teil A: wohin der Aufzug fährt, oder warum nicht, und wie voll er gestern war.</summary>
    public static string Aufzug(Raumplan plan, Uprise.Core.Gaeste.Gaestesystem g, Raum r)
    {
        if (!plan.Katalog[r.ArtId].IstAufzug || r.ImBau) return "";
        double mitte = (r.VonM + r.BisM) / 2.0;
        var schacht = plan.Wege.Aufzuege.FirstOrDefault(a => a.Halte.Any(h => h.Stockwerk == r.Stockwerk && Math.Abs(h.XM - mitte) < 1e-6));
        if (schacht is null)
            return !plan.AufzugFaehrt(r)
                ? T("\nAufzug steht: kein Strom.")
                : T("\nAufzug fährt noch nirgendwohin: genau darüber oder darunter ein weiteres Aufzugstück bauen (mit Gang daneben).");
        var a = plan.Katalog.Aufzug;
        string text = T("\nAufzug fährt vom {0} bis zum {1}. {2} Personen je Fahrt, alle {3:0} min.",
            Stockwerkname(schacht.VonStockwerk), Stockwerkname(schacht.BisStockwerk), a.PersonenJeFahrt, a.MinutenJeFahrt);
        var fuss = plan.Raeume.FirstOrDefault(x => plan.Katalog[x.ArtId].IstAufzug && x.Stockwerk == schacht.VonStockwerk
            && Math.Abs((x.VonM + x.BisM) / 2.0 - schacht.Halte[0].XM) < 1e-6);
        if (fuss is not null && g.Gestern.Berichte.FirstOrDefault(b => b.RaumId == fuss.Id) is { } b)
            text += T(" Gestern: {0} Fahrten, Ø Wartezeit {1:0} min, längste Schlange {2}.", b.Gaeste, b.WarteSchnitt, b.LaengsteSchlange);
        return text;
    }

    private static string Stockwerkname(int k) => k switch
    {
        < 0 => T("Keller"),
        0 => T("Erdgeschoss"),
        _ => T("{0}. Stock", k),
    };

    /// <summary>Stufe 0.7, Teil C: Plätze und wie es gestern lief („Ø Wartezeit 12 min, 2 aufgegeben“).</summary>
    private static string Andrang(Uprise.Core.Gaeste.Gaestesystem g, Raum r)
    {
        string text = T("\nPlätze: {0} (gleichzeitig).", g.Plaetze(r));
        if (g.Gestern.Berichte.FirstOrDefault(b => b.RaumId == r.Id) is not { } b) return text;
        return text + T(" Gestern: {0} Gäste, Ø Wartezeit {1:0} min, längste Schlange {2}", b.Gaeste, b.WarteSchnitt, b.LaengsteSchlange)
            + (b.Aufgegeben > 0 ? T(", {0} aufgegeben.", b.Aufgegeben) : ".");
    }

    public static string Raum(Raumplan plan, Raum r)
    {
        var art = plan.Katalog[r.ArtId];
        string lage = Stockwerk(r.Stockwerk);
        return T("{0} (Raum Nr. {1})\n", art.Name, r.Id)
            + T("{0} m breit · {1} · von {2} m bis {3} m\n", r.BreiteM, lage, r.VonM, r.BisM)
            + Zustand(r.Zustand, tragend: false) +(r.Kaputt ? T(" – kaputt, nicht benutzbar") : "") + "\n"
            + T("Last auf dem Boden: {0:0} kg je m²\n", art.NutzlastKgM2)
            + (plan.Wegproblem(r) is { } weg ? "⚠ " + weg + "\n" : "")
            + (art.BrauchtFenster && !plan.HatFenster(r) ? T("⚠ Kein Fenster mehr: Beide Seiten sind zugebaut.\n") : "")
            + (plan.Eingestuerzt(r) ? T("⚠ Eingestürzt: Die Decke darunter ist weg. Erst eine neue Decke bauen, dann reparieren.\n")
                : plan.Getragen(r) ? "" : T("⚠ Steht auf keiner Decke mehr.\n"))
            + T("Abreißen gibt {0} zurück; das Tragwerk bleibt stehen.", Mass.Euro(plan.Kosten(r.ArtId) * plan.Katalog.AbrissErstattung));
    }
}
