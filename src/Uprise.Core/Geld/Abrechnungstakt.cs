using Uprise.Core.Versagen;
using Uprise.Core.Welt;

namespace Uprise.Core.Geld;

/// <summary>
/// R28-1 (Norman 21.12.2026): Laufende Einnahmen und Ausgaben alle paar Spielstunden (Standard 4) statt einmal um Mitternacht,
/// damit die Kasse sich über den Tag bewegt. Was gebucht wird, gibt die Spielwelt als Aktion herein (Tag, Minute im Tag, Anteil).
/// Um 0:00 läuft der Takt vor dem Tagesabschluss und rechnet den letzten Abschnitt dem alten Tag zu.
/// </summary>
public sealed class Abrechnungstakt : ISpielsystem
{
    private readonly Bauwerk _bw;
    private readonly double _minuten;
    private readonly Action<int, double, double> _abrechnen;
    private long _zuletzt = -1;

    /// <param name="abrechnen">Tag, Minute im Tag (bis wann), Anteil am Tag.</param>
    public Abrechnungstakt(Bauwerk bauwerk, double alleStunden, Action<int, double, double> abrechnen)
    {
        if (alleStunden <= 0 || 24 % alleStunden != 0) throw new ArgumentException("Der Takt muss den Tag teilen.", nameof(alleStunden));
        _bw = bauwerk;
        _minuten = alleStunden * 60;
        _abrechnen = abrechnen;
    }

    public double StundenBisZumNaechstenTermin => (_minuten - _bw.Spielminuten % _minuten) / 60;

    public void Zuruecksetzen() => _zuletzt = -1;

    public void Fortschreiten(double stunden, List<Meldung> meldungen)
    {
        double rest = _bw.Spielminuten % _minuten;
        if (rest > 1e-6 && _minuten - rest > 1e-6) return;
        long termin = (long)Math.Round(_bw.Spielminuten / _minuten);
        if (termin == _zuletzt) return;
        _zuletzt = termin;
        double ende = termin * _minuten;
        int tag = (int)Math.Floor((ende - 1) / Kalender.MinutenJeTag) + 1; // Kalender zählt ab Tag 1
        double minute = ende - (tag - 1) * (double)Kalender.MinutenJeTag;
        _abrechnen(tag, minute, _minuten / Kalender.MinutenJeTag);
    }
}
