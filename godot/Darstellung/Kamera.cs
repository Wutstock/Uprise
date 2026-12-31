using Godot;
using Uprise.Core;

namespace Uprise.Darstellung;

/// <summary>Kamera: Mausrad zoomt in festen Stufen, mittlere Maustaste oder WASD/Pfeiltasten verschieben.</summary>
public partial class Kamera : Camera2D
{
    /// <summary>Zoomstufen laut Bauplan 0.1: ab 100 % bleiben die Pixel scharf. 12,5 % zeigt einen 150-m-Turm ganz (Paket Hochbau).</summary>
    public static readonly float[] Stufen = { 0.125f, 0.25f, 0.5f, 1f, 2f, 4f };

    private const float TastenGeschwindigkeit = 700f; // Bildschirm-Pixel je Sekunde
    private const int Normalstufe = 3; // 100 %
    private int _stufe = Normalstufe;

    public float Faktor => Stufen[_stufe];

    public event Action? Bewegt;

    /// <summary>Breite des Grundstuecks in Metern; die Kamera bleibt in seiner Naehe (64 m Sandkasten, 30 m Motel).</summary>
    public int GelaendeBreiteMeter { get; set; } = Raster.BaugelaendeBreiteMeter;

    public override void _Ready()
    {
        Zoom = new Vector2(Faktor, Faktor);
        Startansicht();
    }

    /// <summary>Start: Bodenlinie knapp ueber der unteren Leiste, links etwas Rand. Nach dem Einstellen der
    /// Oberflaechengroesse noch einmal, weil der sichtbare Ausschnitt dann kleiner ist (T-25).</summary>
    public void Startansicht()
    {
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

    /// <summary>Zeigt einen Weltbereich (Pixel) ganz: groesste Zoomstufe, bei der er zwischen die Leisten passt.</summary>
    public void Zeige(Rect2 welt)
    {
        var sicht = GetViewportRect().Size - new Vector2(80, 260);
        int stufe = 0;
        for (int i = Stufen.Length - 1; i >= 0; i--)
        {
            if (welt.Size.X * Stufen[i] <= sicht.X && welt.Size.Y * Stufen[i] <= sicht.Y) { stufe = i; break; }
        }
        _stufe = Math.Min(stufe, Normalstufe); // nicht naeher als 100 %
        Zoom = new Vector2(Faktor, Faktor);
        // Der Bau sitzt etwas tiefer als die Bildmitte: oben ist Platz fuer die Legende, unten sieht man nur wenig Erde.
        Position = welt.GetCenter() + new Vector2(0, -60 / Faktor);
        Begrenzen();
    }

    /// <summary>Ansicht auf einen Weltpunkt (Pixel) setzen, z. B. „Zur Stelle“ bei einer Warnung.</summary>
    public void Zentriere(Vector2 welt)
    {
        Position = welt;
        Begrenzen();
    }

    public void Verschieben(Vector2 bildschirmPixel)
    {
        Position += bildschirmPixel / Faktor;
        Begrenzen();
    }

    public override void _Process(double delta)
    {
        if (Input.IsKeyPressed(Key.Ctrl)) return; // Strg+S ist Speichern, nicht Kamera
        // T-126: Wer in ein Textfeld tippt (Name des Hauses, Spielstand), bewegt nicht das Spielfeld.
        if (GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit) return;
        var richtung = Vector2.Zero;
        if (Input.IsActionPressed(Tastenbelegung.KameraLinks)) richtung.X -= 1;
        if (Input.IsActionPressed(Tastenbelegung.KameraRechts)) richtung.X += 1;
        if (Input.IsActionPressed(Tastenbelegung.KameraHoch)) richtung.Y -= 1;
        if (Input.IsActionPressed(Tastenbelegung.KameraRunter)) richtung.Y += 1;
        if (richtung != Vector2.Zero) Verschieben(richtung * TastenGeschwindigkeit * (float)delta);
    }

    private void Begrenzen()
    {
        float rand = 20 * Mass.PixelJeMeter;
        Position = new Vector2(
            Math.Clamp(Position.X, -rand, GelaendeBreiteMeter * Mass.PixelJeMeter + rand),
            Math.Clamp(Position.Y, -(Raster.BaugelaendeHoeheMeter * Mass.PixelJeMeter + rand), rand));
        Position = Position.Round();
        Bewegt?.Invoke();
    }
}
