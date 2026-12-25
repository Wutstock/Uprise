using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Kurzes Blinken an einer Stelle, z. B. nach dem Sprung mit der Leertaste zu einer Meldung (Norman, T-09):
/// zwei Sekunden ein pulsierender gelber Ring, damit man sofort sieht, worum es geht.
/// </summary>
public partial class BauAnsicht
{
    public const double HervorhebungSekunden = 2.0;
    private const float RingRadiusPx = 46;

    private Vector2? _hervorhebung;
    private double _hervorhebungRest;

    /// <summary>Blinken an diesem Weltpunkt (Pixel) beginnen.</summary>
    public void Hervorheben(Vector2 welt)
    {
        _hervorhebung = welt;
        _hervorhebungRest = HervorhebungSekunden;
        QueueRedraw();
    }

    /// <summary>Laeuft gerade ein Blinken? Fuer die Eingabeprobe.</summary>
    internal bool HebtHervor => _hervorhebung is not null;

    private long _letzterTakt;
    private Vector2 _letzteKamera;
    private float _letzterFaktor;

    /// <summary>Beim letzten Zeichnen war ein Teil kurz vor dem Bruch: weiter neu zeichnen, damit es blinkt (T-37).</summary>
    internal bool WarntGerade { get; private set; }

    /// <summary>Zeit weiterzaehlen und neu zeichnen, solange es blinkt (auch in der Pause).</summary>
    /// <param name="tempo">Spieltempo (0 = Pause): Figuren auf dem Spielfeld bewegen sich nur, wenn die Zeit läuft (T-99).</param>
    public void HervorhebungWeiter(double delta, int tempo = 1)
    {
        _spielfeldMs += delta * 1000 * tempo;
        // Kamera bewegt oder gezoomt: neu zeichnen, weil nur der sichtbare Ausschnitt gezeichnet wird (D-03).
        if (Kamera is not null && (Kamera.Position != _letzteKamera || Kamera.Faktor != _letzterFaktor))
        {
            _letzteKamera = Kamera.Position;
            _letzterFaktor = Kamera.Faktor;
            QueueRedraw();
        }
        EffekteWeiter(delta);
        if (WarntGerade || GeldFehltBlinkt || (tempo > 0 && Niederschlag) || EffekteLeben || (tempo > 0 && BaustelleLebt)) QueueRedraw();
        // Figuren laufen als Daumenkino (DR 1.5): bei laufender Zeit je neuem Laufbild neu zeichnen.
        // Gaeste wechseln alle paar Sekunden ihren Platz im Zimmer (T-80).
        long takt = tempo > 0 ? (long)(_spielfeldMs / Uprise.Core.Gaeste.Figurenweg.MsJeBild) : Spielfeldtakt;
        if (takt != _letzterTakt)
        {
            _letzterTakt = takt;
            QueueRedraw();
        }
        if (_hervorhebung is null) return;
        _hervorhebungRest -= delta;
        if (_hervorhebungRest <= 0) _hervorhebung = null;
        QueueRedraw();
    }

    private void ZeichneHervorhebung()
    {
        if (_hervorhebung is not { } ort || Kamera is null) return;
        float k = Kamera.Faktor;
        // Drei Pulse in zwei Sekunden: der Ring zieht sich zusammen und blendet dabei auf.
        float phase = (float)((HervorhebungSekunden - _hervorhebungRest) * 1.5 % 1.0);
        float radius = RingRadiusPx * (1.4f - 0.6f * phase) / k;
        var farbe = AuswahlFarbe with { A = 0.35f + 0.6f * phase };
        DrawArc(ort, radius, 0, Mathf.Tau, 48, Colors.Black with { A = farbe.A * 0.6f }, 7 / k);
        DrawArc(ort, radius, 0, Mathf.Tau, 48, farbe, 4 / k);
    }
}
