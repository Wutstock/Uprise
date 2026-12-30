using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Warteschlange der Forschung zum Umsortieren per Ziehen (T-46, T-87). Steht im Forschungsfenster und seit Normans Test
/// vom 12.12.2026 (T-147) auch in der Übersicht unter „Wird geforscht“, genau wie die Bauliste unter „Wird gebaut“.
/// Baut sich nur neu, wenn sich Reihenfolge oder Stand ändern, damit ein Ziehen nicht abbricht.
/// </summary>
public partial class Forschungsschlange : VBoxContainer
{
    private readonly List<Ziehzeile> _ziehzeilen = new();
    private readonly bool _mitTitel;
    private string _zuletzt = "\0";
    private double _bisNaechstes;

    public Forschungsschlange(bool mitTitel = true) => _mitTitel = mitTitel;

    /// <summary>Woher die Welt kommt, wenn die Liste sich selbst auffrischt (Übersicht).</summary>
    public Func<Spielwelt?>? Welt { get; set; }

    /// <summary>Projekt (Id) an einen neuen Platz ziehen.</summary>
    public event Action<string, int>? Verschieben;

    public override void _Process(double delta)
    {
        _bisNaechstes -= delta;
        if (_bisNaechstes > 0 || !IsVisibleInTree() || Welt?.Invoke() is not { } w) return;
        _bisNaechstes = 0.5;
        Zeigen(w);
    }

    public void Zeigen(Spielwelt w)
    {
        var ids = w.Forschung.Schlange.ToList();
        var texte = ids.Select(id => Forschungsfenster.Stand(w, w.Forschung.Regeln.Finde(id)!)).ToList();
        var kurz = ids.Select(id => Kurz(w, id)).ToList();
        string jetzt = string.Join("\n", texte.Concat(kurz));
        if (jetzt == _zuletzt) return;
        _zuletzt = jetzt;
        foreach (var c in GetChildren())
        {
            RemoveChild(c);
            c.QueueFree();
        }
        _ziehzeilen.Clear();
        if (_mitTitel)
            AddChild(new Label
            {
                Text = ids.Count == 0 ? T("Reihenfolge: noch nichts eingereiht.\nEin Klick auf eine Forschung reiht sie ein.")
                    : ids.Count > 1 ? T("Reihenfolge (zum Umsortieren ziehen):") : T("Reihenfolge:"),
            });
        if (ids.Count == 0) return;
        for (int i = 0; i < ids.Count; i++)
        {
            var p = w.Forschung.Regeln.Finde(ids[i])!;
            var zeile = new Ziehzeile { Liste = "forschung", Platz = i, Vorschau = p.Name };
            var text = new Label
            {
                Text = T("{0}. {1}", i + 1, kurz[i]), MouseFilter = MouseFilterEnum.Pass, SizeFlagsHorizontal = SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(150, 0), // T-209: ohne Mindestbreite blieb vom Namen nur „1. S“
                ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, TooltipText = texte[i],
            };
            if (!_mitTitel) UiBaukasten.SchriftSetzen(text, 13);
            zeile.AddChild(text);
            // T-194 (Normans Test 0.9): Fortschritt als Schauglas mit Prozent wie in der Bauliste (T-151).
            var balken = new ProgressBar
            {
                CustomMinimumSize = new Vector2(44, 14), SizeFlagsVertical = SizeFlags.ShrinkCenter, MaxValue = 100, ShowPercentage = true,
                MouseFilter = MouseFilterEnum.Pass, Value = p.Fp <= 0 ? 100 : Math.Clamp(100 * w.Forschung.PunkteVon(p.Id) / p.Fp, 0, 100),
            };
            balken.AddThemeFontSizeOverride("font_size", 10);
            zeile.AddChild(balken);
            zeile.Abgelegt += (von, nach) => Verschieben?.Invoke(ids[von], nach);
            zeile.PfeileAnhaengen(ids.Count);
            _ziehzeilen.Add(zeile);
            AddChild(zeile);
        }
    }

    /// <summary>„Elektrik 1 · noch 4 Tage“: Name und wann sie fertig ist, der Rest steht im Tipp.</summary>
    private static string Kurz(Spielwelt w, string id)
    {
        string name = w.Forschung.Regeln.Finde(id)!.Name;
        return w.Forschung.TageBisFertig(id, w.Forschungsrate) is { } tage ? T("{0} · fertig in {1:0} Tagen", name, tage) : name;
    }

    /// <summary>Eingabeprobe: Zeile <paramref name="von"/> auf Platz <paramref name="nach"/> legen.</summary>
    internal void Ziehen(int von, int nach) => _ziehzeilen[nach].Ablegen(von);
}
