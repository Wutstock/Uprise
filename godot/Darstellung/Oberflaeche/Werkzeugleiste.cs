using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>Untere Leiste: Werkzeuge, Material, Testlast, Fundamenttiefe und Tastenhilfe (Bauplan 0.1 bis 0.3).</summary>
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
    };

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
        spalte.AddChild(_zeile);
        var werkzeugGruppe = new ButtonGroup();
        foreach (var (wz, name, tipp) in Werkzeuge)
        {
            _werkzeugKnoepfe[wz] = Gruppenknopf(name, tipp, werkzeugGruppe, () => WerkzeugGewaehlt?.Invoke(wz));
            _zeile.AddChild(_werkzeugKnoepfe[wz]);
        }
        MaterialReihe(katalog);
        LastReihe();
        TiefeReihe();
        spalte.AddChild(Hilfe());
    }

    internal Vector2 KnopfMitte(Werkzeug wz) => _werkzeugKnoepfe[wz].GetGlobalRect().GetCenter();
    internal Vector2 KnopfMitte(string materialId) => _materialKnoepfe[materialId].GetGlobalRect().GetCenter();
    internal bool MaterialGesperrt(string materialId) => _materialKnoepfe[materialId].Disabled;
    internal Vector2 LastKnopfMitte(double tonnen) => _lastKnoepfe[tonnen].GetGlobalRect().GetCenter();
    internal Vector2 TiefeKnopfMitte(int tiefe) => _tiefeKnoepfe[tiefe].GetGlobalRect().GetCenter();

    /// <summary>Raeume gibt es nur im Motel; Testlasten nur im Sandkasten.</summary>
    public void ZeigeSpielart(Uprise.Core.Welt.Spielart art)
    {
        bool motel = art == Uprise.Core.Welt.Spielart.Motel;
        _werkzeugKnoepfe[Werkzeug.Raum].Visible = motel;
        _werkzeugKnoepfe[Werkzeug.Testlast].Visible = !motel;
        foreach (var c in _lastTeile) c.Visible = !motel;
    }

    /// <summary>Alles, was zur Testlast-Reihe gehoert (Trenner, Titel, Knoepfe).</summary>
    private readonly List<Control> _lastTeile = new();

    internal bool TestlastSichtbar => _werkzeugKnoepfe[Werkzeug.Testlast].Visible;

    public void WaehleWerkzeug(Werkzeug wz) => _werkzeugKnoepfe[wz].SetPressedNoSignal(true);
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
        Abschnitt(T("Material:"));
        var gruppe = new ButtonGroup();
        foreach (var m in katalog.Alle)
        {
            string id = m.Id;
            var k = Gruppenknopf(m.Name, "", gruppe, () => MaterialGewaehlt?.Invoke(id));
            k.AddThemeColorOverride("font_color", new Color(m.Farbe).Lightened(0.55f));
            k.AddThemeColorOverride("font_pressed_color", Colors.White);
            k.AddThemeColorOverride("font_disabled_color", new Color(1, 1, 1, 0.25f));
            _materialKnoepfe[id] = k;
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
        Abschnitt(T("Tiefe:"));
        var gruppe = new ButtonGroup();
        for (int t = Bauwerk.MinFundamentTiefe; t <= Bauwerk.MaxFundamentTiefe; t++)
        {
            int tiefe = t;
            _tiefeKnoepfe[t] = Gruppenknopf($"{t} m", T("Fundament {0} m tief", t), gruppe, () => TiefeGewaehlt?.Invoke(tiefe));
            _zeile.AddChild(_tiefeKnoepfe[t]);
        }
    }

    private static Label Hilfe()
    {
        var hilfe = new Label
        {
            Text = T("Linksklick ziehen = bauen (fängt an Enden und Kanten, gelbe Hilfslinien) · Mausrad = Zoom · mittlere Maustaste / WASD / Pfeile = Ansicht verschieben · Entf = löschen · Strg+Z / Strg+Y · Esc = abbrechen · T = Ansicht (halten = Liste) · V = Verformung · Q = Pause · 1 2 3 = Tempo · Leertaste = zur letzten Meldung"),
        };
        hilfe.AddThemeColorOverride("font_color", new Color(1, 1, 1, 0.6f));
        hilfe.AddThemeFontSizeOverride("font_size", 13);
        return hilfe;
    }
}
