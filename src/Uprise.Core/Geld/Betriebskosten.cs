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

    /// <summary>Bushaltestelle und Parkplatz: Unterhalt je Tag (Zahlenpaket 8.2).</summary>
    public Aussenanlagen? Aussen { get; set; }

    /// <summary>Miete für den Baukran, solange er steht (Paket Hochbau).</summary>
    public Baukran? Kran { get; set; }

    /// <summary>Wer Lohn bekommt (das Team der Personalabteilung).</summary>
    public IReadOnlyList<Belegschaft.Mitarbeiter> Personal { get; set; } = Array.Empty<Belegschaft.Mitarbeiter>();

    /// <summary>Wie viele Bautrupps gemietet sind (ab dem zweiten kostet jeder am Tag).</summary>
    public Func<int> Bautrupps { get; set; } = () => 1;

    /// <summary>Stufe 0.5: Strom und Wasser nach echtem Netz statt Pauschale (Bauplan 0.5, 6.2); null = alte Pauschale.</summary>
    public Versorgung.Versorgungssystem? Versorgung { get; set; }

    /// <summary>Holz fuer die Oefen der letzten Nacht (Stufe 0.5 Teil D): belegte Zimmer, Kostenfaktor → Posten.</summary>
    public Func<IEnumerable<Raum>, double, IEnumerable<(Buchungsgruppe Gruppe, string Text, double Betrag, int? RaumId)>>? Heizung { get; set; }

    /// <summary>Putzt (und berechnet) die Reinigungsfirma diesen Raum? Nein, wenn abbestellt oder eigene Kräfte ihn heute
    /// schon geputzt haben (Stufe 0.6, Teile A und B).</summary>
    public Func<int, bool> Reinigungsfirma { get; set; } = _ => true;

    /// <summary>Anteil, um den die externe Wartung billiger wird (Hausmeister: 30 %, Zahlenpaket 10).</summary>
    public Func<double> Wartungsrabatt { get; set; } = () => 0;

    /// <summary>Spezialisierung (Norman R35): Faktor auf Wartung und Verbrauch je Raumart (Herberge: einfache Zimmer billiger).</summary>
    public Func<string, double> Unterhaltsfaktor { get; set; } = _ => 1;

    /// <summary>Kosten eines Tages ohne Gaeste, wie sie gebucht wuerden (fuer Anzeige und Tests).</summary>
    public double Tageskosten() => Posten().Sum(p => p.Betrag);

    /// <summary>Was ein Raum am Tag kostet (Wartung, Strom und Wasser, Reinigung), ohne Gaeste.</summary>
    public double Raumkosten(Raum r) => Posten().Where(p => p.RaumId == r.Id).Sum(p => p.Betrag);

    /// <param name="belegt">Zimmer, in denen in der Nacht ein Gast schlief (Reinigung, Verbrauch, Strom je belegter Nacht).</param>
    public void Buchen(int tag, IEnumerable<Raum>? belegt = null)
    {
        Anteil(tag, 0, 1);
        Nacht(tag, belegt ?? Array.Empty<Raum>());
    }

    /// <summary>R28-1: der Abschnitt <paramref name="von"/>–<paramref name="bis"/> (Anteile am Tag, z. B. 8/24–12/24) der Kosten
    /// je Tag, gebucht für <paramref name="tag"/>. Auf Cent so verteilt, dass sechs Abschnitte genau einen Tag ergeben.</summary>
    public void Anteil(int tag, double von, double bis)
    {
        foreach (var p in Posten())
            _kasse.Buchen(p.Gruppe, p.Text, -(Math.Round(p.Betrag * bis, 2) - Math.Round(p.Betrag * von, 2)), p.RaumId, tag);
    }

    /// <summary>Kosten der vergangenen Nacht je belegtem Zimmer (um 0:00).</summary>
    public void Nacht(int tag, IEnumerable<Raum> belegt)
    {
        foreach (var p in Nachtkosten(belegt)) _kasse.Buchen(p.Gruppe, p.Text, -p.Betrag, p.RaumId, tag);
    }

    /// <summary>Kosten je belegter Nacht (Zahlenpaket 7.3): Reinigung 3 € (V1, Norman 09.12.2026), Verbrauch 2–4 €, Strom und Wasser 2 €.</summary>
    public IEnumerable<(Buchungsgruppe Gruppe, string Text, double Betrag, int? RaumId)> Nachtkosten(IEnumerable<Raum> belegt)
    {
        double f = Grad.Kosten;
        foreach (var r in belegt)
        {
            if (Reinigungsfirma(r.Id)) yield return (Buchungsgruppe.Dienstleister, T("Reinigungsfirma"), Saetze.ReinigungJeBelegterNacht * f, r.Id);
            yield return (Buchungsgruppe.Betrieb, T("Verbrauch"), Saetze.VerbrauchJeBelegterNacht.GetValueOrDefault(r.ArtId) * f * Unterhaltsfaktor(r.ArtId), r.Id);
            if (Versorgung is null) yield return (Buchungsgruppe.Betrieb, T("Strom und Wasser"), Saetze.StromWasserJeBelegterNacht * f, r.Id);
        }
        if (Versorgung is not null)
            foreach (var p in Versorgung.Nachtposten(belegt, f)) yield return p;
        if (Heizung is not null)
            foreach (var p in Heizung(belegt, f)) yield return p;
    }

    private IEnumerable<(Buchungsgruppe Gruppe, string Text, double Betrag, int? RaumId)> Posten()
    {
        double f = Grad.Kosten;
        double rabatt = Wartungsrabatt();
        foreach (var k in Personal) yield return (Buchungsgruppe.Personal, T("Lohn {0}", k.Name), k.LohnJeTag * f, null);
        yield return (Buchungsgruppe.Betrieb, T("Pacht"), Saetze.PachtJeTag * f, null);
        for (int i = 1; i < Bautrupps(); i++) yield return (Buchungsgruppe.Dienstleister, T("Zweiter Bautrupp"), Saetze.ZweiterBautruppJeTag * f, null);
        foreach (var r in _plan.Raeume.Where(r => !r.ImBau && !_plan.Katalog[r.ArtId].IstTerrasse)) // draußen gibt es nichts zu warten
        {
            yield return (Buchungsgruppe.Dienstleister, T("Wartung"), Saetze.WartungJeRaumUndTag * f * (1 - rabatt) * Unterhaltsfaktor(r.ArtId), r.Id);
            if (Versorgung is null) yield return (Buchungsgruppe.Betrieb, T("Strom und Wasser"), Saetze.StromWasserJeRaumUndTag * f, r.Id);
            if (Saetze.Gemeinschaftsraeume.Contains(r.ArtId) && Reinigungsfirma(r.Id))
                yield return (Buchungsgruppe.Dienstleister, T("Reinigungsfirma"), Saetze.ReinigungJeGemeinschaftsraumUndTag * f, r.Id);
        }
        double unterhalt = _bw.Bauteile.Where(b => _bw.Katalog.Gibt(b.MaterialId))
            .Sum(b => _bw.Katalog.Berechne(b).PreisEuro * _bw.Katalog[b.MaterialId].UnterhaltJeTag);
        yield return (Buchungsgruppe.Betrieb, T("Materialunterhalt"), unterhalt * f, null);
        if (Versorgung is not null)
            foreach (var p in Versorgung.Tagesposten(f)) yield return p;
        if (Kran is { EuroJeTag: > 0 } kran) yield return (Buchungsgruppe.Dienstleister, T("Miete Baukran"), kran.EuroJeTag * f, null);
        if (Aussen is { UnterhaltJeTag: > 0 } a) yield return (Buchungsgruppe.Betrieb, T("Unterhalt Haltestelle und Parkplatz"), a.UnterhaltJeTag * f, null);
    }
}
