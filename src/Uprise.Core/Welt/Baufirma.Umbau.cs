using Uprise.Core.Versorgung;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>Baufirma: Zwischendecke, Ofen, Aufwerten (ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public sealed partial class Baufirma
{
    /// <summary>Preis einer Zwischendecke fuer diesen Raum (Meter Raumbreite × Satz).</summary>
    public double ZwischendeckePreis(Raum r) => r.BreiteM * _leitungen.Regeln.ZwischendeckeJeMeter;

    /// <summary>Eine Zwischendecke in einen fertigen Raum einbauen (Bauplan 0.5, 4.2). Im Sandkasten sofort.</summary>
    public bool Zwischendecke(int raumId, out string? grund)
    {
        grund = null;
        var r = _plan.Finde(raumId);
        if (r is null) return false;
        if (r.ImBau)
            grund = T("Der Raum ist noch Baustelle.");
        else if (_plan.Katalog[r.ArtId].IstTerrasse)
            grund = T("Eine Terrasse hat keine Decke.");
        else if (r.Zwischendecke || _auftraege.Any(a => a.Schritte.Skip(a.Index).Any(s => s.ZwischendeckeRaumId == raumId)))
            grund = T("Der Raum hat schon eine Zwischendecke.");
        if (grund is not null) return false;
        double preis = ZwischendeckePreis(r);
        if (!_kasse.Bezahlen(Buchungsgruppe.Bau, T("Bauauftrag {0}", T("Zwischendecke")), preis, out grund, r.Id)) return false;
        if (Sofort)
        {
            _plan.ZwischendeckeSetzen(raumId, true);
            Geaendert?.Invoke();
            return true;
        }
        double stunden = r.BreiteM * _leitungen.Regeln.ZwischendeckeStundenJeMeter * Bauzeit.Hoehenfaktor(r.Stockwerk);
        Einreihen(new Bauauftrag(NaechsteAuftragId++, T("Zwischendecke bei {0}–{1} m", r.VonM, r.BisM),
            new[] { new Bauschritt(null, stunden, preis, ZwischendeckeRaumId: raumId) }));
        return true;
    }

    /// <summary>Einen Holzofen in einen Raum einbauen (Bauplan 0.5, Abschnitt 7): 80 €, 1 Stunde. Im Sandkasten sofort.</summary>
    public bool Ofen(int raumId, Heizregeln regeln, out string? grund)
    {
        if (_plan.Finde(raumId) is { Ofen: true })
        {
            grund = T("Der Raum hat schon einen Ofen.");
            return false;
        }
        return HeizungEinbauen(raumId, Welt.Heizkoerper.Keiner, T("Holzofen"), regeln.EinbauEuro, regeln, out grund);
    }

    /// <summary>
    /// Einen Heizkörper einbauen (Paket Heizarten, Norman 26.12.2026): am Rohr oder elektrisch. Der Holzofen heizt weiter, bis
    /// der Heizkörper fertig ist; dann kommt er weg. Im Sandkasten sofort.
    /// </summary>
    public bool HeizkoerperEinbauen(int raumId, Heizkoerper art, Heizregeln regeln, out string? grund)
    {
        grund = null;
        if (art == Welt.Heizkoerper.Keiner) return false;
        if (_plan.Finde(raumId)?.Heizkoerper == art) grund = T("Der Raum hat diesen Heizkörper schon.");
        else if (!_plan.Erforscht(regeln.Koerper(art).Forschung))
            grund = T("Braucht zuerst die Forschung „{0}“.", _plan.ForschungName(regeln.Koerper(art).Forschung));
        return grund is null && HeizungEinbauen(raumId, art, T(regeln.Koerper(art).Name), regeln.Koerper(art).Euro, regeln, out grund);
    }

    private bool HeizungEinbauen(int raumId, Heizkoerper art, string name, double euro, Heizregeln regeln, out string? grund)
    {
        grund = null;
        var r = _plan.Finde(raumId);
        if (r is null) return false;
        if (!regeln.WaermePflicht.Contains(r.ArtId)) grund = T("Dieser Raum braucht keine Heizung.");
        else if (_auftraege.Any(a => a.Schritte.Skip(a.Index).Any(s => s.OfenRaumId == raumId))) grund = T("Hier wird schon eine Heizung eingebaut.");
        if (grund is not null) return false;
        if (!_kasse.Bezahlen(Buchungsgruppe.Bau, T("Bauauftrag {0}", name), euro, out grund, r.Id)) return false;
        if (Sofort)
        {
            _plan.Aendern(MitHeizung(r, art));
            Geaendert?.Invoke();
            return true;
        }
        Einreihen(new Bauauftrag(NaechsteAuftragId++, T("{0} bei {1}–{2} m", name, r.VonM, r.BisM),
            new[] { new Bauschritt(null, regeln.EinbauStunden * Bauzeit.Hoehenfaktor(r.Stockwerk), euro, OfenRaumId: raumId, Heizkoerper: art) }));
        return true;
    }

    /// <summary>Je Raum nur eine Heizung: ein Heizkörper ersetzt den Ofen und umgekehrt.</summary>
    private static Raum MitHeizung(Raum r, Heizkoerper art) => r with { Ofen = art == Welt.Heizkoerper.Keiner, Heizkoerper = art };

    /// <summary>
    /// Was es kostet, ein stehendes Teil in einem anderen Material neu zu bauen (Upgrade-Werkzeug, Normans Test 0.9, T-195),
    /// und ob die Statik danach hält. Preis = neues Teil minus Erstattung für das alte (wie beim Abbruch: 50 %).
    /// </summary>
    public Aufwertungsangebot Aufwertung(int teilId, string materialId)
    {
        var alt = _bw.Finde(teilId);
        if (alt is null) return new Aufwertungsangebot(null, materialId, 0, 0, 0, 0, T("Hier steht kein fertiges Bauteil."));
        var neu = alt with { MaterialId = materialId };
        double vorher = _bw.Planstatik.Teile.TryGetValue(teilId, out var v) ? v.Auslastung : 0;
        string? grund = null;
        if (!_bw.Katalog.Gibt(materialId)) grund = T("Unbekanntes Material „{0}“.", materialId);
        else if (alt.MaterialId == materialId)
            grund = T("{0} Nr. {1} ist schon aus {2}.", Bauteil.ArtName(alt.Art), alt.Id, _bw.Katalog[materialId].Name);
        else if (!_bw.Katalog.Erlaubt(alt.Art, materialId))
            grund = _bw.Katalog[materialId].Hinweis ?? T("{0} aus {1} gibt es nicht.", Bauteil.ArtName(alt.Art), _bw.Katalog[materialId].Name);
        else if (_auftraege.Any(a => a.Schritte.Skip(a.Index).Any(s => s.AufwertenTeilId == teilId)))
            grund = T("Für {0} Nr. {1} gibt es schon einen Auftrag.", Bauteil.ArtName(alt.Art), alt.Id);
        if (grund is not null) return new Aufwertungsangebot(alt, materialId, 0, 0, vorher, vorher, grund);

        double preis = Math.Max(0, _bw.Katalog.Berechne(neu).PreisEuro - ErstattungGebaut * _bw.Katalog.Berechne(alt).PreisEuro);
        var statik = _bw.PlanstatikMit(_bw.Bauteile.Select(b => b.Id == teilId ? neu : b).ToList());
        double nachher = statik.Teile.TryGetValue(teilId, out var n) ? n.Auslastung : 0;
        if (!statik.Berechnet) grund = statik.Fehler;
        else if (statik.Teile.Values
                     .Where(t => t.Auslastung > 1 && (!_bw.Planstatik.Teile.TryGetValue(t.Id, out var a) || a.Auslastung <= 1))
                     .MaxBy(t => t.Auslastung) is { } zuviel && _bw.Finde(zuviel.Id) is { } teil)
            grund = T("Danach wäre {0} Nr. {1} überlastet ({2:0} %). Erst darunter verstärken.", Bauteil.ArtName(teil.Art), teil.Id, zuviel.Auslastung * 100);
        return new Aufwertungsangebot(alt, materialId, preis, Stunden(neu), vorher, nachher, grund);
    }

    /// <summary>Ein Teil aufwerten (T-195): bezahlen und als Auftrag einreihen; im Sandkasten sofort.</summary>
    public bool Aufwerten(Aufwertungsangebot angebot, out string? grund)
    {
        grund = angebot.Grund;
        if (!angebot.Erlaubt || angebot.Teil is not { } alt) return false;
        string titel = T("{0} Nr. {1} → {2}", Bauteil.ArtName(alt.Art), alt.Id, _bw.Katalog[angebot.MaterialId].Name);
        if (!_kasse.Bezahlen(Buchungsgruppe.Bau, T("Bauauftrag {0}", titel), angebot.PreisEuro, out grund)) return false;
        if (Sofort)
        {
            _bw.MaterialTauschen(alt.Id, angebot.MaterialId);
            Geaendert?.Invoke();
            return true;
        }
        Einreihen(new Bauauftrag(NaechsteAuftragId++, titel,
            new[] { new Bauschritt(null, angebot.Stunden, angebot.PreisEuro, AufwertenTeilId: alt.Id, AufwertenMaterial: angebot.MaterialId) }));
        return true;
    }
}
