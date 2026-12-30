using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;
using Uprise.Core.Wissen;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Forschung (UI-Konzept 9; Bauplan 0.4, Abschnitt 12), Taste R: oben links die Rate nach Herkunft, oben rechts die Reihenfolge
/// der Warteschlange (Norman 30.12.2026), darunter jede Forschung als
/// Zeile mit Stand, Uebung und Knopf „Einreihen“ bzw. „Abbrechen“. Das Spiel laeuft weiter. Umschaltbar auf den Tech-Baum (0.7b).
/// </summary>
public partial class Forschungsfenster : Control
{
    private readonly Label _rate = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly VBoxContainer _liste = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly ScrollContainer _listenRahmen = new() { CustomMinimumSize = Inhalt, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, Visible = false };

    /// <summary>Aufgeklappte Themen in der Liste (anfangs das erste).</summary>
    private HashSet<string>? _offen;
    /// <summary>Warteschlange zum Umsortieren per Ziehen (T-46).</summary>
    private readonly Forschungsschlange _schlange = new();
    private readonly Dictionary<string, Button> _knoepfe = new();
    /// <summary>Tech-Baum (Bauplan 0.7b Teil E) statt der Liste, umschaltbar.</summary>
    private readonly Forschungsbaumansicht _baum = new();
    private readonly ScrollContainer _baumRahmen = new() { CustomMinimumSize = Inhalt };
    /// <summary>Platz für die Reihenfolge oben rechts; bei langer Schlange wird darin gescrollt.</summary>
    private readonly ScrollContainer _schlangeRahmen = new()
    {
        CustomMinimumSize = new Vector2(430, 166), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
    };
    /// <summary>Gleiche Größe für Liste und Baum, damit das Fenster beim Umschalten stehen bleibt.</summary>
    private static readonly Vector2 Inhalt = new(1100, 400);
    private Button? _umschalter;
    private Spielwelt? _welt;

