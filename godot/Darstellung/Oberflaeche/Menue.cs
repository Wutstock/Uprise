using Godot;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Grundform fuer Hauptmenue und Pause-Menue (UI-Konzept 2): abgedunkelter Hintergrund, in der Mitte ein Panel mit
/// Ueberschrift und Knoepfen untereinander. Faengt alle Mausklicks ab, damit dahinter nichts gebaut wird.
/// </summary>
public abstract partial class Menue : Control
{
    private readonly VBoxContainer _spalte = new();
    private readonly Label _titel = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Label _untertitel = new() { HorizontalAlignment = HorizontalAlignment.Center, Visible = false };

    protected Menue(string titel, float abdunkeln)
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        var hintergrund = new ColorRect { Color = new Color(0, 0, 0, abdunkeln), MouseFilter = MouseFilterEnum.Ignore };
        hintergrund.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(hintergrund);

        var mitte = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        mitte.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(mitte);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(360, 0) };
        Gestalten(panel);
        mitte.AddChild(panel);
        _spalte.AddThemeConstantOverride("separation", 10);
        panel.AddChild(_spalte);
        _titel.Text = titel;
        SchriftSetzen(_titel, 30);
        _spalte.AddChild(_titel);
        _untertitel.AddThemeColorOverride("font_color", Textblass);
        _spalte.AddChild(_untertitel);
    }

    protected string Untertitel { set { _untertitel.Text = value; _untertitel.Visible = value.Length > 0; } }

    /// <summary>Knopf anhaengen; gibt ihn zurueck, damit er gesperrt oder versteckt werden kann.</summary>
    protected Button Eintrag(string text, string tipp, Action gedrueckt)
    {
        var k = Knopf(text, tipp, gedrueckt);
        k.CustomMinimumSize = new Vector2(0, 40);
        _spalte.AddChild(k);
        return k;
    }

    /// <summary>Beliebiges Element in die Spalte haengen (z. B. eine Auswahl).</summary>
    protected void Hinzufuegen(Control c) => _spalte.AddChild(c);

    /// <summary>Spielversion klein unten ins Menü (Norman 22. und 30.12.2026); die Nummer kommt aus version.json.</summary>
    protected Label Versionszeile()
    {
        var l = new Label { Text = Uprise.Core.Spielversion.Aktuell().Text, HorizontalAlignment = HorizontalAlignment.Center };
        SchriftSetzen(l, 13);
        l.AddThemeColorOverride("font_color", Textblass);
        _spalte.AddChild(l);
        return l;
    }

    /// <summary>Fuer die Eingabeprobe: Mitte eines Knopfs.</summary>
    internal static Vector2 Mitte(Button k) => k.GetGlobalRect().GetCenter();
}
