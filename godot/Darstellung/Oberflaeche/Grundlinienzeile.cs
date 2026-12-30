using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Zeile, in der alle Texte auf derselben Grundlinie stehen (Norman 30.12.2026, T-217: der Kontostand saß höher als der Rest).
/// Zeichen aus der Ersatzschrift (▲, ★, ⚡) machen eine Textzeile höher und verschieben sonst den Text beim Mittigsetzen.
/// Ausgerichtet werden Labels und flache Knöpfe; Knöpfe mit Rahmen bleiben mittig.
/// </summary>
public partial class Grundlinienzeile : HBoxContainer
{
    private readonly TextLine _messung = new();

    /// <summary>Nach diesem Knopf richten sich alle anderen.</summary>
    public Button? Bezug { get; set; }

    public Grundlinienzeile(int abstand)
    {
        AddThemeConstantOverride("separation", abstand);
        SortChildren += Ausrichten;
    }

    private void Ausrichten()
    {
        if (Bezug is null || !Bezug.Visible) return;
        float ziel = Grundlinie(Bezug, "0");
        foreach (var kind in GetChildren())
        {
            if (kind is not Control { Visible: true } c || kind is not (Label or Button { Flat: true })) continue;
            string text = c is Label l ? l.Text : ((Button)c).Text;
            if (text.Length > 0) c.Position = new Vector2(c.Position.X, Mathf.Round(ziel - Grundlinie(c, text)));
        }
    }

    /// <summary>Abstand der Grundlinie von der Oberkante des Elements, wenn der Text darin senkrecht mittig steht.</summary>
    private float Grundlinie(Control c, string text)
    {
        _messung.Clear();
        _messung.AddString(text, c.GetThemeFont("font"), c.GetThemeFontSize("font_size"));
        var kasten = c.GetThemeStylebox("normal");
        float oben = kasten.GetMargin(Side.Top), unten = kasten.GetMargin(Side.Bottom);
        return oben + (c.Size.Y - oben - unten - _messung.GetSize().Y) / 2 + _messung.GetLineAscent();
    }

    /// <summary>Baselines der Einträge (für die Eingabeprobe): alle gleich, sonst steht etwas schief.</summary>
    internal IReadOnlyList<float> Grundlinien => GetChildren().OfType<Control>().Where(c => c.Visible && c is Label or Button { Flat: true })
        .Select(c => (c, Text: c is Label l ? l.Text : ((Button)c).Text)).Where(x => x.Text.Length > 0)
        .Select(x => x.c.Position.Y + Grundlinie(x.c, x.Text)).ToList();
}
