using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Statik;
using Uprise.Core.Versagen;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;
using Uprise.Darstellung.Werkzeuge;

namespace Uprise.Darstellung;

/// <summary>
/// Das Spiel (Motel ab Stufe 0.4, Sandkasten aus 0.1 bis 0.3): setzt Kern (Spielwelt mit Bauwerk und Uhr, Verlauf), Kamera, Ansicht, Leisten und Werkzeuge zusammen
/// und verteilt die Eingaben. Die eigentliche Arbeit machen die Werkzeuge (<see cref="IWerkzeug"/>), die
/// <see cref="Meldungszentrale"/> und <see cref="Speichersteuerung"/> (Code-Richtlinie 4.5, Bauplan 0.4 Schritt U1).
/// Steuerung nach Designreferenz 1.8: Linksklick fuehrt aus, Mausrad zoomt, Rechtsklick oeffnet das Kontextmenue (Bauplan 0.4, Teil H).
/// </summary>
public partial class Hauptszene : Node2D
{
    private Materialkatalog _katalog = null!;
    private Spielwelt _welt = null!;
    private Bauwerk _bauwerk = null!;
    private Verlauf _verlauf = null!;
    private Kamera _kamera = null!;
    private BauAnsicht _ansicht = null!;
    private Oberflaeche _ui = null!;
    private Zeitlauf _zeit = null!;
    private Meldungszentrale _meldungen = null!;
    private Werkzeugkontext _kontext = null!;
    private Abrissaktion _abriss = null!;
    private Kontextaktionen _kontextaktionen = null!;
    private Tippsteuerung _tipps = null!;
    private Schwebeanzeigen _schweben = null!;
    private Leistenort _leistenort = null!;
    private Tonsteuerung _tonsteuerung = null!;
    internal Tonanlage Tonanlage { get; } = new();
    internal Leistenort Leistenort => _leistenort;
    private Oberflaechengroesse _groesse = null!;
    private Schriftgroesse _schrift = null!;
    private Warnsteuerung _warnungen = null!;
    private Kurzinfosteuerung _kurzinfo = null!;
    private Ansichtswahl _ansichten = null!;
    private Geldsteuerung _geld = null!;
    private Gaesteanzeige _gaeste = null!;
    private Personalsteuerung _personal = null!;
    private bool _amTresen;
    private Speichersteuerung _speichern = null!;
    private Gefahrenpause _gefahrenpause = null!;
    private readonly Tastenbefehle _tasten = new();
    private readonly Dictionary<Werkzeug, IWerkzeug> _werkzeuge = new();
    private IWerkzeug _werkzeug = null!;

    private bool _mitteGedrueckt;
    private Vector2 _mausBildschirm;
    private bool _nachAenderung;
    private double _knarzTakt;

    public override void _Ready()
    {
        _katalog = Materialkatalog.Standard();
        _welt = new Spielwelt(new Bauwerk(_katalog, Regelwerk.Standard()), Startwerte.Standard(), Raumkatalog.Standard());
        _bauwerk = _welt.Bauwerk;
        _verlauf = _welt.Verlauf;
        _zeit = _welt.Zeit; // startet in Pause, damit man sich einen Ueberblick verschafft (Norman 09.12.2026, A1)

        _kamera = new Kamera();
        AddChild(_kamera);
        _ansicht = new BauAnsicht { Bauwerk = _bauwerk, Raeume = _welt.Raumplan, Baufirma = _welt.Baufirma, Gaeste = _welt.Gaeste, PersonalZahl = rolle => _welt.Personal.Anzahl(rolle), Leitungen = _welt.Leitungen, Versorgung = _welt.Versorgung, Einbauten = _welt.Einbauten,
            Kalt = r => _welt.Art == Spielart.Motel && !_welt.Heizung.Warm(r, _welt.Kalender.Jahreszeit),
            Beheizt = r => _welt.Art == Spielart.Motel && _welt.Heizung.IstHeizzeit(_welt.Kalender.Jahreszeit)
                && _welt.Heizung.BrauchtWaerme(r.ArtId) && r.Ofen && !_welt.Heizung.Kalt.Contains(r.Id),
            Muellstand = r => _welt.Art != Spielart.Motel || r.ArtId != _welt.Muell.Regeln.Sammelstelle || _welt.Muell.Platz(_welt.Kalender.Jahreszeit) <= 0 ? null
                : _welt.Muell.Saecke / _welt.Muell.Platz(_welt.Kalender.Jahreszeit),
            Sauberkeit = r => _welt.Art == Spielart.Motel && _welt.Sauberkeit.Betroffen(r) ? _welt.Sauberkeit.Wert(r.Id) : null,
            Saecke = () => _welt.Art == Spielart.Motel ? _welt.Muell.Verteilung(_welt.Kalender.Jahreszeit) : new Dictionary<int, (int, int)>(),
            Putzraum = Putzraum,
            Muellwagen = () => _welt.Art == Spielart.Motel && _welt.Muell.LetzteAbfuhrTag == _welt.Kalender.Tag
                && _welt.Bauwerk.Spielminuten % 1440 is >= 6 * 60 and < 8 * 60,
            Geschlossen = r => _welt.Art == Spielart.Motel ? _welt.Gaeste.GeschlossenWeil(r) : null,
            Wirkbereich = r => _welt.Art == Spielart.Motel ? _welt.Gaeste.Wirkbereich(r) : System.Array.Empty<int>(), Kamera = _kamera, Grafik = Grafiksatz.Laden() };
        AddChild(_ansicht);
        _ui = new Oberflaeche();
        AddChild(_ui);
        _ui.Aufbauen(_katalog);
        _ui.Leiste.LeitungenAufbauen(_welt.Leitungen.Regeln);
        _ui.Leiste.RaumartenSetzen(_welt.Raumplan.Katalog);

        _meldungen = new Meldungszentrale(_ui, _kamera, () => _zeit.Gebremst);
        _meldungen.Gemeldet += () => { ZeigeUhr(); Aktualisieren(); };
        _meldungen.Gesprungen += (x, y) => _ansicht.Hervorheben(Mass.ZuPixel(x, y));
        _kontext = new Werkzeugkontext
        {
            Bauwerk = _bauwerk, Welt = _welt, Raeume = _welt.Raumplan, Raumbau = _welt.Raumbau, Baufirma = _welt.Baufirma, Verlauf = _verlauf, Katalog = _katalog, Ansicht = _ansicht, Ui = _ui, Kamera = _kamera,
            Meldungen = _meldungen, Aktualisieren = Aktualisieren, StatikZeigen = StatikZeigen,
        };
        _abriss = new Abrissaktion(_kontext);
        _speichern = new Speichersteuerung(_welt, _ui);
        _geld = new Geldsteuerung(_welt, _ui, _ansicht, _speichern.Ablage, _speichern.NeuestenLaden);
        _gaeste = new Gaesteanzeige(_welt, _ui, _ansicht);
        _personal = new Personalsteuerung(_welt, _ui, MaterialienPruefen);
        WerkzeugeAnlegen();
        _kontextaktionen = new Kontextaktionen(_kontext, _abriss, (Raumwerkzeug)_werkzeuge[Werkzeug.Raum], AuftragAbbrechen);
        LeistenVerbinden();
        MenuesVerbinden();
        TastenBelegen();
        _welt.Neubeginn += NachNeuemSpiel;
        _tipps = new Tippsteuerung(_welt, _ui);
        _schweben = new Schwebeanzeigen(_welt, _ui, ZuBildschirm);
        _leistenort = new Leistenort(_ui);
        // Norman 22.12.2026: Ton-Grundpaket.
        AddChild(Tonanlage);
        foreach (var (kanal, _) in Tonanlage.Kanaele()) _ui.Optionen.TonAnzeigen(kanal, Tonanlage.Prozent(kanal));
        _ui.Optionen.TonGeaendert += (kanal, p) => Tonanlage.Setzen(kanal, p);
        _tonsteuerung = new Tonsteuerung(_welt, _ui, Tonanlage, () => !_zeit.Pausiert);
        _gefahrenpause = new Gefahrenpause(_meldungen, _ui, () => TempoSetzen(0)); // T-132
        _ui.Seite.Welt = _welt;
        _warnungen = new Warnsteuerung(_welt, _ui, (x, y) =>
        {
            _kamera.Zentriere(Mass.ZuPixel(x, y));
            _ansicht.Hervorheben(Mass.ZuPixel(x, y));
        });
        _groesse = new Oberflaechengroesse(GetWindow(), _ui);
        _groesse.Geaendert += () =>
        {
            _ansicht.QueueRedraw();
            // Solange noch nicht gespielt wird, sitzt die Bodenlinie wieder unten (Vollbild kommt erst nach dem Start).
            if (_ui.Hauptmenue.Visible) _kamera.Startansicht();
        };
        _schrift = new Schriftgroesse(_ui); // Texte getrennt von der Oberflaeche (T-39)
        _schrift.Geaendert += () =>
        {
            _ansicht.QueueRedraw();
            _ui.Karte.QueueRedraw();
        };
        _ansichten = new Ansichtswahl(_welt, _ui, StatikSchalten, _geld.GeldAnsichtZeigen, an =>
        {
            _ansicht.ZustandAnsicht = an;
            _ansicht.QueueRedraw();
        }, an =>
        {
            _ansicht.VersorgungAnsicht = an;
            _ansicht.QueueRedraw();
        }, a =>
        {
            _ansicht.Einfaerbung = a switch
            {
                Ansicht.Laerm => r => Komfortfarben.Laerm(_welt, r),
                Ansicht.Waerme => r => Komfortfarben.Waerme(_welt, r),
                Ansicht.NaeheImbiss or Ansicht.NaeheBad => r => Naehefarben.Farbe(_welt, r, Naehefarben.ArtVon(a), GewaehlterRaum()),
                _ => null,
            };
            _ansicht.Weglinie = a is Ansicht.NaeheImbiss or Ansicht.NaeheBad
                ? () => Naehefarben.Weglinie(_welt, Naehefarben.ArtVon(a), GewaehlterRaum())
                : null;
            _ansicht.QueueRedraw();
        });
        _welt.Versorgung.Geaendert += _ansicht.QueueRedraw;
        _kontext.VersorgungZeigen = () => _ansichten.Setzen(Ansicht.Versorgung);
        _ui.VersorgungGedrueckt += () => _ansichten.Setzen(Ansicht.Versorgung);
        _welt.Kasse.Geaendert += RauminfoAuffrischen;
        _kurzinfo = new Kurzinfosteuerung(_welt, _kontext, _ui.Kurzinfo, () => _ansichten.Aktuell);

        WaehleWerkzeug(Werkzeug.Stuetze);
        _ui.WaehleMaterial(_kontext.Material);
        _ui.WaehleLast(_kontext.LastTonnen);
        _ui.WaehleTiefe(_kontext.Tiefe);
        _ui.ZeigeZoom(_kamera.Faktor);
        // Pruefhilfen starten gleich im Sandkasten, sonst kommt zuerst das Hauptmenue.
        _welt.Sandkasten();
        if (Probefoto.StartenFallsGewuenscht(this, _verlauf, _kamera)) return;
        // Spieler starten im Vollbild (Norman, T-01); Pruefhilfen bleiben im Fenster. F11 schaltet um.
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
        _ui.Hauptmenue.Zeigen(_speichern.Vorhanden);
        _groesse.Anwenden(); // Oberflaeche waechst mit dem Bildschirm (T-25)
    }

