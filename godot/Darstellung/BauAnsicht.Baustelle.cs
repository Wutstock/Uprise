using Godot;
using Uprise.Core.Effekte;

namespace Uprise.Darstellung;

/// <summary>
/// Lebendige Baustelle (Norman 25.12.2026, OF-041): Bauarbeiter an den laufenden Aufträgen (einer hämmert, einer trägt ein
/// Brett hin und her) und ein Gerüst, das mit dem Fortschritt des Raums wächst. Wo die Leute stehen, rechnet
/// <see cref="Baustellenleben"/>; hier wird nur gemalt. Die Leute bewegen sich nur, wenn die Zeit läuft.
/// </summary>
public partial class BauAnsicht
{
    private readonly Baustellenleben _baustelle = new(Effektregeln.Standard().Baustelle);

    /// <summary>Anteil der Raumhöhe, den das Gerüst eines Raums im Bau schon hat (1 ohne Auftrag).</summary>
    private float Geruestanteil(int raumId) =>
        Baufirma?.Auftraege.FirstOrDefault(a => a.RaumId == raumId) is { } a ? (float)_baustelle.Geruestanteil(a.Fortschritt) : 1f;

    private void ZeichneBauarbeiter()
    {
        if (Baufirma is null || Raeume is null || Grafik is null || StatikAnsicht || VersorgungAnsicht) return;
        var regeln = _baustelle.Regeln;
        foreach (var p in _baustelle.Plaetze(Baufirma.InArbeit, Raeume.Finde, Raeume.Katalog.RaumhoeheM))
        {
            double x = p.XM;
            bool links = p.NachLinks;
            int spalte;
            if (p.Haemmert) spalte = 1 + Grafiksatz.ArbeiterLaufbilder + (int)(_spielfeldMs / regeln.HaemmernMs + p.Nummer) % 4;
            else
            {
                // Hin und her tragen: Dreieck-Weg über die Laufweite, Blick in Laufrichtung.
                double weg = _spielfeldMs / 1000.0 * 0.9 + p.Nummer;
                double phase = weg / regeln.LaufweiteM % 2;
                x += regeln.LaufweiteM * (phase < 1 ? phase : 2 - phase) - regeln.LaufweiteM / 2;
                links = phase >= 1;
                spalte = 1 + (int)(_spielfeldMs / regeln.LaufMs + p.Nummer) % Grafiksatz.ArbeiterLaufbilder;
            }
            var boden = Mass.ZuPixel(x, p.BodenM);
            if (!_sicht.HasPoint(boden)) continue;
            if (Grafik.Arbeiter(p.Nummer, spalte) is not { } g) return;
            var ziel = new Rect2(boden.X - Grafiksatz.ArbeiterFussX, boden.Y - g.Bereich.Size.Y, g.Bereich.Size);
            if (links) DrawSetTransformMatrix(new Transform2D(0, new Vector2(-1, 1), 0, new Vector2(2 * boden.X, 0)));
            DrawTextureRectRegion(g.Bild, ziel, g.Bereich);
            if (links) DrawSetTransformMatrix(Transform2D.Identity);
        }
    }

    /// <summary>Hat die Baustelle gerade Leute? Dann laufend neu zeichnen, damit sie sich bewegen.</summary>
    internal bool BaustelleLebt => Baufirma is { } b && b.InArbeit.Count > 0;
}
