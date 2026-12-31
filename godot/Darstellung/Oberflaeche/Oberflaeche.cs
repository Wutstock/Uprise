using System.Linq;
using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Statik;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Setzt die UI-Bausteine zusammen (Kopfleiste, Uhr, Warnkarte, Werkzeugleiste, Infofenster, Legende, Meldungen)
/// und reicht ihre Ereignisse weiter. Meldet nur, was geklickt wurde; entscheidet nichts (Leitplanke L2, Code-Richtlinie 4.5).
/// </summary>
public partial class Oberflaeche : CanvasLayer
{
    private readonly Kopfleiste _kopf = new();
    private readonly Uhranzeige _uhr = new();
    private readonly Pauseanzeige _pause = new();
    private readonly Warnkarte _warnung = new();
    private readonly Rueckfrage _rueckfrage = new();
    private readonly Fundfenster _fundfenster = new();
    private readonly Werkzeugleiste _werkzeuge = new();
    private readonly Infofenster _info = new();
    private readonly Infofenster _angeheftet = new(angeheftet: true);
    private readonly Legende _legende = new();
    private readonly Meldungszeile _meldung = new();
    private readonly Mauszeigerhinweis _hinweis = new();
    private readonly Kurzhinweis _zoomHinweis = new();

    /// <summary>Kurze Meldungen hinter dem ℹ-Knopf oben (T-94; ersetzt die Laufschrift links unten, T-78).</summary>
    public Infoanzeige Infos { get; } = new();

    /// <summary>★ Erfolge: wartende Belohnungen der Meilensteine (R41-1).</summary>
    public Erfolgsanzeige Erfolge { get; } = new();
    private readonly Raumfenster _raumfenster = new();
    private readonly Baustellenliste _baustellen = new();
    private readonly Verwaltung _verwaltung = new();
    private readonly Forschungsfenster _forschung = new();
    private readonly Forschungsschlange _seitenForschung = new(mitTitel: false);
    private readonly Kartenansicht _karte = new();

    /// <summary>Menues liegen ueber allem; die Hauptszene verbindet ihre Knoepfe direkt.</summary>
    internal Hauptmenue Hauptmenue { get; } = new();
    internal Pausemenue Pausemenue { get; } = new();
    internal Optionsfenster Optionen { get; } = new();
    internal Speicherfenster Speicherfenster { get; } = new();
    internal Neuesspielfenster NeuesSpiel { get; } = new(); // T-128
    internal Schwebetexte Schwebetexte { get; } = new();
    internal Personalakte Personalakte { get; } = new();
    internal Pleitefenster Pleitefenster { get; } = new();
    internal Verwaltung Verwaltung => _verwaltung;
    internal Forschungsfenster Forschung => _forschung;
    internal Kartenansicht Karte => _karte;
    internal Kontextmenue Kontextmenue { get; } = new();
    internal Turmuebersicht Turm { get; } = new();

    /// <summary>Klapp-Übersicht rechts: Bau, Forschung, Personal (T-44).</summary>
    public Seitenuebersicht Seite { get; } = new();

    /// <summary>Symbolleiste am rechten Rand (Norman 22.12.2026).</summary>
    public Seitenleiste Seitenleiste { get; private set; } = null!;
    internal Tippkarte Tipp { get; } = new();
    private bool _turmGewuenscht;
    internal bool MaterialKnopfSichtbar => _werkzeuge.BauenSichtbar;
    internal bool TestlastSichtbar => _werkzeuge.TestlastSichtbar;

