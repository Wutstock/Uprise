using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Stufe 0.7b, Teil C (Emre): Kellerräume bekommen dicke Wände aus Erdreich und Beton, damit man sieht: Das liegt unter der
/// Erde. Generator und Wassertank sind Pixelbilder (werkzeuge/grafik, raeume.py „technik“).
/// </summary>
public partial class BauAnsicht
{
    private static readonly Color Kellerwand = new("6b6259");
    private static readonly Color Erdreich = new("4a3a2a");

    /// <summary>Meter in Pixel.</summary>
    private static float M(float meter) => meter * Mass.PixelJeMeter;

    private void ZeichneTechnik()
    {
        if (Raeume is null || Kamera is null) return;
        int h = Raeume.Katalog.RaumhoeheM;
        foreach (var r in Raeume.Raeume)
        {
            var f = RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, h);
            if (!_sicht.Intersects(f)) continue;
            if (r.Stockwerk < 0)
            {
                // Erdreich ringsum, darin die Kellerwand (0,25 m).
                DrawRect(f.Grow(M(0.35f)), Erdreich with { A = 0.6f }, false, M(0.3f));
                DrawRect(f, Kellerwand, false, M(0.2f));
            }
        }
    }
}

/// <summary>
/// Bauplan 0.8 Teile B, C, G (Emre): Einbauten im Technikraum stehen nebeneinander auf ihren Plätzen (1 Platz je Meter),
/// als Pixelbild je Stufe. Aufgerüstete Zimmerteile zeigen erst ein kleines Stufen-Zeichen an der Wand (Annahme P1).
/// </summary>
public partial class BauAnsicht
{
    private static readonly Color StufeZwei = new("d8b24a");
    private static readonly Color StufeDrei = new("e9e3d4");

    /// <summary>Einbauten und Zimmerteile (Bauplan 0.8).</summary>
    public Uprise.Core.Welt.Einbauplan? Einbauten { get; set; }

    private void ZeichneEinbauten()
    {
        if (Einbauten is null || Raeume is null) return;
        int h = Raeume.Katalog.RaumhoeheM;
        foreach (var (id, liste) in Einbauten.Alle)
        {
            if (Raeume.Finde(id) is not { } r || r.ImBau) continue;
            var f = RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, h);
            if (r.ArtId == Uprise.Core.Welt.Einbauplan.Technikraum) ZeichneTechnikEinbauten(r, f, liste);
            else ZeichneZimmerstufen(f, liste);
        }
    }

    private void ZeichneTechnikEinbauten(Uprise.Core.Welt.Raum r, Rect2 f, IEnumerable<Uprise.Core.Welt.Einbau> liste)
    {
        float platz = M(1), x = f.Position.X + M(0.5f); // Schaltkasten links frei lassen
        foreach (var e in liste.Where(e => !Einbauten!.Regeln[e.ArtId].IstZimmerteil))
        {
            var art = Einbauten!.Regeln[e.ArtId];
            float breite = art.Plaetze * platz;
            if (x + breite > f.End.X + 0.5f) x = f.End.X - breite; // schmaler Raum: am rechten Rand anschlagen
            if (Grafik?.Einbau(e.ArtId, e.Stufe) is { } bild)
            {
                float hoehe = bild.GetHeight() * platz / Grafik.PixelJeMeter;
                DrawTextureRect(bild, new Rect2(x, f.End.Y - hoehe, breite, hoehe), false, r.Kaputt ? new Color(0.6f, 0.6f, 0.6f) : Colors.White);
            }
            else
            {
                DrawRect(new Rect2(x + 2, f.End.Y - M(1.2f), breite - 4, M(1.2f)), new Color("7f8c8d"));
            }
            x += breite;
        }
    }

    /// <summary>Annahme P1: je aufgerüstetem Teil ein Punkt oben rechts im Zimmer, gold = Stufe 2, hell = Stufe 3.</summary>
    private void ZeichneZimmerstufen(Rect2 f, IEnumerable<Uprise.Core.Welt.Einbau> liste)
    {
        float d = M(0.18f), x = f.Position.X + M(0.3f); // links oben: rechts oben steht schon belegt/frei (T-139)
        foreach (var e in liste.Where(e => e.Stufe >= 2).OrderBy(e => e.ArtId))
        {
            var mitte = new Vector2(x, f.Position.Y + M(0.3f));
            DrawCircle(mitte, d * 0.5f, e.Stufe >= 3 ? StufeDrei : StufeZwei);
            DrawArc(mitte, d * 0.5f, 0, Mathf.Tau, 12, new Color(0, 0, 0, 0.6f), 1);
            x += d * 1.3f;
        }
    }
}

public partial class BauAnsicht
{
    /// <summary>
    /// T-167 (Normans Test 0.8): Eine Installationswand direkt neben einer Stütze oder Wand (0,5 m Abstand) wird bis an diese
    /// herangezogen, damit keine Lücke zu sehen ist. Leitungen laufen dort über den Durchbruch hinüber.
    /// </summary>
    private Rect2 AnWandGerueckt(Uprise.Core.Bauteil iw, Rect2 r)
    {
        if (Bauwerk is null) return r;
        int halb = Uprise.Core.Punkt.ViertelJeMeter / 2;
        int unten = Math.Min(iw.Start.Y, iw.Ende.Y), oben = Math.Max(iw.Start.Y, iw.Ende.Y);
        foreach (var n in Bauwerk.Bauteile)
        {
            if (!n.IstSenkrecht || n.Art == Uprise.Core.BauteilArt.Installationswand || Math.Abs(n.Start.X - iw.Start.X) != halb) continue;
            if (Math.Max(n.Start.Y, n.Ende.Y) <= unten || Math.Min(n.Start.Y, n.Ende.Y) >= oben) continue;
            float kante = Mass.ZuPixel(n.Start).X + (n.Start.X > iw.Start.X ? -1 : 1) * DickeMeter(n.Art) * Mass.PixelJeMeter / 2;
            r = n.Start.X > iw.Start.X ? r with { Size = r.Size with { X = kante - r.Position.X } }
                : new Rect2(kante, r.Position.Y, r.End.X - kante, r.Size.Y);
        }
        return r;
    }
}
