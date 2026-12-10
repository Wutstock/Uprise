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

    public Optionsfenster() : base(T("Optionen"), 0.55f)
    {
        var anzeige = Seite(T("Anzeige"));
        Groesse = Regler(anzeige, T("Oberflächengröße"),
            T("Größer oder kleiner: Schrift, Knöpfe und Bild. Wächst schon von selbst mit dem Bildschirm mit (bei 4K doppelt so groß)."),
            Oberflaechenmassstab.Regler, p => GroesseGeaendert?.Invoke(p), sofort: false);
        Schrift = Regler(anzeige, T("Schriftgröße"),
            T("Nur die Texte kleiner oder größer, Knöpfe und Bild bleiben. Das Spielfeld zoomst du mit dem Mausrad."),
            Schriftmassstab.Regler, p => SchriftGeaendert?.Invoke(p), sofort: true);

        var grafik = Seite(T("Grafik"));
        Vollbild = Schalter(grafik, T("Vollbild"), T("Ganzer Bildschirm oder Fenster (auch mit F11)"), an => VollbildGeaendert?.Invoke(an));

        var spiel = Seite(T("Spiel"));
        Tipps = Schalter(spiel, T("Tipps vom Hausmeister"), T("Tipp-Kärtchen ein- oder ausschalten"), an => TippsGeaendert?.Invoke(an));
        Schwebend = Schalter(spiel, T("Schwebende Anzeigen"), T("Über Räumen kurz aufsteigend: Geld (+85 €) und Zufriedenheit (▲ ▼)"), an => SchwebendGeaendert?.Invoke(an));
        Hinweis(spiel, T("Weitere Einstellungen (z. B. Auto-Bremse, Währung) kommen mit späteren Stufen."));

        var ton = Seite(T("Ton"));
        Hinweis(ton, T("Ton und Musik kommen mit einer späteren Stufe."));

        Hinzufuegen(_reiter);
        Zurueck = Eintrag(T("Zurück"), T("Optionen schließen (Esc)"), () => Visible = false);
    }

    internal HSlider Groesse { get; }
    internal HSlider Schrift { get; }
    internal CheckButton Tipps { get; }
    internal CheckButton Vollbild { get; }
    internal CheckButton Schwebend { get; }
    internal Button Zurueck { get; }
    internal TabContainer Reiter => _reiter;

    public void GroesseAnzeigen(int prozent) => Setzen(Groesse, prozent);
    public void SchriftAnzeigen(int prozent) => Setzen(Schrift, prozent);
    public void TippsAnzeigen(bool an) => Tipps.SetPressedNoSignal(an);
    public void VollbildAnzeigen(bool an) => Vollbild.SetPressedNoSignal(an);
    public void SchwebendAnzeigen(bool an) => Schwebend.SetPressedNoSignal(an);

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
        l.AddThemeColorOverride("font_color", new Color(1, 1, 1, 0.6f));
        seite.AddChild(l);
    }
}
