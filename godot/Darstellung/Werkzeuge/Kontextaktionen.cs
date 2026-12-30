using static Uprise.Core.Texte.Sprache;
using Uprise.Core;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>
/// Was das Rechtsklick-Menue anbietet (UI-Konzept 4), je nachdem, was unter der Maus liegt: Baustelle (Fortschritt,
/// Bau abbrechen…), Bauteil (Info, Statik-Ansicht), Raum (Info, Preis…, Gleichen Raum daneben bauen, Abreißen…) oder
/// freie Flaeche (Raum hier bauen). Stufe 0.5: Hausanschluss (Info, vergroessern), in der Versorgungsansicht Leitungen
/// (Info, Sicherung einschalten, Entfernen), im Raum Holzofen ein-/ausbauen.
/// Ein Rechtsklick reisst nie selbst etwas ab: Gefaehrliches fragt immer nach.
/// </summary>
internal sealed class Kontextaktionen
{
    /// <summary>Vorschlag fuer „Raum hier bauen“: 3 m breit ab der Mausstelle (Annahme H-A5).</summary>
    private const int Vorschlagsbreite = 3;

    private readonly Werkzeugkontext _k;
    private readonly Abrissaktion _abriss;
    private readonly Raumwerkzeug _raum;
    private readonly Action<int> _auftragAbbrechen;

    public Kontextaktionen(Werkzeugkontext kontext, Abrissaktion abriss, Raumwerkzeug raum, Action<int> auftragAbbrechen)
    {
        _k = kontext;
        _abriss = abriss;
        _raum = raum;
        _auftragAbbrechen = auftragAbbrechen;
    }

    private Raumplan Plan => _k.Raeume;

    /// <summary>Wo das Menü zuletzt aufging (für das Untermenü „Aufrüsten…“).</summary>
    private Godot.Vector2 _ort;

    public void Oeffnen(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        _ort = p.Bildschirm;
        var raum = Plan.RaumAm(x, y);
        var (titel, eintraege) =
            AmHausanschluss(x, y) ? Hausanschluss(p)
            : _k.Welt.Reklame.Am(x, y) is { } schild ? Schild(schild)
            : raum is { ImBau: true } baustelle ? Baustelle(baustelle)
            : _k.Ansicht.VersorgungAnsicht && _k.Welt.Leitungen.AlleAm(x, y, Leitungsabstand) is { Count: > 0 } leitungen ? Leitungen(leitungen, p)
            : _k.TeilImBild(p) is { } teil ? Teil(teil)
            : raum is not null ? Raum(raum)
            : Frei(x, y);
        _k.Ui.Kontextmenue.Zeigen(p.Bildschirm, titel, eintraege);
    }

    private (string, List<Kontexteintrag>) Baustelle(Raum raum)
    {
        var liste = new List<Kontexteintrag>();
        var auftrag = _k.Baufirma.Auftraege.FirstOrDefault(a => a.RaumId == raum.Id);
        string titel = T("Baustelle: {0}", Plan.Katalog[raum.ArtId].Name);
        if (auftrag is null) return (titel, liste);
        bool wartet = !_k.Baufirma.InArbeit.Contains(auftrag);
        liste.Add(new Kontexteintrag(T("Fortschritt {0}, noch {1}{2}", Mass.Prozent(auftrag.Fortschritt),
            Mass.Bauzeit(auftrag.RestStunden, 0), wartet ? T(" (wartet)") : "")));
        double zurueck = auftrag.PreisEuro - auftrag.GebautEuro + Baufirma.ErstattungGebaut * auftrag.GebautEuro;
        liste.Add(new Kontexteintrag(T("Bau abbrechen…"), () => _k.Ui.Rueckfrage(
            T("Baustelle „{0}“ abbrechen? Es gibt {1} zurück. Was schon steht, bleibt stehen.", auftrag.Titel, Mass.Euro(zurueck)),
            () => _auftragAbbrechen(auftrag.Id)), Gefahr: true));
        return (titel, liste);
    }

