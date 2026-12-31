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
    private readonly Bildbuendel _buendel = new();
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
        _ansicht = new BauAnsicht { Oefen = () => _welt.BrennendeOefen, Reklame = _welt.Reklame, Hausname = () => _welt.Hotelname, Bauwerk = _bauwerk, Raeume = _welt.Raumplan, Baufirma = _welt.Baufirma, Gaeste = _welt.Gaeste, Kran = _welt.Kran, PersonalZahl = rolle => _welt.Personal.Anzahl(rolle), Leitungen = _welt.Leitungen, Versorgung = _welt.Versorgung, Einbauten = _welt.Einbauten,
            Kalt = r => _welt.Art == Spielart.Motel && !_welt.Heizung.Warm(r, _welt.Kalender.Jahreszeit),
            Beheizt = r => _welt.Art == Spielart.Motel && _welt.Heizung.IstHeizzeit(_welt.Kalender.Jahreszeit)
                && _welt.Heizung.BrauchtWaerme(r.ArtId) && _welt.Heizung.Warm(r, _welt.Kalender.Jahreszeit),
            Muellstand = r => _welt.Art != Spielart.Motel || r.ArtId != _welt.Muell.Regeln.Sammelstelle || _welt.Muell.Platz(_welt.Kalender.Jahreszeit) <= 0 ? null
                : _welt.Muell.Saecke / _welt.Muell.Platz(_welt.Kalender.Jahreszeit),
            Sauberkeit = r => _welt.Art == Spielart.Motel && _welt.Sauberkeit.Betroffen(r) ? _welt.Sauberkeit.Wert(r.Id) : null,
            Saecke = () => _welt.Art == Spielart.Motel ? _welt.Muell.Verteilung(_welt.Kalender.Jahreszeit) : new Dictionary<int, (int, int)>(),
            Putzraum = Putzraum,
            SauberStufe = r => _welt.Art == Spielart.Motel ? _welt.Sauberkeit.Stufe(r.Id) : null,
            ForschungLaeuft = () => _welt.Forschung.Schlange.Count > 0,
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
        _meldungen.Gemeldet += _buendel.Einmal(Aktualisieren);
        _meldungen.Gesprungen += (x, y) => _ansicht.Hervorheben(Mass.ZuPixel(x, y));
        _kontext = new Werkzeugkontext
        {
            Bauwerk = _bauwerk, Welt = _welt, Raeume = _welt.Raumplan, Raumbau = _welt.Raumbau, Baufirma = _welt.Baufirma, Verlauf = _verlauf, Katalog = _katalog, Ansicht = _ansicht, Ui = _ui, Kamera = _kamera,
            Meldungen = _meldungen, Aktualisieren = Aktualisieren, StatikZeigen = StatikZeigen,
        };
        _abriss = new Abrissaktion(_kontext);
        _speichern = new Speichersteuerung(_welt, _ui);
        _geld = new Geldsteuerung(_welt, _ui, _ansicht, _buendel, _speichern.Ablage, _speichern.NeuestenLaden);
        _gaeste = new Gaesteanzeige(_welt, _ui, _ansicht, _buendel);
        _personal = new Personalsteuerung(_welt, _ui, _buendel, () => { MaterialienPruefen(); _ui.Leiste.KranZeigen(_welt.Kran); });
        WerkzeugeAnlegen();
        _kontextaktionen = new Kontextaktionen(_kontext, _abriss, (Raumwerkzeug)_werkzeuge[Werkzeug.Raum], AuftragAbbrechen);
        _kontext.LeitungAufwerten = _kontextaktionen.LeitungAufwerten;
        LeistenVerbinden();
        MenuesVerbinden();
        TastenBelegen();
        _welt.Neubeginn += NachNeuemSpiel;
        _tipps = new Tippsteuerung(_welt, _ui);
        _schweben = new Schwebeanzeigen(_welt, _ui, ZuBildschirm);
        _leistenort = new Leistenort(_ui);
        _ = new Turmgroesse(_ui.Turm);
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
            _ui.Versorgungslegende.Zeigen(an);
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
        // Paket Minikarte Teil A (Norman R42-2): Die Turmübersicht färbt wie die gewählte Ansicht und zeigt Neuigkeiten.
        _ui.Turm.Bild.Farben = () => Turmfarben.Fuer(_ansichten.Aktuell, _welt, _ansicht.Statik, _ansicht.Einfaerbung);
        _ui.Turm.Bild.Neuigkeiten = () => _ui.Infos.Orte;
        _welt.Versorgung.Geaendert += _ansicht.QueueRedraw;
        _kontext.VersorgungZeigen = () => _ansichten.Setzen(Ansicht.Versorgung);
        _ui.VersorgungGedrueckt += () => _ansichten.Setzen(Ansicht.Versorgung);
        _welt.Kasse.Geaendert += _buendel.Einmal(RauminfoAuffrischen);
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
        _buendel.Ausfuehren();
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
        _ui.Leiste.KranZeigen(_welt.Kran);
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
        _ansichten?.GruppeVersorgung(wz != Werkzeug.Auswahl && _ui.Leiste.GruppeFuer(wz) == Baugruppe.Versorgung);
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
        foreach (var medium in _kontext.Leitungsmaterial.Keys.ToList())
            if (Gesperrt(regeln[_kontext.Leitungsmaterial[medium]]) is not null)
                // Heizungsrohre gibt es vor der Forschung gar nicht: dann bleibt die Wahl stehen (alle Knöpfe grau).
                _kontext.Leitungsmaterial[medium] = regeln.Materialien.FirstOrDefault(m => m.Medium == medium && m.Kaufbar && Gesperrt(m) is null)?.Id
                    ?? _kontext.Leitungsmaterial[medium];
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
            art is { } b && _welt.FehlendeForschung(id, b) is { } fehlt ? T("Braucht die Forschung „{0}“ (Taste R).", fehlt) : null);
        if (art is not { } a || _katalog.Erlaubt(a, _kontext.Material) && _welt.MaterialErforscht(_kontext.Material, a)) return;
        // Windverband vor „Hochbau 1“: noch kein Material frei; den Grund nennt das Werkzeug am Mauszeiger.
        if (_katalog.Alle.FirstOrDefault(m => m.Erlaubt(a) && _welt.MaterialErforscht(m.Id, a)) is not { } ersatz) return;
        _ui.Meldung(T("{0} aus {1} gibt es nicht – Material auf {2} gestellt.", Bauteil.ArtName(a), _katalog[_kontext.Material].Name, ersatz.Name));
        _kontext.Material = ersatz.Id;
        _ui.WaehleMaterial(ersatz.Id);
    }

    private void StatikSchalten(bool an)
    {
        _ansicht.StatikAnsicht = an;
        Aktualisieren();
    }

    /// <summary>Stelle der Fundart in funde.json = Stelle ihres Bilds in funde.png.</summary>
    private int FundIndex(string artId) => _welt.Funde.Regeln.Arten.ToList().FindIndex(a => a.Id == artId);

    /// <summary>Der gerade gewählte Raum (für die Ansicht „Nähe“), sonst null.</summary>
    private Raum? GewaehlterRaum() => _ansicht.RaumAuswahlId is { } id ? _welt.Raumplan.Finde(id) : null;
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
