using Uprise.Core.Gaeste;
using Uprise.Core.Geld;
using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Umgebung;

/// <summary>
/// Angebundene Orte (Norman R43-2, 26.12.2026: „Einmal anbinden, kostet Geld“). Ein entdeckter Ort schickt erst Gäste, wenn man
/// ihn einmal bezahlt hat; laufende Kosten gibt es nicht. Welche Klassen wirklich kommen, regelt weiter R39-1 (Ruf und Angebot).
/// </summary>
public sealed class Ortsanbindung
{
    private readonly Anbindungsregeln _regeln;
    private readonly Kasse _kasse;
    private readonly Erkundung _erkundung;
    private readonly HashSet<int> _angebunden = new();

    public Ortsanbindung(Anbindungsregeln regeln, Kasse kasse, Erkundung erkundung)
    {
        _regeln = regeln;
        _kasse = kasse;
        _erkundung = erkundung;
    }

    public event Action? Geaendert;

    /// <summary>Nummern der angebundenen Orte (Spielstand).</summary>
    public IReadOnlyList<int> Nummern => _angebunden.Order().ToList();

    public bool IstAngebunden(Ort o) => _angebunden.Contains(o.Id);

    public Anbindungsart Angebot(Ort o) => _regeln.Fuer(o.Art);

    public bool Anbinden(Ort o, out string? grund)
    {
        grund = !_erkundung.IstEntdeckt(o) ? T("Diesen Ort kennst du noch nicht.") : IstAngebunden(o) ? T("{0} ist schon angebunden.", o.Name) : null;
        if (grund is not null || !_kasse.Bezahlen(Buchungsgruppe.Bau, T("Anbindung {0}", o.Name), Angebot(o).Preis, out grund)) return false;
        _angebunden.Add(o.Id);
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Zusätzliche Gäste je Klasse und Tag aus allen angebundenen Orten, gedeckelt.</summary>
    public IReadOnlyList<Ortsgaeste> Gaeste(Jahreszeit jahreszeit)
    {
        var summe = new SortedDictionary<string, double>(StringComparer.Ordinal);
        foreach (var art in _erkundung.Landschaft.Orte.Where(IstAngebunden).Select(Angebot))
            foreach (var (klasse, jeTag) in art.JeTag)
                summe[klasse] = summe.GetValueOrDefault(klasse) + jeTag * art.Jahreszeit[(int)jahreszeit];
        double gesamt = summe.Values.Sum(), faktor = gesamt > _regeln.HoechstensGaeste ? _regeln.HoechstensGaeste / gesamt : 1;
        return summe.Select(s => new Ortsgaeste(s.Key, s.Value * faktor, _regeln.VonStunde, _regeln.BisStunde)).ToList();
    }

    public void Setzen(IEnumerable<int> nummern)
    {
        _angebunden.Clear();
        _angebunden.UnionWith(nummern);
        Geaendert?.Invoke();
    }
}
