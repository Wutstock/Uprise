using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Hauptleiste unten (UI-Konzept 2 B, 3): oben die Gruppen des Baumenues (Räume, Tragwerk, Wege, Werkzeuge) und rechts die
/// Knoepfe fuer die anderen Ebenen (Karte, Verwaltung, Forschung); darunter die Eintraege der gewaehlten Gruppe mit Material,
/// Fundamenttiefe bzw. Testlast; ganz unten die Tastenhilfe. Im Sandkasten nur Tragwerk und Werkzeuge, ohne Ebenen-Knoepfe.
/// </summary>
public partial class Werkzeugleiste : PanelContainer
{
    /// <summary>Gewichte der Testlast in Tonnen (Bauplan 0.2, Abschnitt 2).</summary>
    public static readonly double[] Lastgewichte = { 0.5, 1, 5 };

    private static readonly (Werkzeug Wz, string Name, string Tipp)[] Werkzeuge =
    {
        (Werkzeug.Auswahl, T("Auswahl"), T("Bauteil anklicken und ansehen")),
        (Werkzeug.Raum, T("Raum"), T("Rahmen auf einem Stockwerk ziehen, dann die Raumart wählen. Oben braucht ein Raum eine Decke darunter.")),
        (Werkzeug.Stuetze, T("Stütze"), T("Senkrecht. Steht auf dem Boden oder auf einem Träger bzw. einer Decke. Rastet auf 25 cm ein.")),
        (Werkzeug.Traeger, T("Träger"), T("Träger = Balken (schmal). Trägt Last und leitet sie zu den Stützen.\nLiegt auf mindestens zwei Stützen oder Wänden. Rastet auf 25 cm ein.")),
        (Werkzeug.Decke, T("Decke/Boden"), T("Decke/Boden = die Fläche, auf der man steht, über die ganze Gebäudetiefe (6 m).\n0,5 m dick, mit Zwischenboden für die Grundversorgung (Leitungen ab Stufe 0.5).\nLiegt auf Trägern, Stützen oder Wänden; Räume brauchen später eine Decke darunter.\nSpringt bevorzugt auf die Stockwerkslinien; die Oberkante ist der Fußboden.")),
        (Werkzeug.Wand, T("Wand"), T("Senkrecht, trennt Räume und kann tragen. Rastet auf 1 m ein.")),
        (Werkzeug.Fundament, T("Fundament"), T("Liegt im Boden und verteilt das Gewicht auf mehr Fläche. Auf der Bodenlinie ziehen:\nBreite = gezogene Länge, Tiefe 1, 2 oder 3 m (rechts wählen). Ein tieferes Fundament reicht in eine bessere Bodenschicht.\nAus Mauerwerk (Stein) oder Stahlbeton.")),
        (Werkzeug.Testlast, T("Testlast"), T("Sandsäcke zum Ausprobieren: auf einen Träger, eine Decke oder einen Stützenkopf klicken.\nAuf vorhandene Sandsäcke klicken = wieder wegnehmen.")),
        (Werkzeug.Bohrung, T("Probebohrung"), T("Auf den Boden klicken: zeigt die Bodenschichten an dieser Stelle bis 10 m Tiefe.\nIm Motel kostet sie 150 €, im Sandkasten nichts. Wo schon gebohrt wurde, kostet es nichts.")),
        (Werkzeug.Abriss, T("Abriss"), T("Bauteil anklicken und abreißen. Was dann nicht mehr aufliegt, stürzt mit ein (das Spiel fragt vorher).\nAuf Trümmer klicken = wegräumen.")),
        (Werkzeug.Treppe, T("Treppe"), T("Rahmen ziehen und eine Treppe bauen. Ab dem 1. Stock braucht jedes Stockwerk eine Treppe nach unten.")),
    };

    private static readonly (Baugruppe Gruppe, string Name, string Tipp)[] Gruppen =
    {
        (Baugruppe.Raeume, T("Räume"), T("Zimmer, Rezeption, Bad und mehr: Rahmen ziehen, dann die Raumart wählen")),
        (Baugruppe.Tragwerk, T("Tragwerk"), T("Stützen, Träger, Decken, Wände und Fundamente einzeln bauen")),
        (Baugruppe.Wege, T("Wege"), T("Treppen (Aufzüge kommen später)")),
        (Baugruppe.Werkzeuge, T("Werkzeuge"), T("Auswählen, Probebohrung, Abriss")),
    };