    public event Action<Werkzeug>? WerkzeugGewaehlt { add => _werkzeuge.WerkzeugGewaehlt += value; remove => _werkzeuge.WerkzeugGewaehlt -= value; }
    public event Action<string>? MaterialGewaehlt { add => _werkzeuge.MaterialGewaehlt += value; remove => _werkzeuge.MaterialGewaehlt -= value; }
    public event Action<double>? LastGewaehlt { add => _werkzeuge.LastGewaehlt += value; remove => _werkzeuge.LastGewaehlt -= value; }
    public event Action<int>? TiefeGewaehlt { add => _werkzeuge.TiefeGewaehlt += value; remove => _werkzeuge.TiefeGewaehlt -= value; }
    public event Action? AnsichtenGedrueckt { add => _kopf.AnsichtenGedrueckt += value; remove => _kopf.AnsichtenGedrueckt -= value; }
    public event Action<bool>? VerformungUmgeschaltet { add { _kopf.VerformungUmgeschaltet += value; _legende.VerformungUmgeschaltet += value; } remove { _kopf.VerformungUmgeschaltet -= value; _legende.VerformungUmgeschaltet -= value; } }
    public event Action<int>? BeispielGewaehlt { add => _kopf.BeispielGewaehlt += value; remove => _kopf.BeispielGewaehlt -= value; }
    public event Action<int>? TempoGewaehlt { add => _uhr.TempoGewaehlt += value; remove => _uhr.TempoGewaehlt -= value; }
    public event Action<bool>? BodenUmgeschaltet { add => _uhr.BodenUmgeschaltet += value; remove => _uhr.BodenUmgeschaltet -= value; }
    public event Action? TruemmerRaeumenGedrueckt { add => _uhr.TruemmerRaeumenGedrueckt += value; remove => _uhr.TruemmerRaeumenGedrueckt -= value; }
    public event Action? DachRaeumenGedrueckt { add => _uhr.DachRaeumenGedrueckt += value; remove => _uhr.DachRaeumenGedrueckt -= value; }
    public void ZeigeSchnee(double cm, double kosten, double warnCm) => _uhr.ZeigeSchnee(cm, kosten, warnCm);
    public void ZeigeTruemmer(bool sichtbar) => _uhr.ZeigeTruemmer(sichtbar);
    internal Button DachKnopf => _uhr.DachKnopf;
    /// <summary>„Zur Stelle“ aus der Warnkarte oder aus den Problemen der Verwaltung (Meter).</summary>
    public event Action<double, double>? ZurStelle
    {
        add
        {
            _warnung.ZurStelle += value;
            _verwaltung.ZurStelle += value;
        }
        remove
        {
            _warnung.ZurStelle -= value;
            _verwaltung.ZurStelle -= value;
        }
    }
    public event Action? AbreissenGedrueckt { add => _info.AbreissenGedrueckt += value; remove => _info.AbreissenGedrueckt -= value; }
    public event Action<int>? BauAbbrechen { add => _baustellen.Abbrechen += value; remove => _baustellen.Abbrechen -= value; }
    public event Action<Vector2>? EinbauenGedrueckt { add => _info.EinbauenGedrueckt += value; remove => _info.EinbauenGedrueckt -= value; }
    public event Action? ReparierenGedrueckt { add => _info.ReparierenGedrueckt += value; remove => _info.ReparierenGedrueckt -= value; }
    public event Action? VersorgungGedrueckt { add => _uhr.VersorgungGedrueckt += value; remove => _uhr.VersorgungGedrueckt -= value; }
    public void ZeigeVersorgung(Uprise.Core.Versorgung.Netzbilanz strom, Uprise.Core.Versorgung.Netzbilanz wasser) => _uhr.ZeigeVersorgung(strom, wasser);
    internal string VersorgungText => _uhr.VersorgungText;
    public event Action? GeldGedrueckt { add => _uhr.GeldGedrueckt += value; remove => _uhr.GeldGedrueckt -= value; }
    public event Action? WarnungenGedrueckt { add => _uhr.WarnungenGedrueckt += value; remove => _uhr.WarnungenGedrueckt -= value; }

    public event Action? WarnungenAlleAus { add => _uhr.WarnungenAlleAus += value; remove => _uhr.WarnungenAlleAus -= value; }

    /// <summary>Liste unter dem Warnsymbol (T-45).</summary>
    public Warnanzeige Warnungen { get; } = new();

    public void ZeigeWarnzahl(int anzahl)
    {
        if (anzahl > _warnzahl) WarnzahlGestiegen?.Invoke();
        _warnzahl = anzahl;
        _uhr.ZeigeWarnzahl(anzahl);
    }

    private int _warnzahl;

    /// <summary>Eine Warnung mehr als vorher (für den Ton, Norman 22.12.2026).</summary>
    public event Action? WarnzahlGestiegen;

