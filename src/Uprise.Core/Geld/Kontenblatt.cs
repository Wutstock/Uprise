using System.Text.RegularExpressions;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Geld;

/// <summary>Ein Konto mit Betrag und (wahlweise) Unterkonten.</summary>
public sealed record Konto(string Name, double Euro, IReadOnlyList<Konto> Unterkonten)
{
    public Konto(string name, double euro) : this(name, euro, Array.Empty<Konto>()) { }
}

/// <summary>
/// R28-2 (Norman 21.12.2026, „Neuer Unterreiter Konten“): Bilanz mit Aktiv- und Passivseite und die Erfolgskonten des
/// Zeitraums, je Gruppe mit Unterkonten (z. B. Personal → Lohn je Mitarbeiter). Das Gebäude steht zum Baupreis (ohne
/// Abschreibung, Annahme); das Eigenkapital ist der Rest, damit beide Seiten gleich groß sind.
/// </summary>
public sealed record Kontenblatt(IReadOnlyList<Konto> Aktiva, IReadOnlyList<Konto> Passiva, IReadOnlyList<Konto> Ertraege,
    IReadOnlyList<Konto> Aufwand)
{
    public double SummeAktiva => Aktiva.Sum(k => k.Euro);
    public double SummePassiva => Passiva.Sum(k => k.Euro);

    /// <param name="anlagen">Was im Gebäude steckt (Name, Baupreis), z. B. Tragwerk, Räume, Leitungen.</param>
    public static Kontenblatt Erstellen(Kasse kasse, double kredit, IEnumerable<(string Name, double Euro)> anlagen, int vonTag, int bisTag)
    {
        var gebaeude = anlagen.Where(a => a.Euro > 0.005).Select(a => new Konto(a.Name, a.Euro)).ToList();
        var aktiva = new List<Konto>();
        if (gebaeude.Count > 0) aktiva.Add(new Konto(T("Gebäude (Baupreis)"), gebaeude.Sum(k => k.Euro), gebaeude));
        if (kasse.Kontostand >= 0) aktiva.Add(new Konto(T("Kasse"), kasse.Kontostand));
        double schulden = kredit + Math.Max(0, -kasse.Kontostand);
        var passiva = new List<Konto> { new(T("Eigenkapital"), aktiva.Sum(k => k.Euro) - schulden) };
        if (kredit > 0) passiva.Add(new Konto(T("Kredit"), kredit));
        if (kasse.Kontostand < 0) passiva.Add(new Konto(T("Kasse im Minus"), -kasse.Kontostand));
        var buchungen = kasse.Buchungen.Where(b => b.Tag >= vonTag && b.Tag <= bisTag && b.Gruppe != Buchungsgruppe.Finanzierung).ToList();
        return new Kontenblatt(aktiva, passiva, Erfolg(buchungen, true), Erfolg(buchungen, false));
    }

    /// <summary>Erträge (Gruppen mit Überschuss) oder Aufwand (Gruppen mit Verlust), je Gruppe die Unterkonten nach Text.</summary>
    private static List<Konto> Erfolg(List<Buchung> buchungen, bool ertraege) =>
        buchungen.GroupBy(b => b.Gruppe)
            .Select(g => (Gruppe: g.Key, Summe: g.Sum(b => b.Betrag), Unter: g.GroupBy(b => Unterkonto(b.Text))
                .Select(u => new Konto(u.Key, u.Sum(b => b.Betrag) * (ertraege ? 1 : -1)))
                .Where(k => Math.Abs(k.Euro) > 0.005).OrderByDescending(k => k.Euro).ToList()))
            .Where(g => ertraege ? g.Summe > 0.005 : g.Summe < -0.005)
            .OrderByDescending(g => Math.Abs(g.Summe))
            .Select(g => new Konto(Buchung.GruppenName(g.Gruppe), Math.Abs(g.Summe), g.Unter)).ToList();

    /// <summary>Gleiches zusammen: „3 Nächte Standardgast“ und „Zimmer Standardgast“ → „Zimmer Standardgast“, „Imbiss: 4 Gäste“ → „Imbiss: Umsatz“.</summary>
    public static string Unterkonto(string text)
    {
        var m = Regex.Match(text, @"^(?:\d+ Nächte|Übernachtung) (.+)$");
        if (m.Success) return T("Zimmer {0}", m.Groups[1].Value);
        m = Regex.Match(text, @"^(.+): -?\d+ Gäste$");
        if (m.Success) return T("{0}: Umsatz", m.Groups[1].Value);
        return text;
    }
}