    private (string, List<Kontexteintrag>) Teil(Bauteil teil)
    {
        var liste = new List<Kontexteintrag>
        {
            new(T("Info"), () => Waehlen(teil.Id, null)),
            new(T("Statik-Ansicht"), () =>
            {
                _k.StatikZeigen(true);
                Waehlen(teil.Id, null);
            }, Tipp: T("Zeigt, wie stark jedes Teil belastet ist (Taste S).")),
        };
        double teilEuro = _k.Welt.Instandhaltung.ReparaturEuro(teil);
        if (teilEuro > 0.5 && _k.Welt.Art == Spielart.Motel)
            liste.Insert(1, new Kontexteintrag(T("Reparieren ({0})", Mass.Euro(teilEuro)), () => Reparieren(teil.Id, null)));
        int leitungen = _k.Welt.Leitungen.Im(teil).Count;
        if (leitungen > 0)
            liste.Add(new Kontexteintrag(T("Versorgungsansicht (Leitungen: {0})", leitungen), () => _k.VersorgungZeigen?.Invoke(),
                Tipp: T("Zeigt Leitungen und ihre Auslastung (T gedrückt halten → Versorgung).")));
        return (T("{0} Nr. {1}", Bauteil.ArtName(teil.Art), teil.Id), liste);
    }

    private (string, List<Kontexteintrag>) Raum(Raum raum)
    {
        var art = Plan.Katalog[raum.ArtId];
        var liste = new List<Kontexteintrag> { new(T("Info"), () => Waehlen(null, raum.Id)) };
        // T-187 (Normans Test 0.8): kaputt oder abgenutzt → „Reparieren“ gleich hier, nicht erst über Info.
        double euro = _k.Welt.Instandhaltung.ReparaturEuro(raum);
        if (raum.Kaputt || euro > 0.5)
            liste.Insert(0, new Kontexteintrag(T("Reparieren ({0})", Mass.Euro(euro)), () => Reparieren(null, raum.Id),
                Tipp: raum.Kaputt ? T("Fehlt die Decke darüber, wird sie gleich mit gebaut.") : null));
        if (art.IstZimmer && _k.Welt.Art == Spielart.Motel)
            liste.Add(new Kontexteintrag(T("Preis…"), () => _k.Ui.Verwaltung.Oeffnen(_k.Welt, Verwaltung.PreiseReiter),
                Tipp: T("Preise stellst du in der Verwaltung ein (nach „Buchhaltung 1“).")));
        if (_k.Welt.Heizung.BrauchtWaerme(raum.ArtId))
        {
            liste.AddRange(Heizkoerpereintraege(raum));
            liste.Add(raum.Ofen
                ? new Kontexteintrag(T("Holzofen ausbauen…"), () => _k.Ui.Rueckfrage(
                    T("Holzofen ausbauen? Es gibt nichts zurück. Im Herbst und Winter ist der Raum dann kalt."), () =>
                    {
                        _k.Welt.OfenAusbauen(raum.Id);
                        _k.Aktualisieren();
                    }), Gefahr: true)
                : new Kontexteintrag(T("Holzofen einbauen ({0})", Mass.Euro(_k.Welt.Heizung.Regeln.EinbauEuro)), () =>
                {
                    if (!_k.Baufirma.Ofen(raum.Id, _k.Welt.Heizung.Regeln, out var grund)) _k.Ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
                    _k.Aktualisieren();
                }, Tipp: T("Im Herbst und Winter braucht der Raum Wärme. Der Hausmeister legt nach.")));
        }
        // Technikraum: Einbauen/Aufrüsten direkt; Zimmer: ein Eintrag „Aufrüsten…“ öffnet die Teile (Menü bleibt kurz).
        if (raum.ArtId == Einbauplan.Technikraum) liste.AddRange(Einbauen(raum));
        else if (art.IstZimmer && !raum.ImBau)
            liste.Add(new Kontexteintrag(T("Aufrüsten…"), () => _k.Ui.Kontextmenue.Zeigen(_ort, T("{0} aufrüsten", art.Name), Einbauen(raum).ToList()),
                Tipp: T("Bett, Bad, Heizung, Boden, Wand eine Stufe besser: mehr Komfort, höherer Preis. Nur wenn das Zimmer frei ist.")));
        liste.Add(new Kontexteintrag(T("Gleichen Raum daneben bauen"), () => Daneben(raum)));
        liste.Add(new Kontexteintrag(T("Abreißen…"), () => _abriss.RaumAbreissen(raum.Id), Gefahr: true));
        return (T("{0} ({1} m)", art.Name, raum.BreiteM), liste);
    }

