using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Boden;
using Uprise.Core.Versagen;

namespace Uprise.Darstellung;

/// <summary>
/// Stufe 0.3 (Bauplan Abschnitte 2 bis 4): Bodenschichten (nur gebohrt oder mit „Boden zeigen“), Fundamente im Boden,
/// eingesunkener und schiefer Bau in echter Groesse, Risse und Knarzen als Vorwarnung, Truemmer.
/// </summary>
public partial class BauAnsicht
{
    private static readonly Color BohrRand = new("f0e6c8");

    /// <summary>Sandkasten-Schalter: alle Bodenschichten aufdecken (A4).</summary>
    public bool BodenZeigen { get; set; }

    /// <summary>Teile, die gerade knarzen (ueber 100 %); vom Zeitlauf.</summary>
    public IReadOnlySet<int> Gewarnt { get; set; } = new HashSet<int>();

    /// <summary>Eingesunkenen Bau verschoben zeichnen (nur wenn etwas eingesunken ist).</summary>
    public bool EinsinkenZeigen { get; set; }

    private Transform2D _basis = Transform2D.Identity;

    /// <summary>Verschiebt die Zeichnung des Teils um sein Einsinken bzw. seine Schraeglage (echte Groesse, nicht ueberhoeht).</summary>
    private void Versetzen(Bauteil b)
    {
        if (!EinsinkenZeigen || Bauwerk is null) return;
        float m = Mass.PixelJeMeter;
        Vector2 ps, pe;
        if (b.IstFundament)
        {
            var (l, r) = Bauwerk.Setzungen.Fundament(b.Id);
            ps = new Vector2(0, (float)l * m);
            pe = new Vector2(0, (float)r * m);
        }
        else if (Statik?.EndVerschiebung(b.Id) is { } v)
        {
            ps = new Vector2((float)v.Start.Dx, -(float)v.Start.Dy) * m;
            pe = new Vector2((float)v.Ende.Dx, -(float)v.Ende.Dy) * m;
        }
        else return;
        if (ps.LengthSquared() < 0.04f && pe.LengthSquared() < 0.04f) return;
        var a = Mass.ZuPixel(b.Start);
        var e = Mass.ZuPixel(b.Ende);
        float winkel = (e - a).AngleTo(e + pe - (a + ps));
        _basis = new Transform2D(winkel, a + ps) * new Transform2D(0, -a);
        DrawSetTransformMatrix(_basis);
    }

    private void Zuruecksetzen()
    {
        if (_basis == Transform2D.Identity) return;
        _basis = Transform2D.Identity;
        DrawSetTransformMatrix(_basis);
    }

