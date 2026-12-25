using static Uprise.Core.Texte.Sprache;
using Godot;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Großes „PAUSE“ oben in der Mitte, solange die Zeit steht (Norman, T-08: Pause muss man sofort sehen).
/// Klicks gehen durch, es zeigt nur an.
/// </summary>
public partial class Pauseanzeige : PanelContainer
{
    public Pauseanzeige()
    {
        Gestalten(this, Rahmenart.Planke);
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        GrowHorizontal = GrowDirection.Both;
        OffsetTop = 104; // unter Kopf- und Statusleiste
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        var text = new Label
        {
            Text = T("II  PAUSE  ·  {0} = weiter", Tastenbelegung.Name(Tastenbelegung.Pause)),
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        SchriftSetzen(text, 30);
        text.AddThemeColorOverride("font_color", Warngelb);
        AddChild(text);
    }

    public void Zeigen(bool pause) => Visible = pause;
}
