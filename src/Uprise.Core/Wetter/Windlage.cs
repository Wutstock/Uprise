using Uprise.Core.Statik;
using Uprise.Core.Versagen;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Wetter;

/// <summary>
/// Bringt den Wind in die Statik (Paket Hochbau mit Stahl, Norman R45-1): bei Sturm voll, sonst ein Teil davon, und nur an
/// Häusern, die über <see cref="Windregeln.AbHoeheM"/> hinausragen. Hielte ein Teil den nächsten Sturm nicht aus, warnt der
/// Wetterbericht vorher und nennt Stelle und Abhilfe.
/// </summary>
public sealed class Windlage : ISpielsystem
{
    private readonly Wetterdienst _wetter;
    private readonly Bauwerk _bw;
    private readonly Func<bool> _wetterWirkt;
    private readonly Func<bool> _hochbauErforscht;
    private double _gewarntVor = -1;

    /// <param name="hochbauErforscht">Kennt der Spieler schon Windverband und starke Stützen? Dann gilt der Bestandsschutz nicht mehr.</param>
    public Windlage(Wetterdienst wetter, Bauwerk bauwerk, Func<bool> wetterWirkt, Func<bool> hochbauErforscht)
    {
        _wetter = wetter;
        _bw = bauwerk;
        _wetterWirkt = wetterWirkt;
        _hochbauErforscht = hochbauErforscht;
    }

    private Windregeln Regeln => _bw.Windregeln;

    /// <summary>Bestandsschutz (Meter): Ein altes Haus, das beim Laden schon so hoch war, bleibt ohne Wind, bis der Spieler höher
    /// baut oder „Hochbau 1“ erforscht. 0 = kein Bestandsschutz (jedes neue Spiel).</summary>
    public double SchonhoeheM { get; set; }

    /// <summary>Spielstände von vor dem Hochbau-Paket: Was schon steht, wird geschont.</summary>
    public void BestandSchuetzen() => SchonhoeheM = _bw.ImWind ? _bw.HoeheMeter : 0;

    public bool Aktiv => _wetterWirkt() && (_hochbauErforscht() || _bw.HoeheMeter > SchonhoeheM);

    private double Jetzt => _bw.Spielminuten / 60;

    public void Fortschreiten(double stunden, List<Meldung> meldungen)
    {
        Auffrischen();
        Warnen(meldungen);
    }

    public void NachAenderung(List<Meldung> meldungen) => Auffrischen();

    public void Zuruecksetzen() => _gewarntVor = -1;

    private void Auffrischen()
    {
        bool aktiv = Aktiv;
        double faktor = !aktiv ? 0 : _wetter.Lage(Jetzt) == Wetterlage.Sturm ? 1 : Regeln.SonstAnteil;
        _bw.WindSetzen(Regeln.SturmKNjeM2 * faktor, aktiv);
    }

    /// <summary>Beginn des nächsten Sturms, wenn er innerhalb der Warnzeit kommt; läuft er schon, null.</summary>
    public double? NaechsterSturm()
    {
        double jetzt = Jetzt;
        for (var p = _wetter.Phase(jetzt); p.BisStunde <= jetzt + Regeln.WarnStundenVorher;)
        {
            p = _wetter.Phase(p.BisStunde);
            if (p.Lage == Wetterlage.Sturm) return p.VonStunde;
        }
        return null;
    }

    /// <summary>Das am stärksten überlastete Teil im Sturm, oder null, wenn alles hält.</summary>
    public TeilErgebnis? Schwachstelle() =>
        !_bw.ImWind ? null : _bw.StatikBeiSturm.Teile.Values.Where(t => t.Auslastung > _bw.Regeln.WarnungAb).MaxBy(t => t.Auslastung);

    private void Warnen(List<Meldung> meldungen)
    {
        if (!Aktiv || !_bw.ImWind || NaechsterSturm() is not { } sturm || sturm == _gewarntVor) return;
        if (Schwachstelle() is not { } s || _bw.Finde(s.Id) is not { } teil) return;
        _gewarntVor = sturm;
        double x = (teil.Start.XMeter + teil.Ende.XMeter) / 2, y = (teil.Start.YMeter + teil.Ende.YMeter) / 2;
        meldungen.Add(new Meldung(Meldungsart.Warnung,
            T("In {0:0} Std. kommt Sturm! {1} Nr. {2} im {3}. Stockwerk wäre dann zu {4:0} % ausgelastet. Hilft: Windverband einbauen oder Stützen auf starken Stahl aufwerten.",
                Math.Max(1, Math.Ceiling(sturm - Jetzt)), Bauteil.ArtName(teil.Art), teil.Id,
                (int)(teil.Start.YMeter / Raster.StockwerkMeter) + 1, s.Auslastung * 100), x, y));
    }
}