    /// <summary>
    /// Bodenschichten: ganz mit „Boden zeigen“ (Sandkasten), sonst nur die aufgedeckten Felder von 1 m × 1 m
    /// (Bohrung, Graben, Gutachten; Paket Welt und Untergrund, Teil B).
    /// </summary>
    private void ZeichneBodenschichten(Rect2 sicht)
    {
        if (Bauwerk is null || sicht.End.Y <= 0) return;
        var boden = Bauwerk.Boden;
        var regeln = Bauwerk.Regeln;
        float m = Mass.PixelJeMeter, k = Kamera!.Faktor;
        int tiefeM = BodenZeigen || boden.AllesAufgedeckt ? Math.Max((int)regeln.BohrtiefeM, 16) : SichtbareTiefe(boden, (int)regeln.BohrtiefeM);
        float tiefe = tiefeM * m;
        foreach (var abschnitt in boden.Abschnitte)
        {
            float ax0 = abschnitt.VonMeter * m, ax1 = abschnitt.BisMeter * m;
            if (ax1 < sicht.Position.X || ax0 > sicht.End.X) continue;
            if (BodenZeigen || boden.AllesAufgedeckt)
            {
                ZeichneSaeule(abschnitt, ax0, ax1, 0, tiefeM, beschriften: true);
                if (boden.GrundwasserTiefeM is { } gwAlles)
                    DrawLine(new Vector2(ax0, (float)gwAlles * m), new Vector2(ax1, (float)gwAlles * m), Grundwasserfarbe, 3 / k);
                continue;
            }
            for (int meter = abschnitt.VonMeter; meter < abschnitt.BisMeter; meter++)
            {
                float x0 = meter * m, x1 = x0 + m;
                if (x1 < sicht.Position.X || x0 > sicht.End.X) continue;
                // Zusammenhaengende aufgedeckte Tiefen am Stueck zeichnen.
                for (int t = 0; t < tiefeM; t++)
                {
                    if (!boden.IstAufgedeckt(meter, t)) continue;
                    int bis = t + 1;
                    while (bis < tiefeM && boden.IstAufgedeckt(meter, bis)) bis++;
                    ZeichneSaeule(abschnitt, x0, x1, t, bis, beschriften: false);
                    t = bis - 1;
                }
                // Grundwasserspiegel (Teil G): nur wo der Boden in dieser Tiefe aufgedeckt ist.
                if (boden.GrundwasserTiefeM is { } gw && boden.IstAufgedeckt(meter, (int)gw))
                    DrawLine(new Vector2(x0, (float)gw * m), new Vector2(x1, (float)gw * m), Grundwasserfarbe, 3 / k);
                if (boden.IstGebohrt(meter))
                {
                    DrawRect(new Rect2(x0, 0, m, (float)regeln.BohrtiefeM * m), BohrRand, false, 2 / k);
                    DrawLine(new Vector2(x0 + m / 2, -0.3f * m), new Vector2(x0 + m / 2, 0.1f * m), BohrRand, 3 / k);
                }
            }
        }
        if (!BodenZeigen && !boden.AllesAufgedeckt) ZeichneVerdeckt(boden, sicht);
        DrawRect(new Rect2(sicht.Position.X, 0, sicht.Size.X, 4), new Color("5d7a3a"));
    }

    /// <summary>Verdeckter Boden (Teil H): ein blasses „?“ je Feld von 5 m × 5 m, in dem noch nichts aufgedeckt ist.</summary>
    private void ZeichneVerdeckt(Bodenkarte boden, Rect2 sicht)
    {
        float m = Mass.PixelJeMeter, k = Kamera!.Faktor;
        if (5 * m * k < 40) return; // zu weit weg: nur Unruhe
        const int feld = 5;
        for (int x = 0; x < boden.BreiteMeter; x += feld)
            for (int t = 0; t < 15; t += feld)
            {
                var mitte = new Vector2((x + feld / 2f) * m, (t + feld / 2f) * m);
                if (!sicht.HasPoint(mitte)) continue;
                bool bekannt = false;
                for (int xx = x; xx < Math.Min(boden.BreiteMeter, x + feld) && !bekannt; xx++)
                    for (int tt = t; tt < t + feld && !bekannt; tt++) bekannt = boden.IstAufgedeckt(xx, tt);
                if (!bekannt) Text(mitte, "?", 22, new Color(1, 1, 1, 0.18f));
            }
    }

    private static readonly Color Grundwasserfarbe = new("3a78d8");

    /// <summary>Wie tief aufgedeckt wurde (mindestens die Bohrtiefe), damit tiefe Gruben ganz zu sehen sind.</summary>
    private static int SichtbareTiefe(Bodenkarte boden, int mindestens)
    {
        int tiefe = mindestens;
        foreach (ulong bits in boden.Aufgedeckt.Values)
            tiefe = Math.Max(tiefe, 64 - System.Numerics.BitOperations.LeadingZeroCount(bits));
        return tiefe;
    }

