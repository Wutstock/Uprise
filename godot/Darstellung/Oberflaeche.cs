using Godot;
using Uprise.Core;
using Uprise.Core.Statik;

namespace Uprise.Darstellung;

public enum Werkzeug
{
    Auswahl,
    Stuetze,
    Traeger,
    Decke,
    Wand,
    Testlast,
    Abriss,
}

/// <summary>Leisten, Infofenster und Meldungen. Meldet nur, was geklickt wurde; entscheidet nichts.</summary>
public partial class Oberflaeche : CanvasLayer
{
    private static readonly Color Panel = new(0.11f, 0.15f, 0.19f, 0.93f);
    private static readonly Color PanelRand = new("2a1d14");

    private readonly Dictionary<Werkzeug, Button> _werkzeugKnoepfe = new();
    private readonly Dictionary<string, Button> _materialKnoepfe = new();
    private readonly Dictionary<double, Button> _lastKnoepfe = new();
    private Button _statikKnopf = null!;
    private Button _verformungKnopf = null!;
    private OptionButton _beispiele = null!;
    private PanelContainer _legende = null!;
    private Label _legendeText = null!;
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
    public event Action<bool>? StatikUmgeschaltet;
    public event Action<bool>? VerformungUmgeschaltet;
    public event Action<int>? BeispielGewaehlt;
    public event Action<double>? LastGewaehlt;

    /// <summary>Gewichte der Testlast in Tonnen (Bauplan 0.2, Abschnitt 2).</summary>
    public static readonly double[] Lastgewichte = { 0.5, 1, 5 };

