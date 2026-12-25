using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Belegschaft;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Personalakte (Norman 10.12.2026, Spieltest 0.5, T-77; R10-1): Bild im Spielstil, Name, Aufgabe, Alter, Erfahrung,
/// Lohn, angestellt seit, Eigenschaft mit Wirkung und Stimmung. Öffnet per Klick auf einen Namen (Verwaltung, Übersicht);
/// schließt mit ✕, Esc oder Klick daneben.
/// </summary>
public partial class Personalakte : Control
{
    private readonly TextureRect _bild = new()
    {
        CustomMinimumSize = new Vector2(Portraitmaler.Breite * 3, Portraitmaler.Hoehe * 3),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = TextureFilterEnum.Nearest,
    };
    private readonly Label _name = new();
    private readonly RichTextLabel _text = new()
    {
        BbcodeEnabled = true, FitContent = true, ScrollActive = false, CustomMinimumSize = new Vector2(380, 0),
    };

    public Personalakte()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        var hintergrund = new ColorRect { Color = new Color(0, 0, 0, 0.35f), MouseFilter = MouseFilterEnum.Stop };
        hintergrund.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        hintergrund.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true }) Visible = false; }; // Klick daneben
        AddChild(hintergrund);
        var mitte = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        mitte.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(mitte);
        var panel = new PanelContainer();
        Gestalten(panel);
        mitte.AddChild(panel);
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 8);
        panel.AddChild(spalte);
        var kopf = Zeile(8);
        var titel = new Label { Text = T("Personalakte"), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        SchriftSetzen(titel, 15);
        titel.AddThemeColorOverride("font_color", Textblass);
        kopf.AddChild(titel);
        kopf.AddChild(Knopf("✕", T("Schließen (Esc)"), () => Visible = false));
        spalte.AddChild(kopf);
        var inhalt = Zeile(14);
        var rahmen = new PanelContainer();
        rahmen.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color("2a1d14"), ContentMarginLeft = 3, ContentMarginRight = 3, ContentMarginTop = 3, ContentMarginBottom = 3 });
        rahmen.SizeFlagsVertical = SizeFlags.ShrinkBegin; // Bild nicht in die Höhe ziehen
        rahmen.AddChild(_bild);
        inhalt.AddChild(rahmen);
        var rechts = new VBoxContainer();
        SchriftSetzen(_name, 22);
        rechts.AddChild(_name);
        rechts.AddChild(_text);
        inhalt.AddChild(rechts);
        spalte.AddChild(inhalt);
    }

    /// <summary>Wer gerade gezeigt wird (für die Eingabeprobe).</summary>
    internal int? PersonId { get; private set; }

    internal string Text => _name.Text + "\n" + _text.GetParsedText();

    /// <summary>Akte dieser Person zeigen (Team oder Bewerbung); false, wenn es sie nicht gibt.</summary>
    public bool Zeigen(Spielwelt w, int id)
    {
        var p = w.Personal;
        var m = p.Team.FirstOrDefault(x => x.Id == id) ?? p.Bewerber.FirstOrDefault(x => x.Id == id);
        if (m is null) return false;
        PersonId = id;
        _bild.Texture = Portraitmaler.Bild(m, p.Team.Contains(m) && w.Stimmung(m) == Stimmung.Ueberlastet);
        _name.Text = m.Name;
        _text.Text = Stilthema.Farben(AktenText(w, m, imTeam: p.Team.Contains(m)));
        Visible = true;
        return true;
    }

    public static string AktenText(Spielwelt w, Mitarbeiter m, bool imTeam)
    {
        var r = w.Personal.Regeln;
        var s = new System.Text.StringBuilder();
        s.AppendLine(T("[b]{0}[/b] · {1} Jahre", r.Rolle(m.Rolle).Name, m.Alter));
        s.AppendLine(T("[color=#ffffff99]{0}[/color]", r.Rolle(m.Rolle).Aufgabe));
        s.AppendLine(T("Erfahrung: Stufe {0} von 5 · Lohn: {1} am Tag", m.Stufe, Mass.Euro(m.LohnJeTag)));
        int heute = w.Kalender.Tag;
        s.AppendLine(imTeam
            ? T("Angestellt seit Tag {0} ({1})", m.SeitTag, (heute - m.SeitTag) switch { 0 => T("seit heute"), 1 => T("seit 1 Tag"), var n => T("seit {0} Tagen", n) })
            : T("Bewerbung vom Tag {0}", m.SeitTag));
        if (r.Eigenschaft(m.Eigenschaft) is { } e) s.AppendLine(T("Eigenschaft: [b]{0}[/b] – {1}", e.Name, Wirkung(e)));
        else s.AppendLine(T("Eigenschaft: keine besondere"));
        if (imTeam && w.Stimmung(m) is { } st)
            s.AppendLine(st switch
            {
                Stimmung.Entspannt => T("Stimmung: [color=#c8f0c0]😊 entspannt[/color]"),
                Stimmung.Ausgelastet => T("Stimmung: [color=#ffd27a]😐 gut ausgelastet[/color]"),
                _ => T("Stimmung: [color=#ff8a7a]😟 überlastet[/color] – arbeitet 20 % schlechter, eine zweite Kraft würde helfen"),
            });
        if (imTeam && w.Stimmungsfolgen.TageVon(m.Id) is > 0 and var tage)
            s.AppendLine(T("Überlastet seit {0} Tag(en) am Stück; nach {1} Tagen kündigt die Kraft.", tage, w.Stimmungsfolgen.Regeln.KuendigungAbTag));
        return s.ToString().TrimEnd();
    }

    /// <summary>„schneller (+15 %), Lohn −10 %“ aus den Werten der Eigenschaft.</summary>
    private static string Wirkung(Eigenschaft e)
    {
        var teile = new List<string>();
        if (e.Tempo != 0) teile.Add(T("Tempo {0}", Prozent(e.Tempo)));
        if (e.Qualitaet != 0) teile.Add(T("Qualität {0}", Prozent(e.Qualitaet)));
        if (e.Zufriedenheit != 0) teile.Add(T("Gäste an der Rezeption zufriedener {0}", Prozent(e.Zufriedenheit)));
        if (e.Lohn != 0) teile.Add(T("Lohn {0}", Prozent(e.Lohn)));
        return string.Join(", ", teile);
    }

    private static string Prozent(double anteil) => (anteil > 0 ? "+" : "−") + Mass.Prozent(Math.Abs(anteil));
}
