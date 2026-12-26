using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Umgebung;

/// <summary>Ein Ausflug, der gerade unterwegs ist: Ziel (Kilometer vom Haus) und der Spieltag der Rückkehr.</summary>
public sealed record Ausflug(double XKm, double YKm, int RueckkehrTag);

/// <summary>Was gespeichert wird: Gästenächte, erkundete Ziele, laufender Ausflug und entdeckte Orte.</summary>
public sealed record Erkundungsstand(int Gaestenaechte, IReadOnlyList<(double XKm, double YKm)> Ziele, Ausflug? Ausflug, IReadOnlyList<int> Entdeckt);

/// <summary>
/// Was der Spieler von der Umgebung kennt (Norman R43-1, 26.12.2026: „Von allein und per Ausflug“). Der Nebel weicht mit den
/// Gästenächten rundum zurück; ein bezahlter Ausflug deckt nach einigen Tagen den Weg zu einem Ziel auf.
/// </summary>
public sealed class Erkundung
{
    private readonly Umgebungsregeln _regeln;
    private readonly Kasse _kasse;
    private readonly Func<int> _startzahl;
    private readonly List<(double XKm, double YKm)> _ziele = new();
    private readonly HashSet<int> _entdeckt = new();
    private Landschaft? _landschaft;
    private int _landschaftZu;

    public Erkundung(Umgebungsregeln regeln, Kasse kasse, Func<int> startzahl)
    {
        _regeln = regeln;
        _kasse = kasse;
        _startzahl = startzahl;
    }

    public event Action? Geaendert;

    public Ausflugsregeln Ausflugsregeln => _regeln.Ausflug;

    /// <summary>Die Landschaft zur Startzahl; entsteht beim ersten Gebrauch.</summary>
    public Landschaft Landschaft
    {
        get
        {
            int zahl = _startzahl();
            if (_landschaft is null || _landschaftZu != zahl)
            {
                _landschaft = Landschaftserzeuger.Erzeugen(_regeln, zahl);
                _landschaftZu = zahl;
            }
            return _landschaft;
        }
    }

    public int Gaestenaechte { get; private set; }

    public Ausflug? Unterwegs { get; private set; }

    /// <summary>So weit rundum ist alles bekannt (Kilometer).</summary>
    public double UmkreisKm => _regeln.Entdecken.StartKm + Gaestenaechte / _regeln.Entdecken.GaestenaechteJeKm;

    /// <summary>Entdeckte Orte, der nächste zuerst.</summary>
    public IEnumerable<Ort> Bekannte => Landschaft.Orte.Where(IstEntdeckt).OrderBy(o => o.EntfernungKm);

    public bool IstEntdeckt(Ort o) => _entdeckt.Contains(o.Id);

    /// <summary>Liegt die Stelle nicht mehr im Nebel?</summary>
    public bool Bekannt(double xKm, double yKm) =>
        Math.Sqrt(xKm * xKm + yKm * yKm) <= UmkreisKm || _ziele.Any(z => AbstandVomWeg(xKm, yKm, z) <= _regeln.Entdecken.SichtKm);

    /// <summary>Der Umkreis reicht bis in die Ecken der Karte.</summary>
    public bool AllesBekannt => UmkreisKm >= _regeln.SeiteKm / 2 * Math.Sqrt(2);

    /// <summary>Warum dort gerade kein Ausflug hin kann, oder null.</summary>
    public string? Grund(double xKm, double yKm)
    {
        if (Unterwegs is not null) return T("Es ist schon jemand unterwegs.");
        if (!Landschaft.Enthaelt(xKm, yKm)) return T("Dort endet die Karte.");
        if (Bekannt(xKm, yKm)) return T("Diese Gegend kennst du schon.");
        return Math.Sqrt(xKm * xKm + yKm * yKm) > UmkreisKm + _regeln.Ausflug.ReichweiteKm
            ? T("Zu weit für einen Ausflug: höchstens {0} km vom Haus.", Math.Floor(UmkreisKm + _regeln.Ausflug.ReichweiteKm)) : null;
    }

    public bool Losschicken(double xKm, double yKm, int heute, out string? grund)
    {
        grund = Grund(xKm, yKm);
        if (grund is not null || !_kasse.Bezahlen(Buchungsgruppe.Betrieb, T("Ausflug in die Umgebung"), _regeln.Ausflug.Preis, out grund)) return false;
        Unterwegs = new Ausflug(xKm, yKm, heute + _regeln.Ausflug.Tage);
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Um Mitternacht: Gästenächte zählen, Ausflug zurück, neue Orte melden.</summary>
    public void NeuerTag(int heute, int gaestenaechte, List<Meldung> meldungen)
    {
        Gaestenaechte += gaestenaechte;
        int vorher = _entdeckt.Count;
        bool zurueck = Unterwegs is { } a && heute >= a.RueckkehrTag;
        if (zurueck)
        {
            _ziele.Add((Unterwegs!.XKm, Unterwegs.YKm));
            Unterwegs = null;
        }
        Aufdecken(meldungen);
        if (zurueck && _entdeckt.Count == vorher)
            meldungen.Add(new Meldung(Meldungsart.Hinweis, T("Der Ausflug ist zurück. Einen neuen Ort gab es diesmal nicht, aber die Karte (F3) zeigt jetzt mehr.")));
        if (zurueck || gaestenaechte > 0) Geaendert?.Invoke();
    }

    public Erkundungsstand Stand => new(Gaestenaechte, _ziele.ToList(), Unterwegs, _entdeckt.Order().ToList());

    /// <summary>Spielstand übernehmen; null = neues Spiel oder ein Stand von vor der Karte.</summary>
    public void Laden(Erkundungsstand? stand)
    {
        Gaestenaechte = Math.Max(0, stand?.Gaestenaechte ?? 0);
        Unterwegs = stand?.Ausflug;
        _ziele.Clear();
        _ziele.AddRange(stand?.Ziele ?? Array.Empty<(double, double)>());
        _entdeckt.Clear();
        _entdeckt.UnionWith(stand?.Entdeckt ?? Array.Empty<int>());
        Aufdecken(null); // was im bekannten Gebiet liegt, gilt ohne Meldung als entdeckt
        Geaendert?.Invoke();
    }

    private void Aufdecken(List<Meldung>? meldungen)
    {
        foreach (var o in Landschaft.Orte.Where(o => !IstEntdeckt(o) && Bekannt(o.XKm, o.YKm)).ToList())
        {
            _entdeckt.Add(o.Id);
            meldungen?.Add(new Meldung(Meldungsart.Hinweis, T("Entdeckt: {0} ({1}), {2} km entfernt. Die Karte (F3) zeigt den Ort.",
                o.Name, Artname(o.Art), Math.Round(o.EntfernungKm))));
        }
    }

    public static string Artname(Ortsart art) => art switch
    {
        Ortsart.Dorf => T("Dorf"),
        Ortsart.Stadt => T("Stadt"),
        Ortsart.Flughafen => T("Flughafen"),
        _ => T("Ausflugsziel"),
    };

    /// <summary>Abstand eines Punkts vom geraden Weg zwischen Haus und Ziel.</summary>
    private static double AbstandVomWeg(double x, double y, (double X, double Y) ziel)
    {
        double laenge2 = ziel.X * ziel.X + ziel.Y * ziel.Y;
        double t = laenge2 == 0 ? 0 : Math.Clamp((x * ziel.X + y * ziel.Y) / laenge2, 0, 1);
        double dx = x - t * ziel.X, dy = y - t * ziel.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