    /// <summary>Zu welcher Gruppe ein Werkzeug gehoert.</summary>
    public static Baugruppe GruppeVon(Werkzeug wz) => wz switch
    {
        Werkzeug.Raum => Baugruppe.Raeume,
        Werkzeug.Treppe => Baugruppe.Wege,
        Werkzeug.Stuetze or Werkzeug.Traeger or Werkzeug.Decke or Werkzeug.Wand or Werkzeug.Fundament => Baugruppe.Tragwerk,
        _ => Baugruppe.Werkzeuge,
    };

    private readonly Dictionary<Baugruppe, Button> _gruppenKnoepfe = new();
    private readonly Dictionary<Baugruppe, Werkzeug> _zuletzt = new();
    private readonly HBoxContainer _kopf = Zeile(6);
    private readonly HBoxContainer _ebenen = Zeile(6);
    private readonly List<Control> _materialTeile = new();
    private readonly List<Control> _tiefeTeile = new();
    private Label? _hilfe;
    private Button _karte = null!;
    private Baugruppe _gruppe = Baugruppe.Tragwerk;
    private bool _motel;
    private bool _nurEbenen;

    public event Action? KarteGedrueckt;
    public event Action? VerwaltungGedrueckt;
    public event Action? ForschungGedrueckt;

    private readonly Dictionary<Werkzeug, Button> _werkzeugKnoepfe = new();
    private readonly Dictionary<string, Button> _materialKnoepfe = new();
    private readonly Dictionary<double, Button> _lastKnoepfe = new();
    private readonly Dictionary<int, Button> _tiefeKnoepfe = new();
    private readonly HBoxContainer _zeile = Zeile(6);

    public event Action<Werkzeug>? WerkzeugGewaehlt;
    public event Action<string>? MaterialGewaehlt;
    public event Action<double>? LastGewaehlt;
    public event Action<int>? TiefeGewaehlt;

