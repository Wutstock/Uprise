using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Statik;

namespace Uprise.Darstellung;

/// <summary>
/// Statik-Ansicht (Bauplan 0.2, Abschnitt 3): Teile nach Auslastung gefaerbt, zusaetzlich Rand und Warnzeichen
/// (damit es auch ohne Farben lesbar ist, Emre E-03), Risszeichen, Pfeile am Boden, Testlasten und Verformung.
/// </summary>
public partial class BauAnsicht
{
    public static readonly Color Gruen = new("4caf50");
    public static readonly Color Gelb = new("f2d12e");
    public static readonly Color Orange = new("f28c28");
    public static readonly Color Rot = new("e53935");
    private static readonly Color AmBoden = new("9e9e9e");
    private static readonly Color Sandsack = new("c9a66b");
    private static readonly Color VerformungFarbe = new("d03cff");
    private static readonly Color PfeilFarbe = new("1f2a33");

    /// <summary>Ergebnis der Statik; wird vom Hauptszenen-Code gesetzt.</summary>
    public Statikergebnis? Statik { get; set; }

    public bool StatikAnsicht { get; set; }
    public bool VerformungZeigen { get; set; }

    /// <summary>Verformung so stark ueberhoeht, dass die groesste Verschiebung 0,5 m im Bild ist.</summary>
    public double Ueberhoehung
    {
        get
        {
            double max = Statik?.GroessteVerschiebungM() ?? 0;
            return max > 1e-9 ? Math.Min(0.5 / max, 5000) : 1;
        }
    }

    public enum Stufe { Gruen, Gelb, Orange, Rot }

    public static Stufe StufeVon(double auslastung) => auslastung switch
    {
        < 0.70 => Stufe.Gruen,
        < 0.85 => Stufe.Gelb,
        <= 1.0 => Stufe.Orange,
        _ => Stufe.Rot,
    };

    public static Color FarbeVon(Stufe s) => s switch
    {
        Stufe.Gruen => Gruen,
        Stufe.Gelb => Gelb,
        Stufe.Orange => Orange,
        _ => Rot,
    };

    /// <summary>Teil in der Statik-Ansicht: Farbe nach Auslastung, Rand nach Stufe, Warn- und Risszeichen.</summary>
    private void ZeichneStatikTeil(Bauteil b)
    {
        float k = Kamera!.Faktor;
        if (b.IstWindverband && Statik?.Fuer(b.Id) is { } w)
        {
            ZeichneStreben(b, FarbeVon(StufeVon(w.Auslastung)));
            if (StufeVon(w.Auslastung) == Stufe.Rot) Warnzeichen(Flaeche(b).GetCenter(), Rot);
            return;
        }
        var r = Flaeche(b);
        var e = Statik?.Fuer(b.Id);
        if (e is null)
        {
            // Haengt oder wurde nicht gerechnet: wie bisher rot schraffiert.
            ZeichneBauteil(b, Haengend, 1f);
            return;
        }
        if (e.AufDemBoden)
        {
            DrawRect(r, AmBoden);
            DrawRect(r, Kontur, false, -1);
            return;
        }
        // R14-2 (Norman 11.12.2026): lange Decken und Traeger je Feld zwischen zwei Stuetzen gefaerbt.
        var felder = e.Felder.Count > 1 ? e.Felder.Select(f => (Flaeche: FeldFlaeche(b, r, f), f.Auslastung)).ToList()
            : new List<(Rect2 Flaeche, double Auslastung)> { (r, e.Auslastung) };
        foreach (var (fr, auslastung) in felder)
        {
            var stufe = StufeVon(auslastung);
            if (e.Riss && stufe < Stufe.Orange) stufe = Stufe.Orange; // gerissen: mindestens „am Limit“
            DrawRect(fr, FarbeVon(stufe));
            if (b.Art == BauteilArt.Decke)
                DrawRect(new Rect2(fr.Position, new Vector2(fr.Size.X, 3)), new Color(1, 1, 1, 0.5f));
            float rand = stufe switch { Stufe.Gelb => 2, Stufe.Orange or Stufe.Rot => 4, _ => 1 } / k;
            DrawRect(fr, Kontur, false, stufe == Stufe.Gruen ? -1 : rand);
            if (stufe == Stufe.Rot) Warnzeichen(fr.GetCenter(), Rot);
        }
        if (e.Riss) Risszeichen(b, Brennpunkt(b, r, e));
    }