    /// <summary>Eine rote Meldung (für den Ton).</summary>
    public event Action? FehlerGemeldet;
    internal Vector2 WarnKnopfMitte => _uhr.WarnKnopfMitte;
    internal string WarnKnopfText => _uhr.WarnKnopfText;
    internal string KopfTitel => _kopf.Titel;
    internal float KopfBreite => _kopf.GetCombinedMinimumSize().X;
    public event Action<double>? KreditGewuenscht { add => _verwaltung.KreditGewuenscht += value; remove => _verwaltung.KreditGewuenscht -= value; }
    public event Action? HaltestelleGewuenscht { add => _karte.HaltestelleGewuenscht += value; remove => _karte.HaltestelleGewuenscht -= value; }
    public event Action<double, double>? AusflugGewuenscht { add => _karte.AusflugGewuenscht += value; remove => _karte.AusflugGewuenscht -= value; }
    public event Action<Uprise.Core.Umgebung.Ort>? AnbindungGewuenscht { add => _karte.AnbindungGewuenscht += value; remove => _karte.AnbindungGewuenscht -= value; }
    public event Action? NachbarlandGewuenscht { add => _karte.NachbarlandGewuenscht += value; remove => _karte.NachbarlandGewuenscht -= value; }
    public event Action? StellplaetzeGewuenscht { add => _karte.StellplaetzeGewuenscht += value; remove => _karte.StellplaetzeGewuenscht -= value; }
    public event Action? KarteGedrueckt { add => _werkzeuge.KarteGedrueckt += value; remove => _werkzeuge.KarteGedrueckt -= value; }
    public event Action? VerwaltungGedrueckt { add => _werkzeuge.VerwaltungGedrueckt += value; remove => _werkzeuge.VerwaltungGedrueckt -= value; }
    public event Action? ForschungGedrueckt { add => _werkzeuge.ForschungGedrueckt += value; remove => _werkzeuge.ForschungGedrueckt -= value; }
    internal Werkzeugleiste Leiste => _werkzeuge;
    /// <summary>Klick auf einen Namen (Verwaltung oder Übersicht): Personalakte öffnen (T-77).</summary>
    public event Action<int>? AkteGewuenscht
    {
        add { _verwaltung.Personal.AkteGewuenscht += value; Seite.AkteGewuenscht += value; _info.Personal.AkteGewuenscht += value; }
        remove { _verwaltung.Personal.AkteGewuenscht -= value; Seite.AkteGewuenscht -= value; _info.Personal.AkteGewuenscht -= value; }
    }

    /// <summary>Plus im Reiter „Personal“ eines Serviceraums (T-192): Bewerber dieser Rolle zeigen.</summary>
    public event Action<string>? RolleEinstellenGewuenscht { add => _info.Personal.EinstellenGewuenscht += value; remove => _info.Personal.EinstellenGewuenscht -= value; }

    public event Action<int>? EinstellenGewuenscht { add => _verwaltung.Personal.EinstellenGewuenscht += value; remove => _verwaltung.Personal.EinstellenGewuenscht -= value; }
    public event Action<int>? EntlassenGewuenscht { add => _verwaltung.Personal.EntlassenGewuenscht += value; remove => _verwaltung.Personal.EntlassenGewuenscht -= value; }
    public event Action<string, double>? PreisGewuenscht { add => _verwaltung.Preise.PreisGewuenscht += value; remove => _verwaltung.Preise.PreisGewuenscht -= value; }
    public event Action<int>? AbfuhrGewuenscht { add => _verwaltung.Dienstleister.AbfuhrGewuenscht += value; remove => _verwaltung.Dienstleister.AbfuhrGewuenscht -= value; }
    public event Action<bool>? ReinigungsfirmaGewuenscht { add => _verwaltung.Dienstleister.ReinigungsfirmaGewuenscht += value; remove => _verwaltung.Dienstleister.ReinigungsfirmaGewuenscht -= value; }
    public event Action<int>? TruppsGewuenscht { add => _verwaltung.Dienstleister.TruppsGewuenscht += value; remove => _verwaltung.Dienstleister.TruppsGewuenscht -= value; }
    public event Action<string, bool>? ForschungGewuenscht { add => _forschung.Gewuenscht += value; remove => _forschung.Gewuenscht -= value; }
    public event Action<string, int>? ForschungVerschieben { add => _forschung.Verschieben += value; remove => _forschung.Verschieben -= value; }
    public event Action<int, int>? BauVerschieben { add => _baustellen.Verschieben += value; remove => _baustellen.Verschieben -= value; }

