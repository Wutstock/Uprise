using Godot;
using Uprise.Core;

namespace Uprise.Darstellung;

public enum Werkzeug
{
    Auswahl,
    Stuetze,
    Traeger,
    Decke,
    Wand,
    Abriss,
}

/// <summary>Leisten, Infofenster und Meldungen. Meldet nur, was geklickt wurde; entscheidet nichts.</summary>
public partial class Oberflaeche : CanvasLayer
{
    private static readonly Color Panel = new(0.11f, 0.15f, 0.19f, 0.93f);
    private static readonly Color PanelRand = new("2a1d14");

    private readonly Dictionary<Werkzeug, Button> _werkzeugKnoepfe = new();
    private readonly Dictionary<string, Button> _materialKnoepfe = new();
    private Label _summe = null!;
    private Label _zoom = null!;
    private Label _meldung = null!;
    private Label _cursorHinweis = null!;
    private PanelContainer _infoFenster = null!;
    private Label _infoText = null!;
    private double _meldungRest;

    public event Action<Werkzeug>? WerkzeugGewaehlt;
    public event Action<string>? MaterialGewaehlt;
    public event Action? SpeichernGedrueckt;
    public event Action? LadenGedrueckt;
    public event Action? AbreissenGedrueckt;

    public void Aufbauen(Materialkatalog katalog)
    {
        // Obere Leiste: Titel, Summen, Zoom, Speichern/Laden.
        var oben = NeuesPanel();
        oben.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        AddChild(oben);
        var obenZeile = new HBoxContainer();
        obenZeile.AddThemeConstantOverride("separation", 24);
        oben.AddChild(obenZeile);
        obenZeile.AddChild(new Label { Text = "Uprise – Bau-Sandkasten (Stufe 0.1)" });
        _summe = new Label();
        obenZeile.AddChild(_summe);
        _zoom = new Label();
        obenZeile.AddChild(_zoom);
        obenZeile.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        obenZeile.AddChild(Knopf("Speichern", "Bau speichern (Strg+S)", () => SpeichernGedrueckt?.Invoke()));
        obenZeile.AddChild(Knopf("Laden", "Gespeicherten Bau laden", () => LadenGedrueckt?.Invoke()));

        // Untere Leiste: Werkzeuge und Material.
        var unten = NeuesPanel();
        unten.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        unten.GrowVertical = Control.GrowDirection.Begin;
        AddChild(unten);
        var untenSpalte = new VBoxContainer();
        unten.AddChild(untenSpalte);
        var untenZeile = new HBoxContainer();
        untenZeile.AddThemeConstantOverride("separation", 6);
        untenSpalte.AddChild(untenZeile);

        var werkzeugGruppe = new ButtonGroup();
        foreach (var (wz, name, tipp) in new[]
        {
            (Werkzeug.Auswahl, "Auswahl", "Bauteil anklicken und ansehen"),
            (Werkzeug.Stuetze, "Stütze", "Senkrecht. Steht auf dem Boden oder auf einem Träger bzw. einer Decke. Rastet auf 25 cm ein."),
            (Werkzeug.Traeger, "Träger", "Träger = Balken (schmal). Trägt Last und leitet sie zu den Stützen.\nLiegt auf mindestens zwei Stützen oder Wänden. Rastet auf 25 cm ein."),
            (Werkzeug.Decke, "Decke/Boden", "Decke/Boden = die Fläche, auf der man steht, über die ganze Gebäudetiefe (6 m).\n0,5 m dick, mit Zwischenboden für die Grundversorgung (Leitungen ab Stufe 0.5).\nLiegt auf Trägern, Stützen oder Wänden; Räume brauchen später eine Decke darunter.\nSpringt bevorzugt auf die Stockwerkslinien; die Oberkante ist der Fußboden."),
            (Werkzeug.Wand, "Wand", "Senkrecht, trennt Räume und kann tragen. Rastet auf 1 m ein."),
            (Werkzeug.Abriss, "Abriss", "Bauteil anklicken und abreißen"),
        })
        {
            var k = Knopf(name, tipp, () => WerkzeugGewaehlt?.Invoke(wz));
            k.ToggleMode = true;
            k.ButtonGroup = werkzeugGruppe;
            _werkzeugKnoepfe[wz] = k;
            untenZeile.AddChild(k);
        }

        untenZeile.AddChild(new VSeparator());
        untenZeile.AddChild(new Label { Text = "Material:" });
        var materialGruppe = new ButtonGroup();
        foreach (var m in katalog.Alle)
        {
            string id = m.Id;
            var k = Knopf(m.Name, "", () => MaterialGewaehlt?.Invoke(id));
            k.ToggleMode = true;
            k.ButtonGroup = materialGruppe;
            k.AddThemeColorOverride("font_color", new Color(m.Farbe).Lightened(0.55f));
            k.AddThemeColorOverride("font_pressed_color", Colors.White);
            k.AddThemeColorOverride("font_disabled_color", new Color(1, 1, 1, 0.25f));
            _materialKnoepfe[id] = k;
            untenZeile.AddChild(k);
        }

        var hilfe = new Label
        {
            Text = "Linksklick ziehen = bauen (fängt an Enden und Kanten, gelbe Hilfslinien) · Mausrad = Zoom · mittlere Maustaste / WASD / Pfeile = Ansicht verschieben · Entf = löschen · Strg+Z / Strg+Y · Esc = abbrechen",
        };
        hilfe.AddThemeColorOverride("font_color", new Color(1, 1, 1, 0.6f));
        hilfe.AddThemeFontSizeOverride("font_size", 13);
        untenSpalte.AddChild(hilfe);

        // Infofenster rechts.
        _infoFenster = NeuesPanel();
        _infoFenster.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _infoFenster.GrowHorizontal = Control.GrowDirection.Begin;
        _infoFenster.OffsetTop = 56;
        _infoFenster.OffsetRight = -12;
        _infoFenster.Visible = false;
        AddChild(_infoFenster);
        var infoSpalte = new VBoxContainer();
        _infoFenster.AddChild(infoSpalte);
        _infoText = new Label();
        infoSpalte.AddChild(_infoText);
        infoSpalte.AddChild(Knopf("Abreißen (Entf)", "Dieses Bauteil abreißen", () => AbreissenGedrueckt?.Invoke()));

        // Meldung links unten ueber der Leiste.
        _meldung = new Label { Visible = false };
        _meldung.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        _meldung.GrowVertical = Control.GrowDirection.Begin;
        _meldung.OffsetLeft = 12;
        _meldung.OffsetBottom = -86;
        _meldung.AddThemeColorOverride("font_outline_color", Colors.Black);
        _meldung.AddThemeConstantOverride("outline_size", 6);
        AddChild(_meldung);

        // Hinweis am Mauszeiger beim Aufziehen.
        _cursorHinweis = new Label { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _cursorHinweis.AddThemeColorOverride("font_outline_color", Colors.Black);
        _cursorHinweis.AddThemeConstantOverride("outline_size", 6);
        AddChild(_cursorHinweis);
    }

    /// <summary>Bildschirmmitte eines Knopfes (fuer die Eingabeprobe).</summary>
    internal Vector2 KnopfMitte(Werkzeug wz) => _werkzeugKnoepfe[wz].GetGlobalRect().GetCenter();

    internal Vector2 KnopfMitte(string materialId) => _materialKnoepfe[materialId].GetGlobalRect().GetCenter();

    internal bool MaterialGesperrt(string materialId) => _materialKnoepfe[materialId].Disabled;

    public void WaehleWerkzeug(Werkzeug wz) => _werkzeugKnoepfe[wz].SetPressedNoSignal(true);

    public void WaehleMaterial(string id) => _materialKnoepfe[id].SetPressedNoSignal(true);

    /// <summary>Graut Materialien aus, die es fuer die Bauteilart nicht gibt.</summary>
    public void MaterialienFuer(BauteilArt? art, Materialkatalog katalog)
    {
        foreach (var m in katalog.Alle)
        {
            var k = _materialKnoepfe[m.Id];
            bool erlaubt = art is null || m.Erlaubt(art.Value);
            k.Disabled = !erlaubt;
            k.TooltipText = erlaubt ? "" : (m.Hinweis ?? "Für dieses Bauteil nicht möglich.");
        }
    }

    public void ZeigeSumme(int anzahl, Kennzahlen summe, int haengend)
    {
        _summe.Text = $"{anzahl} Bauteile · {Mass.Euro(summe.PreisEuro)} · {Mass.Gewicht(summe.GewichtKg)}"
            + (haengend > 0 ? $" · {haengend} hängen in der Luft" : "");
        _summe.AddThemeColorOverride("font_color", haengend > 0 ? new Color("ff8a7a") : Colors.White);
    }

    public void ZeigeZoom(float faktor) => _zoom.Text = $"Zoom {faktor * 100:0} %";

    public void ZeigeInfo(Bauteil? b, Materialkatalog katalog, bool haengt)
    {
        _infoFenster.Visible = b is not null;
        if (b is null) return;
        var k = katalog.Berechne(b);
        _infoText.Text =
            $"{Bauteil.ArtName(b.Art)} Nr. {b.Id}\n" +
            $"Material: {katalog[b.MaterialId].Name}\n" +
            $"Länge: {Mass.Meter(b.LaengeMeter)}\n" +
            $"Von {b.Start} bis {b.Ende}\n" +
            $"Preis: {Mass.Euro(k.PreisEuro)}\n" +
            $"Gewicht: {Mass.Gewicht(k.GewichtKg)}\n" +
            $"Bauzeit: {Mass.Bauzeit(k.BauzeitStunden, k.AushaertenTage)}\n" +
            (haengt ? "Zustand: hängt in der Luft" : "Zustand: steht");
    }

    public void Meldung(string text, bool fehler = false)
    {
        _meldung.Text = text;
        _meldung.AddThemeColorOverride("font_color", fehler ? new Color("ff8a7a") : new Color("c8f0c0"));
        _meldung.Visible = true;
        _meldungRest = 4;
    }

    public void CursorHinweis(string? text, Vector2 position, bool ok)
    {
        _cursorHinweis.Visible = text is not null;
        if (text is null) return;
        _cursorHinweis.Text = text;
        _cursorHinweis.Position = position + new Vector2(18, 14);
        _cursorHinweis.AddThemeColorOverride("font_color", ok ? Colors.White : new Color("ff8a7a"));
    }

    public override void _Process(double delta)
    {
        if (_meldungRest <= 0) return;
        _meldungRest -= delta;
        if (_meldungRest <= 0) _meldung.Visible = false;
    }

    private static PanelContainer NeuesPanel()
    {
        var panel = new PanelContainer();
        var stil = new StyleBoxFlat
        {
            BgColor = Panel,
            BorderColor = PanelRand,
            ContentMarginLeft = 10,
            ContentMarginRight = 10,
            ContentMarginTop = 6,
            ContentMarginBottom = 6,
        };
        stil.SetBorderWidthAll(2);
        panel.AddThemeStyleboxOverride("panel", stil);
        return panel;
    }

    private static Button Knopf(string text, string tipp, Action gedrueckt)
    {
        var k = new Button { Text = text, TooltipText = tipp, FocusMode = Control.FocusModeEnum.None };
        k.Pressed += gedrueckt;
        return k;
    }
}