    /// <summary>Ausschnitt eines Felds (R14-2) aus der Flaeche des ganzen Teils.</summary>
    private static Rect2 FeldFlaeche(Bauteil b, Rect2 r, Feld f)
    {
        double von = b.Start.XMeter, laenge = Math.Max(0.01, b.Ende.XMeter - von);
        float x1 = r.Position.X + (float)((f.VonM - von) / laenge) * r.Size.X;
        float x2 = r.Position.X + (float)((f.BisM - von) / laenge) * r.Size.X;
        return new Rect2(x1, r.Position.Y, x2 - x1, r.Size.Y);
    }

    /// <summary>Wo Warnung, Riss und Restzeit stehen: im schlimmsten Feld, sonst mitten auf dem Teil.</summary>
    private static Rect2 Brennpunkt(Bauteil b, Rect2 r, TeilErgebnis e) =>
        e.SchlimmstesFeld is { } f && e.Felder.Count > 1 ? FeldFlaeche(b, r, f) : r;

    /// <summary>Dreieck mit Ausrufezeichen, immer gleich gross auf dem Bildschirm.</summary>
    private void Warnzeichen(Vector2 mitte, Color farbe)
    {
        float k = Kamera!.Faktor, g = 11 / k;
        var dreieck = new[] { mitte + new Vector2(0, -g), mitte + new Vector2(g, g * 0.8f), mitte + new Vector2(-g, g * 0.8f) };
        DrawColoredPolygon(dreieck, new Color("ffe14d"));
        DrawPolyline(new[] { dreieck[0], dreieck[1], dreieck[2], dreieck[0] }, Kontur, 2 / k);
        DrawLine(mitte + new Vector2(0, -g * 0.45f), mitte + new Vector2(0, g * 0.25f), Kontur, 2.5f / k);
        DrawCircle(mitte + new Vector2(0, g * 0.52f), 1.6f / k, Kontur);
    }

    /// <summary>Zickzack quer ueber das Teil: Mauerwerk reisst bzw. Vorwarnung ab 85 % (Stufe 0.3).</summary>
    private void Risszeichen(Bauteil b, Rect2 r)
    {
        float k = Kamera!.Faktor;
        var m = r.GetCenter();
        float a = 10 / k;
        var punkte = b.IstSenkrecht
            ? new[] { m + new Vector2(-a, -a * 1.5f), m + new Vector2(a * 0.3f, -a * 0.5f), m + new Vector2(-a * 0.3f, a * 0.5f), m + new Vector2(a, a * 1.5f) }
            : new[] { m + new Vector2(-a * 1.5f, -a), m + new Vector2(-a * 0.5f, a * 0.3f), m + new Vector2(a * 0.5f, -a * 0.3f), m + new Vector2(a * 1.5f, a) };
        DrawPolyline(punkte, Colors.White, 4 / k);
        DrawPolyline(punkte, Kontur, 2 / k);
    }

    /// <summary>Sandsaecke: drei Saecke uebereinander mit Gewicht darueber.</summary>
    private void ZeichneTestlasten()
    {
        if (Bauwerk is null) return;
        float m = Mass.PixelJeMeter;
        foreach (var t in Bauwerk.Testlasten)
        {
            var p = Mass.ZuPixel(t.Ort) + new Vector2(0, -OberkanteUeberLinie(t.Ort) * m);
            float breite = 0.8f * m, hoehe = 0.22f * m;
            for (int i = 0; i < 3; i++)
            {
                float versatz = i == 1 ? 0.1f * m : 0;
                var sack = new Rect2(p.X - breite / 2 + versatz - (i == 2 ? 0.1f * m : 0), p.Y - (i + 1) * hoehe, breite, hoehe);
                DrawRect(sack, Sandsack);
                DrawRect(sack, Kontur, false, -1);
            }
            Text(p + new Vector2(0, -3 * hoehe - 4 / Kamera!.Faktor), Mass.Tonnen(t.Tonnen), 15, Colors.White);
        }
    }

