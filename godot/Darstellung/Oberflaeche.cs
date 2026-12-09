using Godot;
using Uprise.Core;
using Uprise.Core.Boden;
using Uprise.Core.Statik;
using Uprise.Core.Versagen;

namespace Uprise.Darstellung;

public enum Werkzeug
{
    Auswahl,
    Stuetze,
    Traeger,
    Decke,
    Wand,
    Fundament,
    Testlast,
    Bohrung,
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
    private Label _uhr = null!;
    private readonly Dictionary<int, Button> _tempoKnoepfe = new();
    private readonly Dictionary<int, Button> _tiefeKnoepfe = new();
    private Button _bodenKnopf = null!;
    private PanelContainer _warnung = null!;
    private Label _warnungText = null!;
    private (double X, double Y)? _warnungOrt;
    private double _warnungRest;
    private ConfirmationDialog _rueckfrage = null!;
    private Action? _rueckfrageJa;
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
    public event Action<int>? TempoGewaehlt;
    public event Action<int>? TiefeGewaehlt;
    public event Action<bool>? BodenUmgeschaltet;
    public event Action? TruemmerRaeumenGedrueckt;
    public event Action<double, double>? ZurStelle;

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
        obenZeile.AddChild(new Label { Text = "Uprise – Bau-Sandkasten (Stufe 0.3)" });
        _summe = new Label();
        obenZeile.AddChild(_summe);
        _zoom = new Label();
        obenZeile.AddChild(_zoom);
        obenZeile.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        _statikKnopf = Knopf("Statik (T)",
            "Färbt jedes Teil danach, wie viel Prozent seiner Kraft es gerade braucht:\n" +
            "grün unter 70 %, gelb bis 85 %, orange bis 100 %, rot = überlastet.\nÜberlastete Teile knarzen und brechen nach einer Weile, über 150 % sofort.",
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

        // Zeitleiste oben rechts: Uhr, Tempo, Boden zeigen, Truemmer raeumen (Bauplan 0.3, Abschnitt 2).
        var zeitPanel = NeuesPanel();
        zeitPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        zeitPanel.GrowHorizontal = Control.GrowDirection.Begin;
        zeitPanel.OffsetTop = 50;
        zeitPanel.OffsetRight = -12;
        AddChild(zeitPanel);
        var zeitZeile = new HBoxContainer();
        zeitZeile.AddThemeConstantOverride("separation", 6);
        zeitPanel.AddChild(zeitZeile);
        _uhr = new Label { CustomMinimumSize = new Vector2(120, 0) };
        zeitZeile.AddChild(_uhr);
        var tempoGruppe = new ButtonGroup();
        foreach (var (tempo, name, tipp) in new[]
        {
            (0, "⏸", "Pause an/aus (Taste 0). Das Spiel startet in Pause. Bauen geht auch in der Pause."),
            (1, "1×", "Normale Geschwindigkeit (Taste 1): 2 Spielminuten je Sekunde"),
            (2, "2×", "Doppelt so schnell (Taste 2)"),
            (4, "4×", "Viermal so schnell (Taste 3). Bei einer Warnung geht es auf 1× zurück."),
        })
        {
            int t = tempo;
            var k = Knopf(name, tipp, () => TempoGewaehlt?.Invoke(t));
            k.ToggleMode = true;
            k.ButtonGroup = tempoGruppe;
            _tempoKnoepfe[t] = k;
            zeitZeile.AddChild(k);
        }
        zeitZeile.AddChild(new VSeparator());
        _bodenKnopf = Knopf("Boden zeigen", "Nur im Sandkasten: deckt alle Bodenschichten auf.\nIm Spiel sieht man den Boden nur dort, wo man eine Probebohrung gemacht hat.",
            () => BodenUmgeschaltet?.Invoke(_bodenKnopf.ButtonPressed));
        _bodenKnopf.ToggleMode = true;
        zeitZeile.AddChild(_bodenKnopf);
        zeitZeile.AddChild(Knopf("Trümmer räumen", "Alle Trümmer wegräumen (in Stufe 0.3 kostenlos)", () => TruemmerRaeumenGedrueckt?.Invoke()));

        // Warnmeldung oben rechts unter der Uhr, mit Sprung zur Stelle (Designreferenz 5.5).
        // Nicht unten: dort verdeckte sie die Bodenlinie, auf der man Fundamente zieht.
        _warnung = NeuesPanel();
        _warnung.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _warnung.GrowHorizontal = Control.GrowDirection.Begin;
        _warnung.OffsetTop = 100;
        _warnung.OffsetRight = -12;
        _warnung.Visible = false;
        AddChild(_warnung);
        var warnZeile = new HBoxContainer();
        warnZeile.AddThemeConstantOverride("separation", 10);
        _warnung.AddChild(warnZeile);
        _warnungText = new Label();
        _warnungText.AddThemeColorOverride("font_color", new Color("ffd27a"));
        warnZeile.AddChild(_warnungText);
        warnZeile.AddChild(Knopf("Zur Stelle", "Ansicht zur Stelle bewegen (Leertaste)", () =>
        {
            if (_warnungOrt is { } o) ZurStelle?.Invoke(o.X, o.Y);
        }));
        warnZeile.AddChild(Knopf("×", "Meldung schließen", () => _warnung.Visible = false));

        _rueckfrage = new ConfirmationDialog { Title = "Wirklich abreißen?", OkButtonText = "Abreißen", CancelButtonText = "Abbrechen" };
        _rueckfrage.Confirmed += () => { var ja = _rueckfrageJa; _rueckfrageJa = null; ja?.Invoke(); };
        _rueckfrage.Canceled += () => _rueckfrageJa = null;
        AddChild(_rueckfrage);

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
            (Werkzeug.Fundament, "Fundament", "Liegt im Boden und verteilt das Gewicht auf mehr Fläche. Auf der Bodenlinie ziehen:\nBreite = gezogene Länge, Tiefe 1, 2 oder 3 m (rechts wählen). Ein tieferes Fundament reicht in eine bessere Bodenschicht.\nAus Mauerwerk (Stein) oder Stahlbeton."),
            (Werkzeug.Testlast, "Testlast", "Sandsäcke zum Ausprobieren: auf einen Träger, eine Decke oder einen Stützenkopf klicken.\nAuf vorhandene Sandsäcke klicken = wieder wegnehmen."),
            (Werkzeug.Bohrung, "Probebohrung", "Auf den Boden klicken: zeigt die Bodenschichten an dieser Stelle bis 10 m Tiefe.\nKostet später 150 € (ab Stufe 0.4)."),
            (Werkzeug.Abriss, "Abriss", "Bauteil anklicken und abreißen. Was dann nicht mehr aufliegt, stürzt mit ein (das Spiel fragt vorher).\nAuf Trümmer klicken = wegräumen."),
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

        untenZeile.AddChild(new VSeparator());
        untenZeile.AddChild(new Label { Text = "Tiefe:" });
        var tiefeGruppe = new ButtonGroup();
        for (int t = Bauwerk.MinFundamentTiefe; t <= Bauwerk.MaxFundamentTiefe; t++)
        {
            int tiefe = t;
            var k = Knopf($"{t} m", $"Fundament {t} m tief", () => TiefeGewaehlt?.Invoke(tiefe));
            k.ToggleMode = true;
            k.ButtonGroup = tiefeGruppe;
            _tiefeKnoepfe[t] = k;
            untenZeile.AddChild(k);
        }

        var hilfe = new Label
        {
            Text = "Linksklick ziehen = bauen (fängt an Enden und Kanten, gelbe Hilfslinien) · Mausrad = Zoom · mittlere Maustaste / WASD / Pfeile = Ansicht verschieben · Entf = löschen · Strg+Z / Strg+Y · Esc = abbrechen · T = Statik · V = Verformung · 0 = Pause · 1 2 3 = Tempo · Leertaste = zur letzten Meldung",
        };
        hilfe.AddThemeColorOverride("font_color", new Color(1, 1, 1, 0.6f));
        hilfe.AddThemeFontSizeOverride("font_size", 13);
        untenSpalte.AddChild(hilfe);

        // Infofenster rechts.
        _infoFenster = NeuesPanel();
        _infoFenster.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _infoFenster.GrowHorizontal = Control.GrowDirection.Begin;
        _infoFenster.OffsetTop = 152;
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
            (BauAnsicht.Rot, "über 100 % – überlastet (⚠, knarzt, bricht nach einer Weile)"),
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

    internal Vector2 TempoKnopfMitte(int tempo) => _tempoKnoepfe[tempo].GetGlobalRect().GetCenter();

    internal Vector2 TiefeKnopfMitte(int tiefe) => _tiefeKnoepfe[tiefe].GetGlobalRect().GetCenter();

    internal bool RueckfrageOffen => _rueckfrage.Visible;

    internal string WarnungText => _warnung.Visible ? _warnungText.Text : "";

    /// <summary>Fuer die Eingabeprobe: Rueckfrage beantworten wie mit den Knoepfen.</summary>
    internal void RueckfrageBeantworten(bool ja)
    {
        if (ja) _rueckfrage.GetOkButton().EmitSignal(BaseButton.SignalName.Pressed);
        else _rueckfrage.GetCancelButton().EmitSignal(BaseButton.SignalName.Pressed);
    }

    public void SetzeStatik(bool an) => _statikKnopf.SetPressedNoSignal(an);

    public void ZeigeUhr(string uhrzeit, int tempo)
    {
        _uhr.Text = uhrzeit;
        if (_tempoKnoepfe.TryGetValue(tempo, out var k) && !k.ButtonPressed) k.SetPressedNoSignal(true);
    }

    public void WaehleTiefe(int tiefe) => _tiefeKnoepfe[tiefe].SetPressedNoSignal(true);

    public void SetzeBoden(bool an) => _bodenKnopf.SetPressedNoSignal(an);

    /// <summary>Rueckfrage vor einem Abriss, bei dem etwas mit einstuerzt (Bauplan 0.3, A3).</summary>
    public void Rueckfrage(string text, Action ja)
    {
        _rueckfrageJa = ja;
        _rueckfrage.DialogText = text;
        _rueckfrage.PopupCentered();
    }

    /// <summary>Warnung, Einsturz oder Schraeglage oben in der Mitte, mit „Zur Stelle“. Bleibt 15 Sekunden.</summary>
    public void Warnung(Meldung m, bool gebremst)
    {
        _warnungText.Text = m.Text + (gebremst ? "  (Zeit auf 1× gebremst)" : "");
        _warnungText.AddThemeColorOverride("font_color", m.Art == Meldungsart.Einsturz ? new Color("ff8a7a") : new Color("ffd27a"));
        _warnungOrt = m.XM is { } x && m.YM is { } y ? (x, y) : null;
        _warnung.Visible = true;
        _warnungRest = 15;
    }

    public void SetzeVerformung(bool an) => _verformungKnopf.SetPressedNoSignal(an);

    public void WaehleLast(double tonnen) => _lastKnoepfe[tonnen].SetPressedNoSignal(true);

    /// <summary>Legende mit Erklaerung; nur sichtbar, wenn Statik oder Verformung an ist.</summary>
    public void ZeigeLegende(bool statik, bool verformung, double ueberhoehung, Statikergebnis ergebnis)
    {
        _legende.Visible = statik || verformung;
        var zeilen = new List<string>();
        if (statik)
        {
            zeilen.Add("Grau = liegt auf dem Boden oder im Boden (Fundament) · Zickzack = Riss im Mauerwerk");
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
            k.TooltipText = erlaubt ? "" : art == BauteilArt.Fundament
                ? "Fundamente gibt es aus Mauerwerk (Stein) oder Stahlbeton."
                : (m.Hinweis ?? "Für dieses Bauteil nicht möglich.");
        }
    }

    public void ZeigeSumme(int anzahl, Kennzahlen summe, int haengend, Statikergebnis statik, int truemmer = 0)
    {
        var teile = statik.Teile.Values.Where(t => !t.AufDemBoden).ToList();
        int ueberlastet = teile.Count(t => t.Auslastung > 1.0);
        string statikText = !statik.Berechnet ? " · Statik: nicht berechenbar"
            : teile.Count == 0 ? ""
            : $" · höchste Auslastung {Mass.Prozent(teile.Max(t => t.Auslastung))}" + (ueberlastet > 0 ? $" · {ueberlastet} überlastet ⚠" : "");
        double neigung = statik.GroessteNeigungGrad;
        string schief = neigung >= 0.1 ? $" · Schräglage {neigung.ToString("0.0", Mass.Deutsch)}°" + (neigung >= 0.5 ? " ⚠" : "") : "";
        _summe.Text = $"{anzahl} Bauteile · {Mass.Euro(summe.PreisEuro)} · {Mass.Gewicht(summe.GewichtKg)}"
            + (haengend > 0 ? $" · {haengend} hängen in der Luft" : "") + statikText + schief
            + (truemmer > 0 ? $" · {truemmer} Trümmerhaufen" : "");
        bool warnung = haengend > 0 || ueberlastet > 0 || !statik.Berechnet || neigung >= 0.5;
        _summe.AddThemeColorOverride("font_color", warnung ? new Color("ff8a7a") : Colors.White);
    }

    public void ZeigeZoom(float faktor) => _zoom.Text = $"Zoom {faktor * 100:0} %";

    public void ZeigeInfo(Bauteil? b, Materialkatalog katalog, bool haengt, TeilErgebnis? statik = null,
        string? versagen = null, string? gruendung = null)
    {
        _infoFenster.Visible = b is not null;
        if (b is null) return;
        var k = katalog.Berechne(b);
        _infoText.Text =
            $"{Bauteil.ArtName(b.Art)} Nr. {b.Id}\n" +
            $"Material: {katalog[b.MaterialId].Name}\n" +
            (b.IstFundament ? $"Breite: {Mass.Meter(b.LaengeMeter)} · Tiefe: {Mass.Meter(b.TiefeMeter)}\n" : $"Länge: {Mass.Meter(b.LaengeMeter)}\n") +
            $"Von {b.Start} bis {b.Ende}\n" +
            $"Preis: {Mass.Euro(k.PreisEuro)}\n" +
            $"Gewicht: {Mass.Gewicht(k.GewichtKg)}\n" +
            $"Bauzeit: {Mass.Bauzeit(k.BauzeitStunden, k.AushaertenTage)}\n" +
            (haengt ? "Zustand: hängt in der Luft" : "Zustand: steht") +
            (b.IstFundament ? "" : StatikText(statik)) +
            (versagen is null ? "" : "\n" + versagen) +
            (gruendung is null ? "" : "\n\n" + gruendung);
    }

    /// <summary>Boden unter einem Fundament oder Fuss in Alltagssprache (Bauplan 0.3, Abschnitt 2, Punkt 7; Emre E-06).</summary>
    public static string GruendungText(Gruendung g, bool bodenBekannt, double setzungM)
    {
        string boden = !bodenBekannt ? "noch unbekannt (Probebohrung machen)"
            : g.Links.Id == g.Rechts.Id ? $"{g.Boden.Name} (trägt {Mass.Tonnen(g.Boden.TraegtKNm2 / Statikrechnung.Erdbeschleunigung)} je m²)"
            : $"links {g.Links.Name}, rechts {g.Rechts.Name}";
        string wie = g.Anteil switch
        {
            < 0.8 => "hält",
            < 1.0 => "gibt langsam nach",
            < 1.2 => "gibt nach",
            _ => "gibt stark nach",
        };
        string sinkt = g.CmJeTag > 0 ? $"Sinkt {g.CmJeTag.ToString("0.#", Mass.Deutsch)} cm am Tag ein" : "Sinkt nicht ein";
        return (g.FundamentId is null ? "Steht ohne Fundament auf dem Boden.\n" : "") +
            $"Boden: {boden}\n" +
            $"Bodendruck: {Mass.Prozent(g.Anteil)} von dem, was der Boden trägt – {wie}\n" +
            $"{sinkt} · bisher {Mass.Zentimeter(setzungM)}";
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
            _ => "überlastet ⚠",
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
            (e.Riss ? "\nDer Riss zählt wie 100 % Überlast." : "");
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
        if (_warnungRest > 0)
        {
            _warnungRest -= delta;
            if (_warnungRest <= 0) _warnung.Visible = false;
        }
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
