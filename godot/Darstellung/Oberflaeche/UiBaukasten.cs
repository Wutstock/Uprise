using Godot;

namespace Uprise.Darstellung;

/// <summary>Gemeinsames Aussehen aller Leisten und Fenster: Panel-Stil, Knoepfe, Farben (UI-Konzept 13).</summary>
internal static class UiBaukasten
{
    public static readonly Color PanelFarbe = new(0.11f, 0.15f, 0.19f, 0.93f);
    public static readonly Color PanelRand = new("2a1d14");
    public static readonly Color Fehlerrot = new("ff8a7a");
    public static readonly Color Warngelb = new("ffd27a");
    public static readonly Color Okgruen = new("c8f0c0");

    /// <summary>Sanfte Umrandung klickbarer Zeilen beim Überfahren (Norman 10.12.2026, T-86).</summary>
    public static readonly Color ZeileHover = new(1, 1, 1, 0.06f);
    public static readonly Color ZeileRand = new(0.75f, 0.85f, 1, 0.55f);

    /// <summary>
    /// Klickbare Listenzeile (T-86): ohne Kasten, beim Überfahren eine sanfte Umrandung. Gilt für alle Listen
    /// (Personal, Übersicht, Meldungen, Warnungen), damit man überall gleich sieht, was anklickbar ist.
    /// </summary>
    public static void Zeilenstil(Button k)
    {
        k.Flat = false;
        k.Alignment = HorizontalAlignment.Left;
        var leer = new StyleBoxEmpty { ContentMarginLeft = 6, ContentMarginRight = 6, ContentMarginTop = 2, ContentMarginBottom = 2 };
        var rand = new StyleBoxFlat { BgColor = ZeileHover, BorderColor = ZeileRand, ContentMarginLeft = 6, ContentMarginRight = 6, ContentMarginTop = 2, ContentMarginBottom = 2 };
        rand.SetBorderWidthAll(1);
        rand.SetCornerRadiusAll(4);
        k.AddThemeStyleboxOverride("normal", leer);
        k.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        k.AddThemeStyleboxOverride("hover", rand);
        k.AddThemeStyleboxOverride("pressed", rand);
        k.AddThemeStyleboxOverride("hover_pressed", rand);
        k.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
    }

    /// <summary>Regler „Schriftgröße“ in Prozent (T-39); setzt <see cref="Schriftgroesse"/>, gilt fuer alle Texte.</summary>
    public static int SchriftRegler { get; set; } = Uprise.Core.Einstellungen.Schriftmassstab.Standard;

    /// <summary>Schriftgröße in Punkt nach dem Regler (fuer selbst gezeichnete Texte).</summary>
    public static int Schrift(int grundPunkt) => Uprise.Core.Einstellungen.Schriftmassstab.Groesse(grundPunkt, SchriftRegler);

    private const string SchriftMeta = "schrift_grund";

    /// <summary>Eigene Schriftgröße fuer ein Element; folgt dem Regler „Schriftgröße“, auch wenn er spaeter verstellt wird.</summary>
    public static void SchriftSetzen(Control c, int grundPunkt)
    {
        c.SetMeta(SchriftMeta, grundPunkt);
        c.AddThemeFontSizeOverride("font_size", Schrift(grundPunkt));
    }

    /// <summary>Nach dem Verstellen des Reglers: alle Elemente mit eigener Schriftgröße neu setzen.</summary>
    public static void SchriftenAuffrischen(Node wurzel)
    {
        if (wurzel is Control c && c.HasMeta(SchriftMeta)) c.AddThemeFontSizeOverride("font_size", Schrift(c.GetMeta(SchriftMeta).AsInt32()));
        foreach (var kind in wurzel.GetChildren()) SchriftenAuffrischen(kind);
    }

    /// <summary>Dunkles Panel mit Holzrand.</summary>
    public static void Gestalten(PanelContainer panel)
    {
        var stil = new StyleBoxFlat
        {
            BgColor = PanelFarbe,
            BorderColor = PanelRand,
            ContentMarginLeft = 10,
            ContentMarginRight = 10,
            ContentMarginTop = 6,
            ContentMarginBottom = 6,
        };
        stil.SetBorderWidthAll(2);
        panel.AddThemeStyleboxOverride("panel", stil);
    }

    /// <summary>Oben rechts verankert, waechst nach links.</summary>
    public static void ObenRechts(Control c, float abstandOben)
    {
        c.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        c.GrowHorizontal = Control.GrowDirection.Begin;
        c.OffsetTop = abstandOben;
        c.OffsetRight = -12;
    }

    public static Button Knopf(string text, string tipp, Action gedrueckt)
    {
        var k = new Button { Text = text, TooltipText = tipp, FocusMode = Control.FocusModeEnum.None };
        k.Pressed += gedrueckt;
        return k;
    }

    /// <summary>Umschaltknopf in einer Gruppe (nur einer gedrueckt).</summary>
    public static Button Gruppenknopf(string text, string tipp, ButtonGroup gruppe, Action gedrueckt)
    {
        var k = Knopf(text, tipp, gedrueckt);
        k.ToggleMode = true;
        k.ButtonGroup = gruppe;
        return k;
    }

    /// <summary>Genau diesen Knopf einer Gruppe gedrueckt zeigen, ohne Signal. SetPressedNoSignal allein loest die anderen
    /// Knoepfe der Gruppe nicht (Godot), dann leuchten zwei zugleich (Testrueckmeldung T-34).</summary>
    public static void NurDiesen<TSchluessel>(IReadOnlyDictionary<TSchluessel, Button> knoepfe, TSchluessel wahl) where TSchluessel : notnull
    {
        foreach (var (schluessel, k) in knoepfe)
        {
            bool an = EqualityComparer<TSchluessel>.Default.Equals(schluessel, wahl);
            if (k.ButtonPressed != an) k.SetPressedNoSignal(an);
        }
    }

    public static HBoxContainer Zeile(int abstand)
    {
        var z = new HBoxContainer();
        z.AddThemeConstantOverride("separation", abstand);
        return z;
    }
}