    /// <summary>Wie weit die Oberkante des Teils an diesem Punkt ueber seiner Linie liegt (Decke: 0, Traeger: halbe Dicke).</summary>
    private float OberkanteUeberLinie(Punkt ort)
    {
        var teil = Bauwerk!.Bauteile.FirstOrDefault(b => b.IstWaagerecht && b.Enthaelt(ort));
        return teil is null ? 0 : teil.Art == BauteilArt.Decke ? 0 : DickeMeter(teil.Art) / 2;
    }

    /// <summary>Pfeile unter der Bodenlinie: so viel Gewicht gibt jeder Fusspunkt in den Boden.</summary>
    private void ZeichneBodenkraefte()
    {
        if (Statik is null) return;
        float k = Kamera!.Faktor, m = Mass.PixelJeMeter;
        float letzteBeschriftung = float.NegativeInfinity;
        foreach (var b in Statik.Bodenkraefte)
        {
            if (Math.Abs(b.Tonnen) < 0.05) continue;
            var oben = Mass.ZuPixel(b.Ort) + new Vector2(0, 0.1f * m);
            var unten = oben + new Vector2(0, 1.1f * m);
            bool zieht = b.KN < 0; // Fusspunkt wird aus dem Boden gezogen
            var (anfang, spitze) = zieht ? (unten, oben) : (oben, unten);
            DrawLine(anfang, spitze, PfeilFarbe, 3 / k);
            float g = 6 / k;
            float richtung = zieht ? -1 : 1;
            DrawColoredPolygon(new[] { spitze, spitze + new Vector2(-g, -g * 1.4f * richtung), spitze + new Vector2(g, -g * 1.4f * richtung) }, PfeilFarbe);
            // Beschriftung nur, wenn sie nicht in die vorige hineinragt (bei kleinem Zoom).
            string text = (zieht ? T("zieht ") : "") + Mass.Tonnen(Math.Abs(b.Tonnen));
            float breite = (ThemeDB.FallbackFont.GetStringSize(text, HorizontalAlignment.Left, -1, UiBaukasten.Schrift(14)).X + 8) / k;
            if (unten.X - breite / 2 < letzteBeschriftung) continue;
            Text(unten + new Vector2(0, 16 / k), text, 14, Colors.White);
            letzteBeschriftung = unten.X + breite / 2;
        }
    }

    private void ZeichneVerformung()
    {
        if (Statik is null || Bauwerk is null) return;
        float k = Kamera!.Faktor;
        double faktor = Ueberhoehung;
        foreach (var b in Bauwerk.Bauteile)
        {
            var linie = Statik.VerformteLinie(b.Id, faktor);
            if (linie.Count < 2) continue;
            var punkte = linie.Select(p => Mass.ZuPixel(p.X, p.Y)).ToArray();
            DrawPolyline(punkte, new Color(0, 0, 0, 0.5f), 5 / k);
            DrawPolyline(punkte, VerformungFarbe, 3 / k);
        }
    }

    /// <summary>Text in fester Bildschirmgroesse an einem Weltpunkt, mittig, mit dunklem Rand.</summary>
    private void Text(Vector2 welt, string text, int groesse, Color farbe)
    {
        groesse = UiBaukasten.Schrift(groesse); // Regler „Schriftgröße“ (T-39)
        float k = Kamera!.Faktor;
        var schrift = ThemeDB.FallbackFont;
        float breite = schrift.GetStringSize(text, HorizontalAlignment.Left, -1, groesse).X;
        DrawSetTransformMatrix(_basis * new Transform2D(0, Vector2.One / k, 0, welt));
        var pos = new Vector2(-breite / 2, 0);
        DrawStringOutline(schrift, pos, text, HorizontalAlignment.Left, -1, groesse, 5, Colors.Black);
        DrawString(schrift, pos, text, HorizontalAlignment.Left, -1, groesse, farbe);
        DrawSetTransformMatrix(_basis);
    }
}