    public void Aufbauen(Materialkatalog katalog)
    {
        // Obere Leiste: Titel, Summen, Zoom, Speichern/Laden.
        var oben = NeuesPanel();
        oben.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        AddChild(oben);
        var obenZeile = new HBoxContainer();
        obenZeile.AddThemeConstantOverride("separation", 24);
        oben.AddChild(obenZeile);
        obenZeile.AddChild(new Label { Text = "Uprise – Bau-Sandkasten (Stufe 0.2)" });
        _summe = new Label();
        obenZeile.AddChild(_summe);
        _zoom = new Label();
        obenZeile.AddChild(_zoom);
        obenZeile.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        _statikKnopf = Knopf("Statik (T)",
            "Färbt jedes Teil danach, wie viel Prozent seiner Kraft es gerade braucht:\n" +
            "grün unter 70 %, gelb bis 85 %, orange bis 100 %, rot = überlastet.\nIn Stufe 0.2 stürzt noch nichts ein.",
            () => StatikUmgeschaltet?.Invoke(_statikKnopf.ButtonPressed));
        _statikKnopf.ToggleMode = true;
        obenZeile.AddChild(_statikKnopf);
        _verformungKnopf = Knopf("Verformung (V)",
            "Zeichnet den Bau verbogen, so wie er unter der Last nachgibt – stark übertrieben, damit man es sieht.",
            () => VerformungUmgeschaltet?.Invoke(_verformungKnopf.ButtonPressed));
        _verformungKnopf.ToggleMode = true;
        obenZeile.AddChild(_verformungKnopf);
        _beispiele = new OptionButton
        {
            FocusMode = Control.FocusModeEnum.None,
            TooltipText = "Fertigen Bau zu einem Prüffall laden (ersetzt den jetzigen Bau)",
            FitToLongestItem = false,
            ClipText = true,
            CustomMinimumSize = new Vector2(190, 0),
        };
        _beispiele.AddItem("Beispiel laden …");
        foreach (var b in Beispielbauten.Alle) _beispiele.AddItem(b.Name);
        _beispiele.ItemSelected += i =>
        {
            if (i > 0) BeispielGewaehlt?.Invoke((int)i - 1);
            _beispiele.Select(0);
        };
        obenZeile.AddChild(_beispiele);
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
            (Werkzeug.Testlast, "Testlast", "Sandsäcke zum Ausprobieren: auf einen Träger, eine Decke oder einen Stützenkopf klicken.\nAuf vorhandene Sandsäcke klicken = wieder wegnehmen."),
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

        untenZeile.AddChild(new VSeparator());
        untenZeile.AddChild(new Label { Text = "Testlast:" });
        var lastGruppe = new ButtonGroup();
        foreach (double t in Lastgewichte)
        {
            var k = Knopf(Mass.Tonnen(t), $"Sandsäcke mit {Mass.Tonnen(t)}", () => LastGewaehlt?.Invoke(t));
            k.ToggleMode = true;
            k.ButtonGroup = lastGruppe;
            _lastKnoepfe[t] = k;
            untenZeile.AddChild(k);
        }

        var hilfe = new Label
        {
            Text = "Linksklick ziehen = bauen (fängt an Enden und Kanten, gelbe Hilfslinien) · Mausrad = Zoom · mittlere Maustaste / WASD / Pfeile = Ansicht verschieben · Entf = löschen · Strg+Z / Strg+Y · Esc = abbrechen · T = Statik · V = Verformung",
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

        // Legende der Statik-Ansicht links oben.
        _legende = NeuesPanel();
        _legende.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
        _legende.OffsetTop = 56;
        _legende.OffsetLeft = 12;
        _legende.Visible = false;
        AddChild(_legende);
        var legendeSpalte = new VBoxContainer();
        _legende.AddChild(legendeSpalte);
        legendeSpalte.AddChild(new Label { Text = "Statik: Wie viel Kraft braucht jedes Teil?" });
        foreach (var (farbe, text) in new[]
        {
            (BauAnsicht.Gruen, "unter 70 % – entspannt"),
            (BauAnsicht.Gelb, "70 bis 85 % – gut beschäftigt (dünner Rand)"),
            (BauAnsicht.Orange, "85 bis 100 % – am Limit (dicker Rand)"),
            (BauAnsicht.Rot, "über 100 % – überlastet (⚠)"),
        })
        {
            var zeile = new HBoxContainer();
            zeile.AddChild(new ColorRect { Color = farbe, CustomMinimumSize = new Vector2(22, 14) });
            zeile.AddChild(new Label { Text = text });
            legendeSpalte.AddChild(zeile);
        }
        _legendeText = new Label();
        _legendeText.AddThemeFontSizeOverride("font_size", 13);
        _legendeText.AddThemeColorOverride("font_color", new Color(1, 1, 1, 0.8f));
        legendeSpalte.AddChild(_legendeText);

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

    internal Vector2 StatikKnopfMitte => _statikKnopf.GetGlobalRect().GetCenter();

    internal Vector2 LastKnopfMitte(double tonnen) => _lastKnoepfe[tonnen].GetGlobalRect().GetCenter();

    public void SetzeStatik(bool an) => _statikKnopf.SetPressedNoSignal(an);

    public void SetzeVerformung(bool an) => _verformungKnopf.SetPressedNoSignal(an);

    public void WaehleLast(double tonnen) => _lastKnoepfe[tonnen].SetPressedNoSignal(true);

    /// <summary>Legende mit Erklaerung; nur sichtbar, wenn Statik oder Verformung an ist.</summary>
    public void ZeigeLegende(bool statik, bool verformung, double ueberhoehung, Statikergebnis ergebnis)
    {
        _legende.Visible = statik || verformung;
        var zeilen = new List<string>();
        if (statik)
        {
            zeilen.Add("Grau = liegt auf dem Boden · Zickzack = Riss im Mauerwerk");
            zeilen.Add("Pfeile unten = Gewicht, das in den Boden geht");
            zeilen.Add($"Jede Decke trägt die Last von Gästen und Möbeln ({Statikrechnung.NutzlastDeckeKgJeM2:0} kg je m²).");
        }
        if (verformung)
            zeilen.Add($"Lila Linie = Verformung, {ueberhoehung.ToString("#,##0", Mass.Deutsch)}-fach übertrieben");
        if (!ergebnis.Berechnet) zeilen.Add("⚠ " + ergebnis.Fehler);
        else if (ergebnis.Staebe > 0)
            zeilen.Add($"Gerechnet in {ergebnis.RechenzeitMs.ToString("0.0", Mass.Deutsch)} ms ({ergebnis.Staebe} Stäbe)");
        _legendeText.Text = string.Join("\n", zeilen);
    }

    public void WaehleWerkzeug(Werkzeug wz) => _werkzeugKnoepfe[wz].SetPressedNoSignal(true);

    public void WaehleMaterial(string id) => _materialKnoepfe[id].SetPressedNoSignal(true);

    /// <summary>Graut Materialien aus, die es fuer die Bauteilart nicht gibt.</summary>
    public void MaterialienFuer(BauteilArt? art, Materialkatalog katalog, bool testlast = false)
    {
        foreach (var m in katalog.Alle)
        {
            var k = _materialKnoepfe[m.Id];
            bool erlaubt = !testlast && (art is null || m.Erlaubt(art.Value));
            k.Disabled = !erlaubt;
            k.TooltipText = erlaubt ? "" : (m.Hinweis ?? "Für dieses Bauteil nicht möglich.");
        }
    }

    public void ZeigeSumme(int anzahl, Kennzahlen summe, int haengend, Statikergebnis statik)
    {
        var teile = statik.Teile.Values.Where(t => !t.AufDemBoden).ToList();
        int ueberlastet = teile.Count(t => t.Auslastung > 1.0);
        string statikText = !statik.Berechnet ? " · Statik: nicht berechenbar"
            : teile.Count == 0 ? ""
            : $" · höchste Auslastung {Mass.Prozent(teile.Max(t => t.Auslastung))}" + (ueberlastet > 0 ? $" · {ueberlastet} überlastet ⚠" : "");
        _summe.Text = $"{anzahl} Bauteile · {Mass.Euro(summe.PreisEuro)} · {Mass.Gewicht(summe.GewichtKg)}"
            + (haengend > 0 ? $" · {haengend} hängen in der Luft" : "") + statikText;
        bool warnung = haengend > 0 || ueberlastet > 0 || !statik.Berechnet;
        _summe.AddThemeColorOverride("font_color", warnung ? new Color("ff8a7a") : Colors.White);
    }

    public void ZeigeZoom(float faktor) => _zoom.Text = $"Zoom {faktor * 100:0} %";

    public void ZeigeInfo(Bauteil? b, Materialkatalog katalog, bool haengt, TeilErgebnis? statik = null)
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
            (haengt ? "Zustand: hängt in der Luft" : "Zustand: steht") +
            StatikText(statik);
    }

    /// <summary>Statik in Alltagssprache: Auslastung, Druck oder Zug in Tonnen, Durchbiegung (Emre E-04).</summary>
    private static string StatikText(TeilErgebnis? e)
    {
        if (e is null) return "";
        if (e.AufDemBoden) return "\n\nStatik: liegt auf dem Boden, trägt nichts.";
        var stufe = BauAnsicht.StufeVon(e.Auslastung) switch
        {
            BauAnsicht.Stufe.Gruen => "entspannt",
            BauAnsicht.Stufe.Gelb => "gut beschäftigt",
            BauAnsicht.Stufe.Orange => "am Limit",
            _ => "überlastet ⚠ (Einsturz erst ab Stufe 0.3)",
        };
        double tonnen = Math.Abs(e.NormalkraftKN) / Statikrechnung.Erdbeschleunigung;
        string kraft = tonnen < 0.05 ? "Kaum Druck oder Zug"
            : e.NormalkraftKN < 0 ? $"Wird zusammengedrückt mit {Mass.Tonnen(tonnen)}"
            : $"Wird auseinandergezogen mit {Mass.Tonnen(tonnen)}";
        string auslastung = e.Riss && e.Auslastung <= 1.0
            ? "gerissen – Mauerwerk hält keinen Zug aus"
            : $"{Mass.Prozent(e.Auslastung)} – {stufe}";
        return $"\n\nAuslastung: {auslastung}\n" +
            $"{kraft}\n" +
            $"Biegt sich durch: {Mass.Zentimeter(e.DurchbiegungM)}" +
            (e.Riss ? "\nDer Riss hat ab Stufe 0.3 Folgen." : "");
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
