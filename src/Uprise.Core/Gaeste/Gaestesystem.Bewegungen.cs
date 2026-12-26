using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>Gästesystem: Ankünfte und Abreisen für die Anzeige, Weitergezogene (ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public sealed partial class Gaestesystem
{
    /// <summary>„Gestern sind 3 Gäste weitergezogen: 2× kein Zimmer frei, 1× Rezeption nachts zu.“</summary>
    public string? WeitergezogenText()
    {
        int n = _weitergezogen.Values.Sum();
        if (n == 0) return null;
        string gruende = string.Join(", ", _weitergezogen.OrderByDescending(w => w.Value).Select(w => T("{0}× {1}", w.Value, w.Key)));
        return n == 1 ? T("Gestern ist 1 Gast weitergezogen: {0}.", gruende) : T("Gestern sind {0} Gäste weitergezogen: {1}.", n, gruende);
    }

    // ---------- Uhr ----------

    /// <summary>Ein Gast kam an (Ankunft = true) oder ging, mit Spielminute und Zimmer.</summary>
    /// <param name="KlasseId">Gästeklasse; bei der Abreise mit <paramref name="GastId"/> und <paramref name="Zufrieden"/> für die Abschiedsgeste.</param>
    public sealed record Bewegung(double Minute, bool Ankunft, int RaumId, string? KlasseId = null, int GastId = 0, double? Zufrieden = null);

    private readonly List<Bewegung> _bewegungen = new();

    private readonly List<Weitergezogen> _weiterNeu = new();

    /// <summary>Wer seit dem letzten Abholen weitergezogen ist: kurze Meldung statt Dauerwarnung (T-94); bei „zu teuer“ mit
    /// dem Zimmer, das er wollte (T-114).</summary>
    public IReadOnlyList<Weitergezogen> WeitergezogenAbholen()
    {
        var neu = _weiterNeu.ToList();
        _weiterNeu.Clear();
        return neu;
    }

    private int _bewegungenAbgeholt;

    private void Merken(bool ankunft, int raumId, string? klasseId = null, int gastId = 0, double? zufrieden = null)
    {
        double jetzt = Jetzt.Spielminuten;
        _bewegungen.Add(new Bewegung(jetzt, ankunft, raumId, klasseId, gastId, zufrieden));
        // Nur die letzten zwei Tage behalten; die Anzeige braucht 24 Stunden.
        int alt = _bewegungen.FindIndex(b => b.Minute >= jetzt - 2 * Kalender.MinutenJeTag);
        if (alt > 0)
        {
            _bewegungen.RemoveRange(0, alt);
            _bewegungenAbgeholt = Math.Max(0, _bewegungenAbgeholt - alt);
        }
    }

    /// <summary>
    /// Wie viele Gaeste in den letzten <paramref name="stunden"/> Spielstunden angekommen und gegangen sind (Norman
    /// 10.12.2026, T-72: Pfeil an der Gästezahl). Zaehlt ab dem Laden des Spielstands.
    /// </summary>
    public (int Angekommen, int Gegangen) Veraenderung(double stunden = 24)
    {
        double ab = Jetzt.Spielminuten - stunden * 60;
        var neu = _bewegungen.Where(b => b.Minute > ab).ToList();
        return (neu.Count(b => b.Ankunft), neu.Count(b => !b.Ankunft));
    }

    /// <summary>Bewegungen seit dem letzten Abholen, fuer kurze Meldungen (T-78).</summary>
    public IReadOnlyList<Bewegung> BewegungenAbholen()
    {
        var neu = _bewegungen.Skip(_bewegungenAbgeholt).ToList();
        _bewegungenAbgeholt = _bewegungen.Count;
        return neu;
    }

    // ---------- Gaeste ----------
}
