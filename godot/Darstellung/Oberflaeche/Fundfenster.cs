using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Pop-up „Fund beim Graben“ (Norman 22.12.2026): Bild, kleine Geschichte, darunter die Wahlen als Knöpfe – Inventar, Händler,
/// Schwarzmarkt (beim Blindgänger: Räumdienst normal oder Express). Über jedem Knopf erscheinen nach kurzer Wartezeit die
/// Auswirkungen, grün was es bringt, rot was es kostet. Schließen ohne Wahl lässt den Fund offen; das Fenster kommt wieder.
/// </summary>
public partial class Fundfenster : AcceptDialog
{
    /// <summary>So lange warten, bis die Auswirkungen über den Knöpfen eingeblendet werden (wie die Tipps an Räumen).</summary>
    private const double Wartezeit = 0.6;

    private Fundbuero? _buero;
    private Fund? _fund;
    private readonly TextureRect _bild = new() { CustomMinimumSize = new Vector2(120, 120), StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
    private readonly Label _titel = new();
    private readonly Label _geschichte = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(560, 0) };
    private readonly Label _ort = new() { Modulate = new Color(1, 1, 1, 0.7f) };
    private readonly HBoxContainer _wahlen = new();
    private readonly Dictionary<Fundwahl, Button> _knoepfe = new();
    private readonly List<Control> _auswirkungen = new();

    /// <summary>Bild zu einer Fundart; null = ohne Bild.</summary>
    public Func<string, Bildausschnitt?> Bild { get; set; } = _ => null;

    public Fundfenster()
    {
        Title = T("Fund beim Graben");
        GetOkButton().Visible = false;
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 12);
        var oben = new HBoxContainer();
        oben.AddThemeConstantOverride("separation", 16);
        oben.AddChild(_bild);
        var text = new VBoxContainer();
        UiBaukasten.SchriftSetzen(_titel, 22);
        text.AddChild(_titel);
        text.AddChild(_geschichte);
        text.AddChild(_ort);
        oben.AddChild(text);
        spalte.AddChild(oben);
        _wahlen.AddThemeConstantOverride("separation", 12);
        _wahlen.Alignment = BoxContainer.AlignmentMode.Center;
        spalte.AddChild(_wahlen);
        AddChild(spalte);
    }

    private static string Wahltext(Fundwahl w) => w switch
    {
        Fundwahl.Inventar => T("Ins Inventar"),
        Fundwahl.Haendler => T("An Händler verkaufen"),
        Fundwahl.Schwarzmarkt => T("Auf dem Schwarzmarkt verkaufen"),
        Fundwahl.Raeumdienst => T("Räumdienst rufen"),
        Fundwahl.Express => T("Räumdienst Express"),
        _ => w.ToString(),
    };

    /// <summary>Zeigt den ältesten offenen Fund, falls es einen gibt und das Fenster nicht schon offen ist.</summary>
    public void Zeigen(Fundbuero buero)
    {
        _buero = buero;
        if (Visible || buero.Offen.Count == 0) return;
        _fund = buero.Offen[0];
        var art = buero.Art(_fund);
        Title = art.Blindgaenger ? T("Alarm auf der Baustelle!") : T("Fund beim Graben!");
        _titel.Text = art.Blindgaenger ? art.Name : T("{0} – Wert {1} €", art.Name, art.WertEuro);
        _geschichte.Text = string.IsNullOrEmpty(art.Geschichte) ? art.Text : art.Geschichte;
        _ort.Text = T("Gefunden bei {0} m, {1}.", _fund.XM, Infotexte.Stockwerk(_fund.Stockwerk));
        _bild.Texture = Bild(art.Id) is { } b ? new AtlasTexture { Atlas = b.Bild, Region = b.Bereich } : null;
        _bild.Visible = _bild.Texture is not null;
        foreach (var c in _wahlen.GetChildren())
        {
            _wahlen.RemoveChild(c);
            c.QueueFree();
        }
        _knoepfe.Clear();
        _auswirkungen.Clear();
        foreach (var wahl in buero.Wahlen(_fund))
        {
            var spalte = new VBoxContainer { CustomMinimumSize = new Vector2(200, 0) };
            spalte.AddThemeConstantOverride("separation", 4);
            var wirkung = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, Modulate = new Color(1, 1, 1, 0) };
            foreach (var a in buero.Auswirkungen(_fund, wahl))
            {
                var l = new Label { Text = (a.Gut ? "▲ " : "▼ ") + a.Text, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(200, 0) };
                l.AddThemeColorOverride("font_color", a.Gut ? UiBaukasten.Okgruen : UiBaukasten.Fehlerrot);
                UiBaukasten.SchriftSetzen(l, 13);
                wirkung.AddChild(l);
            }
            _auswirkungen.Add(wirkung);
            spalte.AddChild(wirkung);
            var w = wahl;
            var knopf = UiBaukasten.Knopf(Wahltext(wahl), "", () => Antworten(w));
            _knoepfe[wahl] = knopf;
            spalte.AddChild(knopf);
            _wahlen.AddChild(spalte);
        }
        ResetSize();
        PopupCentered();
        // Auswirkungen erst nach kurzer Wartezeit einblenden.
        foreach (var w in _auswirkungen)
        {
            var t = w.CreateTween();
            t.TweenInterval(Wartezeit);
            t.TweenProperty(w, "modulate:a", 1f, 0.25);
        }
    }

    private void Antworten(Fundwahl wahl)
    {
        if (_buero is null || _fund is null) return;
        _buero.Entscheiden(_fund.Nr, wahl, out _);
        _fund = null;
        Hide();
        // Nächsten offenen Fund gleich danach zeigen.
        Callable.From(() => Zeigen(_buero)).CallDeferred();
    }

    /// <summary>Für die Eingabeprobe und das Probefoto.</summary>
    internal void Beantworten(Fundwahl wahl)
    {
        if (_knoepfe.TryGetValue(wahl, out var k)) k.EmitSignal(BaseButton.SignalName.Pressed);
    }

    internal bool AuswirkungenSichtbar => _auswirkungen.Count > 0 && _auswirkungen.All(a => a.Modulate.A > 0.99f);
}
