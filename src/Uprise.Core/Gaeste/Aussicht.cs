using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>
/// Aussicht höherer Zimmer (Bauplan 0.9 Teil D, Norman R24-2 und Auflage 17.12.2026): ab einem Stockwerk je Stockwerk mehr
/// Preis und im gleichen Maß mehr Zahlungsbereitschaft, dazu Komfort. So sind obere Zimmer teurer und zugleich beliebter.
/// </summary>
public sealed class Aussicht
{
    public int AbStockwerk { get; set; } = 2;
    public double EuroJeStockwerk { get; set; } = 1;
    public double HoechstensEuro { get; set; } = 5;
    public double KomfortJeStockwerk { get; set; } = 3;
    public double HoechstensKomfort { get; set; } = 15;

    /// <summary>Wie viele Stockwerke Aussicht das Stockwerk zählt: 2. Stock = 1, 3. Stock = 2 … (darunter 0).</summary>
    public int Stufen(int stockwerk) => Math.Max(0, stockwerk - AbStockwerk + 1);

    public double Euro(int stockwerk) => Math.Min(HoechstensEuro, Stufen(stockwerk) * EuroJeStockwerk);

    public double Komfort(int stockwerk) => Math.Min(HoechstensKomfort, Stufen(stockwerk) * KomfortJeStockwerk);

    /// <summary>Nur Zimmer haben Aussicht.</summary>
    public double Euro(Raum r) => IstZimmer(r) ? Euro(r.Stockwerk) : 0;

    public double Komfort(Raum r) => IstZimmer(r) ? Komfort(r.Stockwerk) : 0;

    private static bool IstZimmer(Raum r) => r.ArtId.StartsWith("zimmer", StringComparison.Ordinal);
}
