using Godot;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>Ein Eintrag im Rechtsklick-Menue. <paramref name="Gefahr"/> = rot und ganz unten; ohne Aktion nur Anzeige.</summary>
/// <paramref name="Karte"/>: Gerätekarte mit Nutzen und Kosten, erscheint beim Überfahren neben dem Menü (T-166).
public sealed record Kontexteintrag(string Text, Action? Aktion = null, bool Gefahr = false, string? Tipp = null, Bilanz? Karte = null);

/// <summary>
/// Rechtsklick-Menue als Liste (UI-Konzept 4): Ueberschrift, Eintraege, Gefaehrliches rot ganz unten. Esc oder ein Klick
/// daneben schliesst es. Entscheidet nichts: welche Eintraege es gibt, sagt <see cref="Werkzeuge.Kontextaktionen"/>.
/// </summary>
public partial class Kontextmenue : PanelContainer
{
    private readonly Label _titel = new();
    private readonly VBoxContainer _liste = new();
    private readonly List<Button> _knoepfe = new();
    /// <summary>Gerätekarte rechts neben dem Menü (T-166), nur solange die Maus auf einem Eintrag mit Karte steht.</summary>
    private readonly PanelContainer _kartenrahmen = new() { Visible = false, TopLevel = true, MouseFilter = MouseFilterEnum.Ignore };
    private readonly Bilanzkarte _karte = new("Geraetekarte", 300);

    public Kontextmenue()
    {
        Gestalten(this);
        Visible = false;
        var spalte = new VBoxContainer();
        AddChild(spalte);
        _titel.AddThemeColorOverride("font_color", Warngelb);
        spalte.AddChild(_titel);
        spalte.AddChild(_liste);
        Gestalten(_kartenrahmen);
        _kartenrahmen.AddChild(_karte);
        AddChild(_kartenrahmen);
    }

    private void KarteZeigen(Button knopf, Bilanz karte)
    {
        _karte.Setzen(karte);
        _kartenrahmen.Size = Vector2.Zero;
        _kartenrahmen.Visible = true;
        var bild = GetViewportRect().Size;
        var groesse = _kartenrahmen.GetCombinedMinimumSize();
        var r = GetGlobalRect();
        float x = r.End.X + 6 + groesse.X <= bild.X ? r.End.X + 6 : r.Position.X - groesse.X - 6;
        float y = Math.Clamp(knopf.GetGlobalRect().Position.Y, 4, Math.Max(4, bild.Y - groesse.Y - 4));
        _kartenrahmen.Position = new Vector2(x, y);
    }

    /// <summary>Text der gerade gezeigten Gerätekarte (Eingabeprobe); leer, wenn keine offen ist.</summary>
    internal string KartenText => _kartenrahmen.Visible ? _karte.Text : "";

    public void Zeigen(Vector2 bildschirm, string titel, IEnumerable<Kontexteintrag> eintraege)
    {
        foreach (var k in _liste.GetChildren())
        {
            _liste.RemoveChild(k);
            k.QueueFree();
        }
        _knoepfe.Clear();
        _titel.Text = titel;
        foreach (var e in eintraege.OrderBy(e => e.Gefahr))
        {
            var knopf = Knopf(e.Text, e.Tipp ?? "", () =>
            {
                Schliessen();
                e.Aktion?.Invoke();
            });
            knopf.Alignment = HorizontalAlignment.Left;
            knopf.Flat = e.Aktion is null;
            knopf.Disabled = e.Aktion is null;
            if (e.Gefahr) knopf.AddThemeColorOverride("font_color", Fehlerrot);
            if (e.Karte is { } karte)
            {
                knopf.MouseEntered += () => KarteZeigen(knopf, karte);
                knopf.MouseExited += () => _kartenrahmen.Visible = false;
                knopf.MouseFilter = MouseFilterEnum.Stop; // auch ausgegraute Einträge zeigen ihre Karte
            }
            _liste.AddChild(knopf);
            _knoepfe.Add(knopf);
        }
        Size = Vector2.Zero;
        Visible = true;
        // Am Mauszeiger, aber nie aus dem Bild ragen.
        var bild = GetViewportRect().Size;
        var groesse = GetCombinedMinimumSize();
        Position = new Vector2(Math.Min(bildschirm.X + 4, bild.X - groesse.X - 4), Math.Min(bildschirm.Y + 4, bild.Y - groesse.Y - 4));
    }

    /// <summary>Ein Klick daneben schliesst das Menue, auch ueber anderen Fenstern; ein Linksklick tut dann sonst nichts.</summary>
    public override void _Input(InputEvent ereignis)
    {
        if (!Visible || ereignis is not InputEventMouseButton { Pressed: true } klick || GetGlobalRect().HasPoint(klick.Position)) return;
        Schliessen();
        if (klick.ButtonIndex == MouseButton.Left) GetViewport().SetInputAsHandled();
    }

    /// <summary>Schliessen; true, wenn es offen war.</summary>
    public bool Schliessen()
    {
        bool offen = Visible;
        Visible = false;
        _kartenrahmen.Visible = false;
        return offen;
    }

    internal IReadOnlyList<string> Texte => _knoepfe.Select(k => k.Text).ToList();

    internal string Titel => _titel.Text;

    internal Vector2 EintragMitte(string anfang) =>
        _knoepfe.First(k => k.Text.StartsWith(anfang, StringComparison.Ordinal)).GetGlobalRect().GetCenter();
}
