using Godot;
using Uprise.Core.Oberflaeche;

namespace Uprise.Darstellung;

/// <summary>Rahmenart eines Fensters oder einer Leiste im Oberflächenstil (Bauplan Oberflächenstil, Teil C).</summary>
public enum Rahmenart
{
    /// <summary>Fenster, Karten, Menüs: helles Pergament mit Holzrahmen, dunkle Schrift.</summary>
    Seite,
    /// <summary>Leisten (oben, Uhr, Bauleiste): Holzplanke, helle Schrift.</summary>
    Planke,
}

/// <summary>
/// Baut aus dem Oberflächenstil (Kern <see cref="Stilkatalog"/>, <c>Daten/oberflaeche.json</c>) und seinem Grafikblatt
/// (<c>werkzeuge/grafik/rahmen.py</c>) zwei Godot-Themen: „Seite“ und „Planke“ (Norman 25.12.2026, OF-093, Pixel-Holz).
/// Ein anderer Stil (DLC) braucht nur andere Daten und ein anderes Blatt.
/// </summary>
internal static class Stilthema
{
    /// <summary>Feldgröße im Grafikblatt in Pixeln; Reihenfolge wie <c>FELDER</c> in rahmen.py.</summary>
    private const int Feld = 32;
    private enum Feldname { Seite, Planke, Knopf, KnopfDrueber, KnopfGedrueckt, KnopfGesperrt, KnopfWichtig, KnopfGefahr, ReiterAktiv, Reiter, Balken, Griff, ZeileDrueber, Zu }

    public static readonly Oberflaechenstil Stil = Stilkatalog.Laden().Waehle();
    private static readonly Stilfarben F = Stil.Farben!;

    public static Color Seitenfarbe => new(F.Seite);
    public static Color Text => new(F.Text);
    public static Color TextBlass => new(F.TextBlass);
    public static Color Gut => new(F.Gut);
    public static Color Warnung => new(F.Warnung);
    public static Color Gefahr => new(F.Gefahr);
    public static Color Akzent => new(F.Akzent);
    public static Color PlankeText => new(F.PlankeText);
    public static Color PlankeTextBlass => new(F.PlankeTextBlass);

    private static Texture2D? _blatt;
    private static Texture2D Blatt => _blatt ??= GD.Load<Texture2D>("res://grafik/" + Stil.Grafik);
    private static Font? _textschrift, _titelschrift;
    public static Font Textschrift => _textschrift ??= Schrift(Stil.SchriftText!);
    public static Font Titelschrift => _titelschrift ??= Schrift(Stil.SchriftTitel!);

    private static Theme? _seite, _planke;
    public static Theme Seite => _seite ??= Bauen(Rahmenart.Seite);
    public static Theme Planke => _planke ??= Bauen(Rahmenart.Planke);

    private static Font Schrift(string datei)
    {
        var f = GD.Load<FontFile>("res://schrift/" + datei);
        // Zeichen, die die Pixelschrift nicht hat (Pfeile, Symbole), kommen aus Godots Grundschrift.
        f.Fallbacks = new Godot.Collections.Array<Font> { ThemeDB.FallbackFont };
        return f;
    }

    /// <summary>Rahmen (Hintergrund) einer Rahmenart, z. B. für eigene Panels.</summary>
    public static StyleBox Rahmen(Rahmenart art) => art == Rahmenart.Seite ? Box(Feldname.Seite, 10, 14, 10) : Box(Feldname.Planke, 2, 10, 6, kacheln: true);

    /// <summary>Schriftgrößen nach dem Regler setzen (vom Regler „Schriftgröße“ aufgerufen).</summary>
    public static void SchriftAnwenden(int grundPunkt)
    {
        Seite.DefaultFontSize = Stil.Groesse(grundPunkt);
        Planke.DefaultFontSize = Stil.Groesse(grundPunkt);
    }