    /// <summary>Bausteine einhaengen; die Reihenfolge bestimmt, was oben liegt.</summary>
    public void Aufbauen(Materialkatalog katalog)
    {
        AddChild(_karte); // ganz unten: Statusleiste, Meldungen und Fenster bleiben darueber sichtbar
        AddChild(Turm);
        AddChild(_kopf);
        _uhr.InKopfleiste();
        _kopf.Mitte.AddChild(_uhr); // T-69: Statusleiste oben in der Kopfleiste
        AddChild(_uhr.Warnknopf); // T-67: rundes Warnsymbol, eigenes Element
        AddChild(Infos.Knopf); // T-94: ℹ daneben
        AddChild(Erfolge.Knopf); // Norman 25.12.2026: ★ Erfolge links neben dem ⚠
        AddChild(_pause);
        AddChild(_warnung);
        AddChild(_rueckfrage);
        AddChild(_fundfenster);
        // Oben links stapeln sich Tipp, „Raum einrichten“ und Statik-Legende untereinander, statt sich zu verdecken (T-23).
        var linksOben = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        linksOben.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
        linksOben.OffsetLeft = 12;
        linksOben.OffsetTop = 56;
        linksOben.AddThemeConstantOverride("separation", 8);
        _werkzeuge.Aufbauen(katalog);
        AddChild(_werkzeuge);
        AddChild(linksOben); // unter den Infofenstern, damit diese anklickbar bleiben, wenn sie darueber liegen
        AddChild(_info);
        AddChild(_angeheftet);
        _info.AnheftenGedrueckt += Anheften;
        AddChild(_meldung);
        _meldung.Ueber = _werkzeuge;
        AddChild(_hinweis);
        AddChild(Kurzinfo);
        _baustellen.Einbetten();
        Seite.BaulisteEinsetzen(_baustellen); // T-68: Bauliste steht unter „Wird gebaut“
        // T-147 (Norman 12.12.2026): Forschung genauso per Ziehen umsortieren wie die Bauliste.
        _seitenForschung.Welt = () => Seite.Welt;
        _seitenForschung.Verschieben += (id, platz) => _forschung.VerschiebenAusloesen(id, platz);
        Seite.ForschungEinsetzen(_seitenForschung);
        AddChild(Seite);
        // Norman 22.12.2026: Statt der Lasche (T-66) steht rechts eine Symbolleiste: Rubriken der Übersicht, darunter das Baumenü.
        Seitenleiste = new Seitenleiste(Seite, _werkzeuge.Gruppenspalte, _werkzeuge.Ebenenspalte);
        AddChild(Seitenleiste);
        AddChild(_werkzeuge.Klappe);
        Turm.PlatzGeaendert += RechtsOrdnen;
        RechtsOrdnen();
        // Klappe und Übersicht stehen am selben Platz links neben der Leiste: immer nur eins offen.
        _werkzeuge.GruppeGeoeffnet += () => { if (_werkzeuge.Rechts && Seite.Ausgeklappt) Seite.Ausklappen(false); };
        Seite.RubrikGeoeffnet += () => { if (_werkzeuge.Rechts) _werkzeuge.BaumenueZu(); };
        AddChild(_zoomHinweis);
        AddChild(Schwebetexte); // unter allen Fenstern (T-74)
        AddChild(Warnungen); // T-83: Listen unter ⚠ und ℹ
        AddChild(Infos);
        AddChild(Erfolge);
        Infos.Geoeffnet += () => { Warnungen.Visible = false; Erfolge.Visible = false; };
        Erfolge.Geoeffnet += () => { Warnungen.Visible = false; Infos.Visible = false; };
        linksOben.AddChild(Tipp);
        linksOben.AddChild(_raumfenster);
        linksOben.AddChild(_legende);
        linksOben.AddChild(Versorgungslegende);
        AddChild(Kontextmenue);
        AddChild(_verwaltung);
        AddChild(_forschung);
        AddChild(Personalakte); // über Verwaltung und Übersicht (T-77)
        AddChild(Pausemenue);
        AddChild(Pleitefenster);
        AddChild(Hauptmenue);
        AddChild(NeuesSpiel);
        AddChild(Optionen); // über beiden Menüs (T-65)
        AddChild(Speicherfenster); // T-116
        Pausemenue.OptionenGedrueckt += OptionenZeigen;
        Hauptmenue.OptionenGedrueckt += OptionenZeigen;
        // Das Menü darunter scheint durch das Panel; solange die Optionen offen sind, steht es nicht da (T-65).
        Optionen.VisibilityChanged += () =>
        {
            if (!Optionen.Visible && _optionenVon is not null) _optionenVon.Visible = true;
        };
        Speicherfenster.VisibilityChanged += () =>
        {
            if (Speicherfenster.Visible) return;
            if (_speicherVon is not null) _speicherVon.Visible = true;
            _speicherVon = null;
        };
    }

