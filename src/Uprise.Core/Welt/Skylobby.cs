namespace Uprise.Core.Welt;

/// <summary>Werte der Skylobby aus <c>Daten/skylobby.json</c> (Norman R32, 22.12.2026; Konzept docs/Leyla_Inhalt/Konzept_Skylobby.md).</summary>
public sealed record Skylobbyregeln(string Raumart, double Freizeit, double ReichweiteWegmeter, double Komfort, int KomfortEtagen,
    double Ruf, int FundPlaetze, double FundFaktor)
{
    public static Skylobbyregeln Standard() => Datenquelle.Json<Skylobbyregeln>(Datenquelle.Text("skylobby.json"));
}

/// <summary>
/// Die Skylobby (Norman R32, 22.12.2026): eine offene Etage hoch im Turm für alle Gäste. Sie wirkt nur, wenn sie fertig und
/// benutzbar ist, auf ihrer Etage ein Aufzug hält und sie Strom hat (S2, Norman 26.12.2026): Freizeit für Gäste in Wegreichweite, Komfort für Zimmer auf den Etagen
/// darüber und darunter, Ruf als Wahrzeichen. Funde zählen dort mehr (<see cref="Fundbuero"/>). Wo und wie oft sie gebaut
/// werden darf, steht in raumarten.json (abStockwerk, einmalig, brauchtAufzug).
/// </summary>
public sealed class Skylobby
{
    private readonly Raumplan _plan;

    public Skylobby(Skylobbyregeln regeln, Raumplan plan)
    {
        Regeln = regeln;
        _plan = plan;
    }

    public Skylobbyregeln Regeln { get; }

    /// <summary>Kommt genug Strom an? Ohne Strom ist die Skylobby zu (S2, Norman 26.12.2026).</summary>
    public Func<Raum, bool> HatStrom { get; set; } = _ => true;

    /// <summary>Hält auf dieser Etage ein Aufzug (fertiges Aufzugstück)?</summary>
    public bool AufzugHaelt(int stockwerk) =>
        _plan.Raeume.Any(r => r.Stockwerk == stockwerk && !r.ImBau && _plan.Katalog[r.ArtId].IstAufzug);

    /// <summary>Die Skylobby, die gerade wirkt, oder null.</summary>
    public Raum? Wirksam => _plan.Raeume.FirstOrDefault(r => r.ArtId == Regeln.Raumart && r.Benutzbar && AufzugHaelt(r.Stockwerk) && HatStrom(r));

    /// <summary>Warum eine gebaute Skylobby nicht wirkt (für die Info), oder null.</summary>
    public string? Grund(Raum lobby) => !lobby.Benutzbar ? null
        : !AufzugHaelt(lobby.Stockwerk) ? Texte.Sprache.T("Kein Aufzug hält auf dieser Etage: Gäste kommen nicht hin.")
        : HatStrom(lobby) ? null : Texte.Sprache.T("Kein Strom: Die Skylobby ist zu und wirkt nicht.");

    /// <summary>Freizeit-Zuschlag für ein Zimmer in Wegreichweite.</summary>
    public double Freizeit(Raum zimmer) =>
        Wirksam is { } l && _plan.Wegmeter(zimmer, l) is double weg && weg <= Regeln.ReichweiteWegmeter ? Regeln.Freizeit : 0;

    /// <summary>Komfort für Zimmer auf den Etagen um die Skylobby (ruhiger Treffpunkt in der Nähe).</summary>
    public double Komfort(Raum zimmer) =>
        Wirksam is { } l && zimmer.Stockwerk != l.Stockwerk && Math.Abs(zimmer.Stockwerk - l.Stockwerk) <= Regeln.KomfortEtagen ? Regeln.Komfort : 0;

    /// <summary>Ruf als Wahrzeichen, solange sie wirkt.</summary>
    public double Ruf => Wirksam is null ? 0 : Regeln.Ruf;
}
