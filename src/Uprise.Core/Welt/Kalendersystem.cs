using Uprise.Core.Versagen;

namespace Uprise.Core.Welt;

/// <summary>
/// Loest um 0:00 den Tagesabschluss aus und nach jedem 7. Tag den Jahreszeitabschluss (Bauplan 0.4, Abschnitt 5).
/// Kosten, Bewertung, Zinsen und Bericht haengen sich ab Teil D und E an diese Ereignisse.
/// </summary>
public sealed class Kalendersystem : ISpielsystem
{
    private readonly Bauwerk _bw;
    private int _zuletztGemeldet;

    public Kalendersystem(Bauwerk bauwerk) => _bw = bauwerk;

    /// <summary>Ein Tag ist zu Ende; Wert = der Tag, der gerade begonnen hat. Neue Meldungen kommen in die Liste.</summary>
    public event Action<Kalender, List<Meldung>>? Tagesabschluss;

    /// <summary>Eine Jahreszeit ist zu Ende; Wert = Kalender am ersten Tag der neuen Jahreszeit.</summary>
    public event Action<Kalender, List<Meldung>>? Jahreszeitabschluss;

    public void Zuruecksetzen() => _zuletztGemeldet = 0;

    public double StundenBisZumNaechstenTermin
    {
        get
        {
            double rest = Kalender.MinutenJeTag - _bw.Spielminuten % Kalender.MinutenJeTag;
            return rest / 60;
        }
    }

    public void Fortschreiten(double stunden, List<Meldung> meldungen)
    {
        // Die Uhr hat schon weitergezaehlt; genau auf 0:00 angekommen?
        double imTag = _bw.Spielminuten % Kalender.MinutenJeTag;
        if (imTag > 1e-6 && Kalender.MinutenJeTag - imTag > 1e-6) return;
        var heute = new Kalender(Math.Round(_bw.Spielminuten));
        if (heute.Tag == _zuletztGemeldet) return; // Rundung: dieselbe Mitternacht nur einmal
        _zuletztGemeldet = heute.Tag;
        Tagesabschluss?.Invoke(heute, meldungen);
        if (heute.TagDerJahreszeit == 1) Jahreszeitabschluss?.Invoke(heute, meldungen);
    }
}
