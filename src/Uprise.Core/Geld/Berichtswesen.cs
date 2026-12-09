using Uprise.Core.Welt;

namespace Uprise.Core.Geld;

/// <summary>Schreibt am Ende jeder Jahreszeit den Bericht und nach dem Winter den Jahresabschluss; haelt das Archiv.</summary>
public sealed class Berichtswesen
{
    private readonly Kasse _kasse;
    private readonly Kredit _kredit;
    private readonly List<Bericht> _archiv = new();

    public Berichtswesen(Kasse kasse, Kredit kredit)
    {
        _kasse = kasse;
        _kredit = kredit;
    }

    public IReadOnlyList<Bericht> Archiv => _archiv;

    /// <summary>Fuer Belegung und Bewertung im Bericht (Teil E).</summary>
    public Gaeste.Gaestesystem? Gaeste { get; set; }

    /// <summary>Ein neuer Bericht liegt vor (die Oberflaeche zeigt ihn an).</summary>
    public event Action<Bericht>? Erstellt;

    /// <summary>Am ersten Tag der neuen Jahreszeit; berichtet ueber die 7 Tage davor.</summary>
    public void Jahreszeitabschluss(Kalender neu)
    {
        int bis = neu.Tag - 1, von = bis - Kalender.TageJeJahreszeit + 1;
        var alt = new Kalender((bis - 1) * (double)Kalender.MinutenJeTag);
        var bericht = new Bericht(alt.Jahr, alt.Jahreszeit, von, bis, Summen(von, bis), _kasse.Kontostand, _kredit.Schuld,
            Belegung(von, bis), Gaeste?.Bewertung.Bewertung);
        _archiv.Add(bericht);
        if (alt.Jahreszeit == Jahreszeit.Winter)
        {
            var jahr = _archiv.Where(b => b.Jahr == alt.Jahr && b.Jahreszeit is not null).ToList();
            var summen = jahr.SelectMany(b => b.Summen).GroupBy(s => s.Key).ToDictionary(g => g.Key, g => g.Sum(s => s.Value));
            var abschluss = new Bericht(alt.Jahr, null, jahr.Min(b => b.VonTag), bis, summen, _kasse.Kontostand, _kredit.Schuld,
                Belegung(jahr.Min(b => b.VonTag), bis), Gaeste?.Bewertung.Bewertung);
            _archiv.Add(abschluss);
            Erstellt?.Invoke(abschluss);
        }
        else Erstellt?.Invoke(bericht);
        _kasse.Aufraeumen(neu.Tag);
    }

    /// <summary>Der Bericht davor gleicher Art (Jahreszeit oder Jahr), fuer den Vergleich.</summary>
    public Bericht? Vorher(Bericht b) =>
        _archiv.TakeWhile(x => !ReferenceEquals(x, b)).LastOrDefault(x => (x.Jahreszeit is null) == (b.Jahreszeit is null));

    public void Leeren() => _archiv.Clear();

    public void Setzen(IEnumerable<Bericht> berichte)
    {
        _archiv.Clear();
        _archiv.AddRange(berichte);
    }

    private double? Belegung(int von, int bis)
    {
        var tage = Gaeste?.Belegung.Where(b => b.Tag >= von && b.Tag <= bis).ToList();
        if (tage is null || tage.Sum(b => b.Zimmer) == 0) return null;
        return (double)tage.Sum(b => b.Belegt) / tage.Sum(b => b.Zimmer);
    }

    private Dictionary<Buchungsgruppe, double> Summen(int von, int bis) =>
        _kasse.Buchungen.Where(b => b.Tag >= von && b.Tag <= bis).GroupBy(b => b.Gruppe).ToDictionary(g => g.Key, g => Math.Round(g.Sum(b => b.Betrag), 2));
}