    /// <summary>Paket Heizarten (Norman 26.12.2026): Zimmer für Zimmer auf Heizkörper umstellen; ohne Forschung grau mit Grund.</summary>
    private IEnumerable<Kontexteintrag> Heizkoerpereintraege(Raum raum)
    {
        var regeln = _k.Welt.Heizung.Regeln;
        foreach (var art in new[] { Heizkoerper.Rohr, Heizkoerper.Strom })
        {
            if (raum.Heizkoerper == art) continue;
            var koerper = regeln.Koerper(art);
            if (art == Heizkoerper.Strom && !Plan.Erforscht(koerper.Forschung)) continue; // Menü kurz halten: erst zeigen, wenn erforscht
            string? gesperrt = Plan.Erforscht(koerper.Forschung) ? null : T("Braucht zuerst die Forschung „{0}“.", Plan.ForschungName(koerper.Forschung));
            yield return new Kontexteintrag(T("{0} einbauen ({1})", T(koerper.Name), Mass.Euro(koerper.Euro)), gesperrt is not null ? null : () =>
            {
                if (!_k.Baufirma.HeizkoerperEinbauen(raum.Id, art, regeln, out var grund)) _k.Ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
                _k.Aktualisieren();
            }, Tipp: gesperrt ?? (art == Heizkoerper.Rohr
                ? T("Braucht ein Heizungsrohr zum Kessel ({0} kW). Ersetzt den Holzofen, sobald er fertig ist; kein Holz und kein Nachlegen mehr.", koerper.Kw) + Zimmerplus(koerper)
                : T("Braucht {0} kW Strom, aber kein Rohr und keinen Kessel. Kostet {1} je Heiztag und Zimmer.", koerper.Kw, Mass.Euro(koerper.EuroJeHeiztag)) + Zimmerplus(koerper)));
        }
    }

    /// <summary>Was der Heizkörper dem Zimmer bringt, als zweite Zeile im Tipp (Balance 26.12.2026).</summary>
    private static string Zimmerplus(Uprise.Core.Versorgung.Heizkoerperart k) =>
        "\n" + T("Läuft er, hat das Zimmer Komfort +{0:0} und kostet {1} mehr je Nacht.", k.Komfort, Mass.Euro(k.Preis));

    /// <summary>Text des Knopfs im Infofenster (T-170); null = hier gibt es nichts einzubauen.</summary>
    public static string? EinbauKnopf(Spielwelt w, Raum raum) =>
        raum.ImBau ? null
        : raum.ArtId == Einbauplan.Technikraum ? T("Einbauen / Aufrüsten… ({0} von {1} Plätzen belegt)", w.Einbauten.Belegt(raum.Id), w.Einbauten.Plaetze(raum))
        : w.Raumplan.Katalog[raum.ArtId].IstZimmer ? T("Zimmer aufrüsten…") : null;

