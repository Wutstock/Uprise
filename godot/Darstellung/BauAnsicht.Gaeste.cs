using Godot;
using Uprise.Core.Gaeste;

namespace Uprise.Darstellung;

/// <summary>
/// Gaeste als einfache Pixelfiguren (Bauplan 0.4, Abschnitt 11.2; Platzhalter-Grafik): wer wohnt, steht in seinem Zimmer;
/// wer gerade ankommt, steht kurz an der Rezeption. Laufwege kommen spaeter (Annahme E-A5).
/// </summary>
public partial class BauAnsicht
{
    private static readonly Color Rucksackfarbe = new("e0a040");
    private static readonly Color Standardfarbe = new("5aa0e0");
    private static readonly Color Hautfarbe = new("f0c8a0");

    public Gaestesystem? Gaeste { get; set; }

    private void ZeichneGaeste()
    {
        if (Gaeste is not { Aktiv: true } || Raeume is null) return;
        int h = Raeume.Katalog.RaumhoeheM;
        var rezeption = Raeume.Raeume.FirstOrDefault(r => r.ArtId == "rezeption" && r.Benutzbar);
        var amTresen = Gaeste.AnDerRezeption.Select(g => g.Id).ToHashSet();
        int nebeneinander = 0;
        foreach (var g in Gaeste.Gaeste)
        {
            Rect2 f;
            float versatz;
            if (amTresen.Contains(g.Id) && rezeption is not null)
            {
                f = RaumFlaeche(rezeption.VonM, rezeption.BisM, rezeption.Stockwerk, h);
                versatz = 0.25f + 0.18f * nebeneinander++;
            }
            else if (Raeume.Finde(g.ZimmerId) is { } zimmer)
            {
                f = RaumFlaeche(zimmer.VonM, zimmer.BisM, zimmer.Stockwerk, h);
                versatz = 0.72f;
            }
            else continue;
            Figur(new Vector2(f.Position.X + f.Size.X * Math.Min(0.9f, versatz), f.End.Y), g.KlasseId == "rucksack" ? Rucksackfarbe : Standardfarbe);
        }
    }

    /// <summary>Kleine Figur, Fuesse auf <paramref name="boden"/>: Beine, Koerper, Kopf (1,7 m hoch).</summary>
    private void Figur(Vector2 boden, Color farbe)
    {
        float m = Mass.PixelJeMeter;
        float b = 0.45f * m;
        DrawRect(new Rect2(boden.X - b / 2, boden.Y - 0.8f * m, b, 0.8f * m), farbe.Darkened(0.45f));
        DrawRect(new Rect2(boden.X - b / 2, boden.Y - 1.4f * m, b, 0.65f * m), farbe);
        DrawCircle(new Vector2(boden.X, boden.Y - 1.58f * m), 0.2f * m, Hautfarbe);
    }
}