    private Menue? _optionenVon;
    private Menue? _speicherVon;

    /// <summary>Spielstände zum Speichern oder Laden zeigen; das Menü darunter verschwindet solange (wie bei den Optionen).</summary>
    internal void SpeicherfensterVorbereiten()
    {
        _speicherVon = Pausemenue.Visible ? Pausemenue : Hauptmenue.Visible ? Hauptmenue : null;
        if (_speicherVon is not null) _speicherVon.Visible = false;
    }

    /// <summary>Nach erfolgreichem Laden: das Menü darunter nicht wieder zeigen.</summary>
    internal void SpeicherfensterSchliessen(bool menueWiederZeigen)
    {
        if (!menueWiederZeigen) _speicherVon = null;
        Speicherfenster.Visible = false;
    }

    /// <summary>Vor dem Öffnen den Vollbild-Schalter auf den echten Stand bringen (F11 schaltet auch ohne Fenster um).</summary>
    internal void OptionenZeigen()
    {
        _optionenVon = Pausemenue.Visible ? Pausemenue : Hauptmenue.Visible ? Hauptmenue : null;
        if (_optionenVon is not null) _optionenVon.Visible = false;
        Optionen.VollbildAnzeigen(DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen);
        Optionen.Visible = true;
    }

    /// <summary>Was nur im Sandkasten gebraucht wird (Beispiele, Boden zeigen), verschwindet im Motel.</summary>
    public void ZeigeSpielart(Spielart art, string hotelname = "")
    {
        _kopf.ZeigeSpielart(art, hotelname);
        if (art != Spielart.Motel) Warnungen.Visible = false;
        Infos.Erlaubt = art == Spielart.Motel;
        Erfolge.Erlaubt = art == Spielart.Motel;
        if (art != Spielart.Motel) Infos.AlleLoeschen();
        _uhr.ZeigeSpielart(art);
        _werkzeuge.ZeigeSpielart(art);
    }

    /// <summary>Erklärung der Leitungsfarben in der Versorgungsansicht (T-219).</summary>
    public Versorgungslegende Versorgungslegende { get; } = new();

    /// <summary>Karte (Ebene 2) zeigen oder zurueck zum Turm: Bauleiste, Infofenster und Raumfenster verschwinden solange.</summary>
    public void KarteZeigen(Spielwelt welt, bool an)
    {
        // Karte, Verwaltung, Forschung bleiben auf der Karte genau da stehen, wo man eben geklickt hat (T-216).
        if (an && !_karte.Visible) _ebenenOben = Seitenleiste.ObenFuerEbenen;
        _karte.Seitenrand = _werkzeuge.Rechts ? Seitenleiste.Breite : 0;
        if (an) _karte.Oeffnen(welt);
        else _karte.Schliessen();
        foreach (var c in new Control[] { _legende, _hinweis }) c.Visible = !an;
        Versorgungslegende.Verdecken(an);
        Seite.SetProcess(!an);
        Seite.Auffrischen();
        Seitenleiste.Visible = !an || _werkzeuge.Rechts;
        Seitenleiste.Auffrischen(); // sofort, nicht erst im nächsten Takt: sonst rutschen die Knöpfe unter der Maus weg
        _werkzeuge.NurEbenen(an);
        TurmSichtbar();
        RechtsOrdnen();
        if (an)
        {
            _info.Visible = false;
            _angeheftet.Visible = false;
            _raumfenster.Schliessen();
        }
        _werkzeuge.SetzeKarte(an);
    }