    /// <summary>Liste „Einbauen / Aufrüsten“ an dieser Stelle öffnen (aus dem Infofenster, T-170).</summary>
    public void EinbautenZeigen(Raum raum, Godot.Vector2 ort) =>
        _k.Ui.Kontextmenue.Zeigen(ort, T("{0} – einbauen und aufrüsten", Plan.Katalog[raum.ArtId].Name), Einbauen(raum).ToList());

    /// <summary>
    /// Bauplan 0.8 Teile B, C: im Technikraum Technik nachrüsten und aufrüsten, im Gästezimmer die Zimmerteile eine Stufe
    /// höher. Was gerade nicht geht, steht grau da und sagt im Tipp, warum (L13).
    /// </summary>
    private IEnumerable<Kontexteintrag> Einbauen(Raum raum)
    {
        var w = _k.Welt;
        var regeln = w.Einbauten.Regeln;
        // T-166: Was es bringt (+) und kostet (−) zeigt die Gerätekarte neben dem Menü; geht es nicht, sagt der Tipp warum.
        double zimmerBedarf(Uprise.Core.Versorgung.Medium m) => m == Uprise.Core.Versorgung.Medium.Waerme ? w.Heizung.Regeln.Rohr.Kw : w.Versorgung.Regeln.Bedarf("zimmer_standard", m);
        Bilanz Karte(Einbauart art, int stufe)
        {
            var m = art.Medium ?? Uprise.Core.Versorgung.Medium.Strom;
            var k = Einbaukarte.Fuer(art, stufe, art.IstZimmerteil ? null : w.Versorgung.Bilanz(m), zimmerBedarf(m), id => regeln.Finde(id)?.Name ?? id);
            return new Bilanz(k.Titel, k.Plus, k.Minus, k.Ergebnis, k.Lohnt);
        }
        Kontexteintrag Eintrag(string text, string? grund, Bilanz karte, Func<(bool, string?)> tun, string erfolg) =>
            new(text, grund is null ? () =>
            {
                var (ok, warum) = tun();
                _k.Ui.Meldung(ok ? erfolg : warum ?? T("Geht nicht."), fehler: !ok);
                _k.Aktualisieren();
            } : null, Tipp: grund, Karte: karte);
        if (raum.ArtId == Einbauplan.Technikraum)
        {
            int frei = w.Einbauten.Plaetze(raum) - w.Einbauten.Belegt(raum.Id);
            foreach (var art in regeln.Technik)
            {
                string? grund = w.Einbauten.PasstIn(raum.BreiteM, w.Einbauten.Von(raum.Id).Where(e => !regeln[e.ArtId].IstZimmerteil)
                    .Select(e => e.ArtId).Append(art.Id), raum.Stockwerk) ?? w.Einbauten.ForschungFehlt(art.Id); // Router erst nach „Internet 1“
                yield return Eintrag(T("{0} einbauen ({1}, {2} Platz, frei: {3})", art.Name, Mass.Euro(art.Euro), art.Plaetze, frei), grund, Karte(art, 1),
                    () => (w.Einbauen(raum.Id, art.Id, out var g), g), T("{0} eingebaut.", art.Name));
            }
        }
        foreach (var art in raum.ArtId == Einbauplan.Technikraum ? regeln.Technik : Plan.Katalog[raum.ArtId].IstZimmer ? regeln.Zimmerteile : Enumerable.Empty<Einbauart>())
        {
            int stufe = w.Einbauten.Stufe(raum.Id, art.Id);
            if (stufe == 0 || art.Stufe(stufe + 1) is not { } neu) continue;
            yield return Eintrag(T("Aufrüsten: {0} → {1} ({2})", art.NameIn(stufe), neu.Name, Mass.Euro(neu.Euro)), w.AufruestenGrund(raum.Id, art.Id),
                Karte(art, stufe + 1),
                () => (w.Aufruesten(raum.Id, art.Id, out var g), g), T("Aufgerüstet: {0}.", neu.Name));
        }
    }

