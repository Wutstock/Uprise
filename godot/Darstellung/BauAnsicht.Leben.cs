using Godot;
using Uprise.Core.Gaeste;

namespace Uprise.Darstellung;

/// <summary>
/// Stufe 0.7, Teil E (Bauplan Abschnitt 8, Norman R16-2 „Türhänger + Fensterlicht“): Man sieht ohne Klicken, wo jemand wohnt
/// (roter Türhänger, abends warmes Licht) und wo es hakt (Seufzer-Blase über Wartenden, „+N“ über zu langen Schlangen).
/// Was gilt, rechnet der Kern (<see cref="Lebenszeichen"/>); hier wird nur gezeichnet.
/// </summary>
public partial class BauAnsicht
{
    private static readonly Color Tuerhaenger = new("c0392b");
    private static readonly Color TuerhaengerKante = new("6e1a12");
    private static readonly Color LichtHell = new(1f, 0.82f, 0.42f, 0.32f);
    private static readonly Color LichtGedimmt = new(1f, 0.70f, 0.35f, 0.12f);
    private static readonly Color Blase = new("f4f1e8");
    private static readonly Color BlasenKante = new("3a3530");

    /// <summary>Türhänger (4 × 7 Pixel, an der Tür rechts im Zimmer) und Fensterlicht belegter Zimmer.</summary>
    private void ZeichneBelegt()
    {
        if (Gaeste is not { Aktiv: true } || Raeume is null) return;
        int h = Raeume.Katalog.RaumhoeheM;
        var belegt = Gaeste.BelegteZimmer;
        foreach (var r in Raeume.Raeume.Where(r => Raeume.Katalog[r.ArtId].IstZimmer && r.Benutzbar && ImBild(r)))
            ZeichneBelegtZeichen(RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, h), belegt.Contains(r.Id));
        foreach (var r in Raeume.Raeume.Where(r => belegt.Contains(r.Id) && !r.ImBau && ImBild(r)))
        {
            var f = RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, h);
            // Türklinke in Hüfthöhe (1,1 m), Hänger hängt darunter, knapp innen an der rechten Wand.
            float x = f.End.X - 9;
            float y = f.End.Y - 1.1f * Mass.PixelJeMeter;
            DrawRect(new Rect2(x - 1, y - 2, 6, 2), TuerhaengerKante);
            DrawRect(new Rect2(x, y, 4, 7), Tuerhaenger);
            DrawRect(new Rect2(x, y, 4, 7), TuerhaengerKante, false, 1);
        }
    }

    private static readonly Color Nachtfarbe = new(0.04f, 0.06f, 0.16f);

    /// <summary>
    /// Tag und Nacht (OF-079, Norman R4-2): Das Bild dunkelt in der Dämmerung ab (Sonne je Jahreszeit); belegte Zimmer
    /// leuchten abends, gehen nachts nach und nach aus und morgens wieder an; die Rezeption leuchtet, solange es dunkel ist.
    /// In Statik-, Versorgungs- und Zustandsansicht bleibt es hell, damit man alles erkennt.
    /// </summary>
    private void ZeichneNacht(Rect2 sicht)
    {
        if (Gaeste is not { Aktiv: true } || Raeume is null || StatikAnsicht || VersorgungAnsicht || ZustandAnsicht) return;
        var jetzt = Gaeste.Uhrzeit;
        var leben = Gaeste.Leben;
        float dunkel = (float)leben.Dunkelheit(jetzt);
        int h = Raeume.Katalog.RaumhoeheM;
        var belegt = Gaeste.BelegteZimmer;
        bool betrieb = leben.BetriebLeuchtet(jetzt);
        var hell = new List<Rect2>();
        var gedimmt = new List<Rect2>();
        foreach (var r in Raeume.Raeume.Where(r => !r.ImBau))
        {
            var licht = belegt.Contains(r.Id) ? leben.Licht(r.Id, true, jetzt)
                : r.ArtId is "rezeption" or "skylobby" && betrieb ? Fensterlicht.Hell : Fensterlicht.Aus;
            if (licht == Fensterlicht.Hell) hell.Add(RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, h));
            else if (licht == Fensterlicht.Gedimmt) gedimmt.Add(RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, h));
        }
        // Dunkel überall außer in hellen Räumen; gedimmte bekommen die halbe Dunkelheit. Darüber warmes Licht.
        var nacht = Nachtfarbe with { A = dunkel * (float)leben.NachtDunkel };
        if (dunkel > 0)
        {
            foreach (var teil in Ohne(sicht, hell.Concat(gedimmt).ToList())) DrawRect(teil, nacht);
            foreach (var f in gedimmt) DrawRect(f, nacht with { A = nacht.A / 2 });
        }
        foreach (var f in hell) DrawRect(f, LichtHell with { A = 0.1f + 0.12f * dunkel });
        foreach (var f in gedimmt) DrawRect(f, LichtGedimmt);
    }

    /// <summary>Die Fläche <paramref name="ganz"/> ohne die Löcher, als Streifen (senkrecht geschnitten an jeder Lochkante).</summary>
    private static IEnumerable<Rect2> Ohne(Rect2 ganz, List<Rect2> loecher)
    {
        var xs = loecher.SelectMany(l => new[] { l.Position.X, l.End.X }).Append(ganz.Position.X).Append(ganz.End.X)
            .Where(x => x >= ganz.Position.X && x <= ganz.End.X).Distinct().OrderBy(x => x).ToList();
        for (int i = 0; i + 1 < xs.Count; i++)
        {
            float x0 = xs[i], x1 = xs[i + 1], mitte = (x0 + x1) / 2;
            float y = ganz.Position.Y;
            foreach (var l in loecher.Where(l => l.Position.X <= mitte && l.End.X >= mitte).OrderBy(l => l.Position.Y))
            {
                if (l.Position.Y > y) yield return new Rect2(x0, y, x1 - x0, l.Position.Y - y);
                y = Math.Max(y, l.End.Y);
            }
            if (ganz.End.Y > y) yield return new Rect2(x0, y, x1 - x0, ganz.End.Y - y);
        }
    }

    private static readonly Color FreiFarbe = new("2e9a4a");

    /// <summary>
    /// Belegt/frei auf einen Blick (Norman 12.12.2026, Test 0.7, T-139): rundes Zeichen oben rechts im Zimmer, rot mit
    /// Figur = belegt, grün mit leerem Bett = frei. Bleibt beim Herauszoomen gleich groß,
    /// solange es ins Zimmer passt; auf den weitesten Stufen sitzt es kleiner in der Mitte (Paket Hochbau).
    /// </summary>
    private void ZeichneBelegtZeichen(Rect2 f, bool istBelegt)
    {
        if (Kamera is null) return;
        float s = 1 / Kamera.Faktor, passend = f.Size.Y * 0.035f;
        var m = 38 * s <= f.Size.Y ? new Vector2(f.End.X - 14 * s, f.Position.Y + 28 * s) : f.GetCenter();
        s = Math.Min(s, passend);
        DrawCircle(m, 10 * s, Colors.White);
        DrawCircle(m, 8.5f * s, istBelegt ? Tuerhaenger : FreiFarbe);
        if (istBelegt)
        {
            DrawCircle(m + new Vector2(0, -3 * s), 2.5f * s, Colors.White);
            DrawRect(new Rect2(m.X - 3.5f * s, m.Y, 7 * s, 5 * s), Colors.White);
        }
        else
        {
            DrawRect(new Rect2(m.X - 5 * s, m.Y, 10 * s, 2.5f * s), Colors.White);
            DrawRect(new Rect2(m.X - 5 * s, m.Y - 3 * s, 3 * s, 3 * s), Colors.White);
        }
    }

    /// <summary>Kleine Denkwolke „…“ über dem Kopf eines Wartenden (ab 15 Minuten).</summary>
    private void ZeichneSeufzer(Vector2 boden)
    {
        var mitte = boden + new Vector2(4, -2.3f * Mass.PixelJeMeter);
        var r = new Rect2(mitte.X - 9, mitte.Y - 5, 18, 10);
        DrawRect(r, Blase);
        DrawRect(r, BlasenKante, false, 1);
        DrawRect(new Rect2(mitte.X - 5, r.End.Y + 1, 3, 3), Blase);
        DrawRect(new Rect2(mitte.X - 7, r.End.Y + 5, 2, 2), Blase);
        for (int i = -1; i <= 1; i++) DrawRect(new Rect2(mitte.X + i * 5 - 1, mitte.Y - 1, 2, 2), BlasenKante);
    }

    /// <summary>„+N“ über dem Ende einer zu langen Schlange vor dem Raum.</summary>
    private void ZeichneMehrWartende(IEnumerable<Aufenthalt> aufenthalte)
    {
        if (Gaeste is null || Raeume is null || Kamera is null) return;
        int h = Raeume.Katalog.RaumhoeheM;
        foreach (var (raumId, mehr) in Gaeste.Leben.Mehr(aufenthalte))
        {
            if (Raeume.Finde(raumId) is not { } dienst) continue;
            double letzteM = dienst.VonM + 0.4 - Aufenthalte.SchlangenabstandM * (Gaeste.Leben.SchlangeSichtbar - 1);
            var ort = Mass.ZuPixel(letzteM - Aufenthalte.SchlangenabstandM, dienst.BodenM(h) + 2.2);
            Text(ort, "+" + mehr, 13, new Color("ffd890"));
        }
    }

    private static readonly Color Weglinienfarbe = new("7fd8ff");

    /// <summary>Weglinie der Ansicht „Nähe“ (Teil F) in Metern: x und Höhe des Bodens; null = keine Linie.</summary>
    public Func<IReadOnlyList<(double XM, double HoeheM)>>? Weglinie { get; set; }

    /// <summary>Weg als gestrichelte helle Linie knapp über dem Boden, Punkte an Anfang und Ende (Teil F).</summary>
    private void ZeichneWeglinie()
    {
        if (Weglinie?.Invoke() is not { Count: >= 2 } punkte || Kamera is null) return;
        var p = punkte.Select(x => Mass.ZuPixel(x.XM, x.HoeheM + 0.3)).ToArray();
        float dicke = 3 / Kamera.Faktor;
        for (int i = 1; i < p.Length; i++) DrawDashedLine(p[i - 1], p[i], Weglinienfarbe, dicke, 8 / Kamera.Faktor);
        DrawCircle(p[0], 5 / Kamera.Faktor, Weglinienfarbe);
        DrawCircle(p[^1], 5 / Kamera.Faktor, Weglinienfarbe);
    }
}
