using Uprise.Core.Versorgung;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>Baufirma: Bauzeit, Tempo, Ruhen und Ausführen der Schritte (ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public sealed partial class Baufirma
{
    /// <summary>Bauzeit einer Leitung: Meter × Stunden je Meter × Hoehenaufschlag.</summary>
    public double Stunden(Leitung l)
    {
        int stockwerk = Math.Max(0, l.Start.Y) / (_plan.Katalog.RaumhoeheM * Punkt.ViertelJeMeter);
        return l.LaengeMeter * _leitungen.Regeln.StundenJeMeter * Bauzeit.Hoehenfaktor(stockwerk);
    }

    public double StundenBisZumNaechstenTermin
    {
        get
        {
            var aktiv = InArbeit;
            double tempo = Tempo();
            // In echten Stunden: bei Tempo unter 1 (Regen, Schnee) dauert ein Schritt länger.
            return aktiv.Count == 0 || tempo <= 0 ? double.PositiveInfinity : aktiv.Min(Noetig) / tempo;
        }
    }

    private static double Noetig(Bauauftrag a) => Math.Max(0, a.Aktuell!.Stunden - a.StundenImSchritt);

    /// <summary>Aufträge, die gerade ruhen müssen (Blindgänger im Keller); setzt die Spielwelt.</summary>
    public Func<Bauauftrag, bool> Ruht { get; set; } = _ => false;

    /// <summary>Liegt der Auftrag unter der Erde (Kellerraum oder Bauteil unter der Bodenlinie)?</summary>
    public bool ImKeller(Bauauftrag a) =>
        (a.RaumId is int id && _plan.Finde(id) is { Stockwerk: < 0 }) || a.Aktuell?.Teil is { } t && Math.Min(t.Start.Y, t.Ende.Y) < 0;

    /// <summary>Arbeitet der Auftrag gerade an einem Bauteil über der Erde (bei Sturm ruht das, Paket Wetter Teil E)?</summary>
    public bool AmTragwerkDraussen(Bauauftrag a) => a.Aktuell?.Teil is { } t && Math.Min(t.Start.Y, t.Ende.Y) >= 0;

    /// <summary>Bautempo aus Mini-Techs (R17-1), 1 = normal; setzt die Spielwelt.</summary>
    public Func<double> Tempo { get; set; } = () => 1;

    public void Fortschreiten(double stunden, List<Meldung> meldungen)
    {
        double rest = stunden * Tempo();
        while (_auftraege.Count > 0 && rest > Genauigkeit)
        {
            var aktiv = InArbeit;
            if (aktiv.Count == 0) break; // alles ruht (Blindgänger im Keller)
            double noetig = aktiv.Min(Noetig);
            // Fehlt nur noch ein Rundungsrest, gilt der Schritt als fertig (sonst kleben Uhr und Baufirma an winzigen Schritten).
            double schritt = noetig - rest <= Genauigkeit ? noetig : rest;
            foreach (var a in aktiv) a.StundenImSchritt += schritt;
            rest -= schritt;
            bool etwas = false;
            foreach (var a in aktiv.Where(a => Noetig(a) <= Genauigkeit))
            {
                etwas = true;
                if (!SchrittAusfuehren(a, meldungen)) _auftraege.Remove(a);
                else if (a.Fertig) Fertig(a, meldungen);
            }
            if (etwas) Geaendert?.Invoke();
        }
        // Schritte ohne Dauer (sollte es nicht geben) gleich erledigen.
        while (_auftraege.Count > 0 && _auftraege[0].Aktuell is { Stunden: <= Genauigkeit })
        {
            var a = _auftraege[0];
            if (!SchrittAusfuehren(a, meldungen)) _auftraege.Remove(a);
            else if (a.Fertig) Fertig(a, meldungen);
        }
    }

    /// <summary>Bauzeit eines Teils: nach Material, mit Aushaerten und Hoehenaufschlag.</summary>
    public double Stunden(Bauteil teil)
    {
        var k = _bw.Katalog.Berechne(teil);
        int stockwerk = Math.Min(teil.Start.Y, teil.Ende.Y) / (_plan.Katalog.RaumhoeheM * Punkt.ViertelJeMeter);
        return (k.BauzeitStunden * Bauzeit.Materialfaktor(teil.MaterialId) + k.AushaertenTage * 24) * Bauzeit.Hoehenfaktor(stockwerk);
    }

    private Bauschritt Schritt(Bauteil teil) => new(teil, Stunden(teil), _bw.Katalog.Berechne(teil).PreisEuro);

    private void Einreihen(Bauauftrag auftrag)
    {
        _auftraege.Add(auftrag);
        Geaendert?.Invoke();
    }

    /// <summary>Fuehrt den aktuellen Schritt aus; false = ging nicht mehr (Auftrag wird abgebrochen, Meldung).</summary>
    private bool SchrittAusfuehren(Bauauftrag a, List<Meldung> meldungen)
    {
        var schritt = a.Aktuell!;
        if (schritt.Teil is { } t)
        {
            var neu = Sofort
                ? _verlauf.Setzen(t.Art, t.MaterialId, t.Start, t.Ende, out var grund, t.TiefeMeter)
                : _bw.Hinzufuegen(t.Art, t.MaterialId, t.Start, t.Ende, out grund, t.TiefeMeter);
            if (neu is null)
            {
                if (a.RaumId is { } raumId) _plan.Entfernen(raumId);
                meldungen.Add(new Meldung(Meldungsart.Warnung, T("Baustelle „{0}“ abgebrochen: {1}", a.Titel, grund ?? ""),
                    t.Start.XMeter, t.Start.YMeter));
                return false;
            }
        }
        else if (schritt.LeitungId is { } lid)
        {
            // T-185: Fehlt nur ein Stück einer mehrteiligen Leitung (Decke eingestürzt), baut die Firma den Rest weiter.
            // Geld gibt es dafür nicht zurück – ein Einsturz ist Fehlplanung (Norman 16.12.2026); erstattet wird nur
            // beim aktiven Abbruch.
            if (!_leitungen.Fertigstellen(lid) && a.Schritte.Count(s => s.LeitungId is not null) <= 1)
            {
                meldungen.Add(new Meldung(Meldungsart.Warnung, T("Baustelle „{0}“ abgebrochen: Das Bauteil für die Leitung gibt es nicht mehr.", a.Titel)));
                return false;
            }
        }
        else if (schritt.ZwischendeckeRaumId is { } zid)
        {
            if (_plan.Finde(zid) is null)
            {
                meldungen.Add(new Meldung(Meldungsart.Warnung, T("Baustelle „{0}“ abgebrochen: Den Raum gibt es nicht mehr.", a.Titel)));
                return false;
            }
            _plan.ZwischendeckeSetzen(zid, true);
        }
        else if (schritt.AufwertenTeilId is { } aid)
        {
            if (!_bw.MaterialTauschen(aid, schritt.AufwertenMaterial ?? ""))
            {
                meldungen.Add(new Meldung(Meldungsart.Warnung, T("Baustelle „{0}“ abgebrochen: Das Bauteil gibt es nicht mehr.", a.Titel)));
                return false;
            }
        }
        else if (schritt.AufwertenLeitungId is { } alid)
        {
            // Wie beim Verlegen (T-185): Fehlt nur ein Stück, geht es mit dem Rest weiter.
            if (!_leitungen.MaterialTauschen(alid, schritt.AufwertenMaterial ?? "") && a.Schritte.Count <= 1)
            {
                meldungen.Add(new Meldung(Meldungsart.Warnung, T("Baustelle „{0}“ abgebrochen: Die Leitung gibt es nicht mehr.", a.Titel)));
                return false;
            }
        }
        else if (schritt.OfenRaumId is { } oid)
        {
            if (_plan.Finde(oid) is not { } raum)
            {
                meldungen.Add(new Meldung(Meldungsart.Warnung, T("Baustelle „{0}“ abgebrochen: Den Raum gibt es nicht mehr.", a.Titel)));
                return false;
            }
            _plan.Aendern(MitHeizung(raum, schritt.Heizkoerper));
        }
        else if (a.RaumId is { } raumId) _plan.Fertigstellen(raumId);
        a.Index++;
        a.StundenImSchritt = 0;
        return true;
    }

    private void Fertig(Bauauftrag a, List<Meldung> meldungen)
    {
        _auftraege.Remove(a);
        var leitungen = a.Schritte.Where(s => s.LeitungId is not null).Select(s => s.LeitungId!.Value).ToList();
        if (leitungen.Count > 1) _leitungen.Zusammenfassen(leitungen); // die Meterstücke wieder zu geraden Leitungen
        var r = a.RaumId is { } id ? _plan.Finde(id) : null;
        meldungen.Add(new Meldung(Meldungsart.Hinweis, T("Fertig gebaut: {0}.", a.Titel),
            r is null ? null : (r.VonM + r.BisM) / 2.0, r is null ? null : r.BodenM(_plan.Katalog.RaumhoeheM) + 1.5));
    }
}
