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

    public static HBoxContainer Zeile(int abstand)
    {
        var z = new HBoxContainer();
        z.AddThemeConstantOverride("separation", abstand);
        return z;
    }
}
