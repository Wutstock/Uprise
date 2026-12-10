using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Hilfe;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Liste direkt unter dem runden Warnsymbol oben (T-83) (Norman 09.12.2026, R6-2, T-45): die dringenden Probleme, dringendstes zuerst.
/// Linksklick springt zur Stelle, Rechtsklick blendet den Eintrag einen Spieltag aus. Nur Anzeige; was ein Problem ist,
/// sagt <see cref="Problemliste"/>, was ausgeblendet ist, <see cref="Warnliste"/>.
/// </summary>
public partial class Warnanzeige : PanelContainer
{
    private readonly VBoxContainer _liste = new();
    private readonly List<(Problem Problem, Button Knopf)> _eintraege = new();

    /// <summary>Linksklick auf einen Eintrag mit Ort.</summary>
    public event Action<Problem>? Gewaehlt;

    /// <summary>Rechtsklick: einen Spieltag ausblenden.</summary>
    public event Action<Problem>? Ausblenden;

    public Warnanzeige()
    {
        Gestalten(this);
        Infoanzeige.Unter(this); // T-83: direkt unter dem ⚠-Knopf
        Visible = false;
        var spalte = new VBoxContainer();
        AddChild(spalte);
        var kopf = new Label { Text = T("Dringend · Klick = hinspringen · Rechtsklick = einen Tag ausblenden") };
        SchriftSetzen(kopf, 13);
        kopf.AddThemeColorOverride("font_color", Warngelb);
        spalte.AddChild(kopf);
        spalte.AddChild(_liste);
    }

    /// <summary>Liste neu fuellen (nur wenn sich etwas geaendert hat, damit Klicks nicht verloren gehen).</summary>
    public void Zeigen(IReadOnlyList<Problem> probleme)
    {
        if (probleme.Select(p => p.Text).SequenceEqual(_eintraege.Select(e => e.Problem.Text))) return;
        foreach (var k in _liste.GetChildren()) k.QueueFree();
        _eintraege.Clear();
        if (probleme.Count == 0)
        {
            _liste.AddChild(new Label { Text = T("Gerade nichts Dringendes.") });
            return;
        }
        foreach (var p in probleme)
        {
            var problem = p;
            var k = Knopf("⚠ " + p.Text, p.XMeter is null ? T("Rechtsklick: einen Spieltag ausblenden") : T("Klick: hinspringen · Rechtsklick: einen Spieltag ausblenden"),
                () => Gewaehlt?.Invoke(problem));
            k.Alignment = HorizontalAlignment.Left;
            k.GuiInput += e =>
            {
                if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true })
                {
                    Ausblenden?.Invoke(problem);
                    k.AcceptEvent();
                }
            };
            _eintraege.Add((p, k));
            _liste.AddChild(k);
        }
    }

    public void Umschalten() => Visible = !Visible;

    /// <summary>Fuer die Eingabeprobe.</summary>
    internal IReadOnlyList<string> Texte => _eintraege.Select(e => e.Problem.Text).ToList();
    internal Vector2 EintragMitte(int i) => _eintraege[i].Knopf.GetGlobalRect().GetCenter();
}
