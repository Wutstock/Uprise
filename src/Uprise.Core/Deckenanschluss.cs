namespace Uprise.Core;

/// <summary>
/// Eine Decke hängt im Bild 0,5 m unter ihrer Linie (Zwischenboden, Oberkante = Fußboden). Wer eine Stütze oder Wand
/// bis an die sichtbare Unterkante zieht, meint die Decke (Norman 11.12.2026, Test 0.6, T-119): Solche Enden rasten
/// auf die Deckenlinie und tragen ab dort. Ältere Spielstände werden beim Laden genauso gerade gezogen.
/// </summary>
public static class Deckenanschluss
{
    /// <summary>Dicke der Decke unter ihrer Linie in Viertelmetern.</summary>
    public const int DickeViertel = 2;

    /// <summary>Liegt der Punkt (Viertelmeter) im Band einer Decke? Dann deren Linie (Y), sonst null.</summary>
    public static int? Linie(IEnumerable<Bauteil> teile, double x, double y) =>
        teile.Where(b => b.Art == BauteilArt.Decke && x >= b.Start.X && x <= b.Ende.X
                && y < b.Start.Y && y >= b.Start.Y - DickeViertel)
            .Select(b => (int?)b.Start.Y).OrderBy(l => l).FirstOrDefault();

    /// <summary>Senkrechte Teile, die knapp unter einer Decke enden, bis an die Deckenlinie verlängern.</summary>
    public static Bauteil Anschliessen(Bauteil teil, IReadOnlyList<Bauteil> alle)
    {
        if (!teil.IstSenkrecht) return teil;
        return Linie(alle, teil.Ende.X, teil.Ende.Y) is { } linie && linie > teil.Ende.Y
            ? teil with { Ende = teil.Ende with { Y = linie } }
            : teil;
    }

    /// <summary>Ab so viel Ziehen nach oben (Viertelmeter) springt eine Stütze bis zur nächsten Decke (T-140).</summary>
    public const int SprungAbViertel = 4;

    /// <summary>
    /// Stütze nach oben gezogen (Norman 12.12.2026, Test 0.7, T-140): ab 1 m springt das Ende bis unter die nächste Decke,
    /// man muss sie nicht mehr durch den ganzen Raum ziehen. Ein bloßer Klick baut nichts (sonst baut jeder Klick daneben).
    /// </summary>
    public static Punkt StuetzeHoch(IEnumerable<Bauteil> teile, Punkt start, Punkt ende) =>
        ende.X == start.X && ende.Y - start.Y >= SprungAbViertel
            && BisZurDecke(teile, start, Raster.StockwerkMeter * Punkt.ViertelJeMeter) is { } oben && oben.Y > ende.Y
            ? oben
            : ende;

    /// <summary>
    /// Nächste Decke über dem Fußpunkt (T-140): vom Fußpunkt senkrecht bis zur nächsten Decke darüber,
    /// höchstens <paramref name="hoechstensViertel"/> hoch. Null, wenn darüber keine Decke liegt.
    /// </summary>
    public static Punkt? BisZurDecke(IEnumerable<Bauteil> teile, Punkt fuss, int hoechstensViertel) =>
        teile.Where(b => b.Art == BauteilArt.Decke && fuss.X >= b.Start.X && fuss.X <= b.Ende.X
                && b.Start.Y > fuss.Y && b.Start.Y - fuss.Y <= hoechstensViertel)
            .Select(b => (int?)b.Start.Y).OrderBy(l => l).FirstOrDefault() is { } linie
            ? new Punkt(fuss.X, linie)
            : null;
}