    private (string, List<Kontexteintrag>) Frei(double x, double y)
    {
        int stockwerk = Math.Max(Math.Min(Raumplan.KellerStockwerk, Plan.Katalog.Keller.TiefstesStockwerk), (int)Math.Floor(y / Plan.Katalog.RaumhoeheM));
        int von = (int)Math.Floor(x);
        var liste = new List<Kontexteintrag>
        {
            new(T("Raum hier bauen"), () => _raum.Anbieten(von, von + Vorschlagsbreite, stockwerk),
                Tipp: T("Schlägt 3 m vor. Breiter oder schmaler: mit dem Werkzeug „Raum“ einen Rahmen ziehen.")),
        };
        return (Infotexte.Stockwerk(stockwerk), liste);
    }

    private bool AmHausanschluss(double x, double y)
    {
        var ort = _k.Welt.Versorgung.Haus.Ort;
        return Math.Abs(ort.XMeter - x) <= 0.5 && Math.Abs(ort.YMeter - y) <= 0.5;
    }

    /// <summary>Schild am Haus (Paket Fassade, R38): Wirkung, Zustand, Reparieren, Neonfarbe, Abnehmen.</summary>
    private (string, List<Kontexteintrag>) Schild(Schild s)
    {
        var r = _k.Welt.Reklame;
        var art = r.Regeln.Art(s.ArtId)!;
        string strom = art.Kw <= 0 ? T("braucht keinen Strom") : r.Leuchtet(s) ? T("leuchtet ({0:0.0} kW)", art.Kw) : T("ohne Strom: wirkt nur halb");
        var liste = new List<Kontexteintrag>
        {
            new(T("+{0:0.0} Gäste/Tag · Zustand {1} · {2}", r.GaesteVon(s), Mass.Prozent(s.Zustand), strom),
                Tipp: T("Alle Schilder zusammen: +{0:0.0} von höchstens {1:0.0} Gästen am Tag.", r.Gaeste, r.Regeln.HoechstensGaeste)),
        };
        if (art.Ruf > 0) liste.Add(new Kontexteintrag(T("Ruf +{0:0.0}", art.Ruf * r.Anteil(s))));
        if (s.Zustand < 0.995)
            liste.Add(new Kontexteintrag(T("Reparieren ({0})", Mass.Euro(r.ReparaturEuro(s))), () =>
            {
                if (!r.Reparieren(s.Id, out var grund)) _k.Ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
                _k.Aktualisieren();
            }, Tipp: T("Der Hausmeister bessert Schilder auch von selbst aus (5 % am Tag).")));
        if (art.AufsDach)
            foreach (var (id, name) in new[] { ("rot", T("Rot")), ("blau", T("Blau")), ("gruen", T("Grün")), ("pink", T("Pink")) })
                if (id != s.Farbe) liste.Add(new Kontexteintrag(T("Farbe: {0}", name), () => { r.FarbeSetzen(s.Id, id); _k.Aktualisieren(); }));
        liste.Add(new Kontexteintrag(T("Abnehmen (+{0})", Mass.Euro(art.Preis * r.Regeln.AbrissErstattung)), () =>
        {
            r.Abreissen(s.Id);
            _k.Aktualisieren();
        }, Gefahr: true));
        return (art.Name, liste);
    }

    private (string, List<Kontexteintrag>) Hausanschluss(Mauspunkt p)
    {
        var haus = _k.Welt.Versorgung.Haus;
        var liste = new List<Kontexteintrag> { new(T("Info"), () => InfoZeigen(_k.Welt.Auskunft.Hausanschluss(), p)) };
        foreach (var m in new[] { Medium.Strom, Medium.Wasser })
        {
            if (haus.NaechsteStufe(m) is not { } stufe) continue;
            string name = m == Medium.Strom ? T("Strom") : T("Wasser");
            string menge = m.Menge(stufe.Kapazitaet);
            liste.Add(new Kontexteintrag(T("{0} vergrößern auf {1} ({2})", name, menge, Mass.Euro(stufe.Preis)), () =>
            {
                if (!haus.Vergroessern(m, _k.Welt.Kasse, _k.Welt.Leitungen.Erforscht, out var grund))
                    _k.Ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
                else _k.Ui.Meldung(T("Hausanschluss {0} vergrößert.", name));
                _k.Aktualisieren();
            }, Tipp: stufe.Forschung is { } f && !_k.Welt.Leitungen.Erforscht(f)
                ? T("Braucht die Forschung „{0}“ (Taste R).", _k.Welt.Forschung.Regeln.Finde(f)?.Name ?? f) : null));
        }
        return (T("Hausanschluss"), liste);
    }

