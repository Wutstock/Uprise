using static Uprise.Core.Texte.Sprache;
using Godot;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Kleine, unauffällige Meldungen links unten, wer gekommen und wer gegangen ist (Norman 10.12.2026, T-78): „Rucksacktourist
/// in Zimmer Einfach“. Klick springt zum Zimmer; jede Meldung verblasst nach wenigen Sekunden von selbst.
/// </summary>
public partial class Gaestemeldungen : VBoxContainer
{
    private const double Dauer = 6, Ausblenden = 1;
    private const int Hoechstens = 4;
    private readonly Dictionary<Button, double> _rest = new();

    /// <summary>Klick auf eine Meldung: zu dieser Stelle (Meter).</summary>
    public event Action<double, double>? ZurStelle;

    public Gaestemeldungen()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        GrowVertical = GrowDirection.Begin;
        OffsetLeft = 12;
        OffsetBottom = -96;
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 2);
    }

    /// <summary>Neue Meldung; <paramref name="ankunft"/> = jemand kam an (grün), sonst ging jemand (grau).</summary>
    public void Melden(string text, bool ankunft, double xM, double yM)
    {
        var knopf = Knopf((ankunft ? "→ " : "← ") + text, T("Klick: zum Zimmer springen"), () => ZurStelle?.Invoke(xM, yM));
        knopf.Flat = true;
        knopf.Alignment = HorizontalAlignment.Left;
        SchriftSetzen(knopf, 13);
        knopf.AddThemeColorOverride("font_color", ankunft ? Okgruen : new Color("c8c8c8"));
        AddChild(knopf);
        _rest[knopf] = Dauer;
        while (_rest.Count > Hoechstens)
        {
            var aeltester = _rest.OrderBy(p => p.Value).First().Key;
            _rest.Remove(aeltester);
            aeltester.QueueFree();
        }
    }

    internal int Anzahl => _rest.Count;

    public override void _Process(double delta)
    {
        foreach (var knopf in _rest.Keys.ToList())
        {
            double rest = _rest[knopf] - delta;
            if (rest <= 0)
            {
                _rest.Remove(knopf);
                knopf.QueueFree();
                continue;
            }
            _rest[knopf] = rest;
            knopf.Modulate = new Color(1, 1, 1, (float)Math.Min(1, rest / Ausblenden));
        }
    }
}
