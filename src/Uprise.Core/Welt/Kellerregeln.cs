namespace Uprise.Core.Welt;

/// <summary>
/// Keller (Bauplan 0.7b Teil B, Norman R18 13.12.2026): Aushub je Meter Raumbreite mal Faktor der Bodenart, Bauzeit-Aufschlag.
/// Tiefe Keller bis −5 (Paket Welt und Untergrund, Teil C): je Geschoss eine Forschung, Aushub +50 % je Geschoss unter −1,
/// Sand ab −2 nur mit Verbau, Fels mit Felsbohrer billiger. Werte in <c>Daten/raumarten.json</c> („keller“).
/// </summary>
public sealed record Kellerregeln(double AushubJeMeter, double BauzeitFaktor, IReadOnlyDictionary<string, double> Boden)
{
    /// <summary>Tiefstes erlaubtes Kellergeschoss.</summary>
    public int TiefstesStockwerk { get; init; } = -1;

    /// <summary>Welche Forschung ein Kellergeschoss braucht (z. B. −2 → „bagger1“). −1 braucht keine.</summary>
    public IReadOnlyDictionary<int, string> Tiefen { get; init; } = new Dictionary<int, string>();

    /// <summary>Aushub-Aufschlag je Geschoss unter −1 (0,5 = +50 %).</summary>
    public double AufschlagJeGeschoss { get; init; } = 0.5;

    /// <summary>Bodenart, die ab <see cref="VerbauAbStockwerk"/> nur mit der Forschung <see cref="VerbauForschung"/> gegraben werden darf.</summary>
    public string? VerbauBoden { get; init; }
    public int VerbauAbStockwerk { get; init; } = -2;
    public string? VerbauForschung { get; init; }

    /// <summary>Mit dieser Forschung kostet Fels beim Aushub nur noch <see cref="FelsbohrerFaktor"/>.</summary>
    public string? FelsbohrerForschung { get; init; }
    public double FelsbohrerFaktor { get; init; } = 1;

    /// <summary>Unter dem Grundwasser braucht ein Kellerraum diese Forschung und eine Pumpe mit <see cref="PumpeKw"/> (Teil G).</summary>
    public string? WasserhaltungForschung { get; init; }
    public double PumpeKw { get; init; } = 1;

    /// <summary>Kellerraum-Tiefe, in der die Bodenart zählt (Mitte des Raums) im Geschoss −1.</summary>
    public const double TiefeM = 1.5;

    /// <summary>Mitte eines Kellerraums in Metern unter der Bodenlinie (−1 → 1,5 m, −2 → 4,5 m …).</summary>
    public static double MitteM(int stockwerk, int raumhoeheM) => -stockwerk * raumhoeheM - raumhoeheM / 2.0;

    public double Bodenfaktor(string bodenartId) => Boden.TryGetValue(bodenartId, out double f) ? f : 1;

    /// <summary>Aushub-Faktor fuer das Geschoss: −1 → 1, −2 → 1,5, −3 → 2 …</summary>
    public double Geschossfaktor(int stockwerk) => 1 + AufschlagJeGeschoss * Math.Max(0, -1 - stockwerk);

    /// <summary>Forschung fuer dieses Geschoss oder null.</summary>
    public string? ForschungFuer(int stockwerk) => Tiefen.TryGetValue(stockwerk, out var f) ? f : null;
}