    /// <summary>Schichten eines Abschnitts zwischen zwei Tiefen (ganze Meter) als Rechtecke mit Muster.</summary>
    private void ZeichneSaeule(Bodenabschnitt abschnitt, float x0, float x1, int vonM, int bisM, bool beschriften)
    {
        var regeln = Bauwerk!.Regeln;
        float m = Mass.PixelJeMeter, k = Kamera!.Faktor;
        double oben = 0;
        foreach (var s in abschnitt.Schichten)
        {
            double unten = s.BisTiefeM;
            float y0 = (float)Math.Max(oben, vonM) * m, y1 = (float)Math.Min(unten, bisM) * m;
            if (y1 > y0)
            {
                var art = regeln.Bodenart(s.ArtId);
                var r = new Rect2(x0, y0, x1 - x0, y1 - y0);
                DrawRect(r, new Color(art.Farbe));
                // Krume, damit man die Bodenart auch ohne Farbe erkennt.
                ZeichneBodenmuster(art.Id, r);
                // Schichtgrenze (Teil H): dunkle Linie, wo die nächste Schicht beginnt.
                if (unten < bisM && unten < Schicht.Endlos)
                    DrawLine(new Vector2(x0, y1), new Vector2(x1, y1), new Color(0, 0, 0, 0.35f), 2 / k);
                if (beschriften && y1 - y0 >= 0.8f * m && (x1 - x0) * k > 60)
                    Text(new Vector2((x0 + x1) / 2, y0 + 18 / k), art.Name, 13, new Color(1, 1, 1, 0.85f));
            }
            oben = unten;
            if (oben >= bisM) break;
        }
    }

    private void ZeichneBodenmuster(string art, Rect2 r)
    {
        float m = Mass.PixelJeMeter;
        var punkt = new Color(0, 0, 0, 0.18f);
        switch (art)
        {
            case "fels": // Risse im Gestein
                for (float x = r.Position.X + m * 0.3f; x < r.End.X; x += m * 1.3f)
                    for (float y = r.Position.Y + m * 0.4f; y < r.End.Y; y += m * 1.1f)
                        DrawLine(new Vector2(x, y), new Vector2(x + m * 0.4f, y + m * 0.25f), punkt, -1);
                break;
            case "moor": // Wellen
                for (float y = r.Position.Y + m * 0.3f; y < r.End.Y; y += m * 0.6f)
                    for (float x = r.Position.X; x < r.End.X - m * 0.25f; x += m * 0.5f)
                        DrawLine(new Vector2(x, y), new Vector2(x + m * 0.25f, y - m * 0.1f), punkt, -1);
                break;
            case "kies": // Kiesel: kleine helle und dunkle Steinchen
                var hell = new Color(1, 1, 1, 0.22f);
                for (float x = r.Position.X + m * 0.15f; x < r.End.X - 3; x += m * 0.35f)
                    for (float y = r.Position.Y + m * 0.15f; y < r.End.Y - 2; y += m * 0.3f)
                    {
                        float versatz = ((int)(x * 7 + y * 13) % 5) * 1.2f;
                        DrawRect(new Rect2(x + versatz, y, 4, 3), punkt);
                        DrawRect(new Rect2(x + versatz, y, 2, 1), hell);
                    }
                break;
            case "sand": // Sand: feine, dichte Körner
                for (float x = r.Position.X + m * 0.1f; x < r.End.X; x += m * 0.2f)
                    for (float y = r.Position.Y + m * 0.1f + ((int)(x / (m * 0.2f)) % 2) * m * 0.1f; y < r.End.Y; y += m * 0.2f)
                        DrawRect(new Rect2(x, y, 1, 1), punkt);
                break;
            default: // Lehm: Punkte
                for (float x = r.Position.X + m * 0.25f; x < r.End.X; x += m * 0.5f)
                    for (float y = r.Position.Y + m * 0.25f; y < r.End.Y; y += m * 0.5f)
                        DrawRect(new Rect2(x, y, 2, 2), punkt);
                break;
        }
    }

