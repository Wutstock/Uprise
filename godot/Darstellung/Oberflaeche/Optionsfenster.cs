using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Einstellungen;

namespace Uprise.Darstellung;

/// <summary>
/// Optionen aus Haupt- und Pausemenü (Norman 10.12.2026, Spieltest 0.5, T-65): Reiter wie in anderen Spielen (Anzeige,
/// Grafik, Spiel, Ton), je Zeile links der Name, rechts ein Schieberegler in 5-%-Schritten oder ein Schalter. Merkt sich
/// selbst nichts: Die Einstellungen gehören den Steuerklassen (Oberflächengröße, Schriftgröße, Tipps), das Fenster meldet
/// nur, was der Spieler verstellt hat.
/// </summary>
public partial class Optionsfenster : Menue
{
    private const float NamensBreite = 230, ReglerBreite = 280;
    private readonly TabContainer _reiter = new() { CustomMinimumSize = new Vector2(620, 170) };
    private readonly Dictionary<HSlider, Label> _werte = new();

    /// <summary>Neuer Wert für die Oberflächengröße (Prozent), erst beim Loslassen des Reglers, damit sich das Bild
    /// nicht unter der Maus verschiebt.</summary>
    public event Action<int>? GroesseGeaendert;
    public event Action<int>? SchriftGeaendert;
    public event Action<bool>? TippsGeaendert;
    public event Action<bool>? VollbildGeaendert;
    public event Action<bool>? SchwebendGeaendert;
    public event Action<int>? AutospeichernGeaendert;
    public event Action<bool>? GefahrenpauseGeaendert;

    /// <summary>T-109: Für diese Aktion wurde eine neue Taste gedrückt.</summary>
    public event Action<string, InputEventKey>? TasteGewaehlt;
    public event Action? TastenZuruecksetzen;

    private readonly VBoxContainer _tastenListe = new();
    private readonly Dictionary<string, Button> _tastenKnoepfe = new();
    private string? _wartetAuf;
    private string _altText = "";

