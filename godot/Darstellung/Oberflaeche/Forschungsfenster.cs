using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;
using Uprise.Core.Wissen;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Forschung (UI-Konzept 9; Bauplan 0.4, Abschnitt 12), Taste R: oben die Rate nach Herkunft, darunter jede Forschung als
/// Zeile mit Stand, Uebung und Knopf „Einreihen“ bzw. „Abbrechen“. Das Spiel laeuft weiter. In 0.4 eine Liste statt Baum.
/// </summary>
public partial class Forschungsfenster : Control
{
    private readonly Label _rate = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly VBoxContainer _liste = new();
    /// <summary>Warteschlange zum Umsortieren per Ziehen (T-46).</summary>
    private readonly VBoxContainer _schlange = new();
    private readonly List<Ziehzeile> _ziehzeilen = new();
    private readonly Dictionary<string, Button> _knoepfe = new();
    private Spielwelt? _welt;

    /// <summary>Einreihen (true) oder abbrechen (false).</summary>
    public event Action<string, bool>? Gewuenscht;
    /// <summary>Projekt (Id) an einen neuen Platz der Warteschlange ziehen.</summary>
    public event Action<string, int>? Verschieben;

    public Forschungsfenster()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        var hintergrund = new ColorRect { Color = new Color(0, 0, 0, 0.45f), MouseFilter = MouseFilterEnum.Ignore };
        hintergrund.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(hintergrund);
        var mitte = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        mitte.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(mitte);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(700, 420) };
        Gestalten(panel);
        mitte.AddChild(panel);
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 8);
        panel.AddChild(spalte);
        var kopf = Zeile(8);
        var titel = new Label { Text = T("Forschung"), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        SchriftSetzen(titel, 22);
        kopf.AddChild(titel);
        kopf.AddChild(Knopf("✕", T("Schließen (R oder Esc)"), Schliessen));
        spalte.AddChild(kopf);
        spalte.AddChild(_rate);
        spalte.AddChild(_schlange);
        spalte.AddChild(new HSeparator());
        _liste.AddThemeConstantOverride("separation", 6);
        spalte.AddChild(_liste);
    }

    public void Oeffnen(Spielwelt welt)
    {
        _welt = welt;
        Visible = true;
        Auffrischen();
    }

    public void Schliessen() => Visible = false;

    public void Auffrischen()
    {
        if (!Visible || _welt is null) return;
        var w = _welt;
        double buero = w.Personal.Bueroforschung(w.Forscherplaetze);
        _rate.Text = T("{0:0.0} Punkte am Tag: Grundforschung aller {1} Leute {2:0.0} · Planungsbüro {3:0.0} ({4} Plätze)",
            w.Forschungsrate, w.Personal.Team.Count, w.Personal.Grundforschung, buero, w.Forscherplaetze)
            + T("\nWarteschlange: {0} von {1} Plätzen. Bezahlt wird beim Einreihen; Abbrechen gibt das Geld zurück.",
                w.Forschung.Schlange.Count, w.Forschung.Regeln.Warteschlange);
        foreach (var c in _liste.GetChildren())
        {
            _liste.RemoveChild(c);
            c.QueueFree();
        }
        _knoepfe.Clear();
        foreach (var p in w.Forschung.Regeln.Projekte) _liste.AddChild(ProjektZeile(w, p));
        SchlangeZeigen(w);
    }

    /// <summary>Warteschlange oben, jede Zeile mit Griff „⠿“; die erste laeuft.</summary>
    private void SchlangeZeigen(Spielwelt w)
    {
        foreach (var c in _schlange.GetChildren())
        {
            _schlange.RemoveChild(c);
            c.QueueFree();
        }
        _ziehzeilen.Clear();
        var ids = w.Forschung.Schlange.ToList();
        if (ids.Count == 0) return;
        _schlange.AddChild(new Label { Text = ids.Count > 1 ? T("Warteschlange (zum Umsortieren ziehen):") : T("Warteschlange:") });
        for (int i = 0; i < ids.Count; i++)
        {
            var p = w.Forschung.Regeln.Finde(ids[i])!;
            var zeile = new Ziehzeile { Liste = "forschung", Platz = i, Vorschau = p.Name };
            zeile.AddChild(new Label { Text = T("{0}. {1}", i + 1, Stand(w, p)), MouseFilter = MouseFilterEnum.Pass });
            zeile.Abgelegt += (von, nach) => Verschieben?.Invoke(ids[von], nach);
            zeile.PfeileAnhaengen(ids.Count); // T-87
            _ziehzeilen.Add(zeile);
            _schlange.AddChild(zeile);
        }
    }

    /// <summary>Eingabeprobe: Zeile <paramref name="von"/> der Warteschlange auf Platz <paramref name="nach"/> legen.</summary>
    internal void Ziehen(int von, int nach) => _ziehzeilen[nach].Ablegen(von);

    internal Vector2 KnopfMitte(string id) => _knoepfe[id].GetGlobalRect().GetCenter();

    internal string ZeilenText(string id) => _welt is null ? "" : Stand(_welt, _welt.Forschung.Regeln.Finde(id)!);

    private Control ProjektZeile(Spielwelt w, Forschungsprojekt p)
    {
        var f = w.Forschung;
        var zeile = Zeile(8);
        var text = new Label
        {
            Text = Stand(w, p),
            TooltipText = p.Bringt,
            MouseFilter = MouseFilterEnum.Pass,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        if (f.Erforscht(p.Id)) text.AddThemeColorOverride("font_color", Okgruen);
        zeile.AddChild(text);
        if (!f.Erforscht(p.Id))
        {
            bool drin = f.Schlange.Contains(p.Id);
            string? grund = drin ? null : f.Grund(p.Id);
            var k = Knopf(drin ? T("Abbrechen") : T("Einreihen ({0})", Mass.Euro(p.Euro)), grund ?? p.Bringt, () => Gewuenscht?.Invoke(p.Id, !drin));
            k.Disabled = grund is not null;
            _knoepfe[p.Id] = k;
            zeile.AddChild(k);
        }
        return zeile;
    }

    /// <summary>„Mauerwerk · 12/30 Punkte · läuft, noch 4 Tage · Übung +10“.</summary>
    private static string Stand(Spielwelt w, Forschungsprojekt p)
    {
        var f = w.Forschung;
        if (f.Erforscht(p.Id)) return T("✓ {0} · erforscht", p.Name);
        int platz = f.Schlange.ToList().IndexOf(p.Id);
        string stand = platz switch
        {
            0 => f.TageBisFertig(p.Id, w.Forschungsrate) is { } t ? T("läuft, noch {0:0} Tage", t) : T("läuft, aber niemand forscht"),
            > 0 => T("wartet auf Platz {0}", platz + 1),
            _ => p.Voraussetzungen.Count > 0 && p.Voraussetzungen.Any(v => !f.Erforscht(v))
                ? T("braucht {0}", string.Join(", ", p.Voraussetzungen.Select(v => f.Regeln.Finde(v)?.Name ?? v))) : "",
        };
        string uebung = f.Boost.GetValueOrDefault(p.Id) is > 0 and var b ? T(" · 🔥 Übung +{0:0}", b) : "";
        return T("{0} · {1:0}/{2:0} Punkte", p.Name, f.PunkteVon(p.Id), p.Fp) + (stand == "" ? "" : " · " + stand) + uebung;
    }
}