    private void WerkzeugeAnlegen()
    {
        IWerkzeug[] alle =
        {
            new Auswahlwerkzeug(_kontext),
            new Raumwerkzeug(_kontext),
            new Raumwerkzeug(_kontext, Werkzeug.Treppe, "treppe"),
            new Raumwerkzeug(_kontext, Werkzeug.Aufzug, "aufzug"),
            new Raumwerkzeug(_kontext, Werkzeug.Flur, "flur"),
            new Bauwerkzeug(_kontext, Werkzeug.Stuetze, BauteilArt.Stuetze),
            new Bauwerkzeug(_kontext, Werkzeug.Traeger, BauteilArt.Traeger),
            new Bauwerkzeug(_kontext, Werkzeug.Decke, BauteilArt.Decke),
            new Bauwerkzeug(_kontext, Werkzeug.Wand, BauteilArt.Wand),
            new Bauwerkzeug(_kontext, Werkzeug.Fundament, BauteilArt.Fundament),
            new Bauwerkzeug(_kontext, Werkzeug.Installationswand, BauteilArt.Installationswand),
            new Leitungswerkzeug(_kontext, Werkzeug.Stromkabel, Medium.Strom),
            new Leitungswerkzeug(_kontext, Werkzeug.Wasserrohr, Medium.Wasser),
            new Zwischendeckenwerkzeug(_kontext),
            new Ofenwerkzeug(_kontext),
            new Testlastwerkzeug(_kontext),
            new Bohrwerkzeug(_kontext),
            new Gutachtenwerkzeug(_kontext),
            new Abrisswerkzeug(_kontext, _abriss),
            new Aufwertwerkzeug(_kontext),
        };
        foreach (var w in alle) _werkzeuge[w.Art] = w;
        _werkzeug = _werkzeuge[Werkzeug.Stuetze];
    }

