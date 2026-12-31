namespace Uprise.Core.Welt;

/// <summary>
/// Wie lange die Baufirma braucht: Höhenaufschlag, Aufschlag im Keller und was der Baukran davon wegnimmt (Paket Hochbau).
/// Die Bauzeit wird beim Auftrag festgelegt; ein Kran hilft also allen Aufträgen, die nach ihm kommen.
/// </summary>
public sealed class Bauzeit
{
    private readonly Raumkatalog _raumarten;

    public Bauzeit(Raumkatalog raumarten) => _raumarten = raumarten;

    /// <summary>Der Baukran des Spiels; ohne ihn gelten die normalen Zeiten.</summary>
    public Baukran? Kran { get; set; }

    private bool KranDa => Kran is { Steht: true };

    /// <summary>Aufschlag für Arbeiten weit oben; mit Kran keiner.</summary>
    public double Hoehenfaktor(int stockwerk) => KranDa ? 1 : Raumbau.Hoehenfaktor(stockwerk);

    /// <summary>Aufschlag für einen Raum: im Keller ×1,5, oben der Höhenaufschlag.</summary>
    public double Raumfaktor(int stockwerk) => stockwerk < 0 ? _raumarten.Keller.BauzeitFaktor : Hoehenfaktor(stockwerk);

    /// <summary>Stahlteile hebt der Kran doppelt so schnell an ihren Platz.</summary>
    public double Materialfaktor(string materialId) => KranDa && Kran!.Regeln.Stahl.Contains(materialId) ? Kran.Regeln.StahlZeitfaktor : 1;
}
