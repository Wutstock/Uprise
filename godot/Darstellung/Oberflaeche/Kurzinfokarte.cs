using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Info am Mauszeiger (T-13): erst ein Kringel, der sich füllt, dann eine kleine Karte neben dem Mauszeiger. Nimmt keine
/// Mausklicks an, damit darunter weiter gebaut und ausgewählt werden kann.
/// </summary>
public partial class Kurzinfokarte : Control
{
    private const float Radius = 9;
    private static readonly Color RingFarbe = new(1f, 0.85f, 0.3f);
    private readonly PanelContainer _karte = new() { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
    private readonly Label _text = new() { MouseFilter = MouseFilterEnum.Ignore };
    private double _fortschritt;

    public Kurzinfokarte()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
        _karte.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.08f, 0.09f, 0.11f, 0.94f), BorderColor = RingFarbe,
            BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
            ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 6, ContentMarginBottom = 6,
        });
        _karte.AddChild(_text);
        AddChild(_karte);
    }

    private Vector2 _maus;

    /// <summary>Kringel mit diesem Fortschritt (0 = aus) oder, mit Text, die Karte.</summary>
    public void Zeigen(Vector2 maus, double fortschritt, string? text)
    {
        _maus = maus;
        _fortschritt = text is null ? fortschritt : 0;
        _karte.Visible = text is not null;
        if (text is not null)
        {
            _text.Text = text;
            _karte.ResetSize();
            var bild = GetViewportRect().Size;
            var pos = maus + new Vector2(20, 20);
            if (pos.X + _karte.Size.X > bild.X - 8) pos.X = maus.X - 20 - _karte.Size.X;
            if (pos.Y + _karte.Size.Y > bild.Y - 64) pos.Y = maus.Y - 20 - _karte.Size.Y;
            _karte.Position = pos;
        }
        QueueRedraw();
    }

    public void Verbergen() => Zeigen(Vector2.Zero, 0, null);

    internal bool KarteOffen => _karte.Visible;

    internal string Text => _text.Text;

    public override void _Draw()
    {
        if (_fortschritt <= 0.05) return;
        var mitte = _maus + new Vector2(16, 16);
        DrawArc(mitte, Radius, 0, Mathf.Tau, 24, new Color(0, 0, 0, 0.5f), 4);
        DrawArc(mitte, Radius, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * (float)_fortschritt, 24, RingFarbe, 3);
    }
}