    /// <summary>Liegen Kabel und Rohre in derselben Decke, fragt das Menü zuerst, welche Leitung gemeint ist.</summary>
    private (string, List<Kontexteintrag>) Leitungen(IReadOnlyList<Leitung> hier, Mauspunkt p) => hier.Count == 1 ? Leitung(hier[0], p)
        : (T("Welche Leitung?"), hier.Select(l => new Kontexteintrag(T("{0} Nr. {1}…", _k.Welt.Leitungen.Regeln[l.MaterialId].Name, l.Id), () =>
        {
            var (titel, eintraege) = Leitung(l, p);
            _k.Ui.Kontextmenue.Zeigen(_ort, titel, eintraege);
        })).ToList());

    /// <summary>
    /// Werkzeug „Aufwerten“ auf ein Kabel oder Rohr (Norman 30.12.2026, T-221): nur die stärkeren Sorten anbieten,
    /// für dieses Stück und den ganzen Weg. false = hier liegt keine fertige Leitung.
    /// </summary>
    public bool LeitungAufwerten(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        var hier = _k.Welt.Leitungen.AlleAm(x, y, Leitungsabstand).Where(l => l.Fertig).ToList();
        if (hier.Count == 0) return false;
        _ort = p.Bildschirm;
        if (hier.Count == 1) Zeigen(hier[0]);
        else _k.Ui.Kontextmenue.Zeigen(_ort, T("Welche Leitung?"), hier.Select(l => new Kontexteintrag(T("{0} Nr. {1}…", Name(l), l.Id), () => Zeigen(l))).ToList());
        return true;

        string Name(Leitung l) => _k.Welt.Leitungen.Regeln[l.MaterialId].Name;
        void Zeigen(Leitung l)
        {
            var liste = Leitungsaufwertungen(l).ToList();
            if (liste.Count == 0) liste.Add(new Kontexteintrag(T("Stärker geht es nicht: Das ist schon die stärkste Sorte.")));
            _k.Ui.Kontextmenue.Zeigen(_ort, T("{0} Nr. {1}", Name(l), l.Id), liste);
        }
    }

    /// <summary>So nah muss der Klick an einer Leitung sein (Meter).</summary>
    public const double Leitungsabstand = 0.3;

    private (string, List<Kontexteintrag>) Leitung(Leitung l, Mauspunkt p)
    {
        string name = _k.Welt.Leitungen.Regeln[l.MaterialId].Name;
        var liste = new List<Kontexteintrag> { new(T("Info"), () => InfoZeigen(_k.Welt.Auskunft.Leitung(l), p)) };
        if (_k.Welt.Versorgung.SicherungRaus.Contains(l.Id))
            liste.Add(new Kontexteintrag(T("Sicherung einschalten"), () =>
            {
                if (!_k.Welt.Versorgung.SicherungEinschalten(l.Id, out var grund)) _k.Ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
                else _k.Ui.Meldung(T("Sicherung wieder drin."));
                _k.Aktualisieren();
            }));
        if (l.Fertig) liste.AddRange(Leitungsaufwertungen(l));
        liste.Add(new Kontexteintrag(T("Entfernen…"), () => _k.Ui.Rueckfrage(
            T("{0} entfernen? Es gibt 30 % zurück. Räume dahinter verlieren den Anschluss.", name),
            () => _abriss.LeitungAbreissen(l.Id)), Gefahr: true));
        return (T("{0} Nr. {1}", name, l.Id), liste);
    }

