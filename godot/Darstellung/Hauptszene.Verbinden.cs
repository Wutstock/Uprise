using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Statik;
using Uprise.Core.Versagen;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;
using Uprise.Darstellung.Werkzeuge;

namespace Uprise.Darstellung;

/// <summary>Hauptszene: Werkzeuge, Leisten und Menüs verbinden (ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public partial class Hauptszene
{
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
            new Windverbandwerkzeug(_kontext),
            new Leitungswerkzeug(_kontext, Werkzeug.Stromkabel, Medium.Strom),
            new Leitungswerkzeug(_kontext, Werkzeug.Wasserrohr, Medium.Wasser),
            new Leitungswerkzeug(_kontext, Werkzeug.Heizungsrohr, Medium.Waerme),
            new Zwischendeckenwerkzeug(_kontext),
            new Ofenwerkzeug(_kontext),
            new Schildwerkzeug(_kontext, Werkzeug.Holzschild, "holzschild"),
            new Schildwerkzeug(_kontext, Werkzeug.Leuchtkasten, "leuchtkasten"),
            new Schildwerkzeug(_kontext, Werkzeug.Neonschrift, "neon"),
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
        _bauwerk.Geaendert += _buendel.Einmal(Aktualisieren);
        _welt.Nachbarland.Geaendert += () => _kamera.GelaendeBreiteMeter = _bauwerk.Grundstueck.BreiteMeter; // nur eine Zahl, kein Bild
        _welt.Raumplan.Geaendert += _buendel.Einmal(Aktualisieren);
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
        _ui.Leiste.FarbeGewaehlt += f => _kontext.Schildfarbe = f;
        _welt.Reklame.Geaendert += () => _ansicht.QueueRedraw();
        _ui.Leiste.LeitungsmaterialGewaehlt += id =>
        {
            _kontext.Leitungsmaterial[_welt.Leitungen.Regeln[id].Medium] = id;
            LeitungenPruefen();
        };
        _welt.Leitungen.Geaendert += () => _ansicht.QueueRedraw();
        _welt.Profil.Geaendert += _buendel.Einmal(_gaeste.Auffrischen); // Paket Spezialisierung: Abzeichen und Firmendaten
        // R41-1: ★ Erfolge oben; Klick holt die Belohnung ab.
        _welt.Belohnungen.Geaendert += _buendel.Einmal(() => _ui.Erfolge.Auffrischen(_welt.Belohnungen)); // mehrere auf einmal um Mitternacht (E-01)
        _ui.Erfolge.Abholen += id => { if (_welt.Belohnungen.Abholen(id, _welt.Kalender.Tag) is { } text) _ui.Meldung(text); Aktualisieren(); };
        _ui.Erfolge.AlleAbholen += () => { _welt.Belohnungen.AlleAbholen(_welt.Kalender.Tag); _ui.Meldung(T("Alle Belohnungen abgeholt.")); Aktualisieren(); };
        // Paket „Lebendige Baustelle und Klangwelt“: Staubwolke über neuen Trümmern.
        var bekannteTruemmer = _bauwerk.Grundstueck.Truemmer.Select(t => t.Id).ToHashSet();
        _bauwerk.Eingestuerzt += () =>
        {
            foreach (var t in _bauwerk.Grundstueck.Truemmer.Where(t => bekannteTruemmer.Add(t.Id)))
                _ansicht.StaubAusloesen(t.XVonM, t.XBisM, 0.2, t.Tonnen);
        };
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
        _ui.Statiklegende.BeiSturmUmgeschaltet += an => { _beiSturm = an; Aktualisieren(); };
        var kran = new Kransteuerung(_welt, _ui);
        _ui.Leiste.KranGedrueckt += kran.Umschalten;
        _welt.Kran.Geaendert += _buendel.Einmal(() => { _ui.Leiste.KranZeigen(_welt.Kran); _ansicht.QueueRedraw(); });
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
        neu.StartenGedrueckt += () => NeuesMotel(NeueStartzahl(), neu.Schwierigkeit, neu.Hotelname, neu.FundamentGewaehlt);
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
}