    /// <summary>BBCode-Farben, die für dunkle Fenster gedacht waren, auf die Seite umsetzen (Texte bleiben gleich).</summary>
    public static string Farben(string bbcode) => bbcode
        .Replace("color=#9aa]", $"color=#{F.TextBlass}]").Replace("color=#ffffff99]", $"color=#{F.TextBlass}]")
        .Replace("color=#ffffff66]", $"color=#{F.TextBlass}]").Replace("color=#ff8a7a]", $"color=#{F.Gefahr}]")
        .Replace("color=#ffd27a]", $"color=#{F.Warnung}]").Replace("color=#ffb347]", $"color=#{F.Warnung}]")
        .Replace("color=#c8f0c0]", $"color=#{F.Gut}]").Replace("color=#e8d48a]", $"color=#{F.Warnung}]");

    private static StyleBoxTexture Box(Feldname feld, int rand, int innenX, int innenY, bool kacheln = false)
    {
        var b = new StyleBoxTexture
        {
            Texture = Blatt,
            RegionRect = new Rect2((int)feld * Feld, 0, Feld, Feld),
            ContentMarginLeft = innenX, ContentMarginRight = innenX, ContentMarginTop = innenY, ContentMarginBottom = innenY,
        };
        b.SetTextureMarginAll(rand);
        if (kacheln) { b.AxisStretchHorizontal = StyleBoxTexture.AxisStretchMode.Tile; b.AxisStretchVertical = StyleBoxTexture.AxisStretchMode.Tile; }
        return b;
    }