    /// <summary>
    /// Stärkeres Kabel oder Rohr auf demselben Weg (Paket Stromnetz): nur dieses Stück oder der ganze Weg bis zum Anschluss.
    /// Was nicht geht, steht grau da und sagt im Tipp warum.
    /// </summary>
    private IEnumerable<Kontexteintrag> Leitungsaufwertungen(Leitung l)
    {
        var w = _k.Welt;
        var weg = w.Versorgung.WegZumAnschluss(l);
        foreach (var m in w.Leitungen.Staerkere(l))
        {
            yield return Eintrag(T("Aufwerten: {0}", m.Name), new[] { l.Id }, m);
            if (weg.Count > 1) yield return Eintrag(T("Ganzen Weg bis zum Anschluss: {0}", m.Name), weg, m);
        }

        Kontexteintrag Eintrag(string text, IReadOnlyList<int> ids, Leitungsmaterial m)
        {
            var angebot = w.Baufirma.LeitungenAufwertung(ids, m.Id);
            string? tipp = angebot.Grund is null ? T("Trägt bis {0}. Das alte versorgt weiter, bis das neue fertig ist.", l.Medium.Menge(m.Kapazitaet))
                : m.Forschung is { } f && !w.Leitungen.Erforscht(f) ? T("Braucht die Forschung „{0}“ (Taste R).", w.Forschung.Regeln.Finde(f)?.Name ?? f)
                : angebot.Grund;
            return new Kontexteintrag(angebot.Erlaubt ? T("{0} ({1})", text, Mass.Euro(angebot.PreisEuro)) : text, angebot.Erlaubt ? () =>
            {
                if (w.Baufirma.LeitungenAufwerten(angebot, out var grund)) _k.Ui.Meldung(T("Auftrag erteilt: {0}.", text));
                else _k.Ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
                _k.Aktualisieren();
            } : null, Tipp: tipp);
        }
    }

    private void InfoZeigen(string text, Mauspunkt p)
    {
        _k.Ansicht.AuswahlId = null;
        _k.Ansicht.RaumAuswahlId = null;
        _k.Ui.Info.ZeigeText(text);
        _k.Ui.InfoPlatzieren(new Godot.Rect2(p.Bildschirm, Godot.Vector2.One));
    }

    /// <summary>Gleiche Art und Breite rechts daneben, sonst links; sonst sagt eine Meldung, warum nicht.</summary>
    private void Daneben(Raum raum)
    {
        int breite = raum.BreiteM, bis = raum.BisM, von = raum.VonM;
        var rechts = _k.Raumbau.Anbieten(raum.ArtId, bis, bis + breite, raum.Stockwerk, _raum.Material);
        var links = _k.Raumbau.Anbieten(raum.ArtId, von - breite, von, raum.Stockwerk, _raum.Material);
        var angebot = rechts.Moeglich ? rechts : links.Moeglich ? links : null;
        if (angebot is null)
        {
            _k.Ui.Meldung(T("Daneben passt kein {0}: {1}", Plan.Katalog[raum.ArtId].Name, rechts.Grund ?? links.Grund ?? ""), fehler: true);
            return;
        }
        _raum.Anbieten(angebot.VonM, angebot.BisM, angebot.Stockwerk, raum.ArtId);
    }

    private void Reparieren(int? teil, int? raum)
    {
        Reparatur.Ausfuehren(_k.Welt, _k.Ui, teil, raum);
        _k.Aktualisieren();
    }

    private void Waehlen(int? teil, int? raum)
    {
        _k.Ansicht.AuswahlId = teil;
        _k.Ansicht.RaumAuswahlId = raum;
        _k.Aktualisieren();
    }
}