    /// <summary>Zeigt das Fenster gerade den Baum?</summary>
    internal bool BaumSichtbar => _baumRahmen.Visible;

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
        // T-205 (Normans Test 0.9 Teil 2): erst der Baum, die Liste per Knopf.
        _umschalter = Knopf(T("Liste"), T("Zwischen Liste und Tech-Baum umschalten"), BaumUmschalten);
        kopf.AddChild(_umschalter);
        kopf.AddChild(Knopf("✕", T("Schließen (R oder Esc)"), Schliessen));
        spalte.AddChild(kopf);
        var oben = Zeile(16);
        _rate.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        oben.AddChild(_rate);
        oben.AddChild(new VSeparator());
        _schlange.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _schlangeRahmen.AddChild(_schlange);
        oben.AddChild(_schlangeRahmen);
        spalte.AddChild(oben);
        _schlange.Verschieben += (id, platz) => Verschieben?.Invoke(id, platz);
        spalte.AddChild(new HSeparator());
        _liste.AddThemeConstantOverride("separation", 6);
        _listenRahmen.AddChild(_liste);
        spalte.AddChild(_listenRahmen);
        _baumRahmen.AddChild(_baum);
        _baum.Gewuenscht += (id, ja) => Gewuenscht?.Invoke(id, ja);
        spalte.AddChild(_baumRahmen);
    }

    /// <summary>Liste ↔ Baum.</summary>
    internal void BaumUmschalten()
    {
        _baumRahmen.Visible = !_baumRahmen.Visible;
        _listenRahmen.Visible = !_baumRahmen.Visible;
        if (_umschalter is not null) _umschalter.Text = _baumRahmen.Visible ? T("Liste") : T("Baum");
        Auffrischen();
    }

    public void Oeffnen(Spielwelt welt)
    {
        _welt = welt;
        Visible = true;
        Auffrischen();
    }

    public void Schliessen() => Visible = false;

    /// <summary>Weg zu einer Forschung im Baum hervorheben (Eingabeprobe und Probefoto; im Spiel durch Überfahren).</summary>
    internal void PfadZeigen(string id) => _baum.Hervorheben(id);

    internal IReadOnlySet<string> Pfad => _baum.Pfad;

    internal Vector2 FeldMitte(string id) => _baum.FeldMitte(id);

    /// <summary>Verschieben aus der Übersicht (T-147) über denselben Weg wie im Fenster.</summary>
    internal void VerschiebenAusloesen(string id, int platz) => Verschieben?.Invoke(id, platz);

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
        // T-163 (Normans Test 0.8): Liste nach Themen, jede Gruppe zum Aufklappen; Kopf zeigt „erforscht / alle“.
        var regeln = w.Forschung.Regeln;
        _offen ??= new HashSet<string>(regeln.Themen.Take(1).Select(t => t.Id));
        var bekannt = regeln.Themen.Select(t => t.Id).ToHashSet();
        foreach (var (id, name) in regeln.Themen.Select(t => (t.Id, t.Name)).Append(("", T("Sonstiges"))))
        {
            var projekte = regeln.Projekte.Where(p => id == "" ? !bekannt.Contains(p.Thema) : p.Thema == id).ToList();
            if (projekte.Count == 0) continue;
            bool offen = _offen.Contains(id);
            int fertig = projekte.Count(p => w.Forschung.Erforscht(p.Id));
            var kopf = Knopf(T("{0} {1}  ({2} von {3} erforscht)", offen ? "▾" : "▸", name, fertig, projekte.Count), T("Aufklappen oder zuklappen"), () =>
            {
                if (!_offen.Remove(id)) _offen.Add(id);
                Auffrischen();
            });
            kopf.Alignment = HorizontalAlignment.Left;
            _liste.AddChild(kopf);
            if (offen)
                foreach (var p in projekte) _liste.AddChild(ProjektZeile(w, p));
        }
        if (_baumRahmen.Visible) _baum.Zeigen(w);
        _schlange.Zeigen(w);
    }

    /// <summary>Eingabeprobe: Zeile <paramref name="von"/> der Warteschlange auf Platz <paramref name="nach"/> legen.</summary>
    internal void Ziehen(int von, int nach) => _schlange.Ziehen(von, nach);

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
        if (f.Erforscht(p.Id)) text.AddThemeColorOverride("font_color", Gut);
        // T-206: Icon vor dem Text.
        zeile.AddChild(new TextureRect
        {
            Texture = Forschungsbilder.Bild(p.Id), TextureFilter = TextureFilterEnum.Nearest, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, CustomMinimumSize = new Vector2(24, 24), MouseFilter = MouseFilterEnum.Ignore,
        });
        zeile.AddChild(text);
        if (!f.Erforscht(p.Id))
        {
            bool drin = f.Schlange.Contains(p.Id);
            string? grund = drin ? null : f.GrundMitPfad(p.Id);
            var pfad = f.FehlenderPfad(p.Id);
            var k = Knopf(drin ? T("Abbrechen") : pfad.Count > 1 ? T("Einreihen mit {0} davor ({1})", pfad.Count - 1, Mass.Euro(pfad.Sum(x => x.Euro)))
                    : T("Einreihen ({0})", Mass.Euro(p.Euro)), grund ?? p.Bringt + PfadText(f, p.Id), () => Gewuenscht?.Invoke(p.Id, !drin));
            k.Disabled = grund is not null;
            _knoepfe[p.Id] = k;
            zeile.AddChild(k);
        }
        return zeile;
    }

    /// <summary>Hinweis im Tipp, was automatisch davor eingereiht wird (Norman 30.12.2026); leer, wenn nichts fehlt.</summary>
    internal static string PfadText(Forschungsabteilung f, string id)
    {
        var pfad = f.FehlenderPfad(id);
        return pfad.Count <= 1 ? "" : "\n" + T("Klick reiht automatisch davor ein: {0}. Zusammen {1}.",
            string.Join(", ", pfad.SkipLast(1).Select(x => x.Name)), Mass.Euro(pfad.Sum(x => x.Euro)));
    }

    /// <summary>„Mauerwerk · 12/30 Punkte · läuft, noch 4 Tage · Übung +10“.</summary>
    internal static string Stand(Spielwelt w, Forschungsprojekt p)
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