    private void LeistenVerbinden()
    {
        _kamera.Bewegt += () => { _ui.ZeigeZoom(_kamera.Faktor); _ansicht.QueueRedraw(); AusschnittMelden(); };
        _ui.TurmSprung += (x, y) => _kamera.Zentriere(Mass.ZuPixel(x, y));
        _ui.Infos.ZurStelle += (x, y) => { _kamera.Zentriere(Mass.ZuPixel(x, y)); _ansicht.Hervorheben(Mass.ZuPixel(x, y)); };
        _bauwerk.Geaendert += Aktualisieren;
        _welt.Raumplan.Geaendert += Aktualisieren;
        _welt.Baufirma.Geaendert += () => { _ui.ZeigeBaustellen(_welt.Baufirma, _welt.Art); _ansicht.QueueRedraw(); };
        _ui.BauAbbrechen += AuftragAbbrechen;
        _ui.BauVerschieben += (id, platz) =>
        {
            if (!_welt.Baufirma.Verschieben(id, platz, out var grund)) _ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
            Aktualisieren();
        };
        _ui.WerkzeugGewaehlt += WaehleWerkzeug;
        _ui.Leiste.RaumartGewaehlt += WaehleRaumart;
        _ui.MaterialGewaehlt += id => { _kontext.Material = id; _ui.WaehleMaterial(id); };
        _ui.Leiste.LeitungsmaterialGewaehlt += id =>
        {
            _kontext.Leitungsmaterial[_welt.Leitungen.Regeln[id].Medium] = id;
            LeitungenPruefen();
        };
        _welt.Leitungen.Geaendert += () => _ansicht.QueueRedraw();
        _welt.Funde.Geaendert += () => { _ui.FundZeigen(_welt.Funde); _ansicht.QueueRedraw(); RauminfoAuffrischen(); _ui.Verwaltung.Auffrischen(); };
        _ansicht.WetterJetzt = () => _welt.WetterJetzt;
        _ansicht.Schneedecke = () => _welt.Art == Spielart.Motel ? (_welt.Schnee.HoeheCm, _welt.Schnee.Dachmeter()) : (0, System.Array.Empty<(int, Uprise.Core.Bauteil)>());
        _ansicht.FundeImRaum = r => _welt.Funde.PlaetzeVon(r).Select(f => f is null ? (int?)null : FundIndex(f.ArtId)).ToList();
        _ui.Fundbild = id => _ansicht.Grafik?.Fund(FundIndex(id));
        _ui.AbreissenGedrueckt += _abriss.Auswahl;
        _ui.ReparierenGedrueckt += Reparieren;
        _ui.EinbauenGedrueckt += ort =>
        {
            if (_ansicht.RaumAuswahlId is { } rid && _welt.Raumplan.Finde(rid) is { } raum) _kontextaktionen.EinbautenZeigen(raum, ort);
        };
        _ui.InfoSchliessenGedrueckt += AuswahlAufheben;
        _ui.AnsichtenGedrueckt += () => _ansichten.ListeZeigen(_ui.AnsichtKnopfUnten);
        _ui.VerformungUmgeschaltet += VerformungZeigen;
        _ui.BeispielGewaehlt += BeispielLaden;
        _ui.LastGewaehlt += t => { _kontext.LastTonnen = t; WaehleWerkzeug(Werkzeug.Testlast); };
        _ui.TempoGewaehlt += TempoSetzen;
        _ui.TiefeGewaehlt += t =>
        {
            _kontext.Tiefe = t;
            _ui.WaehleTiefe(t);
            if (_werkzeug.Art != Werkzeug.Fundament) WaehleWerkzeug(Werkzeug.Fundament);
        };
        _ui.BodenUmgeschaltet += BodenZeigen;
        _ui.TruemmerRaeumenGedrueckt += () =>
        {
            int n = _bauwerk.Grundstueck.AlleTruemmerRaeumen();
            _ui.Meldung(n == 0 ? T("Hier liegen keine Trümmer.") : T("{0} Trümmerhaufen weggeräumt.", n));
        };
        _ui.DachRaeumenGedrueckt += () =>
        {
            double kosten = _welt.Schnee.RaeumenKosten;
            if (_welt.Schnee.Raeumen(_welt.Kasse, out var grund)) _ui.Meldung(T("Dächer geräumt ({0}).", Mass.Euro(kosten)));
            else _ui.Meldung(grund ?? "", fehler: true);
            ZeigeUhr();
        };
        _ui.ZurStelle += (x, y) =>
        {
            _kamera.Zentriere(Mass.ZuPixel(x, y));
            _ansicht.Hervorheben(Mass.ZuPixel(x, y));
        };
    }

    private void MenuesVerbinden()
    {
        var haupt = _ui.Hauptmenue;
        var neu = _ui.NeuesSpiel; // T-128: Einstellungen erst nach „Neues Spiel …“
        neu.Vorschlag = () => _welt.NamensVorschlag(System.Random.Shared.Next());
        haupt.NeuesSpielGedrueckt += () => { haupt.Visible = false; neu.Zeigen(); };
        neu.ZurueckGedrueckt += () => { neu.Visible = false; haupt.Visible = true; };
        neu.StartenGedrueckt += () => NeuesMotel(System.Random.Shared.Next(1, 1_000_000), neu.Schwierigkeit, neu.Hotelname, neu.FundamentGewaehlt);
        haupt.SandkastenGedrueckt += () => { haupt.Visible = false; _welt.Sandkasten(); _speichern.NachNeuemSpiel(geladen: false); };
        haupt.WeiterspielenGedrueckt += () => { if (_speichern.NeuestenLaden()) haupt.Visible = false; };
        haupt.LadenGedrueckt += _speichern.FensterLaden;
        haupt.BeendenGedrueckt += () => GetTree().Quit();
        var pause = _ui.Pausemenue;
        pause.WeiterGedrueckt += PausemenueSchliessen;
        pause.SpeichernGedrueckt += _speichern.FensterSpeichern; // T-116: mit Namen; danach bleibt das Pausemenue offen (T-59)
        pause.LadenGedrueckt += _speichern.FensterLaden;
        pause.HauptmenueGedrueckt += () =>
        {
            _speichern.BeimVerlassen(); // T-118
            pause.Visible = false;
            _ui.Hauptmenue.Zeigen(_speichern.Vorhanden);
        };
    }

    private void TastenBelegen()
    {
        Tastenbelegung.Eintragen();
        // T-109: Tasten in den Optionen selbst belegen.
        _ui.Optionen.TastenZeigen(Tastenbelegung.Liste());
        _ui.Optionen.TasteGewaehlt += (aktion, taste) =>
        {
            _ui.Meldung(Tastenbelegung.Umbelegen(aktion, taste));
            _ui.Optionen.TastenZeigen(Tastenbelegung.Liste());
        };
        _ui.Optionen.TastenZuruecksetzen += () =>
        {
            Tastenbelegung.Zuruecksetzen();
            _ui.Optionen.TastenZeigen(Tastenbelegung.Liste());
            _ui.Meldung(T("Alle Tasten wie am Anfang."));
        };
        _tasten.Belegen(Tastenbelegung.Rueckgaengig, () => { if (!_verlauf.Zurueck()) _ui.Meldung(T("Nichts mehr rückgängig zu machen.")); });
        _tasten.Belegen(Tastenbelegung.Wiederholen, () => { if (!_verlauf.Vor()) _ui.Meldung(T("Nichts zu wiederholen.")); });
        _tasten.Belegen(Tastenbelegung.Speichern, _speichern.Schnell);
        _tasten.Belegen(Tastenbelegung.Schnellspeichern, _speichern.Schnellspeichern);
        _tasten.Belegen(Tastenbelegung.Abreissen, _abriss.Auswahl);
        _tasten.Belegen(Tastenbelegung.Verformung, () => VerformungZeigen(!_ansicht.VerformungZeigen));
        _tasten.Belegen(Tastenbelegung.ZurMeldung, _meldungen.ZumEreignis);
        _tasten.Belegen(Tastenbelegung.Pause, PauseUmschalten);
        _tasten.Belegen(Tastenbelegung.Tempo1, () => TempoSetzen(1));
        _tasten.Belegen(Tastenbelegung.Tempo2, () => TempoSetzen(2));
        _tasten.Belegen(Tastenbelegung.Tempo4, () => TempoSetzen(4));
        _tasten.Belegen(Tastenbelegung.Abbrechen, Abbrechen);
        _tasten.Belegen(Tastenbelegung.Verwaltung, _geld.VerwaltungUmschalten);
        _ui.VerwaltungGedrueckt += _geld.VerwaltungUmschalten;
        _ui.ForschungGedrueckt += _personal.ForschungUmschalten;
        _tasten.Belegen(Tastenbelegung.Forschung, _personal.ForschungUmschalten);
        _tasten.Belegen(Tastenbelegung.Karte, _gaeste.KarteUmschalten);
        _tasten.Belegen(Tastenbelegung.Vollbild, VollbildUmschalten);
        _tasten.Belegen(Tastenbelegung.Baumenue, _ui.Leiste.BaumenueUmschalten);
        _tasten.Belegen(Tastenbelegung.Inventar, _geld.InventarUmschalten);
        _tasten.Belegen(Tastenbelegung.Uebersicht, () => { if (_welt.Art == Spielart.Motel) _ui.Seite.Rubrik(0); });
        _ui.Optionen.VollbildGeaendert += an => DisplayServer.WindowSetMode(
            an ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Maximized);
    }

