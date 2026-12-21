using Uprise.Core.Versagen;
using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Versorgung;

/// <summary>
/// Grundwasser (Paket Welt und Untergrund, Teil G; R30 Norman 21.12.2026): Ein Kellerraum unter dem Spiegel braucht Strom
/// für seine Pumpe. Fehlt er, läuft der Raum voll und ist gesperrt, bis wieder Strom da ist.
/// </summary>
public sealed class Grundwasser : ISpielsystem
{
    private readonly Raumplan _plan;
    private readonly Versorgungssystem _versorgung;

    public Grundwasser(Raumplan plan, Versorgungssystem versorgung)
    {
        _plan = plan;
        _versorgung = versorgung;
    }

    public void Fortschreiten(double stunden, List<Meldung> meldungen) => Pruefen(meldungen);

    public void NachAenderung(List<Meldung> meldungen) => Pruefen(meldungen);

    /// <summary>Setzt für jeden Kellerraum „vollgelaufen“ passend zum Pumpenstrom; meldet jeden Wechsel.</summary>
    public void Pruefen(List<Meldung> meldungen)
    {
        int h = _plan.Katalog.RaumhoeheM;
        foreach (var r in _plan.Raeume.Where(r => !r.ImBau && (r.Ueberflutet || _plan.ImGrundwasser(r))).ToList())
        {
            bool nass = _plan.ImGrundwasser(r) && !_versorgung.HatStrom(r);
            if (nass == r.Ueberflutet) continue;
            _plan.Aendern(r with { Ueberflutet = nass });
            string name = _plan.Katalog[r.ArtId].Name;
            double x = (r.VonM + r.BisM) / 2.0, y = r.BodenM(h) + 1.5;
            meldungen.Add(nass
                ? new Meldung(Meldungsart.Warnung, T("„{0}“ läuft voll: Die Pumpe hat keinen Strom. Der Raum ist gesperrt, bis wieder Strom da ist.", name), x, y)
                : new Meldung(Meldungsart.Hinweis, T("„{0}“ ist wieder trocken: Die Pumpe läuft.", name), x, y));
        }
    }
}
