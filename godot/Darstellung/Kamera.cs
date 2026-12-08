using Godot;
using Uprise.Core;

namespace Uprise.Darstellung;

/// <summary>Kamera: Mausrad zoomt in festen Stufen, mittlere Maustaste oder WASD/Pfeiltasten verschieben.</summary>
public partial class Kamera : Camera2D
{
    /// <summary>Zoomstufen laut Bauplan 0.1: ab 100 % bleiben die Pixel scharf.</summary>
    public static readonly float[] Stufen = { 0.25f, 0.5f, 1f, 2f, 4f };

    private const float TastenGeschwindigkeit = 700f; // Bildschirm-Pixel je Sekunde
    private int _stufe = 2;

    public float Faktor => Stufen[_stufe];

    public event Action? Bewegt;

    public override void _Ready()
    {
        Zoom = new Vector2(Faktor, Faktor);
        // Start: Bodenlinie knapp ueber der unteren Leiste, links etwas Rand.
        var groesse = GetViewportRect().Size;
        Position = new Vector2(groesse.X / 2 - 2 * Mass.PixelJeMeter, -(groesse.Y / 2 - 130));
    }

    public void ZoomUm(int richtung, Vector2 bildschirmPunkt)
    {
        int neu = Math.Clamp(_stufe + richtung, 0, Stufen.Length - 1);
        if (neu == _stufe) return;
        var mitte = GetViewportRect().Size / 2;
        var weltVorher = Position + (bildschirmPunkt - mitte) / Faktor;
        _stufe = neu;
        Zoom = new Vector2(Faktor, Faktor);
        Position = weltVorher - (bildschirmPunkt - mitte) / Faktor;
        Begrenzen();
    }

    public void Verschieben(Vector2 bildschirmPixel)
    {
        Position += bildschirmPixel / Faktor;
        Begrenzen();
    }

    public override void _Process(double delta)
    {
        if (Input.IsKeyPressed(Key.Ctrl)) return;
        var richtung = Vector2.Zero;
        if (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left)) richtung.X -= 1;
        if (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right)) richtung.X += 1;
        if (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up)) richtung.Y -= 1;
        if (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down)) richtung.Y += 1;
        if (richtung != Vector2.Zero) Verschieben(richtung * TastenGeschwindigkeit * (float)delta);
    }

    private void Begrenzen()
    {
        float rand = 20 * Mass.PixelJeMeter;
        Position = new Vector2(
            Math.Clamp(Position.X, -rand, Raster.BaugelaendeBreiteMeter * Mass.PixelJeMeter + rand),
            Math.Clamp(Position.Y, -(Raster.BaugelaendeHoeheMeter * Mass.PixelJeMeter + rand), rand));
        Position = Position.Round();
        Bewegt?.Invoke();
    }
}
