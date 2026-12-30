using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Effekte;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Effekte (Paket „Lebendige Baustelle und Klangwelt“, Norman 25.12.2026): Rauch aus dem Schornstein brennender Holzöfen,
/// Funken an überlasteten Stromkabeln („Stromkabel zu dünn“), Staubwolken beim Einsturz. Rechnung im Kern
/// (<see cref="Rauchfahne"/>, <see cref="Funkenschlag"/>, <see cref="Staubwolken"/>), hier nur Kreise und Striche.
/// </summary>
public partial class BauAnsicht
{
    private static readonly Effektregeln EffektWerte = Effektregeln.Standard();
    private readonly Rauchfahne _rauch = new(EffektWerte.Rauch);
    private readonly Funkenschlag _funken = new(EffektWerte.Funken);
    private readonly Staubwolken _staub = new(EffektWerte.Staub);
    private static readonly Color Rauchfarbe = new("8e8983"), Staubfarbe = new("a89878"), Funkenfarbe = new("ffe38a");

    /// <summary>Räume, deren Ofen gerade brennt (Spielwelt.BrennendeOefen).</summary>
    public Func<IEnumerable<Raum>>? Oefen { get; set; }

    private double Sekunden => Time.GetTicksMsec() / 1000.0;

    /// <summary>Gibt es gerade Rauch, Funken oder Staub? Dann laufend neu zeichnen.</summary>
    internal bool EffekteLeben => _staub.Anzahl > 0 || _hatteRauchOderFunken;
    private bool _hatteRauchOderFunken;

    /// <summary>Staub an einer Einsturzstelle (Hauptszene, beim Einsturz).</summary>
    public void StaubAusloesen(double vonM, double bisM, double yM, double tonnen) => _staub.Ausloesen(vonM, bisM, yM, tonnen);

    /// <summary>Echte Zeit für die Staubteilchen (aus HervorhebungWeiter).</summary>
    private void EffekteWeiter(double delta) => _staub.Fortschreiten(delta);

    private void Kreis(Teilchen t, Color farbe)
    {
        if (t.Deckkraft <= 0.01) return;
        var p = Mass.ZuPixel(t.XM, t.YM);
        if (!_sicht.Grow(40).HasPoint(p)) return;
        DrawCircle(p, (float)(t.RadiusM * Mass.PixelJeMeter), farbe with { A = (float)t.Deckkraft });
    }

    private void ZeichneRauchUndStaub()
    {
        _hatteRauchOderFunken = false;
        if (StatikAnsicht || VersorgungAnsicht) return;
        if (Oefen is not null && Raeume is not null)
        {
            int h = Raeume.Katalog.RaumhoeheM;
            foreach (var ofen in Oefen())
            {
                var (x, y) = Rauchfahne.Schornstein(ofen, Raeume.Raeume, h);
                // kleiner Schornstein auf dem Dach
                var fuss = Mass.ZuPixel(x, y);
                DrawRect(new Rect2(fuss.X - 4, fuss.Y - 10, 8, 10), new Color("6a3a2a"));
                foreach (var t in _rauch.Wolken(x, y + 0.3, Sekunden, 0.6, ofen.Id)) Kreis(t, Rauchfarbe);
                _hatteRauchOderFunken = true;
            }
        }
        foreach (var t in _staub.Alle) Kreis(t, Staubfarbe);
    }

    private void ZeichneFunken()
    {
        if (StatikAnsicht || Leitungen is null || Versorgung is null) return;
        float k = Kamera!.Faktor;
        var ueberlastet = Versorgung.Ergebnis(Medium.Strom).Ueberlastet;
        if (ueberlastet.Count == 0) return;
        foreach (var l in Leitungen.Alle)
        {
            if (l.Medium != Medium.Strom || !l.Fertig || !ueberlastet.Contains(l.Id)) continue;
            var mitte = Mass.ZuPixel((l.Start.XMeter + l.Ende.XMeter) / 2, (l.Start.YMeter + l.Ende.YMeter) / 2);
            if (!_sicht.HasPoint(mitte)) continue;
            _hatteRauchOderFunken = true;
            // Norman 30.12.2026 (T-219): Funken ohne Erklärung verwirren, also steht der Grund daneben.
            if (!VersorgungAnsicht)
                Text(mitte + new Vector2(0, 16 / k), T("Stromkabel zu dünn: {0} % voll", (int)Math.Ceiling(Versorgung.Ergebnis(Medium.Strom).Auslastung[l.Id] * 100 - 1e-6)),
                    12, UiBaukasten.Warngelb);
            var (mx, my) = Mass.ZuMeter(mitte);
            foreach (var f in _funken.Funken(mx, my, Sekunden, l.Id))
            {
                var p = Mass.ZuPixel(f.XM, f.YM);
                var schweif = (p - mitte).Normalized() * 5 / k;
                DrawLine(p - schweif, p, Funkenfarbe with { A = (float)f.Deckkraft }, 3 / k);
            }
        }
    }
}
