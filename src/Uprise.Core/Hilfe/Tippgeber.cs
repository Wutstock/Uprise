using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Hilfe;

public sealed record Tipp(string Id, string Text);

/// <summary>
/// Tipp-Kaertchen vom Hausmeister (UI-Konzept 12): Jeder Tipp kommt einmal, sobald seine Lage eintritt, in der Reihenfolge der
/// Datei. Abschaltbar. Was schon gesehen wurde, merkt sich die Oberflaeche fuer den Spieler (nicht im Spielstand, Annahme H-A7).
/// </summary>
public sealed class Tippgeber
{
    private readonly List<Tipp> _tipps;
    private readonly HashSet<string> _gesehen = new();

    /// <summary>Kassenstand, ab dem „knapp“ kommt (Annahme H-A7).</summary>
    public const double KnappAb = 500;

    public Tippgeber(string sprecher, IEnumerable<Tipp> tipps)
    {
        Sprecher = sprecher;
        _tipps = tipps.ToList();
        var ohne = _tipps.Select(t => t.Id).FirstOrDefault(id => !Bekannt.Contains(id));
        if (ohne is not null) throw new FormatException(T("Tipp ohne Bedingung: {0}", ohne));
    }

    public static Tippgeber Standard()
    {
        var d = Datenquelle.Json<Datei>(Datenquelle.Text("tipps.json"));
        return new Tippgeber(d.Sprecher, d.Tipps.Select(t => new Tipp(t.Id, t.Text)));
    }

    public string Sprecher { get; }

    public IReadOnlyList<Tipp> Alle => _tipps;

    /// <summary>Alle Tipps aus.</summary>
    public bool Aus { get; set; }

    public IReadOnlyCollection<string> Gesehen => _gesehen;

    public void Merken(string id) => _gesehen.Add(id);

    public void Vergessen() => _gesehen.Clear();

    /// <summary>Der naechste ungesehene Tipp, dessen Lage gerade eintritt; null = keiner (oder alle aus, oder kein Motel).</summary>
    public Tipp? Naechster(Spielwelt w) =>
        Aus || w.Art != Spielart.Motel ? null : _tipps.FirstOrDefault(t => !_gesehen.Contains(t.Id) && Passt(t.Id, w));

    private static readonly HashSet<string> Bekannt = new()
        { "start", "haltestelle", "raumbauen", "bad", "treppe", "weitergezogen", "forschung", "ueberlastet", "knapp", "preise", "versorgung", "winter", "mehrgaeste" };

    private static bool Passt(string id, Spielwelt w) => id switch
    {
        "start" => true,
        "haltestelle" => w.Aussenanlagen.HaltestelleStufe == 0 && w.Raumplan.Raeume.All(r => !r.Kaputt),
        "raumbauen" => w.Aussenanlagen.HaltestelleStufe > 0 && w.Raumplan.Raeume.Count(r => r.ArtId.StartsWith("zimmer", StringComparison.Ordinal)) <= 2,
        "bad" => w.Gaeste.Markt.Zimmer.Any(z => !w.Gaeste.Markt.MitBad().Contains(z.Id)),
        "treppe" => w.Raumplan.Raeume.Any(r => r.Benutzbar && !w.Raumplan.Erreichbar(r)),
        "weitergezogen" => w.Gaeste.Weitergezogen.Count > 0,
        "forschung" => w.Kalender.Tag >= 3 && w.Forschung.Schlange.Count == 0 && !w.Forschung.Erforscht("mauerwerk"),
        "ueberlastet" => w.Zeit.Gewarnt.Count > 0,
        "knapp" => w.Kasse.Kontostand < KnappAb,
        "preise" => w.PreiseEinstellbar,
        "versorgung" => w.Raumplan.Raeume.Any(r => r.Benutzbar && !w.Versorgung.Erfuellt(r)
            && (w.Versorgung.Regeln.Bedarf(r.ArtId, Versorgung.Medium.Strom) > 0 || w.Versorgung.Regeln.Bedarf(r.ArtId, Versorgung.Medium.Wasser) > 0)),
        "winter" => w.Kalender.Jahreszeit == Jahreszeit.Sommer && w.Kalender.TagDerJahreszeit >= Kalender.TageJeJahreszeit - 2
            || Versorgung.Heizung.Heizzeit(w.Kalender.Jahreszeit) && w.Raumplan.Raeume.Any(r => r.Benutzbar && !w.Heizung.Warm(r, w.Kalender.Jahreszeit)),
        "mehrgaeste" => LeereZimmer(w), // Stufe 0.9b (R27)
        _ => false,
    };

    /// <summary>Stufe 0.9b: mindestens 8 Zimmer, an den letzten 3 Tagen im Schnitt weniger als 60 % belegt,
    /// und Parkplatz oder Haltestelle lassen sich noch ausbauen.</summary>
    private static bool LeereZimmer(Spielwelt w)
    {
        var tage = w.Gaeste.Belegung.TakeLast(3).ToList();
        if (tage.Count < 3 || tage[^1].Zimmer < 8) return false;
        bool ausbaubar = w.Aussenanlagen.HaltestelleStufe < 2 || w.Aussenanlagen.Stellplaetze < w.Aussenanlagen.HoechstensStellplaetze;
        return ausbaubar && tage.Average(t => t.Zimmer == 0 ? 1 : t.Belegt / (double)t.Zimmer) < 0.6;
    }

    private sealed class Datei
    {
        public string Sprecher { get; set; } = "";
        public List<Eintrag> Tipps { get; set; } = new();
    }

    private sealed class Eintrag
    {
        public string Id { get; set; } = "";
        public string Text { get; set; } = "";
    }
}
