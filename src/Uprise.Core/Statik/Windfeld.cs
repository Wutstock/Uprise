namespace Uprise.Core.Statik;

/// <summary>Ein Feld für einen Windverband: links unten bis rechts oben, zwischen zwei senkrechten Teilen (Paket Hochbau, R45-1).</summary>
public sealed record Windfeld(Punkt LinksUnten, Punkt RechtsOben)
{
    /// <summary>
    /// Das Feld unter der Maus: das Stockwerk an dieser Höhe zwischen der nächsten Stütze oder Wand links und rechts, die über
    /// das ganze Stockwerk läuft. Null, wenn auf einer Seite keine steht.
    /// </summary>
    public static Windfeld? Suche(IEnumerable<Bauteil> bauteile, double xMeter, double yMeter)
    {
        if (yMeter < 0) return null;
        int unten = (int)(yMeter / Raster.StockwerkMeter) * Raster.StockwerkMeter * Punkt.ViertelJeMeter;
        int oben = unten + Raster.StockwerkMeter * Punkt.ViertelJeMeter;
        double maus = xMeter * Punkt.ViertelJeMeter;
        int? links = null, rechts = null;
        foreach (var b in bauteile)
        {
            if (!b.IstSenkrecht || b.Start.Y > unten || b.Ende.Y < oben) continue;
            if (b.Start.X <= maus) links = Math.Max(links ?? b.Start.X, b.Start.X);
            else rechts = Math.Min(rechts ?? b.Start.X, b.Start.X);
        }
        return links is { } l && rechts is { } r ? new Windfeld(new Punkt(l, unten), new Punkt(r, oben)) : null;
    }
}
