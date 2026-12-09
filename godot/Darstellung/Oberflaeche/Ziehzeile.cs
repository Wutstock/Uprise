using static Uprise.Core.Texte.Sprache;
using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Eine Zeile, die sich mit der Maus an einen anderen Platz derselben Liste ziehen laesst (Norman 09.12.2026, T-46):
/// links der Griff „⠿“, beim Loslassen meldet <see cref="Abgelegt"/> (von Platz, auf Platz). Die Liste selbst entscheidet,
/// ob das geht (Spielregeln im Kern).
/// </summary>
public partial class Ziehzeile : HBoxContainer
{
    /// <summary>Kennung der Liste; Ziehen geht nur innerhalb derselben Liste.</summary>
    public string Liste { get; set; } = "";
    public int Platz { get; set; }
    public string Vorschau { get; set; } = "";
    public event Action<int, int>? Abgelegt;

    public Ziehzeile()
    {
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = CursorShape.Drag;
        AddThemeConstantOverride("separation", 6);
        TooltipText = T("Ziehen, um die Reihenfolge zu ändern. Der Fortschritt bleibt erhalten.");
        AddChild(new Label { Text = "⠿", MouseFilter = MouseFilterEnum.Pass });
    }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        SetDragPreview(new Label { Text = "⠿ " + Vorschau });
        return new Godot.Collections.Dictionary { { "liste", Liste }, { "platz", Platz } };
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data) =>
        data.VariantType == Variant.Type.Dictionary && data.AsGodotDictionary() is var d && d.ContainsKey("liste")
        && d["liste"].AsString() == Liste;

    public override void _DropData(Vector2 atPosition, Variant data) => Ablegen(data.AsGodotDictionary()["platz"].AsInt32());

    /// <summary>Ohne Maus (Eingabeprobe): die Zeile von Platz <paramref name="von"/> hierher legen.</summary>
    internal void Ablegen(int von)
    {
        if (von != Platz) Abgelegt?.Invoke(von, Platz);
    }
}