    // ---------- Zeit (Stufe 0.3) ----------

    /// <summary>Fenster schließen: im Fundament-Modus vorher noch speichern (T-118).</summary>
    public override void _Notification(int was)
    {
        if (was == NotificationWMCloseRequest && !_ui.Hauptmenue.Visible) _speichern?.BeimVerlassen();
    }

    public override void _Process(double delta)
    {
        if (_nachAenderung)
        {
            _nachAenderung = false;
            _meldungen.Melden(_zeit.NachAenderung());
        }
        _meldungen.Melden(_zeit.Takt(delta));
        if (_welt.Art == Spielart.Motel)
        {
            _meldungen.Melden(_welt.Versorgung.MeldungenAbholen()); // Sicherung raus sofort (Teil E)
            GaesteMelden();
            _schweben.Auffrischen();
            _geld.Takt(_welt.Kalender.Spielminuten);
            _speichern.Takt();
        }
        ZeigeUhr();
        _tipps.Weiter(delta, _ui.MenueOffen || _gaeste.KarteOffen);
        _warnungen.Weiter(delta);
        _tonsteuerung.Weiter(delta);
        _ansichten.Weiter(delta, _mausBildschirm);
        _ansicht.HervorhebungWeiter(delta, _zeit.Tempo);
        // Ueber Leisten und Fenstern gehoert der Hinweis am Mauszeiger nicht hin (T-22).
        bool ueberFenster = GetViewport().GuiGetHoveredControl() is not null;
        if (ueberFenster) _ui.CursorHinweis(null, Vector2.Zero, true);
        // Info am Mauszeiger nur ohne offene Baugruppe, nicht ueber Fenstern und nicht im Menue (T-13).
        bool kurzinfo = !ueberFenster && _werkzeugId == Werkzeug.Auswahl && !_ui.MenueOffen && !_mitteGedrueckt
            && !_ui.Kontextmenue.Visible && !_gaeste.KarteOffen;
        _kurzinfo.Weiter(delta, kurzinfo ? Maus() : null);
        // Gaeste an der Rezeption gehen nach einer halben Spielstunde aufs Zimmer: solange jemand dort steht, neu zeichnen.
        bool amTresen = _welt.Gaeste.Aktiv && _welt.Gaeste.AnDerRezeption.Any();
        if (amTresen || _amTresen) _ansicht.QueueRedraw();
        _amTresen = amTresen;
        // Knarzende Teile blinken mit ihrer Sprechblase: dafuer gelegentlich neu zeichnen.
        _knarzTakt -= delta;
        if (_zeit.Gewarnt.Count > 0 && _knarzTakt <= 0)
        {
            _knarzTakt = 0.35;
            _ansicht.Gewarnt = _zeit.Gewarnt;
            _ansicht.QueueRedraw();
            if (_ansicht.AuswahlId is not null) Aktualisieren(); // „Hält noch etwa …“ laufend
        }
    }

    private void ZeigeUhr()
    {
        _ui.ZeigeUhr(_welt.Art == Spielart.Motel ? _welt.Uhrzeit + "  " + _welt.WetterAnzeige : _welt.Uhrzeit, _zeit.Tempo);
        _ui.ZeigeBaustellen(_welt.Baufirma, _welt.Art);
        double schnee = _welt.Art == Spielart.Motel ? _welt.Schnee.HoeheCm : 0;
        _ui.ZeigeTruemmer(_welt.Art != Spielart.Motel || _bauwerk.Grundstueck.Truemmer.Any());
        _ui.ZeigeSchnee(schnee, schnee >= 5 ? _welt.Schnee.RaeumenKosten : 0, _welt.Schnee.Regeln.WarnCm);
    }

    private static void VollbildUmschalten() => DisplayServer.WindowSetMode(
        DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen ? DisplayServer.WindowMode.Maximized : DisplayServer.WindowMode.Fullscreen);

    private void PauseUmschalten()
    {
        _zeit.PauseUmschalten();
        ZeigeUhr();
        _ui.Meldung(_zeit.Pausiert ? T("Pause. Bauen geht weiter.") : T("Die Zeit läuft wieder."));
    }

    // ---------- Spiel beginnen, Menues (Stufe 0.4, Teil B) ----------

    internal void NeuesMotel(int startzahl, Uprise.Core.Geld.Schwierigkeit? grad = null, string? name = null, bool fundament = false)
    {
        _ui.Hauptmenue.Visible = false;
        _ui.NeuesSpiel.Visible = false;
        _welt.NeuesMotel(startzahl, grad, name, fundament);
        _speichern.NachNeuemSpiel(geladen: false);
    }

    /// <summary>Nach neuem Spiel, Sandkasten oder Laden: Ansicht, Leisten und Uhr passend zur Spielart.</summary>
    private void NachNeuemSpiel()
    {
        _verlauf.Leeren();
        _ansicht.AuswahlId = null;
        _ui.ZeigeSpielart(_welt.Art, _welt.Hotelname);
        GetWindow().Title = _welt.Art == Spielart.Motel ? $"Uprise – {_welt.Hotelname}" : T("Uprise – Bau-Sandkasten"); // T-174
        _geld.NeuesSpiel();
        _gaeste.Auffrischen();
        _ui.Forschung.Schliessen();
        if (_gaeste.KarteOffen) _ui.KarteZeigen(_welt, false);
        MaterialienPruefen();
        _kamera.GelaendeBreiteMeter = _bauwerk.Grundstueck.BreiteMeter;
        if (_welt.Art == Spielart.Motel) BodenZeigen(false);
        if (_welt.Art == Spielart.Motel)
        {
            // Im Motel beginnt man ohne offene Baugruppe: Klicken waehlt aus, kein Raster (Baumodus, Norman 09.12.2026).
            _ui.Leiste.GruppeSchliessen();
            WaehleWerkzeug(Werkzeug.Auswahl);
        }
        else if (_werkzeugId is Werkzeug.Raum or Werkzeug.Treppe or Werkzeug.Flur or Werkzeug.Aufzug) WaehleWerkzeug(Werkzeug.Stuetze);
        else _ui.WaehleWerkzeug(_werkzeugId); // Gruppe der Hauptleiste passend zur Spielart
        _nachAenderung = true;
        ZeigeUhr();
        Aktualisieren();
        ZeigeGanzenBau();
        _ui.Meldung(_welt.Art == Spielart.Motel
            ? T("Willkommen im Motel. Das Spiel steht auf Pause: Schau dich in Ruhe um. 1 2 3 = Tempo, {0} = Pause, {1} = Baumenü, Esc = Menü.", Tastenbelegung.Name(Tastenbelegung.Pause), Tastenbelegung.Name(Tastenbelegung.Baumenue))
            : T("Willkommen im Bau-Sandkasten: frei bauen ohne Geld, oben rechts Beispiele. 1 2 3 = Tempo, {0} = Pause, Esc = Menü.", Tastenbelegung.Name(Tastenbelegung.Pause)));
    }

    private int _tempoVorMenue;

    /// <summary>Nur für Probefotos: feste Wetterlage im Bild (Paket Wetter).</summary>
    internal void WetterErzwingen(Uprise.Core.Wetter.Wetterlage lage) => _ansicht.WetterJetzt = () => lage;

