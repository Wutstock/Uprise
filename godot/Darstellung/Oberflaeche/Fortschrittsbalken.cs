using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Fortschritt als Schauglas (Norman 30.12.2026, T-218): Die Füllung läuft innerhalb des dunklen Rahmens, nicht darüber, und wird
/// dort sichtbar voller. Die Prozentzahl steht bei Bedarf darauf.
/// </summary>
public partial class Fortschrittsbalken : Control
{
    private const float Rand = 2;
    private static readonly Color Rahmen = new("2a1a10");
    private static readonly Color Leer = new("6e4a2a");
    private static readonly Color Voll = new("f0b030");
    private readonly bool _mitZahl;
    private double _anteil;

    /// <param name="mitZahl">Prozentzahl in den Balken schreiben.</param>
    public Fortschrittsbalken(Vector2 groesse, bool mitZahl)
    {
        _mitZahl = mitZahl;
        CustomMinimumSize = groesse;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Pass;
    }

    /// <summary>Fortschritt von 0 bis 1.</summary>
    public double Anteil
    {
        get => _anteil;
        set
        {
            double neu = Math.Clamp(value, 0, 1);
            if (neu == _anteil) return;
            _anteil = neu;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var innen = Innen;
        DrawRect(new Rect2(Vector2.Zero, Size), Rahmen);
        DrawRect(innen, Leer);
        var f = Fuellung;
        if (f.Size.X > 0)
        {
            DrawRect(f, Voll);
            DrawRect(new Rect2(f.Position, new Vector2(f.Size.X, 1)), Voll.Lightened(0.5f)); // Lichtkante
        }
        if (!_mitZahl) return;
        var schrift = GetThemeDefaultFont();
        int groesse = UiBaukasten.Schrift(13);
        string text = $"{Math.Floor(_anteil * 100):0}%";
        var platz = schrift.GetStringSize(text, HorizontalAlignment.Left, -1, groesse);
        var ort = new Vector2(Mathf.Round((Size.X - platz.X) / 2), Mathf.Round(Size.Y / 2 + groesse * 0.35f));
        DrawStringOutline(schrift, ort, text, HorizontalAlignment.Left, -1, groesse, 4, Rahmen);
        DrawString(schrift, ort, text, HorizontalAlignment.Left, -1, groesse, Colors.White);
    }

    private Rect2 Innen => new Rect2(Vector2.Zero, Size).Grow(-Rand);

    /// <summary>Der gefüllte Teil, immer innerhalb des Rahmens.</summary>
    internal Rect2 Fuellung => new(Innen.Position, new Vector2(Mathf.Round(Innen.Size.X * (float)_anteil), Innen.Size.Y));
}
