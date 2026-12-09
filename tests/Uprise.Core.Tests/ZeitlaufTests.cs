using Uprise.Core.Versagen;
using static Uprise.Core.Tests.Hilfen;

namespace Uprise.Core.Tests;

/// <summary>Die Uhr treibt angemeldete Spielsysteme an (Bauplan 0.4, Umbau U4).</summary>
public class ZeitlaufTests
{
    /// <summary>Zaehlt Spielzeit und meldet sich zu jeder halben Stunde.</summary>
    private sealed class Zaehler : ISpielsystem
    {
        public double Summe;
        public int Termine;
        private double _bisTermin = 0.5;

        public double StundenBisZumNaechstenTermin => _bisTermin;

        public void Fortschreiten(double stunden, List<Meldung> meldungen)
        {
            Summe += stunden;
            _bisTermin -= stunden;
            if (_bisTermin > 1e-9) return;
            Termine++;
            _bisTermin = 0.5;
        }
    }

    [Fact]
    public void AngemeldetesSystem_bekommt_alle_Zeit_und_jeden_Termin()
    {
        var zeit = new Zeitlauf(NeuesBauwerk());
        var zaehler = new Zaehler();
        zeit.Anmelden(zaehler);
        zeit.Voranschreiten(3.25);
        Assert.Equal(3.25, zaehler.Summe, 9);
        Assert.Equal(6, zaehler.Termine);
    }

    [Fact]
    public void Ohne_bremsende_Meldung_bleibt_das_Tempo()
    {
        var zeit = new Zeitlauf(NeuesBauwerk());
        zeit.SetzeTempo(4);
        zeit.Voranschreiten(5);
        Assert.Equal(4, zeit.Tempo);
        Assert.False(zeit.Gebremst);
    }
}
