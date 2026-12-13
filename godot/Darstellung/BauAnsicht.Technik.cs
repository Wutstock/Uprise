using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Stufe 0.7b, Teil C (Emre): Kellerräume bekommen dicke Wände aus Erdreich und Beton, damit man sieht: Das liegt unter der
/// Erde. Generator und Wassertank sind Pixelbilder (werkzeuge/grafik, raeume.py „technik“).
/// </summary>
public partial class BauAnsicht
{
    private static readonly Color Kellerwand = new("6b6259");
    private static readonly Color Erdreich = new("4a3a2a");

    /// <summary>Meter in Pixel.</summary>
    private static float M(float meter) => meter * Mass.PixelJeMeter;

    private void ZeichneTechnik()
    {
        if (Raeume is null || Kamera is null) return;
        int h = Raeume.Katalog.RaumhoeheM;
        foreach (var r in Raeume.Raeume)
        {
            var f = RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, h);
            if (r.Stockwerk < 0)
            {
                // Erdreich ringsum, darin die Kellerwand (0,25 m).
                DrawRect(f.Grow(M(0.35f)), Erdreich with { A = 0.6f }, false, M(0.3f));
                DrawRect(f, Kellerwand, false, M(0.2f));
            }
        }
    }
}
