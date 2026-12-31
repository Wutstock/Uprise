using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Belegschaft;
using Uprise.Core.Boden;
using Uprise.Core.Gaeste;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using Uprise.Core.Versorgung;
using Uprise.Core.Wissen;

namespace Uprise.Core.Welt;

/// <summary>Spielwelt: Handlungen des Spielers (Preise, Aufwerten, Bohren, Gutachten, Abreißen, Reparieren, Einbauen) (ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public sealed partial class Spielwelt
{
    /// <summary>Preis einer Zimmerart setzen; false mit Grund, wenn es noch nicht geht.</summary>
    public bool PreisSetzen(string art, double euro, out string? grund)
    {
        grund = PreiseEinstellbar ? null : Texte.Sprache.T("Eigene Preise gibt es nach der Forschung „Buchhaltung 1“.");
        if (grund is not null) return false;
        Gaeste.Markt.PreisSetzen(art, euro);
        Gaeste.PreiseGeaendert();
        return true;
    }

    /// <summary>Darf dieses Material fuer dieses Bauteil gebaut werden? Im Motel erst nach der Forschung (Annahme F-A1:
    /// Fundamente aus Stein gehen immer, sonst waere die Moorlinse am Anfang nicht zu bebauen).</summary>
    public bool MaterialErforscht(string materialId, BauteilArt art) =>
        Art != Spielart.Motel || art == BauteilArt.Fundament
        || Forschung.MaterialFrei(materialId) && (art != BauteilArt.Windverband || Forschung.Erforscht(HochbauForschung));

    /// <summary>Name der Forschung, die für dieses Material und Bauteil noch fehlt; null = darf gebaut werden.</summary>
    public string? FehlendeForschung(string materialId, BauteilArt art) =>
        MaterialErforscht(materialId, art) ? null
        : !Forschung.MaterialFrei(materialId) ? Forschung.FuerMaterial(materialId)?.Name ?? materialId
        : Forschung.Regeln.Finde(HochbauForschung)?.Name ?? HochbauForschung;

    /// <summary>Upgrade-Werkzeug (Normans Test 0.9, T-195): Preis, Statik und ob das Material schon erforscht ist.</summary>
    public Aufwertungsangebot Aufwertung(int teilId, string materialId)
    {
        var a = Baufirma.Aufwertung(teilId, materialId);
        if (a.Erlaubt && a.Teil is { } t && FehlendeForschung(materialId, t.Art) is { } fehlt)
            a = a with { Grund = T("Braucht die Forschung „{0}“ (Taste R).", fehlt) };
        return a;
    }

    /// <summary>Ein Bauteil in einem besseren Material neu bauen lassen (T-195).</summary>
    public bool Aufwerten(int teilId, string materialId, out string? grund) => Baufirma.Aufwerten(Aufwertung(teilId, materialId), out grund);

    /// <summary>Probebohrung im Motel: kostet Geld (Bauplan 0.4; im Sandkasten frei). Wo schon gebohrt wurde, kostet sie nichts.
    /// Ergebnis: true = neu gebohrt; false mit Grund = zu wenig Geld; false ohne Grund = war schon gebohrt.</summary>
    public bool Bohren(int meter, out string? grund)
    {
        grund = null;
        if (Bauwerk.Boden.Gebohrt.Contains(meter)) return false;
        if (!Kasse.Bezahlen(Buchungsgruppe.Bau, Texte.Sprache.T("Probebohrung bei {0} m", meter), Betriebskosten.Saetze.Probebohrung, out grund)) return false;
        return Bauwerk.Grundstueck.Bohren(meter, (int)Bauwerk.Regeln.BohrtiefeM);
    }

    /// <summary>Streifen (von/bis Meter), den ein Gutachten an dieser Stelle aufdeckt.</summary>
    public (int Von, int Bis) GutachtenStreifen(int meter)
    {
        int b = Betriebskosten.Saetze.GutachtenBreiteM;
        int von = Math.Clamp(meter, 0, Bauwerk.Grundstueck.BreiteMeter - 1) / b * b;
        return (von, Math.Min(Bauwerk.Grundstueck.BreiteMeter, von + b));
    }

    /// <summary>
    /// Bodengutachten: deckt einen 5-m-Streifen bis 15 m Tiefe auf (150 €, braucht die Forschung). Ergebnis wie
    /// <see cref="Bohren"/>: true = aufgedeckt; false mit Grund = nicht moeglich; false ohne Grund = war schon bekannt.
    /// </summary>
    public bool Gutachten(int meter, out string? grund)
    {
        grund = null;
        if (Art == Spielart.Motel && !Forschung.Erforscht(GutachtenForschung))
        {
            grund = Texte.Sprache.T("Ein Bodengutachten braucht zuerst die Forschung „{0}“.", Forschung.Regeln.Finde(GutachtenForschung)?.Name ?? GutachtenForschung);
            return false;
        }
        var (von, bis) = GutachtenStreifen(meter);
        int tiefe = Betriebskosten.Saetze.GutachtenTiefeM;
        bool unbekannt = false;
        for (int m = von; m < bis && !unbekannt; m++)
            for (int t = 0; t < tiefe && !unbekannt; t++) unbekannt = !Bauwerk.Boden.IstAufgedeckt(m, t);
        if (!unbekannt) return false;
        if (Art == Spielart.Motel && !Kasse.Bezahlen(Buchungsgruppe.Bau, Texte.Sprache.T("Bodengutachten {0}–{1} m", von, bis),
                Betriebskosten.Saetze.Bodengutachten, out grund)) return false;
        Bauwerk.Grundstueck.Aufdecken(von, bis, 0, tiefe);
        return true;
    }

    /// <summary>
    /// Raum abreissen: 30 % des Ausbaus zurueck (Annahme A4), das Tragwerk bleibt. Lag er zwischen zwei Raeumen, bleibt an
    /// seiner Stelle ein leerer Flur stehen, kostenlos, statt eines Lochs im Haus (Norman 10.12.2026, T-56).
    /// </summary>
    public bool RaumAbreissen(int id)
    {
        var raum = Raumplan.Finde(id);
        bool luecke = raum is not null && !raum.ImBau && Raumplan.Eingebettet(raum);
        double zurueck = Raumplan.Abreissen(id);
        if (zurueck < 0 || raum is null) return false;
        if (luecke)
            Raumplan.Einsetzen(new Raum(Raumplan.NaechsteId, Raumplan.LueckenArt, raum.VonM, raum.BisM, raum.Stockwerk,
                Zustand: raum.Zustand, Zwischendecke: raum.Zwischendecke));
        if (raum.Zwischendecke) zurueck += Baufirma.ZwischendeckePreis(raum) * Leitungen.Regeln.AbrissErstattung;
        Kasse.Buchen(Buchungsgruppe.Bau, Texte.Sprache.T("Abriss {0}", Raumplan.Katalog[raum.ArtId].Name), zurueck);
        return true;
    }

    /// <summary>Leitung abreissen: 30 % des Preises zurueck (Bauplan 0.5, 4.3).</summary>
    public bool LeitungAbreissen(int id)
    {
        var l = Leitungen.Finde(id);
        double zurueck = Leitungen.Abreissen(id);
        if (zurueck < 0 || l is null) return false;
        Kasse.Buchen(Buchungsgruppe.Bau, Texte.Sprache.T("Abriss {0}", Leitungen.Regeln[l.MaterialId].Name), zurueck);
        return true;
    }

    /// <summary>Holzofen ausbauen (Kontextmenue Raum): sofort, ohne Erstattung.</summary>
    public bool OfenAusbauen(int raumId)
    {
        if (Raumplan.Finde(raumId) is not { Ofen: true } r) return false;
        Raumplan.Aendern(r with { Ofen = false });
        return true;
    }

    /// <summary>
    /// Raum reparieren (Normans Test 0.8, T-187): fehlt die Decke darüber (eingestürzt), gibt die Spielwelt sie gleich mit in
    /// Auftrag – im Material der Nachbardecke, sonst Holz. <paramref name="hinweis"/> sagt, was mit der Decke passiert ist.
    /// Gibt die Reparaturkosten zurück, -1 mit Grund, wenn es nicht geht.
    /// </summary>
    public double RaumReparieren(int raumId, out string? grund, out string? hinweis)
    {
        hinweis = null;
        if (Raumplan.Finde(raumId) is not { ImBau: false } raum)
        {
            grund = T("Den Raum gibt es nicht mehr.");
            return -1;
        }
        double euro = Instandhaltung.Reparieren(raum, out grund);
        if (euro < 0) return -1;
        int hoehe = raum.DeckeM(Raumplan.Katalog.RaumhoeheM), y = hoehe * Punkt.ViertelJeMeter;
        // Stützen/Wände, die bis zu dieser Höhe reichen: die neue Decke läuft bis zur nächsten (höchstens 1 m weiter), sonst hinge sie in der Luft.
        var auflager = Bauwerk.Bauteile.Concat(Baufirma.GeplanteTeile)
            .Where(b => b.IstSenkrecht && Math.Max(b.Start.Y, b.Ende.Y) == y).Select(b => b.Start.X).ToList();
        foreach (var (lueckeVon, lueckeBis) in Raumplan.DeckenLuecken(raum.VonM, raum.BisM, hoehe, Baufirma.GeplanteTeile))
        {
            int von = auflager.Where(x => x <= lueckeVon && x >= lueckeVon - Punkt.ViertelJeMeter).DefaultIfEmpty(lueckeVon).Max();
            int bis = auflager.Where(x => x >= lueckeBis && x <= lueckeBis + Punkt.ViertelJeMeter).DefaultIfEmpty(lueckeBis).Min();
            string material = Bauwerk.Bauteile.Where(b => b.Art == BauteilArt.Decke && b.Start.Y == y)
                .OrderBy(b => Math.Min(Math.Abs(b.Start.X - von), Math.Abs(b.Ende.X - bis))).Select(b => b.MaterialId).FirstOrDefault() ?? "holz";
            hinweis = Baufirma.Teil(BauteilArt.Decke, material, new Punkt(von, y), new Punkt(bis, y), out var g) is null
                ? T("Die fehlende Decke darüber ging nicht: {0}", g ?? "")
                : T("Die fehlende Decke darüber ist mit in Auftrag.");
        }
        return euro;
    }

    /// <summary>Technik nachrüsten (Bauplan 0.8 Teil B): Platz, Voraussetzung, Geld; nur in einem fertigen Technikraum.</summary>
    public bool Einbauen(int raumId, string artId, out string? grund)
    {
        grund = Raumplan.Finde(raumId) is not { ImBau: false } r ? T("Der Raum ist noch nicht fertig.") : null;
        return grund is null && Einbauten.Einbauen(Raumplan.Finde(raumId)!, artId, Kasse, out grund);
    }

    /// <summary>Einbau oder Zimmerteil eine Stufe höher (Bauplan 0.8 Teile B, C); Zimmer nur, wenn gerade niemand darin wohnt (P3).</summary>
    public bool Aufruesten(int raumId, string artId, out string? grund)
    {
        if (Raumplan.Finde(raumId) is not { ImBau: false } r)
        {
            grund = T("Der Raum ist noch nicht fertig.");
            return false;
        }
        return Einbauten.Aufruesten(r, artId, Kasse, Gaeste.BelegteZimmer.Contains(raumId), out grund);
    }

    /// <summary>Warum ein Teil gerade nicht aufgerüstet werden kann (null = es geht).</summary>
    public string? AufruestenGrund(int raumId, string artId) => Raumplan.Finde(raumId) is { ImBau: false } r
        ? Einbauten.AufruestenGrund(r, artId, Gaeste.BelegteZimmer.Contains(raumId)) : T("Der Raum ist noch nicht fertig.");
}