    /// <summary>Ist ein Menue offen? Dann gehen Maus und Tasten nicht an den Bau.</summary>
    /// <summary>Info am Mauszeiger (T-13).</summary>
    internal Kurzinfokarte Kurzinfo { get; } = new();

    /// <summary>Liegt der Mauszeiger auf einem offenen Fenster? Dann gehoert das Mausrad dem Fenster, nicht dem Spielfeld (T-91).</summary>
    public bool MausAufFenster(Vector2 p) =>
        MenueOffen
        || new Control[] { _verwaltung, _forschung, _karte, Personalakte, _info, _angeheftet, _raumfenster, Seite }
            .Any(c => c.IsVisibleInTree() && c.GetGlobalRect().HasPoint(p));

    public bool MenueOffen => Hauptmenue.Visible || Pausemenue.Visible || Pleitefenster.Visible || Optionen.Visible || Speicherfenster.Visible || NeuesSpiel.Visible;

    // ---------- Anzeigen ----------

    public void ZeigeUhr(string uhrzeit, int tempo)
    {
        _uhr.ZeigeUhr(uhrzeit, tempo);
        _pause.Zeigen(tempo == 0 && !MenueOffen);
    }

    internal bool PauseSichtbar => _pause.Visible;
    public void ZeigeGeld(double kontostand, double bilanz, bool vorschau, double? hochrechnung = null) =>
        _uhr.ZeigeGeld(kontostand, bilanz, vorschau, hochrechnung);
    internal Vector2 GeldMitte => _uhr.GeldMitte;
    internal int GedrueckteTempoKnoepfe => _uhr.GedrueckteTempoKnoepfe;
    public void ZeigeGaeste(double halbeSterne, int belegt, int zimmer, int gaeste = 0, int an = 0, int ab = 0) =>
        _uhr.ZeigeGaeste(halbeSterne, belegt, zimmer, gaeste, an, ab);

    public void RufZeigen(double ruf, double gaesteFaktor, double bereitschaftFaktor) => _uhr.RufZeigen(ruf, gaesteFaktor, bereitschaftFaktor);

    public void ProfilZeigen(string? text, string tipp, Color farbe) => _uhr.ProfilZeigen(text, tipp, farbe);
    internal string GaesteText => _uhr.GaesteText;
    internal string GeldText => _uhr.GeldText;
    internal IReadOnlyList<float> Grundlinien => _uhr.Grundlinien;
    /// <summary>Zoomstufe nur kurz am Mauszeiger (Norman 10.12.2026, T-70).</summary>
    public void ZeigeZoom(float faktor) => _zoomHinweis.Zeigen(T("Zoom {0:0} %", faktor * 100));
    public void ZeigeSumme(int anzahl, Kennzahlen summe, int haengend, Statikergebnis statik, int truemmer = 0) =>
        _kopf.ZeigeSumme(anzahl, summe, haengend, statik, truemmer);
    public void ZeigeLegende(bool statik, bool verformung, double ueberhoehung, Statikergebnis ergebnis, bool imWind, bool beiSturm) =>
        _legende.Zeigen(statik, verformung, ueberhoehung, ergebnis, imWind, beiSturm);

    internal Legende Statiklegende => _legende;
    public void ZeigeInfo(Bauteil? b, Materialkatalog katalog, bool haengt, TeilErgebnis? statik = null,
        string? versagen = null, string? gruendung = null, string? zustand = null) =>
        _info.Zeigen(b, katalog, haengt, statik, versagen, gruendung, zustand);

    public void ZeigeReparatur(double? euro) => _info.Reparatur(euro);
    public void ZeigeEinbauten(string? text) => _info.Einbauten(text);
    internal Vector2 EinbauenMitte => _info.EinbauenMitte;
    internal Vector2 ReparierenMitte => _info.ReparierenMitte;
    public void ZeigeRaum(string ueberblick, string bau, Bilanz? geld, Bilanz? zufrieden = null, string? versorgung = null,
        string? name = null, Uprise.Core.Belegschaft.Besetzung? personal = null, Uprise.Core.Belegschaft.Personalregeln? regeln = null) =>
        _info.ZeigeRaum(ueberblick, bau, geld, zufrieden, versorgung, name, personal, regeln);
    internal Infofenster Info => _info;
    public void ZeigeBaustellen(Baufirma firma, Spielart art) => _baustellen.Zeigen(firma, art);