    /// <summary>
    /// Vorwarnung auch ohne Statik-Ansicht (Zahlenpaket 3.4): ab 85 % Risse, ab 100 % Warnzeichen und „*knarz*“.
    /// </summary>
    private void ZeichneVorwarnung(Bauteil b)
    {
        if (Statik?.Fuer(b.Id) is not { AufDemBoden: false } e || Bauwerk is null) return;
        double w = Versagensrechnung.Wirksam(e, Bauwerk.Regeln);
        if (w < Bauwerk.Regeln.RissAb) return;
        var r = Brennpunkt(b, Flaeche(b), e);
        Risszeichen(b, r);
        if (!ZeichneBruchwarnung(b)) return;
        float k = Kamera!.Faktor;
        // Knarzen als Sprechblase, die immer wieder kurz erscheint (Ton kommt spaeter).
        ulong takt = Time.GetTicksMsec() / 700 + (ulong)b.Id;
        if (takt % 3 != 0) return;
        Text(r.GetCenter() + new Vector2(18 / k, -22 / k), T("*knarz*"), 14, new Color("ffe14d"));
    }

    /// <summary>
    /// Deutlich, bevor es bricht (Norman 10.12.2026, T-37): ueberlastete Teile blinken rot, mit Warnzeichen und der
    /// Restzeit direkt am Teil; in jeder Ansicht. false, wenn das Teil nicht ueberlastet ist.
    /// </summary>
    private bool ZeichneBruchwarnung(Bauteil b)
    {
        if (Statik?.Fuer(b.Id) is not { AufDemBoden: false } e || Bauwerk is null || Kamera is null) return false;
        if (Versagensrechnung.Wirksam(e, Bauwerk.Regeln) < Bauwerk.Regeln.WarnungAb) return false;
        WarntGerade = true;
        var r = Brennpunkt(b, Flaeche(b), e); // R14-2: nur das ueberlastete Feld blinkt
        float k = Kamera.Faktor;
        float puls = 0.5f + 0.5f * Mathf.Sin((float)(Time.GetTicksMsec() / 1000.0 * Mathf.Tau * 1.2));
        DrawRect(r.Grow(3 / k), Rot with { A = 0.25f + 0.5f * puls });
        Warnzeichen(r.GetCenter(), Rot);
        if (Versagensrechnung.BrichtInText(Versagensrechnung.RestStunden(Bauwerk, b, e)) is { } rest)
            Text(r.GetCenter() + new Vector2(0, 34 / k), rest, 15, Rot.Lightened(0.35f));
        return true;
    }

    /// <summary>Truemmerhaufen auf der Bodenlinie in Materialfarbe.</summary>
    private void ZeichneTruemmer()
    {
        if (Bauwerk is null) return;
        float m = Mass.PixelJeMeter;
        foreach (var t in Bauwerk.Grundstueck.Truemmer)
        {
            var farbe = Bauwerk.Katalog.Gibt(t.MaterialId) ? new Color(Bauwerk.Katalog[t.MaterialId].Farbe) : new Color("777777");
            float x0 = (float)t.XVonM * m, x1 = (float)t.XBisM * m;
            float hoehe = Math.Clamp((float)Math.Sqrt(Math.Max(0.1, t.Tonnen)) * 0.3f, 0.35f, 1.0f) * m;
            var haufen = new[] { new Vector2(x0, 0), new Vector2(x0 + (x1 - x0) * 0.3f, -hoehe), new Vector2(x0 + (x1 - x0) * 0.65f, -hoehe * 0.8f), new Vector2(x1, 0) };
            DrawColoredPolygon(haufen, farbe.Darkened(0.25f));
            var zufall = new Random(t.Id);
            for (int i = 0; i < Math.Max(3, (int)((x1 - x0) / m) * 2); i++)
            {
                float x = x0 + (float)zufall.NextDouble() * (x1 - x0);
                float y = -(float)zufall.NextDouble() * hoehe * 0.8f;
                float g = (0.12f + (float)zufall.NextDouble() * 0.2f) * m;
                var brocken = new Rect2(x - g / 2, y - g / 2, g, g * 0.6f);
                DrawRect(brocken, farbe);
                DrawRect(brocken, Kontur, false, -1);
            }
            DrawPolyline(haufen, Kontur, -1);
        }
    }
}
