namespace Uprise.Core.Welt;

/// <summary>
/// Ein Arbeitsschritt der Baufirma: ein Bauteil setzen, (ohne Teil) einen Raum ausbauen, eine Leitung verlegen oder eine Zwischendecke einbauen.
/// Geplante Teile tragen negative IDs; die echte ID vergibt das <see cref="Bauwerk"/>, wenn das Teil fertig ist.
/// </summary>
/// <param name="LeitungId">Stufe 0.5: dieser Schritt verlegt die (geplante) Leitung mit dieser ID.</param>
/// <param name="ZwischendeckeRaumId">Stufe 0.5: dieser Schritt baut eine Zwischendecke in den Raum.</param>
/// <param name="OfenRaumId">Stufe 0.5: dieser Schritt baut einen Holzofen in den Raum.</param>
/// <param name="Heizkoerper">Paket Heizarten: statt des Holzofens kommt dieser Heizkörper in den Raum <paramref name="OfenRaumId"/>.</param>
/// <param name="AufwertenTeilId">Normans Test 0.9 (T-195): dieser Schritt baut das stehende Teil in <paramref name="AufwertenMaterial"/> neu.</param>
/// <param name="AufwertenLeitungId">Paket Stromnetz: dieser Schritt legt die Leitung in <paramref name="AufwertenMaterial"/> neu.</param>
public sealed record Bauschritt(Bauteil? Teil, double Stunden, double PreisEuro, int? LeitungId = null, int? ZwischendeckeRaumId = null,
    int? OfenRaumId = null, int? AufwertenTeilId = null, string? AufwertenMaterial = null, Heizkoerper Heizkoerper = Heizkoerper.Keiner,
    int? AufwertenLeitungId = null)
{
    public bool IstAusbau => Teil is null && LeitungId is null && ZwischendeckeRaumId is null && OfenRaumId is null && AufwertenTeilId is null
        && AufwertenLeitungId is null;
}

/// <summary>
/// Ein Bauauftrag (Bauplan 0.4, Abschnitt 8): ein einzelnes Tragwerksteil oder ein Raum mit seinem Standard-Tragwerk.
/// Die Schritte laufen nacheinander (erst Stuetzen, dann Decke, dann Ausbau).
/// </summary>
public sealed class Bauauftrag
{
    public Bauauftrag(int id, string titel, IReadOnlyList<Bauschritt> schritte, int? raumId = null)
    {
        Id = id;
        Titel = titel;
        Schritte = schritte;
        RaumId = raumId;
    }

    public int Id { get; }

    public string Titel { get; }

    public IReadOnlyList<Bauschritt> Schritte { get; }

    /// <summary>Der Raum (im Bau), den dieser Auftrag fertigstellt; null bei einem einzelnen Tragwerksteil.</summary>
    public int? RaumId { get; }

    /// <summary>Der Schritt, an dem gerade gearbeitet wird.</summary>
    public int Index { get; internal set; }

    /// <summary>Schon gearbeitete Stunden am aktuellen Schritt.</summary>
    public double StundenImSchritt { get; internal set; }

    public bool Fertig => Index >= Schritte.Count;

    public Bauschritt? Aktuell => Fertig ? null : Schritte[Index];

    public double GesamtStunden => Schritte.Sum(s => s.Stunden);

    public double RestStunden => Fertig ? 0 : Schritte.Skip(Index).Sum(s => s.Stunden) - StundenImSchritt;

    /// <summary>Anteil fertig, 0 bis 1.</summary>
    public double Fortschritt => GesamtStunden <= 0 ? 1 : 1 - RestStunden / GesamtStunden;

    /// <summary>Teile, die noch nicht stehen (fuer Ansicht und Kollisionspruefung).</summary>
    public IEnumerable<Bauteil> OffeneTeile => Schritte.Skip(Index).Where(s => s.Teil is not null).Select(s => s.Teil!);

    public double PreisEuro => Schritte.Sum(s => s.PreisEuro);

    /// <summary>Preis der Schritte, die schon fertig sind.</summary>
    public double GebautEuro => Schritte.Take(Index).Sum(s => s.PreisEuro);
}