    /// <summary>Turmuebersicht (nur im Motel, nicht auf der Karte); das Infofenster rueckt dann nach links.</summary>
    public void ZeigeTurm(Bauwerk bw, Raumplan plan, IReadOnlySet<int> gewarnt, bool motel)
    {
        _turmGewuenscht = motel;
        TurmSichtbar();
        if (Turm.Visible) Turm.Zeigen(bw, plan, gewarnt);
    }

    /// <summary>Oberkante der Seitenleiste auf der Karte: die Ebenen-Knöpfe bleiben dort, wo sie im Turm stehen.</summary>
    private float _ebenenOben = Seitenleiste.Oben;

    private void TurmSichtbar() => Turm.Visible = _turmGewuenscht && !_karte.Visible;

    /// <summary>
    /// Rechts oben die Turmübersicht, darunter die Seitenleiste. Ist die Übersicht groß, steht sie links neben der Leiste; Baumenü
    /// und Übersicht klappen dann links davon auf, damit sich nichts verdeckt (Paket Minikarte Teil A, 26.12.2026).
    /// </summary>
    private void RechtsOrdnen()
    {
        bool gross = Turm.Visible && Turm.Groesse == Uprise.Core.Oberflaeche.Uebersichtsgroesse.Gross;
        float oben = Turm.Visible && !gross ? Turmuebersicht.Oben + Turm.Size.Y + Turmuebersicht.Abstand : Seitenleiste.Oben;
        float rand = gross ? Turm.Size.X + Turmuebersicht.Abstand : 0;
        Seitenleiste.OffsetTop = Seitenleiste.OffsetBottom = _karte.Visible ? _ebenenOben : oben;
        Seite.Platz(oben, rand);
        _werkzeuge.KlappeOben = oben;
        _werkzeuge.KlappeRand = rand;
        // Warnung links neben der Übersicht; ist sie groß, darunter (links steht die Baumenü-Klappe).
        if (gross) _warnung.Platz(Turm.GetRect().End.Y + Turmuebersicht.Abstand, Seitenleiste.Breite + 2 * Turmuebersicht.Abstand);
        else _warnung.Platz(Turmuebersicht.Oben, (Turm.Visible ? Turm.Size.X : Seitenleiste.Breite) + 2 * Turmuebersicht.Abstand);
    }

    /// <summary>Kopie des Infofensters bleibt, wo es steht (UI-Konzept 5); das Infofenster selbst rueckt daneben.</summary>
    private void Anheften()
    {
        _angeheftet.Uebernehmen(_info);
        _info.Daneben(_angeheftet.GetGlobalRect());
    }

    /// <summary>Infofenster schraeg ueber dem gewaehlten Ding oeffnen (Bildschirmpixel), neben einem angehefteten (T-05).</summary>
    public void InfoPlatzieren(Rect2 ziel) =>
        _info.Platzieren(ziel, _angeheftet.Visible ? _angeheftet.GetGlobalRect() : null);

    public event Action? InfoSchliessenGedrueckt { add => _info.SchliessenGedrueckt += value; remove => _info.SchliessenGedrueckt -= value; }

    internal Infofenster Angeheftet => _angeheftet;

    public event Action<double, double>? TurmSprung { add => Turm.Springen += value; remove => Turm.Springen -= value; }
    internal Baustellenliste Baustellen => _baustellen;
    public void Meldung(string text, bool fehler = false)
    {
        _meldung.Zeigen(text, fehler);
        if (fehler) FehlerGemeldet?.Invoke();
    }
    public void CursorHinweis(string? text, Vector2 position, bool ok) => _hinweis.Zeigen(text, position, ok);
    public void Warnung(Meldung m, bool gebremst) => _warnung.Zeigen(m, gebremst);
    public void Rueckfrage(string text, Action ja, string? titel = null, string? jaText = null) =>
        _rueckfrage.Fragen(text, ja, titel, jaText);
    public void RaumAnbieten(Raumplan plan, IReadOnlyList<Raumangebot> angebote, Action<Raumangebot> gewaehlt, Action abgebrochen,
        bool mitStelle = true, string material = "Holz", Action<Stuetzenplan>? stuetzenGeaendert = null, string? versorgung = null) =>
        _raumfenster.Anbieten(plan, angebote, gewaehlt, abgebrochen, mitStelle, material, stuetzenGeaendert, versorgung);

