using Uprise.Core.Versagen;

namespace Uprise.Core.Wissen;

/// <summary>
/// Forschungspunkte laufend über den Tag (Normans Test 0.9, T-197): Je Spielzeitschritt kommt der passende Anteil der
/// Tagesrate dazu, statt alles um Mitternacht. Die Rate gibt die Spielwelt als Funktion herein (Forscher, Büro, Strom).
/// </summary>
public sealed class Forschungstakt : ISpielsystem
{
    private readonly Forschungsabteilung _forschung;
    private readonly Func<double> _rateJeTag;

    public Forschungstakt(Forschungsabteilung forschung, Func<double> rateJeTag)
    {
        _forschung = forschung;
        _rateJeTag = rateJeTag;
    }

    public void Fortschreiten(double stunden, List<Meldung> meldungen) =>
        _forschung.Forschen(_rateJeTag() * stunden / 24, meldungen);
}
