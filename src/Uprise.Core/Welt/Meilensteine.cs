using Uprise.Core.Versagen;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>Ein Meilenstein aus <c>Daten/meilensteine.json</c>: erreicht, sobald <see cref="Wert"/> die Schwelle erreicht.</summary>
public sealed record Meilenstein(string Id, string Text, string Wert, double Schwelle);

/// <summary>Bester Stand eines Werts und der Spieltag, an dem er erreicht wurde.</summary>
public sealed record Rekord(double Hoechst, int Tag);

/// <summary>
/// Merkt sich Bestwerte und erreichte Meilensteine für die Turm-Übersicht (Norman 10.12.2026, Spieltest 0.5, T-71:
/// „Peak an Bewohnern, höchster Gewinn …“). Misst einmal je Spielstunde; was es misst, gibt die Spielwelt als Funktion
/// herein (Konstruktor), damit diese Klasse nur zählt und vergleicht. Ein neuer Meilenstein gibt eine Meldung.
/// </summary>
public sealed class Meilensteine : ISpielsystem
{
    public const string Gaeste = "gaeste", Zimmer = "zimmer", Sterne = "sterne", Stockwerke = "stockwerke", Kasse = "kasse", Tagesgewinn = "tagesgewinn";

    private readonly Func<IReadOnlyDictionary<string, double>> _messen;
    private readonly Func<double> _spielminuten;
    private readonly Dictionary<string, Rekord> _rekorde = new();
    private readonly Dictionary<string, int> _erreicht = new();
    private int _letzteStunde = -1;

    public Meilensteine(IReadOnlyList<Meilenstein> katalog, Func<IReadOnlyDictionary<string, double>> messen, Func<double> spielminuten)
    {
        Katalog = katalog;
        _messen = messen;
        _spielminuten = spielminuten;
    }

    public IReadOnlyList<Meilenstein> Katalog { get; }

    /// <summary>Bestwerte je Wert (z. B. <see cref="Gaeste"/>).</summary>
    public IReadOnlyDictionary<string, Rekord> Rekorde => _rekorde;

    /// <summary>Erreichte Meilensteine: Id → Spieltag.</summary>
    public IReadOnlyDictionary<string, int> Erreicht => _erreicht;

    public static IReadOnlyList<Meilenstein> Standard()
    {
        var d = Datenquelle.Json<DateiDto>(Datenquelle.Text("meilensteine.json"));
        return d.Meilensteine.Select(m => new Meilenstein(m.Id, m.Text, m.Wert, m.Schwelle)).ToList();
    }

    public double StundenBisZumNaechstenTermin => 1 - _spielminuten() / 60 % 1;

    public void Fortschreiten(double stunden, List<Meldung> meldungen)
    {
        int stunde = (int)(_spielminuten() / 60);
        if (stunde == _letzteStunde) return;
        _letzteStunde = stunde;
        Messen(meldungen);
    }

    /// <summary>Jetzt messen (auch für Tests): Bestwerte nachziehen, neue Meilensteine melden.</summary>
    public void Messen(List<Meldung> meldungen)
    {
        var werte = _messen();
        if (werte.Count == 0) return;
        int tag = new Kalender(_spielminuten()).Tag;
        foreach (var (wert, zahl) in werte)
            if (!_rekorde.TryGetValue(wert, out var alt) || zahl > alt.Hoechst)
                _rekorde[wert] = new Rekord(zahl, wert == Tagesgewinn ? tag - 1 : tag);
        foreach (var m in Katalog)
            if (!_erreicht.ContainsKey(m.Id) && werte.TryGetValue(m.Wert, out var w) && w >= m.Schwelle)
            {
                _erreicht[m.Id] = tag;
                meldungen.Add(new Meldung(Meldungsart.Hinweis, T("Meilenstein erreicht: {0}", m.Text)));
            }
    }

    public void Zuruecksetzen()
    {
        _rekorde.Clear();
        _erreicht.Clear();
        _letzteStunde = -1;
    }

    /// <summary>Aus dem Spielstand übernehmen.</summary>
    public void Uebernehmen(IEnumerable<KeyValuePair<string, Rekord>> rekorde, IEnumerable<KeyValuePair<string, int>> erreicht)
    {
        Zuruecksetzen();
        foreach (var (k, v) in rekorde) _rekorde[k] = v;
        foreach (var (k, v) in erreicht) _erreicht[k] = v;
        _letzteStunde = (int)(_spielminuten() / 60);
    }

    private sealed class DateiDto
    {
        public List<MeilensteinDto> Meilensteine { get; set; } = new();
    }

    private sealed class MeilensteinDto
    {
        public string Id { get; set; } = "";
        public string Text { get; set; } = "";
        public string Wert { get; set; } = "";
        public double Schwelle { get; set; }
    }
}
