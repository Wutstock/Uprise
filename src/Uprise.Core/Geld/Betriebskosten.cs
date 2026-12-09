using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Welt;

namespace Uprise.Core.Geld;

/// <summary>
/// Laufende Kosten um 0:00 fuer den Tag, der gerade zu Ende ging (Bauplan 0.4, Abschnitt 10; Zahlenpaket 7.3): Loehne, Pacht,
/// Wartung und Strom je Raum, Reinigung der Gemeinschaftsraeume, Materialunterhalt. Alles × Kosten-Faktor der Schwierigkeit.
/// Kosten je belegter Nacht kommen mit den Gaesten (Teil E).
/// </summary>
public sealed class Betriebskosten
{
    private readonly Kasse _kasse;
    private readonly Bauwerk _bw;
    private readonly Raumplan _plan;

    public Betriebskosten(Kasse kasse, Bauwerk bauwerk, Raumplan plan, Kostensaetze saetze)
    {
        _kasse = kasse;
        _bw = bauwerk;
        _plan = plan;
        Saetze = saetze;
    }

    public Kostensaetze Saetze { get; }

    public Schwierigkeit Grad { get; set; } = Schwierigkeit.Normal();

    /// <summary>Wer Lohn bekommt (Startteam; Personal mit Bewerbern kommt mit Teil F).</summary>
    public IReadOnlyList<Startkraft> Personal { get; set; } = Array.Empty<Startkraft>();

    /// <summary>Kosten eines Tages ohne Gaeste, wie sie gebucht wuerden (fuer Anzeige und Tests).</summary>
    public double Tageskosten() => Posten().Sum(p => p.Betrag);

    /// <summary>Was ein Raum am Tag kostet (Wartung, Strom und Wasser, Reinigung), ohne Gaeste.</summary>
    public double Raumkosten(Raum r) => Posten().Where(p => p.RaumId == r.Id).Sum(p => p.Betrag);

    public void Buchen(int tag)
    {
        foreach (var p in Posten()) _kasse.Buchen(p.Gruppe, p.Text, -p.Betrag, p.RaumId, tag);
    }

    private IEnumerable<(Buchungsgruppe Gruppe, string Text, double Betrag, int? RaumId)> Posten()
    {
        double f = Grad.Kosten;
        foreach (var k in Personal) yield return (Buchungsgruppe.Personal, T("Lohn {0}", k.Name), k.LohnJeTag * f, null);
        yield return (Buchungsgruppe.Betrieb, T("Pacht"), Saetze.PachtJeTag * f, null);
        foreach (var r in _plan.Raeume.Where(r => !r.ImBau))
        {
            yield return (Buchungsgruppe.Dienstleister, T("Wartung"), Saetze.WartungJeRaumUndTag * f, r.Id);
            yield return (Buchungsgruppe.Betrieb, T("Strom und Wasser"), Saetze.StromWasserJeRaumUndTag * f, r.Id);
            if (Saetze.Gemeinschaftsraeume.Contains(r.ArtId))
                yield return (Buchungsgruppe.Dienstleister, T("Reinigung"), Saetze.ReinigungJeGemeinschaftsraumUndTag * f, r.Id);
        }
        double unterhalt = _bw.Bauteile.Where(b => _bw.Katalog.Gibt(b.MaterialId))
            .Sum(b => _bw.Katalog.Berechne(b).PreisEuro * _bw.Katalog[b.MaterialId].UnterhaltJeTag);
        yield return (Buchungsgruppe.Betrieb, T("Materialunterhalt"), unterhalt * f, null);
    }
}
