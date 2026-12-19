using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Belegschaft;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Reiter „Personal“ der Verwaltung (UI-Konzept 8; Bauplan 0.4, Abschnitt 12): das Team als Personalakten-Zeilen mit
/// „Entlassen“, darunter die Bewerber mit „Einstellen“. Rueckfrage und Rechnen machen andere; hier wird nur gezeigt und gemeldet.
/// </summary>
public partial class Personalseite : VBoxContainer
{
    private readonly VBoxContainer _team = new();
    private readonly VBoxContainer _bewerber = new();
    private readonly Label _kopf = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Dictionary<int, Button> _knoepfe = new();

    /// <summary>Einstellen gewuenscht (Id des Bewerbers).</summary>
    public event Action<int>? EinstellenGewuenscht;

    /// <summary>Personalakte öffnen (Id, Team oder Bewerbung; T-77).</summary>
    private readonly Dictionary<int, TextureButton> _bilder = new();

    /// <summary>Mitte des Bildes (Eingabeprobe T-89).</summary>
    internal Vector2? BildMitte(int id) => _bilder.TryGetValue(id, out var b) && b.IsInsideTree() ? b.GetGlobalRect().GetCenter() : null;

    public event Action<int>? AkteGewuenscht;

    /// <summary>Entlassen gewuenscht (Id); die Rueckfrage stellt die Oberflaeche.</summary>
    public event Action<int>? EntlassenGewuenscht;

    public Personalseite()
    {
        Name = T("Personal");
        AddThemeConstantOverride("separation", 6);
        AddChild(_kopf);
        AddChild(Ueberschrift(T("Team")));
        AddChild(_team);
        AddChild(Ueberschrift(T("Bewerbungen (neue zu jeder Jahreszeit)")));
        AddChild(_bewerber);
    }

    /// <summary>Nur Bewerbungen dieser Rolle zeigen (T-192); null = alle.</summary>
    public string? Filter { get; set; }

    public void Fuellen(Spielwelt w)
    {
        var p = w.Personal;
        double loehne = p.Team.Sum(m => m.LohnJeTag);
        _kopf.Text = T("{0} Leute, Löhne {1} am Tag · Grundforschung {2:0.0} Punkte am Tag", p.Team.Count, Mass.Euro(loehne), p.Grundforschung)
            + (p.ForscherOhnePlatz(w.Forscherplaetze) is > 0 and var ohne
                ? T("\n⚠ {0} Forscher ohne Arbeitsplatz: Das Planungsbüro braucht 2 m je Platz.", ohne) : "");
        _knoepfe.Clear();
        _namen.Clear();
        _bilder.Clear();
        Leeren(_team);
        foreach (var m in p.Team) _team.AddChild(Akte(p.Regeln, m, T("Entlassen"), () => EntlassenGewuenscht?.Invoke(m.Id),
            w.Stimmung(m) == Uprise.Core.Belegschaft.Stimmung.Ueberlastet));
        Leeren(_bewerber);
        // T-192: vom Plus im Serviceraum aus nur die Bewerbungen dieser Rolle, mit Knopf zurück zu allen.
        var bewerber = Filter is null ? p.Bewerber : p.Bewerber.Where(b => b.Rolle == Filter).ToList();
        if (Filter is not null)
        {
            var zeile = Zeile(8);
            zeile.AddChild(new Label { Text = T("Nur Bewerbungen für: {0}", p.Regeln.Rolle(Filter).Name) });
            zeile.AddChild(Knopf(T("Alle zeigen"), "", () => { Filter = null; Fuellen(w); }));
            _bewerber.AddChild(zeile);
        }
        if (bewerber.Count == 0) _bewerber.AddChild(new Label { Text = T("Gerade keine. Zur nächsten Jahreszeit kommen neue.") });
        foreach (var b in bewerber) _bewerber.AddChild(Akte(p.Regeln, b, T("Einstellen"), () => EinstellenGewuenscht?.Invoke(b.Id)));
    }

    internal Vector2 KnopfMitte(int id) => _knoepfe[id].GetGlobalRect().GetCenter();

    private readonly Dictionary<int, Button> _namen = new();

    /// <summary>Eingabeprobe: Mitte des Namens (öffnet die Akte).</summary>
    internal Vector2 NameMitte(int id) => _namen[id].GetGlobalRect().GetCenter();

    /// <summary>„Doris Klingel · Rezeption · Stufe 1 · gründlich · 22 €/Tag“, Aufgabe als Tipp.</summary>
    private Control Akte(Personalregeln r, Mitarbeiter m, string knopf, Action gedrueckt, bool muede = false)
    {
        var zeile = Zeile(8);
        string eigenschaft = r.Eigenschaft(m.Eigenschaft)?.Name is { } e ? " · " + e : "";
        // T-77: Bild und Name sind ein Knopf, der die Personalakte öffnet.
        // T-89: auch ein Klick aufs Bild öffnet die Akte.
        var bild = new TextureButton
        {
            TextureNormal = Portraitmaler.Bild(m, muede), CustomMinimumSize = new Vector2(32, 40), IgnoreTextureSize = true,
            StretchMode = TextureButton.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.Nearest,
            TooltipText = T("Personalakte öffnen"), MouseDefaultCursorShape = CursorShape.PointingHand,
        };
        bild.Pressed += () => AkteGewuenscht?.Invoke(m.Id);
        _bilder[m.Id] = bild;
        zeile.AddChild(bild);
        var text = Knopf(T("{0} · {1} · Stufe {2}{3} · {4}/Tag", m.Name, r.Rolle(m.Rolle).Name, m.Stufe, eigenschaft, Mass.Euro(m.LohnJeTag)),
            T("Personalakte öffnen. {0}", r.Rolle(m.Rolle).Aufgabe), () => AkteGewuenscht?.Invoke(m.Id));
        UiBaukasten.Zeilenstil(text); // T-86
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _namen[m.Id] = text;
        zeile.AddChild(text);
        var k = Knopf(knopf, "", gedrueckt);
        _knoepfe[m.Id] = k;
        zeile.AddChild(k);
        return zeile;
    }

    private static Label Ueberschrift(string text)
    {
        var l = new Label { Text = text };
        SchriftSetzen(l, 17);
        return l;
    }

    private static void Leeren(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            n.RemoveChild(c);
            c.QueueFree();
        }
    }
}
