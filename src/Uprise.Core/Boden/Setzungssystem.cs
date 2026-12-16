using Uprise.Core.Versagen;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Boden;

/// <summary>
/// Einsinken jede volle Spielstunde und Schraeglage mit Meldung in drei Stufen (Designreferenz 5.6, Bauplan 0.3 Abschnitt 4).
/// </summary>
public sealed class Setzungssystem : ISpielsystem
{
    private readonly Bauwerk _bw;
    private double _bisEinsinken;

    public Setzungssystem(Bauwerk bauwerk)
    {
        _bw = bauwerk;
        Stufe = StufeVon(bauwerk.Statik.GroessteNeigungGrad);
    }

    /// <summary>0 = gerade, 1 = sichtbar (Tueren klemmen), 2 = gefaehrlich, 3 = kippt.</summary>
    public int Stufe { get; private set; }

    public double StundenBisZumNaechstenTermin => 1 - _bisEinsinken;

    public void Zuruecksetzen()
    {
        _bisEinsinken = 0;
        Stufe = StufeVon(_bw.Statik.GroessteNeigungGrad);
    }

    public void Fortschreiten(double stunden, List<Meldung> meldungen)
    {
        _bisEinsinken += stunden;
        if (_bisEinsinken < 1 - 1e-9) return;
        _bisEinsinken = 0;
        Einsinken(meldungen);
    }

    private void Einsinken(List<Meldung> meldungen)
    {
        if (_bw.Statik.Fehler is not null) return;
        var gruendungen = _bw.Gruendungen();
        // Bauplan 0.8 Teil F: einmal warnen, wenn Füße ohne Pflicht-Fundament schneller sinken.
        var fehlt = gruendungen.FirstOrDefault(g => g.FehltFundament && g.CmJeTag > 0);
        if (fehlt is not null && !_fundamentGemeldet)
            meldungen.Add(new Meldung(Meldungsart.Warnung,
                T("Fundament fehlt: Ab dem 3. Stock oder auf Moor sinken Stützen ohne Fundament dreimal so schnell ein. Abhilfe: unter die Stützen ein Fundament bauen."),
                fehlt.XVon / (double)Punkt.ViertelJeMeter, 0));
        _fundamentGemeldet = fehlt is not null;
        if (!Gruendungsrechnung.Einsinken(gruendungen, _bw.Setzungen, 1.0, _bw.Regeln.SetzungHoechstensCmJeStunde)) return;
        _bw.Grundstueck.SetzungGeaendert();

        var neu = _bw.Statik;
        int stufe = StufeVon(neu.GroessteNeigungGrad);
        if (stufe > Stufe)
        {
            var schief = neu.Neigungen.OrderByDescending(n => n.Grad).First();
            double x = (schief.XVonM + schief.XBisM) / 2;
            string grad = T("{0:0.0}°", schief.Grad);
            meldungen.Add(new Meldung(Meldungsart.Schraeglage, stufe switch
            {
                1 => T("Im Bau klemmen die Türen. Er steht {0} schief.", grad),
                2 => T("⚠ Der Bau steht gefährlich schief ({0}). Das Gewicht drückt zur tiefen Seite.", grad),
                _ => T("⚠ Der Bau kippt! ({0})", grad),
            }, x, schief.HoeheM / 2) { Bremst = stufe >= 2 });
        }
        Stufe = stufe;
    }

    private bool _fundamentGemeldet;

    private int StufeVon(double grad) =>
        grad >= _bw.Regeln.KippenAbGrad ? 3
        : grad >= _bw.Regeln.SchraegWarnungAbGrad ? 2
        : grad >= _bw.Regeln.SchraegSichtbarAbGrad ? 1 : 0;
}