    internal void PausemenueOeffnen()
    {
        _tempoVorMenue = _zeit.Tempo;
        _zeit.SetzeTempo(0);
        ZeigeUhr();
        _ui.Pausemenue.Visible = true;
    }

    private void PausemenueSchliessen()
    {
        _ui.Pausemenue.Visible = false;
        _zeit.SetzeTempo(_tempoVorMenue);
        ZeigeUhr();
    }

    // ---------- Werkzeuge und Eingabe ----------

    private void WaehleWerkzeug(Werkzeug wz)
    {
        _werkzeug.Abbrechen();
        _werkzeug = _werkzeuge[wz];
        _werkzeugId = wz;
        _ui.WaehleWerkzeug(wz);
        _ansicht.RasterZeigen = wz != Werkzeug.Auswahl;
        _ansichten?.GruppeVersorgung(wz != Werkzeug.Auswahl && Werkzeugleiste.GruppeVon(wz) == Baugruppe.Versorgung);
        MaterialienPruefen();
        LeitungenPruefen();
        _ui.CursorHinweis(null, Vector2.Zero, true);
        _ansicht.QueueRedraw();
    }

    private Werkzeug _werkzeugId = Werkzeug.Stuetze;

    /// <summary>Leitungsknoepfe: ohne Forschung gesperrt; ist die Wahl gesperrt, springt sie auf das erste freie Material.</summary>
    internal void LeitungenPruefen()
    {
        var regeln = _welt.Leitungen.Regeln;
        string? Gesperrt(Leitungsmaterial m) => m.Forschung is { } f && !_welt.Leitungen.Erforscht(f)
            ? T("Braucht die Forschung „{0}“ (Taste R).", _welt.Forschung.Regeln.Finde(f)?.Name ?? f) : null;
        foreach (var medium in new[] { Medium.Strom, Medium.Wasser })
            if (Gesperrt(regeln[_kontext.Leitungsmaterial[medium]]) is not null)
                _kontext.Leitungsmaterial[medium] = regeln.Materialien.First(m => m.Medium == medium && m.Kaufbar && Gesperrt(m) is null).Id;
        _ui.Leiste.LeitungenZeigen(Gesperrt, _kontext.Leitungsmaterial.Values);
    }

    /// <summary>Raumart in der Leiste gewaehlt: Werkzeug „Raum“ baut ab jetzt diese Art.</summary>
    private void WaehleRaumart(string id)
    {
        ((Raumwerkzeug)_werkzeuge[Werkzeug.Raum]).Raumart = id;
        WaehleWerkzeug(Werkzeug.Raum);
        _ui.Leiste.WaehleRaumart(id);
    }

    /// <summary>Materialknoepfe fuer das aktuelle Werkzeug: was es fuer das Bauteil nicht gibt oder noch nicht erforscht ist,
    /// ist grau; ist das gewaehlte Material gesperrt, springt es auf das erste erlaubte.</summary>
    internal void MaterialienPruefen()
    {
        var art = _werkzeug.Bauteilart;
        _ui.MaterialienFuer(art, _katalog, _werkzeugId == Werkzeug.Testlast, id =>
            art is { } b && !_welt.MaterialErforscht(id, b) && _welt.Forschung.FuerMaterial(id) is { } f
                ? T("Braucht die Forschung „{0}“ (Taste R).", f.Name) : null);
        if (art is not { } a || _katalog.Erlaubt(a, _kontext.Material) && _welt.MaterialErforscht(_kontext.Material, a)) return;
        var ersatz = _katalog.Alle.First(m => m.Erlaubt(a) && _welt.MaterialErforscht(m.Id, a));
        _ui.Meldung(T("{0} aus {1} gibt es nicht – Material auf {2} gestellt.", Bauteil.ArtName(a), _katalog[_kontext.Material].Name, ersatz.Name));
        _kontext.Material = ersatz.Id;
        _ui.WaehleMaterial(ersatz.Id);
    }

