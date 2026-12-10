using Godot;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Kurze Texte, die über einem Raum aufsteigen und verblassen (Norman 10.12.2026, Spieltest 0.5, T-74), z. B. „+85 €“
/// in Grün oder „Zufriedenheit ▼“ in Rot. Fängt keine Mausklicks ab.
/// </summary>
public partial class Schwebetexte : Control
{
    private const float Steigen = 46, Dauer = 1.8f, Abstand = 22;

    public Schwebetexte()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Wie viele gerade schweben (für die Eingabeprobe).</summary>
    internal int Anzahl => GetChildCount();

    /// <summary>Text an dieser Bildschirmstelle aufsteigen lassen; nummer = wievielter am selben Raum (stapelt nach oben).</summary>
    public void Zeigen(string text, bool gut, Vector2 stelle, int nummer = 0)
    {
        var l = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        SchriftSetzen(l, 18);
        l.AddThemeColorOverride("font_color", gut ? Okgruen : Fehlerrot);
        l.AddThemeColorOverride("font_outline_color", Colors.Black);
        l.AddThemeConstantOverride("outline_size", 5);
        AddChild(l);
        var groesse = l.GetCombinedMinimumSize();
        l.Position = stelle - new Vector2(groesse.X / 2, groesse.Y + nummer * Abstand);
        var tween = l.CreateTween().SetParallel();
        tween.TweenProperty(l, "position:y", l.Position.Y - Steigen, Dauer).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Sine);
        tween.TweenProperty(l, "modulate:a", 0f, Dauer * 0.5f).SetDelay(Dauer * 0.5f);
        tween.Chain().TweenCallback(Callable.From(l.QueueFree));
    }
}
