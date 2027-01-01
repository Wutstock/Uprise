using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>
/// Belohnung für verwinkeltes Bauen (Paket Bauformen, Teil C und D; Norman R46/R47-1): Ein Eckzimmer hat links und rechts
/// freien Raum, ein Terrassenzimmer eine Terrasse direkt daneben. Beides bringt Komfort und im gleichen Maß Preis und
/// Zahlungsbereitschaft (wie die <see cref="Aussicht"/>).
/// </summary>
public sealed class Bauformbonus
{
    private readonly Raumplan _plan;

    public Bauformbonus(Bauformregeln regeln, Raumplan plan)
    {
        Regeln = regeln;
        _plan = plan;
    }

    public Bauformregeln Regeln { get; }

    /// <summary>Was ein Zimmer an einer Stelle bringt (fertig gebaut oder nur geplant).</summary>
    public readonly record struct Gewinn(bool Eckzimmer, bool Terrasse, double Komfort, double Euro);

    /// <summary>Welche Seiten haben genug freien Raum? Für die Sonnen beim Ziehen und fürs Eckzimmer.</summary>
    public (bool Links, bool Rechts) FreieSeiten(int vonM, int bisM, int stockwerk)
    {
        int frei = Regeln.Eckzimmer.FreiM;
        return (_plan.FreierRaum(vonM - frei, vonM, stockwerk), _plan.FreierRaum(bisM, bisM + frei, stockwerk));
    }

    public Gewinn FuerZimmer(int vonM, int bisM, int stockwerk)
    {
        var (links, rechts) = FreieSeiten(vonM, bisM, stockwerk);
        bool ecke = links && rechts;
        bool terrasse = _plan.TerrassenNeben(vonM, bisM, stockwerk).Any(t => t.Benutzbar && _plan.FreiNachOben(t));
        return new Gewinn(ecke, terrasse,
            (ecke ? Regeln.Eckzimmer.Komfort : 0) + (terrasse ? Regeln.Terrasse.Komfort : 0),
            (ecke ? Regeln.Eckzimmer.Euro : 0) + (terrasse ? Regeln.Terrasse.Euro : 0));
    }

    /// <summary>Was ein geplanter Raum bringt: Sonnen an den freien Seiten, sein eigener Gewinn (bei einer Terrasse der fürs
    /// Nachbarzimmer) und wie viele vorhandene Eckzimmer er zubaut.</summary>
    public readonly record struct Vorschau(bool SonneLinks, bool SonneRechts, Gewinn Gewinn, int VerloreneEckzimmer);

    public Vorschau Planen(string artId, int vonM, int bisM, int stockwerk)
    {
        var art = _plan.Katalog[artId];
        var zimmer = _plan.Raeume.Where(r => r.Stockwerk == stockwerk && _plan.Katalog[r.ArtId].IstZimmer).ToList();
        if (art.IstTerrasse)
        {
            int neu = zimmer.Count(r => (r.BisM == vonM || r.VonM == bisM) && !Fuer(r).Terrasse);
            return new Vorschau(false, false, new Gewinn(false, neu > 0, neu * Regeln.Terrasse.Komfort, neu * Regeln.Terrasse.Euro), 0);
        }
        int frei = Regeln.Eckzimmer.FreiM;
        int verloren = zimmer.Count(r => Fuer(r).Eckzimmer
            && (r.Ueberlappt(vonM - frei, bisM, stockwerk) || r.Ueberlappt(vonM, bisM + frei, stockwerk)));
        if (!art.IstZimmer) return new Vorschau(false, false, default, verloren);
        var (links, rechts) = FreieSeiten(vonM, bisM, stockwerk);
        return new Vorschau(links, rechts, FuerZimmer(vonM, bisM, stockwerk), verloren);
    }

    /// <summary>Gewinn eines Raums; alles außer Gästezimmern bekommt nichts.</summary>
    public Gewinn Fuer(Raum r) => _plan.Katalog[r.ArtId].IstZimmer ? FuerZimmer(r.VonM, r.BisM, r.Stockwerk) : default;

    public double Euro(Raum r) => Fuer(r).Euro;

    public double Komfort(Raum r) => Fuer(r).Komfort;
}