    public override void _UnhandledInput(InputEvent ereignis)
    {
        // Mausposition immer aus dem Ereignis nehmen (auch fuer die automatische Eingabeprobe).
        if (ereignis is InputEventMouse maus) _mausBildschirm = maus.Position;
        switch (ereignis)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true } rad when !_ui.MausAufFenster(rad.Position):
                _kamera.ZoomUm(+1, rad.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true } rad when !_ui.MausAufFenster(rad.Position):
                _kamera.ZoomUm(-1, rad.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Middle } mitte:
                _mitteGedrueckt = mitte.Pressed;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } when !_ui.MenueOffen:
                // Laeuft gerade ein Rahmen oder ist „Raum einrichten“ offen, bricht der Rechtsklick nur ab (T-02).
                // Danach schliesst er erst die offene Baugruppe (freier Mauszeiger), erst dann kommt das Kontextmenue (T-35).
                if (!AufziehenVerwerfen() && !BaugruppeSchliessen()) _kontextaktionen.Oeffnen(Maus());
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } links:
                if (links.Pressed) LinksGedrueckt();
                else LinksLosgelassen();
                break;
            case InputEventMouseMotion bewegung:
                if (_mitteGedrueckt || KarteZiehen(bewegung)) _kamera.Verschieben(-bewegung.Relative);
                _werkzeug.Bewegt(Maus());
                break;
            case InputEventKey { Pressed: true, Echo: false } taste when _ui.MenueOffen:
                // Esc schließt zuerst die Optionen, dann das Pausemenü (T-65).
                if (_ui.Optionen.Visible && taste.IsActionPressed(Tastenbelegung.Abbrechen)) _ui.Optionen.Visible = false;
                else if (_ui.Speicherfenster.Visible && taste.IsActionPressed(Tastenbelegung.Abbrechen)) _ui.Speicherfenster.Visible = false;
                else if (_ui.NeuesSpiel.Visible && taste.IsActionPressed(Tastenbelegung.Abbrechen)) _ui.NeuesSpiel.Zurueck.EmitSignal(BaseButton.SignalName.Pressed);
                else if (_ui.Pausemenue.Visible && taste.IsActionPressed(Tastenbelegung.Abbrechen)) PausemenueSchliessen();
                break;
            case InputEventKey { Echo: false } t when t.IsAction(Tastenbelegung.StatikAnsicht):
                // Q antippen = Normal/letzte Ansicht, Q halten = Auswahlliste (T-108) (UI-Konzept 6, F-UI-05).
                if (t.Pressed) _ansichten.TasteGedrueckt();
                else _ansichten.TasteLosgelassen();
                break;
            case InputEventKey { Pressed: true, Echo: false } taste:
                _tasten.Ausfuehren(taste);
                break;
            default:
                return;
        }
        GetViewport().SetInputAsHandled();
    }

    private Mauspunkt Maus() => new(_mausBildschirm, GetCanvasTransform().AffineInverse() * _mausBildschirm);

    /// <summary>Linksklick auf die Spielflaeche: Ein offenes Infofenster schliesst sich (angeheftete bleiben, T-05);
    /// das Auswahlwerkzeug waehlt dabei gleich das Neue aus.</summary>
    /// <summary>Ohne Werkzeug (Auswahl) zieht gedrückte linke Maustaste die Karte (Norman 11.12.2026, T-110); ein kurzer Klick
    /// wählt erst beim Loslassen aus, damit Ziehen nichts anklickt.</summary>
    private const float ZiehSchwellePixel = 6;

    private Vector2? _linksStart;
    private bool _linksZieht;

    private bool KarteZiehen(InputEventMouseMotion bewegung)
    {
        if (_linksStart is not { } start) return false;
        if (!_linksZieht && bewegung.Position.DistanceTo(start) < ZiehSchwellePixel) return false;
        if (!_linksZieht) _kamera.Verschieben(start - bewegung.Position + bewegung.Relative); // Weg bis zur Schwelle nachholen
        _linksZieht = true;
        return true;
    }

    private void LinksLosgelassen()
    {
        if (_linksStart is not null)
        {
            bool gezogen = _linksZieht;
            _linksStart = null;
            _linksZieht = false;
            if (gezogen) return;
            _werkzeug.Gedrueckt(Maus());
        }
        _werkzeug.Losgelassen(Maus());
    }

    private void LinksGedrueckt()
    {
        if (_werkzeug.Art == Werkzeug.Auswahl)
        {
            _linksStart = _mausBildschirm;
            _linksZieht = false;
            return;
        }
        if (_werkzeug.Art != Werkzeug.Auswahl && (_ansicht.AuswahlId is not null || _ansicht.RaumAuswahlId is not null))
            AuswahlAufheben();
        _werkzeug.Gedrueckt(Maus());
    }

    private void AuswahlAufheben()
    {
        _ansicht.AuswahlId = null;
        _ansicht.RaumAuswahlId = null;
        Aktualisieren();
    }

    /// <summary>Gezogenen Rahmen und offenes „Raum einrichten“ verwerfen; true, wenn es etwas zu verwerfen gab (T-02).</summary>
    private bool AufziehenVerwerfen()
    {
        bool beschaeftigt = _werkzeug.Beschaeftigt;
        _werkzeug.Abbrechen();
        bool fenster = _ui.RaumfensterSchliessen();
        if (beschaeftigt || fenster) _ui.CursorHinweis(null, Vector2.Zero, true);
        return beschaeftigt || fenster;
    }

    /// <summary>Offene Baugruppe unten schliessen: zurueck zu „Auswahl“ mit freiem Mauszeiger (Norman 09.12.2026, T-35).
    /// true, wenn eine offen war.</summary>
    private bool BaugruppeSchliessen()
    {
        if (_ui.Leiste.Gruppe is null) return false;
        _ui.Leiste.GruppeSchliessen();
        WaehleWerkzeug(Werkzeug.Auswahl);
        _ui.CursorHinweis(null, Vector2.Zero, true);
        return true;
    }

    /// <summary>Esc: Aufziehen und Auswahl verwerfen; ist nichts zu verwerfen, oeffnet sich das Pause-Menue.</summary>
    private void Abbrechen()
    {
        // Esc schliesst das Kontextmenue und zugleich einen gezogenen Rahmen samt „Raum einrichten“ (T-02).
        bool menue = _ui.Kontextmenue.Schliessen();
        if (AufziehenVerwerfen() || menue) return;
        if (_ui.Personalakte.Visible) // T-77: Akte liegt über der Verwaltung
        {
            _ui.Personalakte.Visible = false;
            return;
        }
        if (_ui.Verwaltung.Visible)
        {
            _ui.Verwaltung.Schliessen();
            return;
        }
        if (_ui.Forschung.Visible)
        {
            _ui.Forschung.Schliessen();
            return;
        }
        if (_ui.Warnungen.Visible || _ui.Infos.Visible)
        {
            _ui.Warnungen.Visible = false;
            _ui.Infos.Visible = false;
            return;
        }
        if (_gaeste.KarteOffen)
        {
            _gaeste.KarteUmschalten();
            return;
        }
        // Erst offene Fenster, dann die Baugruppe unten, erst danach das Pause-Menue (T-35).
        if (BaugruppeSchliessen()) return;
        if (!_werkzeug.Beschaeftigt && _ansicht.AuswahlId is null && _ansicht.RaumAuswahlId is null)
        {
            PausemenueOeffnen();
            return;
        }
        _werkzeug.Abbrechen();
        _ansicht.Auflager = null;
        _ansicht.AuswahlId = null;
        _ansicht.RaumAuswahlId = null;
        _ui.CursorHinweis(null, Vector2.Zero, true);
        Aktualisieren();
    }

    // ---------- Ansichten ----------

    /// <summary>Statik-Ansicht an oder aus (ueber die Ansichtswahl, damit Knopf und T-Taste stimmen).</summary>
    internal void StatikZeigen(bool an)
    {
        if (an) _ansichten.Setzen(Ansicht.Statik);
        else if (_ansichten.Aktuell == Ansicht.Statik) _ansichten.Setzen(Ansicht.Normal);
    }

    internal void AnsichtSetzen(Ansicht a) => _ansichten.Setzen(a);

    internal Ansichtswahl Ansichten => _ansichten;

    private void StatikSchalten(bool an)
    {
        _ansicht.StatikAnsicht = an;
        Aktualisieren();
    }

    internal void VerformungZeigen(bool an)
    {
        _ansicht.VerformungZeigen = an;
        _ui.SetzeVerformung(an);
        Aktualisieren();
    }

    /// <summary>Stelle der Fundart in funde.json = Stelle ihres Bilds in funde.png.</summary>
    private int FundIndex(string artId) => _welt.Funde.Regeln.Arten.ToList().FindIndex(a => a.Id == artId);

    internal void BodenZeigen(bool an)
    {
        _ansicht.BodenZeigen = an;
        _ui.SetzeBoden(an);
        Aktualisieren();
    }

    // ---------- Beispiele, Speichern, Laden ----------

    internal void BeispielLaden(int nummer)
    {
        var beispiel = Beispielbauten.Alle[nummer];
        try
        {
            Beispielbauten.Laden(_bauwerk, beispiel);
        }
        catch (InvalidOperationException ex)
        {
            _ui.Meldung(T("Beispiel ging nicht: {0}", ex.Message), fehler: true);
            return;
        }
        NachNeuemBau();
        StatikZeigen(true);
        ZeigeGanzenBau();
        _ui.Meldung(beispiel.Erklaerung);
    }

    private void ZeigeGanzenBau()
    {
        if (_bauwerk.Anzahl == 0) return;
        var rahmen = _bauwerk.Bauteile.Where(b => !b.IstFundament).DefaultIfEmpty(_bauwerk.Bauteile.First())
            .Select(BauAnsicht.Flaeche).Aggregate((a, b) => a.Merge(b));
        // Platz fuer Sandsaecke oben und Pfeile unten.
        rahmen = rahmen.GrowIndividual(Mass.PixelJeMeter, 2 * Mass.PixelJeMeter, Mass.PixelJeMeter, 2 * Mass.PixelJeMeter);
        _kamera.Zeige(rahmen);
    }

    /// <summary>Wer gekommen und gegangen ist, als kurze Meldung links unten (Norman 10.12.2026, T-78).</summary>
    private double _infoMinute;

    private void GaesteMelden()
    {
        foreach (var b in _welt.Gaeste.BewegungenAbholen())
        {
            if (_welt.Raumplan.Finde(b.RaumId) is not { } raum) continue;
            string zimmer = _welt.Raumplan.Katalog[raum.ArtId].Name;
            var gast = b.Ankunft ? _welt.Gaeste.Gaeste.LastOrDefault(g => g.ZimmerId == raum.Id) : null;
            string text = b.Ankunft
                ? T("{0} zieht ein: {1}", gast is null ? T("Gast") : _welt.Gaeste.Regeln.Klasse(gast.KlasseId).Name, zimmer)
                : T("Gast reist ab: {0}", zimmer);
            int hoehe = _welt.Raumplan.Katalog.RaumhoeheM;
            _ui.Infos.Melden((b.Ankunft ? "→ " : "← ") + text, b.Ankunft ? UiBaukasten.Okgruen : new Color("c8c8c8"),
                (raum.VonM + raum.BisM) / 2.0, raum.BodenM(hoehe) + hoehe / 2.0);
        }
        // Weitergezogene Gäste: kurze Meldung, verschwindet von selbst (Norman 10.12.2026, T-94).
        foreach (var w in _welt.Gaeste.WeitergezogenAbholen())
        {
            if (w.Zimmer is { } z && w.Preis is { } preis && w.Hoechstens is { } max)
            {
                // T-114: welches Zimmer er wollte und was er zahlen würde; Klick springt hin (Preis anpassen).
                int h = _welt.Raumplan.Katalog.RaumhoeheM;
                _ui.Infos.Melden(T("✗ {0} zieht weiter: zu teuer – wollte {1} für {2}, zahlt höchstens {3}", w.Klasse,
                    _welt.Raumplan.Katalog[z.ArtId].Name, Mass.Euro(preis), Mass.Euro(max)), UiBaukasten.Warngelb,
                    (z.VonM + z.BisM) / 2.0, z.BodenM(h) + h / 2.0);
            }
            else _ui.Infos.Melden(T("✗ {0} zieht weiter: {1}", w.Klasse, w.Grund), UiBaukasten.Warngelb);
        }
        double jetzt = _welt.Bauwerk.Spielminuten;
        _ui.Infos.Weiter(Math.Max(0, jetzt - _infoMinute));
        _infoMinute = jetzt;
    }


    /// <summary>Nach einem Beispielbau im Sandkasten: Verlauf, Auswahl und Uhr neu, Tempo bleibt.</summary>
    private void NachNeuemBau()
    {
        _verlauf.Leeren();
        _ansicht.AuswahlId = null;
        _zeit.Zuruecksetzen();
        _nachAenderung = true;
        ZeigeUhr();
    }

    // ---------- Anzeige ----------

    /// <summary>Infofenster des gewaehlten Raums neu fuellen; auch nach jeder Buchung, damit seine Zahlen zu den Zahlen
    /// im Raum passen (T-31: −7 € im Fenster, −6 € im Raum).</summary>
    private void RauminfoAuffrischen()
    {
        if (_ansicht.AuswahlId is not null || _ansicht.RaumAuswahlId is not { } rid) return;
        if (_welt.Raumplan.Finde(rid) is not { } raum)
        {
            _ansicht.RaumAuswahlId = null;
            return;
        }
        bool motel = _welt.Art == Spielart.Motel;
        string? mangel = motel && raum.Benutzbar
            ? Infotexte.Mangel(_welt.Auskunft.Fehlt(raum, _welt.Kalender.Jahreszeit), _welt.Gaeste.Regeln.ZimmerVon(raum.ArtId) is not null,
                _welt.Gaeste.Regeln.MangelhaftHoechstens)
            : null;
        _ui.ZeigeRaum((mangel is null ? "" : mangel + "\n") + Infotexte.Raum(_welt.Raumplan, raum) + (motel ? (Infotexte.Sauberkeit(_welt.Sauberkeit, raum) is { Length: > 0 } sauber ? "\n" + sauber : "")
            + Komfortfarben.RuheZeile(_welt, raum) + Komfortfarben.FensterZeile(_welt, raum) + Komfortfarben.WaermeZeile(_welt, raum)
            + Infotexte.Muell(_welt.Muell, raum, _welt.Kalender) + Infotexte.Wirkbereich(_welt.Gaeste, raum) + Infotexte.Aufzug(_welt.Raumplan, _welt.Gaeste, raum) + Infotexte.Gaeste(_welt.Gaeste, raum) : ""),
            Infotexte.RaumBau(_bauwerk, _welt.Raumplan, raum), motel ? Infotexte.RaumGeld(_welt, raum) : null,
            motel ? Infotexte.Zufriedenheit(_welt.Gaeste, raum, mangel) : null, _welt.Auskunft.Raum(raum, _welt.Kalender.Jahreszeit),
            Infotexte.Raumname(_welt.Raumplan, raum), motel ? _welt.Besetzung(raum) : null, _welt.Personal.Regeln);
        _ui.ZeigeReparatur(_welt.Instandhaltung.ReparaturEuro(raum));
        _ui.ZeigeEinbauten(Kontextaktionen.EinbauKnopf(_welt, raum));
        _ui.ZeigeAusstellung(motel ? _welt.Funde : null, raum);
    }

    private void Aktualisieren()
    {
        var haengend = Tragpruefung.HaengendeBauteile(_bauwerk.Bauteile);
        _ansicht.HaengendeIds = haengend;
        if (_ansicht.AuswahlId is { } id && _bauwerk.Finde(id) is null) _ansicht.AuswahlId = null;
        var auswahl = _ansicht.AuswahlId is { } a ? _bauwerk.Finde(a) : null;
        var statik = _bauwerk.Statik;
        _ansicht.Statik = statik;
        _ansicht.Gewarnt = _zeit.Gewarnt;
        _ansicht.EinsinkenZeigen = !_bauwerk.Setzungen.Leer;
        _nachAenderung = true;
        var teilStatik = auswahl is null ? null : statik.Fuer(auswahl.Id);
        _ui.ZeigeInfo(auswahl, _katalog, auswahl is not null && haengend.Contains(auswahl.Id), teilStatik,
            auswahl is null ? null : Infotexte.Versagen(_bauwerk, auswahl, teilStatik),
            auswahl is null ? null : Infotexte.Gruendung(_bauwerk, auswahl, _ansicht.BodenZeigen),
            auswahl is null || _welt.Art != Spielart.Motel ? null : Infotexte.Zustand(_bauwerk.ZustandVon(auswahl.Id)));
        _ui.ZeigeEinbauten(null);
        _ui.ZeigeReparatur(auswahl is null || _welt.Art != Spielart.Motel ? null : _welt.Instandhaltung.ReparaturEuro(auswahl));
        if (auswahl is null && _ansicht.RaumAuswahlId is not null) RauminfoAuffrischen();
        InfoPlatzieren(auswahl);
        _ui.ZeigeTurm(_bauwerk, _welt.Raumplan, _zeit.Gewarnt, _welt.Art == Spielart.Motel);
        AusschnittMelden();
        _ui.ZeigeSumme(_bauwerk.Anzahl, _bauwerk.Summe(), haengend.Count, statik, _bauwerk.Grundstueck.Truemmer.Count());
        _ui.ZeigeLegende(_ansicht.StatikAnsicht, _ansicht.VerformungZeigen, _ansicht.Ueberhoehung, statik);
        if (!statik.Berechnet) _ui.Meldung(statik.Fehler!, fehler: true);
        _ansicht.QueueRedraw();
    }

    /// <summary>Wofuer das Infofenster zuletzt platziert wurde („t5“ = Bauteil 5, „r3“ = Raum 3).</summary>
    private string? _infoFuer;

    /// <summary>Bei neuer Auswahl das Infofenster schraeg ueber das Ausgewaehlte setzen (T-05); danach bleibt es, wo es ist
    /// oder wohin es verschoben wurde.</summary>
    private void InfoPlatzieren(Bauteil? auswahl)
    {
        var raum = auswahl is null && _ansicht.RaumAuswahlId is { } rid ? _welt.Raumplan.Finde(rid) : null;
        string? fuer = auswahl is not null ? $"t{auswahl.Id}" : raum is not null ? $"r{raum.Id}" : null;
        if (fuer == _infoFuer) return;
        _infoFuer = fuer;
        if (fuer is null) return;
        var flaeche = auswahl is not null ? BauAnsicht.Flaeche(auswahl)
            : BauAnsicht.RaumFlaeche(raum!.VonM, raum.BisM, raum.Stockwerk, _welt.Raumplan.Katalog.RaumhoeheM);
        _ui.InfoPlatzieren(GetCanvasTransform() * flaeche);
    }

    /// <summary>Sichtbaren Ausschnitt (Meter) an die Turmuebersicht geben.</summary>
    private void AusschnittMelden()
    {
        if (!_ui.Turm.Visible) return;
        var inv = GetCanvasTransform().AffineInverse();
        var bild = GetViewportRect().Size;
        var (x1, y1) = Mass.ZuMeter(inv * Vector2.Zero);
        var (x2, y2) = Mass.ZuMeter(inv * bild);
        _ui.Turm.Ausschnitt(new Rect2((float)Math.Min(x1, x2), (float)Math.Min(y1, y2), (float)Math.Abs(x2 - x1), (float)Math.Abs(y2 - y1)));
    }

    // ---------- Zugriffe fuer Eingabeprobe und Probefoto (godot/Pruefung) ----------

    internal string SpeicherOrdner { get => _speichern.Ablage.Ordner; set => _speichern.Ablage.Ordner = value; }

    /// <summary>Für die Eingabeprobe: Ordner des laufenden Spiels (T-131).</summary>
    internal string SpielOrdner => Path.Combine(ProjectSettings.GlobalizePath(SpeicherOrdner), Spielstandablage.Gruppe(Welt));

    internal Speichersteuerung Speichern => _speichern;
    internal Uprise.Core.Welt.Raumangebot? RaumVorschau => _ansicht.RaumAngebot;
    internal Kamera Kamera => _kamera;
    internal Tippsteuerung Tipps => _tipps;
    internal Zeitlauf Zeit => _zeit;
    internal Spielwelt Welt => _welt;
    internal Bauwerk Bauwerk => _bauwerk;
    internal Oberflaeche Ui => _ui;
    internal Geldsteuerung Geld => _geld;
    internal int? AuswahlId => _ansicht.AuswahlId;
    internal bool StatikAn => _ansicht.StatikAnsicht;
    internal bool VersorgungAn => _ansicht.VersorgungAnsicht;
    internal bool VerformungAn => _ansicht.VerformungZeigen;
    internal (int VonM, int BisM, int Stockwerk, bool Ok)? RaumRahmen => _ansicht.RaumRahmen;
    internal int? RaumAuswahl => _ansicht.RaumAuswahlId;

    /// <summary>Der gerade gewählte Raum (für die Ansicht „Nähe“), sonst null.</summary>
    private Raum? GewaehlterRaum() => _ansicht.RaumAuswahlId is { } id ? _welt.Raumplan.Finde(id) : null;
    internal bool HebtHervor => _ansicht.HebtHervor;
    internal bool WarntGerade => _ansicht.WarntGerade;
    internal Warnsteuerung Warnungen => _warnungen;
    internal IReadOnlyCollection<int> ImWeg => _ansicht.ImWeg;

    /// <summary>Raum in Bildschirmpixeln.</summary>
    internal Rect2 RaumImBild(int id)
    {
        var r = _welt.Raumplan.Finde(id)!;
        return GetCanvasTransform() * BauAnsicht.RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, _welt.Raumplan.Katalog.RaumhoeheM);
    }

    /// <summary>Bildschirmpunkt eines Weltpunkts.</summary>
    internal Vector2 ZuBildschirm(double xMeter, double yMeter) => GetCanvasTransform() * Mass.ZuPixel(xMeter, yMeter);

    /// <summary>Spielzeit vorspulen, Meldungen wie im Spiel.</summary>
    internal void ZeitVorspulen(double stunden) => _meldungen.Melden(_zeit.Voranschreiten(stunden));

    internal void TempoSetzen(int tempo)
    {
        _zeit.SetzeTempo(tempo);
        ZeigeUhr();
    }

    /// <summary>Auswahl setzen, ohne Maus.</summary>
    internal void Auswaehlen(int? id)
    {
        _ansicht.AuswahlId = id;
        Aktualisieren();
    }

    /// <summary>Ausgewaehltes Teil oder ausgewaehlten Raum reparieren und bezahlen (Bauplan 0.4, Abschnitte 9 und 10).</summary>
    private void Reparieren()
    {
        Werkzeuge.Reparatur.Ausfuehren(_welt, _ui, _ansicht.AuswahlId, _ansicht.AuswahlId is null ? _ansicht.RaumAuswahlId : null);
        Aktualisieren();
    }

    /// <summary>Bauauftrag abbrechen (Bauplan 0.4, Abschnitt 8): Unverbautes ganz, Verbautes zur Haelfte zurueck.</summary>
    private void AuftragAbbrechen(int id)
    {
        var titel = _welt.Baufirma.Auftraege.FirstOrDefault(a => a.Id == id)?.Titel;
        double zurueck = _welt.Baufirma.Abbrechen(id);
        if (titel is not null) _ui.Meldung(T("Baustelle „{0}“ abgebrochen. Zurück: {1}.", titel, Mass.Euro(zurueck)));
        Aktualisieren();
    }

    /// <summary>Baustellenliste sofort auffrischen (Eingabeprobe).</summary>
    internal void ZeigeBaustellen() => _ui.ZeigeBaustellen(_welt.Baufirma, _welt.Art);

    /// <summary>Raum auswaehlen, ohne Maus.</summary>
    internal void RaumAuswaehlen(int id)
    {
        _ansicht.AuswahlId = null;
        _ansicht.RaumAuswahlId = id;
        Aktualisieren();
    }

    /// <summary>Raumrahmen mit offenem Fenster „Raum einrichten“ zeigen (Probefoto); wie mit dem Werkzeug „Raum“.</summary>
    internal void RaumAnbieten(int von, int bis, int stockwerk) =>
        ((Raumwerkzeug)_werkzeuge[Werkzeug.Raum]).Anbieten(von, bis, stockwerk);

    internal bool RasterAn => _ansicht.RasterZeigen;

    /// <summary>Leertaste ohne Taste ausloesen.</summary>
    internal void ZumEreignis() => _meldungen.ZumEreignis();

    /// <summary>Wo die Reinigungskraft gerade zu sehen ist (Stufe 0.6): der schmutzigste Raum, sonst tagsüber (8–16 Uhr)
    /// reihum die heute geputzten Räume, sonst der Abstellraum.</summary>
    private Raum? Putzraum()
    {
        if (_welt.Art != Spielart.Motel) return null;
        var plan = _welt.Raumplan;
        if (plan.Raeume.Where(r => r.Benutzbar && _welt.Sauberkeit.Wert(r.Id) < 1).MinBy(r => _welt.Sauberkeit.Wert(r.Id)) is { } schmutzig)
            return schmutzig;
        int stunde = (int)(_welt.Bauwerk.Spielminuten % 1440 / 60);
        var geputzt = _welt.Reinigung.HeuteGeputzt.OrderBy(id => id).Select(plan.Finde).OfType<Raum>().Where(r => r.Benutzbar).ToList();
        if (stunde is >= 8 and < 16 && geputzt.Count > 0) return geputzt[stunde % geputzt.Count];
        return plan.Raeume.FirstOrDefault(r => r.ArtId == "abstellraum" && r.Benutzbar);
    }
}