    public Werkzeugleiste()
    {
        Gestalten(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        GrowVertical = GrowDirection.Begin;
    }

    /// <summary>Knoepfe anlegen; die Materialien kommen aus dem Katalog.</summary>
    public void Aufbauen(Materialkatalog katalog)
    {
        var spalte = new VBoxContainer();
        AddChild(spalte);
        spalte.AddChild(_kopf);
        spalte.AddChild(_zeile);
        var gruppen = new ButtonGroup();
        foreach (var (g, name, tipp) in Gruppen)
        {
            _gruppenKnoepfe[g] = Gruppenknopf(name, tipp, gruppen, () => GruppeGewaehlt(g));
            _gruppenKnoepfe[g].AddThemeFontSizeOverride("font_size", 17);
            _kopf.AddChild(_gruppenKnoepfe[g]);
        }
        _kopf.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _kopf.AddChild(_ebenen);
        _karte = Knopf(T("Karte"), "", () => KarteGedrueckt?.Invoke());
        _ebenen.AddChild(_karte);
        _ebenen.AddChild(Knopf(T("Verwaltung"), T("Finanzen, Berichte, Preise, Personal, Dienstleister (Taste O)"), () => VerwaltungGedrueckt?.Invoke()));
        _ebenen.AddChild(Knopf(T("Forschung"), T("Forschungsliste (Taste R)"), () => ForschungGedrueckt?.Invoke()));
        SetzeKarte(false);
        var werkzeugGruppe = new ButtonGroup();
        foreach (var (wz, name, tipp) in Werkzeuge)
        {
            _werkzeugKnoepfe[wz] = Gruppenknopf(name, tipp, werkzeugGruppe, () => WerkzeugGewaehlt?.Invoke(wz));
            _zeile.AddChild(_werkzeugKnoepfe[wz]);
        }
        MaterialReihe(katalog);
        LastReihe();
        TiefeReihe();
        _hilfe = Hilfe();
        spalte.AddChild(_hilfe);
        Sichtbarkeit();
    }

    /// <summary>Gruppe oben angeklickt: ihr zuletzt benutztes Werkzeug waehlen (sonst das erste).</summary>
    private void GruppeGewaehlt(Baugruppe g)
    {
        var wz = _zuletzt.TryGetValue(g, out var z) ? z : Werkzeuge.Select(w => w.Wz).First(w => GruppeVon(w) == g && Erlaubt(w));
        WerkzeugGewaehlt?.Invoke(wz);
    }

    private bool Erlaubt(Werkzeug wz) => wz switch
    {
        Werkzeug.Raum or Werkzeug.Treppe => _motel,
        Werkzeug.Testlast => !_motel,
        _ => true,
    };

    private bool GruppeErlaubt(Baugruppe g) => g is not (Baugruppe.Raeume or Baugruppe.Wege) || _motel;

    private void Sichtbarkeit()
    {
        foreach (var (g, k) in _gruppenKnoepfe)
        {
            k.Visible = !_nurEbenen && GruppeErlaubt(g);
            if (g == _gruppe && !k.ButtonPressed) k.SetPressedNoSignal(true);
        }
        _zeile.Visible = !_nurEbenen;
        if (_hilfe is not null) _hilfe.Visible = !_nurEbenen;
        foreach (var (wz, k) in _werkzeugKnoepfe) k.Visible = GruppeVon(wz) == _gruppe && Erlaubt(wz);
        foreach (var c in _materialTeile) c.Visible = _gruppe != Baugruppe.Werkzeuge;
        foreach (var c in _tiefeTeile) c.Visible = _gruppe == Baugruppe.Tragwerk;
        foreach (var c in _lastTeile) c.Visible = _gruppe == Baugruppe.Werkzeuge && !_motel;
        _ebenen.Visible = _motel;
    }

    /// <summary>Auf der Karte: nur die Ebenen-Knoepfe (Turm, Verwaltung, Forschung), kein Baumenue.</summary>
    public void NurEbenen(bool an)
    {
        _nurEbenen = an;
        Sichtbarkeit();
    }

    internal bool BauenSichtbar => Visible && _zeile.Visible;

    internal Baugruppe Gruppe => _gruppe;

    internal bool GruppeSichtbar(Baugruppe g) => _gruppenKnoepfe[g].Visible;

    internal Vector2 GruppeMitte(Baugruppe g) => _gruppenKnoepfe[g].GetGlobalRect().GetCenter();

    internal bool WerkzeugSichtbar(Werkzeug wz) => _werkzeugKnoepfe[wz].Visible;

    internal Vector2 KarteMitte => _karte.GetGlobalRect().GetCenter();

    public void SetzeKarte(bool offen)
    {
        _karte.Text = offen ? T("Turm") : T("Karte");
        _karte.TooltipText = offen ? T("Zurück zur Seitenansicht (Taste M oder Esc)") : T("Draufsicht aufs Grundstück mit Bushaltestelle und Parkplatz (Taste M)");
    }

    internal Vector2 KnopfMitte(Werkzeug wz) => _werkzeugKnoepfe[wz].GetGlobalRect().GetCenter();
    internal Vector2 KnopfMitte(string materialId) => _materialKnoepfe[materialId].GetGlobalRect().GetCenter();
    internal bool MaterialGesperrt(string materialId) => _materialKnoepfe[materialId].Disabled;
    internal Vector2 LastKnopfMitte(double tonnen) => _lastKnoepfe[tonnen].GetGlobalRect().GetCenter();
    internal Vector2 TiefeKnopfMitte(int tiefe) => _tiefeKnoepfe[tiefe].GetGlobalRect().GetCenter();

    /// <summary>Raeume gibt es nur im Motel; Testlasten nur im Sandkasten.</summary>
    public void ZeigeSpielart(Uprise.Core.Welt.Spielart art)
    {
        _motel = art == Uprise.Core.Welt.Spielart.Motel;
        if (!GruppeErlaubt(_gruppe)) _gruppe = Baugruppe.Tragwerk;
        _zuletzt.Clear();
        Sichtbarkeit();
    }

    /// <summary>Alles, was zur Testlast-Reihe gehoert (Trenner, Titel, Knoepfe).</summary>
    private readonly List<Control> _lastTeile = new();

    /// <summary>Gibt es die Testlast in dieser Spielart (im Sandkasten unter „Werkzeuge“)?</summary>
    internal bool TestlastSichtbar => Erlaubt(Werkzeug.Testlast);

    /// <summary>Werkzeug gewaehlt (Knopf, Taste oder Rechtsklick-Menue): seine Gruppe kommt nach vorn.</summary>
    public void WaehleWerkzeug(Werkzeug wz)
    {
        _werkzeugKnoepfe[wz].SetPressedNoSignal(true);
        _gruppe = GruppeVon(wz);
        _zuletzt[_gruppe] = wz;
        Sichtbarkeit();
    }
    public void WaehleMaterial(string id) => _materialKnoepfe[id].SetPressedNoSignal(true);
    public void WaehleLast(double tonnen) => _lastKnoepfe[tonnen].SetPressedNoSignal(true);
    public void WaehleTiefe(int tiefe) => _tiefeKnoepfe[tiefe].SetPressedNoSignal(true);

    /// <summary>Graut Materialien aus, die es fuer die Bauteilart nicht gibt oder die noch nicht erforscht sind
    /// (<paramref name="gesperrt"/> liefert dann den Grund).</summary>
    public void MaterialienFuer(BauteilArt? art, Materialkatalog katalog, bool testlast, Func<string, string?>? gesperrt = null)
    {
        foreach (var m in katalog.Alle)
        {
            var k = _materialKnoepfe[m.Id];
            string? forschung = gesperrt?.Invoke(m.Id);
            bool erlaubt = !testlast && (art is null || m.Erlaubt(art.Value)) && forschung is null;
            k.Disabled = !erlaubt;
            k.TooltipText = erlaubt ? "" : forschung is not null && (art is null || m.Erlaubt(art.Value)) ? forschung : art == BauteilArt.Fundament
                ? T("Fundamente gibt es aus Mauerwerk (Stein) oder Stahlbeton.")
                : (m.Hinweis ?? T("Für dieses Bauteil nicht möglich."));
        }
    }

    private Control[] Abschnitt(string titel)
    {
        var trenner = new VSeparator();
        var label = new Label { Text = titel };
        _zeile.AddChild(trenner);
        _zeile.AddChild(label);
        return new Control[] { trenner, label };
    }

    private void MaterialReihe(Materialkatalog katalog)
    {
        _materialTeile.AddRange(Abschnitt(T("Material:")));
        var gruppe = new ButtonGroup();
        foreach (var m in katalog.Alle)
        {
            string id = m.Id;
            var k = Gruppenknopf(m.Name, "", gruppe, () => MaterialGewaehlt?.Invoke(id));
            k.AddThemeColorOverride("font_color", new Color(m.Farbe).Lightened(0.55f));
            k.AddThemeColorOverride("font_pressed_color", Colors.White);
            k.AddThemeColorOverride("font_disabled_color", new Color(1, 1, 1, 0.25f));
            _materialKnoepfe[id] = k;
            _materialTeile.Add(k);
            _zeile.AddChild(k);
        }
    }

    private void LastReihe()
    {
        _lastTeile.AddRange(Abschnitt(T("Testlast:")));
        var gruppe = new ButtonGroup();
        foreach (double t in Lastgewichte)
        {
            _lastKnoepfe[t] = Gruppenknopf(Mass.Tonnen(t), T("Sandsäcke mit {0}", Mass.Tonnen(t)), gruppe, () => LastGewaehlt?.Invoke(t));
            _zeile.AddChild(_lastKnoepfe[t]);
            _lastTeile.Add(_lastKnoepfe[t]);
        }
    }

    private void TiefeReihe()
    {
        _tiefeTeile.AddRange(Abschnitt(T("Tiefe:")));
        var gruppe = new ButtonGroup();
        for (int t = Bauwerk.MinFundamentTiefe; t <= Bauwerk.MaxFundamentTiefe; t++)
        {
            int tiefe = t;
            _tiefeKnoepfe[t] = Gruppenknopf($"{t} m", T("Fundament {0} m tief", t), gruppe, () => TiefeGewaehlt?.Invoke(tiefe));
            _zeile.AddChild(_tiefeKnoepfe[t]);
            _tiefeTeile.Add(_tiefeKnoepfe[t]);
        }
    }

    private static Label Hilfe()
    {
        var hilfe = new Label
        {
            Text = T("Linksklick ziehen = bauen (fängt an Enden und Kanten, gelbe Hilfslinien) · Mausrad = Zoom · mittlere Maustaste / WASD / Pfeile = Ansicht verschieben · Entf = löschen · Strg+Z / Strg+Y · Esc = abbrechen · T = Ansicht (halten = Liste) · V = Verformung · Q = Pause · 1 2 3 = Tempo · Leertaste = zur letzten Meldung · F11 = Vollbild"),
        };
        hilfe.ClipText = true; // lange Tastenhilfe schneidet ab, statt die Leiste breiter als den Bildschirm zu machen
        hilfe.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        hilfe.AddThemeColorOverride("font_color", new Color(1, 1, 1, 0.6f));
        hilfe.AddThemeFontSizeOverride("font_size", 13);
        return hilfe;
    }
}
