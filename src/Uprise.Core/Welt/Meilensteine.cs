using Uprise.Core.Versagen;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>Ein Meilenstein aus <c>Daten/meilensteine.json</c>: erreicht, sobald <see cref="Wert"/> die Schwelle erreicht.</summary>
public sealed record Meilenstein(string Id, string Text, string Wert, double Schwelle, string? Gruppe = null, string? Stufe = null,
    Belohnung? Belohnung = null);

/// <summary>Was ein Meilenstein bringt (R41-1): Geld, Forschungspunkte oder ein Boost auf Zeit (Prozent, Tage).</summary>
public sealed record Belohnung(double Geld = 0, double Fp = 0, string? Boost = null, double Prozent = 0, int Tage = 0)
{
    /// <summary>Kurz für Listen, z. B. „300 €“, „15 FP“, „3 Tage +10 % Gäste“; <paramref name="euro"/> formatiert Geld (Anzeige).</summary>
    public string Beschreiben(Func<double, string>? euro = null) => Geld > 0
        ? euro?.Invoke(Geld) ?? T("{0} €", Geld.ToString("#,0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")))
        : Fp > 0 ? T("{0} FP", Fp.ToString("0")) :
        T("{0} Tage +{1} % {2}", Tage, Prozent.ToString("0"), Boost == "forschung" ? T("Forschung") : T("Gäste"));
}

/// <summary>Bester Stand eines Werts und der Spieltag, an dem er erreicht wurde.</summary>
public sealed record Rekord(double Hoechst, int Tag);

/// <summary>
/// Merkt sich Bestwerte und erreichte Meilensteine für die Turm-Übersicht (Norman 10.12.2026, Spieltest 0.5, T-71:
/// „Peak an Bewohnern, höchster Gewinn …“). Misst einmal je Spielstunde; was es misst, gibt die Spielwelt als Funktion
/// herein (Konstruktor), damit diese Klasse nur zählt und vergleicht. Ein neuer Meilenstein gibt eine Meldung.
/// </summary>
public sealed class Meilensteine : ISpielsystem
{
    public const string Gaeste = "gaeste", Zimmer = "zimmer", Sterne = "sterne", Stockwerke = "stockwerke", Kasse = "kasse", Tagesgewinn = "tagesgewinn",
        Forschung = "forschung", Sicher = "sicher", Skylobby = "skylobby", KlassePrefix = "klasse_";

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

    /// <summary>Ein Meilenstein wurde gerade erreicht (nicht beim Laden): die Spielwelt legt die Belohnung bereit (R41-1).</summary>
    public event Action<Meilenstein, int>? Neu;

    /// <summary>Nach so vielen Spieltagen wird eine Belohnung automatisch abgeholt (aus der Datei).</summary>
    public static int AbholenNachTagen { get; private set; } = 3;

    /// <summary>Bestwerte je Wert (z. B. <see cref="Gaeste"/>).</summary>
    public IReadOnlyDictionary<string, Rekord> Rekorde => _rekorde;

    /// <summary>Erreichte Meilensteine: Id → Spieltag.</summary>
    public IReadOnlyDictionary<string, int> Erreicht => _erreicht;

    public static IReadOnlyList<Meilenstein> Standard()
    {
        var d = Datenquelle.Json<DateiDto>(Datenquelle.Text("meilensteine.json"));
        AbholenNachTagen = d.AbholenNachTagen;
        return d.Meilensteine.Select(m => new Meilenstein(m.Id, m.Text, m.Wert, m.Schwelle, m.Gruppe, m.Stufe,
            m.Belohnung is { } b ? new Belohnung(b.Geld, b.Fp, b.Boost, b.Prozent, b.Tage) : null)).ToList();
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
                meldungen.Add(new Meldung(Meldungsart.Hinweis, m.Belohnung is { } b
                    ? T("Meilenstein erreicht: {0}. Belohnung wartet: {1}", m.Text, b.Beschreiben())
                    : T("Meilenstein erreicht: {0}", m.Text)));
                Neu?.Invoke(m, tag);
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
        // R41-1: Was ein alter Stand schon geschafft hatte (auch neue Meilensteine), zählt als erreicht, ohne Belohnung.
        foreach (var m in Katalog.Where(m => !_erreicht.ContainsKey(m.Id) && _rekorde.TryGetValue(m.Wert, out var r) && r.Hoechst >= m.Schwelle))
            _erreicht[m.Id] = _rekorde[m.Wert].Tag;
        _letzteStunde = (int)(_spielminuten() / 60);
    }

    private sealed class DateiDto
    {
        public int AbholenNachTagen { get; set; } = 3;
        public List<MeilensteinDto> Meilensteine { get; set; } = new();
    }

    private sealed class MeilensteinDto
    {
        public string Id { get; set; } = "";
        public string Text { get; set; } = "";
        public string Wert { get; set; } = "";
        public double Schwelle { get; set; }
        public string? Gruppe { get; set; }
        public string? Stufe { get; set; }
        public BelohnungDto? Belohnung { get; set; }
    }

    private sealed class BelohnungDto
    {
        public double Geld { get; set; }
        public double Fp { get; set; }
        public string? Boost { get; set; }
        public double Prozent { get; set; }
        public int Tage { get; set; }
    }
}