    private static Theme Bauen(Rahmenart art)
    {
        var t = new Theme { DefaultFont = Textschrift, DefaultFontSize = Stil.Groesse(16) };
        Color schrift = art == Rahmenart.Seite ? Text : PlankeText;
        Color blass = art == Rahmenart.Seite ? TextBlass : new Color(F.PlankeTextBlass);

        t.SetStylebox("panel", "PanelContainer", Rahmen(art));
        t.SetStylebox("panel", "Panel", Rahmen(art));
        foreach (var typ in new[] { "Label", "RichTextLabel", "CheckBox", "CheckButton", "LinkButton" })
        {
            t.SetColor("font_color", typ, schrift);
            t.SetColor("default_color", typ, schrift);
        }
        foreach (var typ in new[] { "CheckBox", "CheckButton" })
        {
            t.SetColor("font_hover_color", typ, schrift); t.SetColor("font_pressed_color", typ, schrift);
            t.SetColor("font_hover_pressed_color", typ, schrift); t.SetColor("font_disabled_color", typ, blass);
            t.SetStylebox("normal", typ, new StyleBoxEmpty()); t.SetStylebox("hover", typ, Box(Feldname.ZeileDrueber, 2, 4, 2));
            t.SetStylebox("pressed", typ, new StyleBoxEmpty()); t.SetStylebox("focus", typ, new StyleBoxEmpty());
        }

        // Knöpfe: hell mit Pixelkante, gedrückt etwas dunkler und eingedrückt (Entwurf Stil 3).
        foreach (var typ in new[] { "Button", "OptionButton", "MenuButton" })
        {
            t.SetStylebox("normal", typ, Box(Feldname.Knopf, 4, 10, 4));
            t.SetStylebox("hover", typ, Box(Feldname.KnopfDrueber, 4, 10, 4));
            t.SetStylebox("pressed", typ, Box(Feldname.KnopfGedrueckt, 4, 10, 4));
            t.SetStylebox("hover_pressed", typ, Box(Feldname.KnopfGedrueckt, 4, 10, 4));
            t.SetStylebox("disabled", typ, Box(Feldname.KnopfGesperrt, 4, 10, 4));
            t.SetStylebox("focus", typ, new StyleBoxEmpty());
            t.SetColor("font_color", typ, Text);
            t.SetColor("font_hover_color", typ, Text);
            t.SetColor("font_pressed_color", typ, Text);
            t.SetColor("font_hover_pressed_color", typ, Text);
            t.SetColor("font_focus_color", typ, Text);
            t.SetColor("font_disabled_color", typ, TextBlass);
            t.SetColor("icon_normal_color", typ, Colors.White);
        }

        // Reiter: der gewählte ist Pergament und steht etwas höher.
        foreach (var typ in new[] { "TabBar", "TabContainer" })
        {
            t.SetStylebox("tab_selected", typ, Box(Feldname.ReiterAktiv, 4, 10, 4));
            t.SetStylebox("tab_unselected", typ, Box(Feldname.Reiter, 4, 10, 3));
            t.SetStylebox("tab_hovered", typ, Box(Feldname.KnopfDrueber, 4, 10, 3));
            t.SetStylebox("tab_disabled", typ, Box(Feldname.KnopfGesperrt, 4, 10, 3));
            t.SetColor("font_selected_color", typ, Text);
            t.SetColor("font_unselected_color", typ, Text);
            t.SetColor("font_hovered_color", typ, Text);
            t.SetColor("font_disabled_color", typ, TextBlass);
        }
        t.SetStylebox("panel", "TabContainer", new StyleBoxEmpty { ContentMarginTop = 6 });

        // Eingabe, Balken, Regler, Listen
        t.SetStylebox("normal", "LineEdit", Box(Feldname.Balken, 4, 8, 4));
        t.SetStylebox("focus", "LineEdit", Box(Feldname.ZeileDrueber, 2, 8, 4));
        t.SetColor("font_color", "LineEdit", Text);
        t.SetColor("caret_color", "LineEdit", Text);
        t.SetStylebox("background", "ProgressBar", Box(Feldname.Balken, 4, 0, 0));
        t.SetStylebox("fill", "ProgressBar", new StyleBoxFlat { BgColor = Akzent });
        t.SetColor("font_color", "ProgressBar", Text);
        t.SetStylebox("slider", "HSlider", Box(Feldname.Balken, 4, 0, 4));
        t.SetStylebox("grabber_area", "HSlider", new StyleBoxFlat { BgColor = Akzent, ContentMarginTop = 4, ContentMarginBottom = 4 });
        t.SetStylebox("grabber_area_highlight", "HSlider", new StyleBoxFlat { BgColor = Akzent.Lightened(0.15f), ContentMarginTop = 4, ContentMarginBottom = 4 });
        foreach (var typ in new[] { "ItemList", "Tree" })
        {
            t.SetColor("font_color", typ, Text);
            t.SetColor("font_selected_color", typ, Text);
            t.SetStylebox("panel", typ, Box(Feldname.Balken, 4, 4, 4));
        }

        // Tooltips und Aufklappmenüs als kleine Seite
        t.SetStylebox("panel", "TooltipPanel", Box(Feldname.Seite, 10, 12, 8));
        t.SetColor("font_color", "TooltipLabel", Text);
        t.SetFont("font", "TooltipLabel", Textschrift);
        t.SetStylebox("panel", "PopupMenu", Box(Feldname.Seite, 10, 12, 10));
        t.SetStylebox("hover", "PopupMenu", Box(Feldname.ZeileDrueber, 2, 6, 2));
        t.SetColor("font_color", "PopupMenu", Text);
        t.SetColor("font_hover_color", "PopupMenu", Text);
        return t;
    }

    /// <summary>Knopf als „wichtig“ (grün) oder „Gefahr“ (rot) kennzeichnen, z. B. Bestätigen oder Abreißen.</summary>
    public static void Kennzeichnen(Button k, bool gefahr)
    {
        var feld = gefahr ? Feldname.KnopfGefahr : Feldname.KnopfWichtig;
        k.AddThemeStyleboxOverride("normal", Box(feld, 4, 10, 4));
        k.AddThemeStyleboxOverride("hover", Box(feld, 4, 10, 4));
        foreach (var name in new[] { "font_color", "font_hover_color", "font_pressed_color" }) k.AddThemeColorOverride(name, Colors.White);
    }
}