    public Optionsfenster() : base(T("Optionen"), 0.55f)
    {
        var anzeige = Seite(T("Anzeige"));
        Groesse = Regler(anzeige, T("Oberflächengröße"),
            T("Größer oder kleiner: Schrift, Knöpfe und Bild. Wächst schon von selbst mit dem Bildschirm mit (bei 4K doppelt so groß)."),
            Oberflaechenmassstab.Regler, p => GroesseGeaendert?.Invoke(p), sofort: false);
        Schrift = Regler(anzeige, T("Schriftgröße"),
            T("Nur die Texte kleiner oder größer, Knöpfe und Bild bleiben. Das Spielfeld zoomst du mit dem Mausrad."),
            Schriftmassstab.Regler, p => SchriftGeaendert?.Invoke(p), sofort: true);
        // Norman 22.12.2026: wo die Bauleiste (Icons für Bauen, Übersicht) stehen soll.
        var leistenZeile = Zeile(anzeige, T("Leiste mit den Knöpfen"), T("Bauen, Karte, Verwaltung und Forschung rechts am Rand (Einträge klappen daneben auf) oder unten in der Hauptleiste."));
        Leiste.AddItem(T("rechts am Rand"), 1);
        Leiste.AddItem(T("unten"), 0);
        Leiste.FocusMode = FocusModeEnum.None;
        Leiste.ItemSelected += i => LeisteGeaendert?.Invoke(Leiste.GetItemId((int)i) == 1);
        leistenZeile.AddChild(Leiste);

        var grafik = Seite(T("Grafik"));
        Vollbild = Schalter(grafik, T("Vollbild"), T("Ganzer Bildschirm oder Fenster (auch mit F11)"), an => VollbildGeaendert?.Invoke(an));

        var spiel = Seite(T("Spiel"));
        Tipps = Schalter(spiel, T("Tipps vom Hausmeister"), T("Tipp-Kärtchen ein- oder ausschalten"), an => TippsGeaendert?.Invoke(an));
        Schwebend = Schalter(spiel, T("Schwebende Anzeigen"), T("Über Räumen kurz aufsteigend: Geld (+85 €) und Zufriedenheit (▲ ▼)"), an => SchwebendGeaendert?.Invoke(an));
        Gefahrenpause = Schalter(spiel, T("Pause beim Sprung zur Gefahr"),
            T("Leertaste springt zu einem drohenden oder geschehenen Einsturz – dann hält das Spiel an (T-132)."), an => GefahrenpauseGeaendert?.Invoke(an));
        // T-117 (Norman 11.12.2026): automatisch speichern, Standard alle 12 Spielstunden.
        var autoZeile = Zeile(spiel, T("Automatisch speichern"), T("So oft speichert das Spiel von selbst (im Fundament-Modus nie aus)."));
        foreach (int h in Uprise.Core.Einstellungen.Autospeichern.Stufen)
            Autospeichern.AddItem(h == 0 ? T("aus") : T("alle {0} Spielstunden", h), h);
        Autospeichern.FocusMode = FocusModeEnum.None;
        Autospeichern.ItemSelected += i => AutospeichernGeaendert?.Invoke(Autospeichern.GetItemId((int)i));
        autoZeile.AddChild(Autospeichern);
        Hinweis(spiel, T("Weitere Einstellungen (z. B. Auto-Bremse, Währung) kommen mit späteren Stufen."));

        // T-109 (Norman 11.12.2026): Tasten selbst belegen. Klick auf die Taste, dann die neue Taste drücken.
        var tasten = Seite(T("Tasten"));
        Hinweis(tasten, T("Auf eine Taste klicken und die neue drücken (Esc bricht ab). Ist sie schon vergeben, tauschen beide."));
        var rollen = new ScrollContainer { CustomMinimumSize = new Vector2(0, 260), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _tastenListe.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _tastenListe.AddThemeConstantOverride("separation", 4);
        rollen.AddChild(_tastenListe);
        tasten.AddChild(rollen);
        TastenStandard = UiBaukasten.Knopf(T("Alle zurücksetzen"), T("Alle Tasten wie am Anfang"), () => TastenZuruecksetzen?.Invoke());
        TastenStandard.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        tasten.AddChild(TastenStandard);

        var ton = Seite(T("Ton"));
        // Norman 22.12.2026: Ton-Grundpaket mit drei Reglern; Musik seit R37 (25.12.2026).
        foreach (var (kanal, name, tipp) in new[]
        {
            (Tonanlage.Gesamt, T("Gesamt"), T("Alles zusammen (0 % = stumm)")),
            (Tonanlage.Effekte, T("Effekte"), T("Klicks, Bauen, Geld, Meldungen, Einsturz, Funde")),
            (Tonanlage.Umgebung, T("Umgebung"), T("Leiser Wind (stärker im Winter und oben am Turm) und Stimmen der Gäste")),
            (Tonanlage.Musik, T("Musik"), T("Ruhiges Klavierstück am Tag, Nachtstück ab 21 Uhr; zwischen den Durchläufen eine kurze Pause")),
        })
        {
            string k = kanal;
            Ton[k] = Regler(ton, name, tipp, Uprise.Core.Ton.Tonregeln.Regler, p => TonGeaendert?.Invoke(k, p), sofort: true);
        }
        Hinweis(ton, T("Töne und Musik sind selbst erzeugt."));

        Hinzufuegen(_reiter);
        Zurueck = Eintrag(T("Zurück"), T("Optionen schließen (Esc)"), () => Visible = false);
    }

    internal HSlider Groesse { get; }
    internal HSlider Schrift { get; }
    internal CheckButton Tipps { get; }
    internal CheckButton Vollbild { get; }
    internal CheckButton Schwebend { get; }
    internal CheckButton Gefahrenpause { get; }
    internal OptionButton Autospeichern { get; } = new() { CustomMinimumSize = new Vector2(220, 0) };
    internal OptionButton Leiste { get; } = new() { CustomMinimumSize = new Vector2(220, 0) };

    /// <summary>Bauleiste rechts (true) oder unten (false) gewählt.</summary>
    public event Action<bool>? LeisteGeaendert;

    internal Dictionary<string, HSlider> Ton { get; } = new();

    /// <summary>Ein Lautstärkeregler (Kanal, Prozent) wurde bewegt.</summary>
    public event Action<string, int>? TonGeaendert;

    public void TonAnzeigen(string kanal, int prozent) => Setzen(Ton[kanal], prozent);

    public void LeisteAnzeigen(bool rechts) => Leiste.Select(Leiste.GetItemIndex(rechts ? 1 : 0));
    internal Button Zurueck { get; }
    internal TabContainer Reiter => _reiter;
    internal Button TastenStandard { get; }

    /// <summary>Knopf der Taste einer Aktion (für die Eingabeprobe).</summary>
    internal Button TastenKnopf(string aktion) => _tastenKnoepfe[aktion];

    /// <summary>Wartet gerade auf eine neue Taste?</summary>
    internal bool WartetAufTaste => _wartetAuf is not null;

    /// <summary>Zeilen der Seite „Tasten“ neu füllen (T-109).</summary>
    public void TastenZeigen(IReadOnlyList<(string Aktion, string Name, string Taste, bool Fest)> zeilen)
    {
        _wartetAuf = null;
        foreach (var c in _tastenListe.GetChildren()) { _tastenListe.RemoveChild(c); c.QueueFree(); }
        _tastenKnoepfe.Clear();
        foreach (var (aktion, name, taste, fest) in zeilen)
        {
            var zeile = new HBoxContainer();
            zeile.AddChild(new Label { Text = name, SizeFlagsHorizontal = SizeFlags.ExpandFill });
            var knopf = UiBaukasten.Knopf(taste, fest ? T("Diese Taste bleibt fest") : T("Klicken, dann die neue Taste drücken"), () => AufTasteWarten(aktion));
            knopf.CustomMinimumSize = new Vector2(150, 0);
            knopf.Disabled = fest;
            zeile.AddChild(knopf);
            _tastenKnoepfe[aktion] = knopf;
            _tastenListe.AddChild(zeile);
        }
    }

    private void AufTasteWarten(string aktion)
    {
        Abbrechen();
        _wartetAuf = aktion;
        _altText = _tastenKnoepfe[aktion].Text;
        _tastenKnoepfe[aktion].Text = T("Taste drücken …");
    }

    /// <summary>Solange auf eine Taste gewartet wird, gehört der nächste Tastendruck diesem Fenster.</summary>
    public override void _Input(InputEvent ereignis)
    {
        if (_wartetAuf is null || !Visible || ereignis is not InputEventKey { Pressed: true, Echo: false } taste) return;
        if (taste.Keycode is Key.Ctrl or Key.Shift or Key.Alt or Key.Meta) return; // auf die eigentliche Taste warten
        GetViewport().SetInputAsHandled();
        if (taste.Keycode == Key.Escape) { Abbrechen(); return; }
        string aktion = _wartetAuf;
        _wartetAuf = null;
        TasteGewaehlt?.Invoke(aktion, taste);
    }

    /// <summary>Warten auf eine Taste abbrechen, alte Beschriftung zurück.</summary>
    private void Abbrechen()
    {
        if (_wartetAuf is { } aktion && _tastenKnoepfe.TryGetValue(aktion, out var knopf)) knopf.Text = _altText;
        _wartetAuf = null;
    }

    public void GroesseAnzeigen(int prozent) => Setzen(Groesse, prozent);
    public void SchriftAnzeigen(int prozent) => Setzen(Schrift, prozent);
    public void TippsAnzeigen(bool an) => Tipps.SetPressedNoSignal(an);
    public void VollbildAnzeigen(bool an) => Vollbild.SetPressedNoSignal(an);
    public void SchwebendAnzeigen(bool an) => Schwebend.SetPressedNoSignal(an);
    public void GefahrenpauseAnzeigen(bool an) => Gefahrenpause.SetPressedNoSignal(an);
    public void AutospeichernAnzeigen(int stunden) => Autospeichern.Select(Autospeichern.GetItemIndex(stunden));

    /// <summary>Text neben dem Regler, z. B. „105 %“ (für die Eingabeprobe).</summary>
    internal string Wert(HSlider regler) => _werte[regler].Text;

    private void Setzen(HSlider regler, int prozent)
    {
        regler.SetValueNoSignal(prozent);
        _werte[regler].Text = T("{0} %", prozent);
    }

    private VBoxContainer Seite(string titel)
    {
        var seite = new VBoxContainer();
        seite.AddThemeConstantOverride("separation", 14);
        var rand = new MarginContainer();
        foreach (var seiteName in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" })
            rand.AddThemeConstantOverride(seiteName, 14);
        rand.AddChild(seite);
        _reiter.AddChild(rand);
        _reiter.SetTabTitle(_reiter.GetTabCount() - 1, titel);
        return seite;
    }

    private static HBoxContainer Zeile(VBoxContainer seite, string name, string tipp)
    {
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 12);
        zeile.AddChild(new Label
        {
            Text = name, TooltipText = tipp, MouseFilter = MouseFilterEnum.Pass,
            CustomMinimumSize = new Vector2(NamensBreite, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill,
        });
        seite.AddChild(zeile);
        return zeile;
    }

    /// <summary>Zeile mit Schieberegler. sofort = schon beim Ziehen anwenden, sonst erst beim Loslassen.</summary>
    private HSlider Regler(VBoxContainer seite, string name, string tipp, Prozentregler bereich, Action<int> geaendert, bool sofort)
    {
        var zeile = Zeile(seite, name, tipp);
        var regler = new HSlider
        {
            MinValue = bereich.Kleinster, MaxValue = bereich.Groesster, Step = bereich.Schritt, Value = bereich.Standard,
            TickCount = (bereich.Groesster - bereich.Kleinster) / 10 + 1, TicksOnBorders = true,
            CustomMinimumSize = new Vector2(ReglerBreite, 24), SizeFlagsVertical = SizeFlags.ShrinkCenter,
            TooltipText = tipp, FocusMode = FocusModeEnum.None,
        };
        var wert = new Label { Text = T("{0} %", bereich.Standard), CustomMinimumSize = new Vector2(64, 0), HorizontalAlignment = HorizontalAlignment.Right };
        _werte[regler] = wert;
        bool ziehen = false;
        regler.DragStarted += () => ziehen = true;
        regler.DragEnded += veraendert =>
        {
            ziehen = false;
            if (veraendert) geaendert((int)regler.Value);
        };
        regler.ValueChanged += v =>
        {
            wert.Text = T("{0} %", (int)v);
            if (sofort || !ziehen) geaendert((int)v);
        };
        zeile.AddChild(regler);
        zeile.AddChild(wert);
        return regler;
    }

    private static CheckButton Schalter(VBoxContainer seite, string name, string tipp, Action<bool> geaendert)
    {
        var zeile = Zeile(seite, name, tipp);
        var schalter = new CheckButton { TooltipText = tipp, FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkEnd };
        schalter.Toggled += an => geaendert(an);
        zeile.AddChild(schalter);
        return schalter;
    }

    private static void Hinweis(VBoxContainer seite, string text)
    {
        var l = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        l.AddThemeColorOverride("font_color", UiBaukasten.Textblass);
        seite.AddChild(l);
    }
}
