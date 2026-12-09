namespace Uprise.Core.Welt;

/// <summary>
/// Ein Arbeitsschritt der Baufirma: ein Bauteil setzen oder (ohne Teil) einen Raum ausbauen.
/// Geplante Teile tragen negative IDs; die echte ID vergibt das <see cref="Bauwerk"/>, wenn das Teil fertig ist.
/// </summary>
public sealed record Bauschritt(Bauteil? Teil, double Stunden, double PreisEuro)
{
    public bool IstAusbau => Teil is null;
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