    /// <summary>Offenes Raumfenster schliessen (Esc); true, wenn eines offen war.</summary>
    public bool RaumfensterSchliessen()
    {
        bool offen = _raumfenster.Visible;
        _raumfenster.Schliessen();
        return offen;
    }

    internal Raumfenster Raumfenster => _raumfenster;

    // ---------- Knoepfe ohne Signal setzen (Tasten und Kern sind die Quelle) ----------

    /// <param name="normal">Normale Ansicht: Turmübersicht in gewöhnlichen Farben, Kopf „Turm“.</param>
    public void SetzeAnsicht(string name, bool normal)
    {
        _kopf.SetzeAnsicht(name);
        Turm.AnsichtSetzen(normal ? null : name);
        Turm.Bild.Auffrischen();
    }
    internal Vector2 AnsichtKnopfUnten => _kopf.AnsichtKnopfUnten;
    public void SetzeVerformung(bool an) => _kopf.SetzeVerformung(an);
    public void SetzeBoden(bool an) => _uhr.SetzeBoden(an);
    public void WaehleWerkzeug(Werkzeug wz) => _werkzeuge.WaehleWerkzeug(wz);
    public void WaehleMaterial(string id) => _werkzeuge.WaehleMaterial(id);
    public void WaehleLast(double tonnen) => _werkzeuge.WaehleLast(tonnen);
    public void WaehleTiefe(int tiefe) => _werkzeuge.WaehleTiefe(tiefe);
    public void MaterialienFuer(BauteilArt? art, Materialkatalog katalog, bool testlast = false, Func<string, string?>? gesperrt = null) =>
        _werkzeuge.MaterialienFuer(art, katalog, testlast, gesperrt);

    // ---------- Fuer die Eingabeprobe ----------

    internal Vector2 KnopfMitte(Werkzeug wz) => _werkzeuge.KnopfMitte(wz);
    internal Vector2 KnopfMitte(string materialId) => _werkzeuge.KnopfMitte(materialId);
    internal bool MaterialGesperrt(string materialId) => _werkzeuge.MaterialGesperrt(materialId);
    internal Vector2 LastKnopfMitte(double tonnen) => _werkzeuge.LastKnopfMitte(tonnen);
    internal Vector2 TiefeKnopfMitte(int tiefe) => _werkzeuge.TiefeKnopfMitte(tiefe);
    internal Vector2 StatikKnopfMitte => _kopf.StatikKnopfMitte;
    internal Vector2 TempoKnopfMitte(int tempo) => _uhr.TempoKnopfMitte(tempo);
    internal bool RueckfrageOffen => _rueckfrage.Visible;

    /// <summary>Fund beim Graben (Teil D): Fenster mit „Ausstellen“ / „Verkaufen“.</summary>
    /// <summary>Optionen (Norman 22.12.2026): Bauleiste rechts am Rand oder unten.</summary>
    public void LeisteSetzen(bool rechts)
    {
        _werkzeuge.LeisteSetzen(rechts);
        Seitenleiste.Baugruppen(rechts);
    }

    public void FundZeigen(Uprise.Core.Welt.Fundbuero buero) => _fundfenster.Zeigen(buero);

    /// <summary>Bild zu einer Fundart (setzt die Hauptszene aus dem Grafiksatz).</summary>
    public Func<string, Bildausschnitt?> Fundbild { set { _fundfenster.Bild = value; _info.Ausstellung.Bild = value; _verwaltung.Inventar.Bild = value; } }

    /// <summary>Plätze für Funde im Infofenster (Vitrine, Ausstellungsraum).</summary>
    public void ZeigeAusstellung(Uprise.Core.Welt.Fundbuero? buero, Uprise.Core.Welt.Raum? raum) => _info.ZeigeAusstellung(buero, raum);
    internal Fundfenster Fundfenster => _fundfenster;
    internal string WarnungText => _warnung.Text;
    internal string MeldungText => _meldung.Text;
    internal void RueckfrageBeantworten(bool ja) => _rueckfrage.Beantworten(ja);
}
