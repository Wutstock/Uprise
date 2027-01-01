using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>Raeume als farbige Flaechen hinter dem Tragwerk, mit Namen (Bauplan 0.4, Abschnitt 7; Platzhalter-Grafik).</summary>
public partial class BauAnsicht
{
    private static readonly Color RaumKaputt = new("5a2a22");
    private static readonly Color RaumRahmenOk = new(0.5f, 0.95f, 0.5f, 0.9f);
    private static readonly Color RaumRahmenNein = new(1f, 0.4f, 0.35f, 0.9f);
    private static readonly Color KaputtSchrift = new("ff5a48");
    private static readonly Color NeuesTeilRand = new(1f, 1f, 1f, 0.95f);

    public Raumplan? Raeume { get; set; }

    /// <summary>Baufirma: geplante Teile werden als Baustelle gezeigt (Bauplan 0.4, Abschnitt 8).</summary>
    public Baufirma? Baufirma { get; set; }

    private static readonly Color Geruest = new(0.95f, 0.75f, 0.25f, 0.9f);

    /// <summary>Rahmen, der gerade fuer einen neuen Raum aufgezogen wird (Meter, Stockwerk).</summary>
    public (int VonM, int BisM, int Stockwerk, bool Ok)? RaumRahmen { get; set; }

    /// <summary>Zu wenig Geld für den geplanten Raum: Rahmen blinkt bis zu diesem Zeitpunkt rot (Norman 11.12.2026, T-112).</summary>
    public ulong GeldFehltBisMs { get; set; }

    private bool GeldFehltBlinkt => Time.GetTicksMsec() < GeldFehltBisMs;

    public int? RaumAuswahlId { get; set; }

    /// <summary>Griffe links und rechts am Rahmen zeigen: „Raum einrichten“ ist offen, die Breite laesst sich noch ziehen (T-14).</summary>
    public bool RaumGriffe { get; set; }

    /// <summary>Raeume, die dem gerade gezogenen Rahmen im Weg stehen: rot markiert (Norman 09.12.2026, T-15).</summary>
    public IReadOnlyCollection<int> ImWeg { get; set; } = Array.Empty<int>();

    /// <summary>Ansicht „Zustand“ (T-21, Norman 09.12.2026): Raeume und Bauteile nach Zustand eingefaerbt, gruen = neu, rot = kaputt.</summary>
    public bool ZustandAnsicht { get; set; }

    /// <summary>Gruen (neu) ueber Gelb (die Haelfte) nach Rot (verbraucht).</summary>
    internal static Color Zustandsfarbe(double zustand)
    {
        var rot = new Color("c0392b");
        var gelb = new Color("e0b030");
        var gruen = new Color("3a9a4a");
        float z = (float)Math.Clamp(zustand, 0, 1);
        return z < 0.5f ? rot.Lerp(gelb, z * 2) : gelb.Lerp(gruen, (z - 0.5f) * 2);
    }

    /// <summary>Ansicht „Lärm“ (Stufe 0.6, grob in drei Farben): Farbe und kurzer Text je Raum; null = Raum nicht einfärben.</summary>
    public Func<Raum, (Color Farbe, string Text)?>? Einfaerbung { get; set; }

    /// <summary>Geld-Ansicht (Bauplan 0.4, Abschnitt 14): je Raum Euro am Tag; null = aus.</summary>
    public IReadOnlyDictionary<int, double>? RaumGeld { get; set; }

    /// <summary>Standard-Tragwerk des Raums, der gerade angeboten wird: neue Teile halb durchsichtig, mitgenutzte grau umrandet.</summary>
    public Raumangebot? RaumAngebot { get; set; }

    /// <summary>Warnzeichen an den Engstellen des angebotenen Raums zeigen (nach „Statik-Grundlagen“, im Sandkasten immer).</summary>
    public bool EngstellenZeigen { get; set; } = true;

    /// <summary>Welcher Fund in einer Vitrine steht (Index in funde.json) oder null (Paket Welt und Untergrund, Teil H).</summary>
    /// <summary>Je Platz die Bild-Nummer des Fundes oder null (leerer Platz); Vitrine 1, Ausstellungsraum 4 Plätze (Norman 22.12.2026).</summary>
    public Func<Raum, IReadOnlyList<int?>>? FundeImRaum { get; set; }

    /// <summary>Fund im Glaskasten der Vitrine (erster Meter): deckt die Vase im Raumbild ab.</summary>
    private void ZeichneFund(Bildausschnitt fund, Rect2 flaeche, int meter)
    {
        float s = flaeche.Size.Y / 80f; // Raumbild: 80 px hoch, 32 px je Meter
        var glas = new Rect2(flaeche.Position.X + (6 + 32 * meter) * s, flaeche.End.Y - 45 * s, 20 * s, 22 * s);
        DrawRect(glas, new Color("b9d2da"));
        float g = 18 * s;
        DrawTextureRectRegion(fund.Bild, new Rect2(glas.GetCenter().X - g / 2, glas.End.Y - g - 1 * s, g, g), fund.Bereich);
    }

    private void ZeichneRaeume()
    {
        if (Raeume is null) return;
        int h = Raeume.Katalog.RaumhoeheM;
        foreach (var r in Raeume.Raeume)
        {
            var art = Raeume.Katalog[r.ArtId];
            var flaeche = RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, h);
            if (!_sicht.Intersects(flaeche)) continue;
            var farbe = new Color(art.Farbe);
            if (r.Zustand < 0.4) farbe = farbe.Darkened(0.35f); // Platzhalter fuer Moos und abblaetternde Farbe (OF-041)
            if (r.Kaputt) farbe = farbe.Lerp(RaumKaputt, 0.6f);
            if (r.ImBau)
            {
                if (!ZeichneBaustelleGrafik(flaeche, Geruestanteil(r.Id))) ZeichneBaustelle(flaeche);
                Text(flaeche.GetCenter(), Passend(T("Baustelle: {0}", art.Name), flaeche.Size.X * Kamera!.Faktor - 6, 12), 12, Geruest);
                continue;
            }
            double? geld = RaumGeld is not null && RaumGeld.TryGetValue(r.Id, out var g) ? g : null;
            if (geld is { } e) farbe = farbe.Lerp(e < 0 ? new Color("b03a2e") : new Color("3a9a4a"), 0.65f);
            if (ZustandAnsicht) farbe = Zustandsfarbe(r.Kaputt ? 0 : r.Zustand);
            var einfaerbung = Einfaerbung?.Invoke(r);
            if (einfaerbung is { } ef) farbe = ef.Farbe;
            bool bild = ZeichneRaumBild(r, flaeche);
            if (!bild) DrawRect(flaeche, farbe with { A = 0.55f });
            else if (geld is not null || ZustandAnsicht || einfaerbung is not null) DrawRect(flaeche, farbe with { A = 0.5f });
            if (!art.IstTerrasse) DrawRect(flaeche, Kontur with { A = 0.5f }, false, 1 / Kamera!.Faktor);
            float platz = flaeche.Size.X * Kamera!.Faktor - 6;
            // Mit Grafik steht der Name klein oben im Raum, damit Moebel und Gaeste frei bleiben.
            var namensOrt = bild ? new Vector2(flaeche.GetCenter().X, flaeche.Position.Y + 14 / Kamera.Faktor)
                : flaeche.GetCenter() + new Vector2(0, -6 / Kamera.Faktor);
            Text(namensOrt, Passend(art.Name, platz, bild ? 11 : 13), bild ? 11 : 13, Colors.White);
            // „kaputt“ in roter Schrift unter dem Namen, damit man es sofort sieht (Norman, T-07).
            bool eingestuerzt = Raeume.Eingestuerzt(r);
            if (eingestuerzt) ZeichneEinsturzKreuz(flaeche);
            if (r.Kaputt)
                Text(namensOrt + new Vector2(0, 14 / Kamera.Faktor), Passend(eingestuerzt ? T("eingestürzt") : T("kaputt"), platz, 13), 13, KaputtSchrift);
            else if (r.Ueberflutet)
            {
                // Grundwasser ohne Pumpenstrom (Paket Welt und Untergrund, Teil G): Wasser steht bis zur halben Höhe.
                DrawRect(new Rect2(flaeche.Position.X, flaeche.GetCenter().Y, flaeche.Size.X, flaeche.Size.Y / 2), new Color(0.2f, 0.45f, 0.85f, 0.6f));
                Text(namensOrt + new Vector2(0, 14 / Kamera.Faktor), Passend(T("vollgelaufen: Pumpe ohne Strom"), platz, 12), 12, KaputtSchrift);
            }
            else if (Geschlossen?.Invoke(r) is { } weil)
            {
                // Raum arbeitet gerade nicht: Absperrband und Grund (Norman 10.12.2026, T-57).
                ZeichneAbsperrband(flaeche);
                Text(flaeche.GetCenter() + new Vector2(0, 2 / Kamera.Faktor), Passend(T("geschlossen: {0}", weil), platz, 12), 12, KaputtSchrift);
            }
            else if (r.Gesperrt)
            {
                // Nach einem Ofenfeuer (Stufe 0.5): Russ an den Waenden, 1 Tag gesperrt.
                if (Grafik?.Versorgung("russ") is { } russ) Gekachelt(russ, flaeche.Position.X, flaeche.End.X, flaeche.Position.Y, flaeche.Size.Y);
                else DrawRect(flaeche, new Color(0.1f, 0.1f, 0.1f, 0.45f));
                Text(namensOrt + new Vector2(0, 14 / Kamera.Faktor), Passend(T("gesperrt (Ofenfeuer)"), platz, 13), 13, KaputtSchrift);
            }
            if (FundeImRaum?.Invoke(r) is { Count: > 0 } funde)
                for (int i = 0; i < funde.Count; i++)
                    if (funde[i] is int fundIndex && Grafik?.Fund(fundIndex) is { } fundBild) ZeichneFund(fundBild, flaeche, i);
            if (einfaerbung is { Text.Length: > 0 } et)
                Text(flaeche.GetCenter() + new Vector2(0, 12 / Kamera.Faktor), Passend(et.Text, platz, 12), 12, Colors.White);
            else if (ZustandAnsicht)
                Text(flaeche.GetCenter() + new Vector2(0, 12 / Kamera.Faktor), Passend(Mass.Prozent(r.Zustand), platz, 13), 13, Colors.White);
            else if (geld is { } euro)
                Text(flaeche.GetCenter() + new Vector2(0, 12 / Kamera.Faktor),
                    Passend(T("{0} {1}/Tag", euro < 0 ? "▼" : "▲", Mass.EuroVorzeichen(euro)), platz, 12), 12, euro < 0 ? new Color("ffb0a0") : new Color("c8f0c0"));
            else if (!Raeume.Erreichbar(r))
                Text(flaeche.GetCenter() + new Vector2(0, 12 / Kamera.Faktor), Passend(T("nicht erreichbar"), platz, 12), 12, new Color("ffb0a0"));
        }
    }

    /// <summary>Warum ein Raum gerade geschlossen ist (null = offen); setzt die Hauptszene aus den Gaesteregeln (T-57).</summary>
    public Func<Raum, string?>? Geschlossen { get; set; }

    /// <summary>Welche Zimmer der ausgewählte Raum versorgt (Bad, Imbiss; T-75). Werden hell umrandet.</summary>
    public Func<Raum, IReadOnlyList<int>>? Wirkbereich { get; set; }

    private static readonly Color WirkFarbe = new("7fd8ff");

    /// <summary>Zwei gekreuzte gelb-schwarze Absperrbaender quer durch den Raum (T-57).</summary>
    private void ZeichneAbsperrband(Rect2 f)
    {
        float breite = 0.22f * Mass.PixelJeMeter, stueck = 0.35f * Mass.PixelJeMeter;
        var gelb = new Color("f2c230");
        var schwarz = new Color("1c1c1c");
        foreach (var (von, bis) in new[]
        {
            (new Vector2(f.Position.X, f.Position.Y + f.Size.Y * 0.35f), new Vector2(f.End.X, f.Position.Y + f.Size.Y * 0.7f)),
            (new Vector2(f.Position.X, f.Position.Y + f.Size.Y * 0.7f), new Vector2(f.End.X, f.Position.Y + f.Size.Y * 0.35f)),
        })
        {
            float laenge = von.DistanceTo(bis);
            int teile = Math.Max(2, (int)(laenge / stueck));
            for (int i = 0; i < teile; i++)
                DrawLine(von.Lerp(bis, i / (float)teile), von.Lerp(bis, (i + 1) / (float)teile), i % 2 == 0 ? gelb : schwarz, breite);
        }
    }

    /// <summary>Grosses rotes X ueber einem eingestuerzten Raum (Norman 09.12.2026, T-36: „einfach mit einem großen X ausxen“).</summary>
    private void ZeichneEinsturzKreuz(Rect2 flaeche)
    {
        float rand = 4 / Kamera!.Faktor, dicke = 4 / Kamera.Faktor;
        var innen = flaeche.Grow(-rand);
        var farbe = KaputtSchrift with { A = 0.9f };
        DrawLine(innen.Position, innen.End, farbe, dicke);
        DrawLine(new Vector2(innen.End.X, innen.Position.Y), new Vector2(innen.Position.X, innen.End.Y), farbe, dicke);
    }

    /// <summary>Auswahlrahmen und gezogener Rahmen, ueber dem Tragwerk gezeichnet.</summary>
    private void ZeichneRaumRahmen()
    {
        if (RaumAngebot is { } angebot && Bauwerk is not null)
        {
            // Neue Teile kraeftig und gestrichelt umrandet, damit man sieht, wo die Stuetzen stehen wuerden (T-06).
            foreach (var t in angebot.NeueTeile)
            {
                ZeichneBauteil(t, null, 0.8f);
                GestricheltUmranden(Flaeche(t).Grow(2 / Kamera!.Faktor), NeuesTeilRand);
            }
            foreach (int mitId in angebot.MitgenutzteTeile)
                if (Bauwerk.Finde(mitId) is { } teil)
                    DrawRect(Flaeche(teil).Grow(3 / Kamera!.Faktor), new Color(0.85f, 0.85f, 0.85f, 0.9f), false, 2 / Kamera.Faktor);
            if (EngstellenZeigen)
                foreach (var e in angebot.Stellen)
                {
                    var ort = Mass.ZuPixel(e.XMeter, e.YMeter);
                    DrawCircle(ort, 11 / Kamera!.Faktor, new Color(0.85f, 0.1f, 0.05f, 0.9f));
                    Text(ort + new Vector2(0, 6 / Kamera.Faktor), "!", 16, Colors.White);
                }
        }
        if (Raeume is not null && RaumAuswahlId is { } wid && Raeume.Finde(wid) is { } quelle && Wirkbereich?.Invoke(quelle) is { Count: > 0 } versorgt)
            foreach (int zid in versorgt)
                if (Raeume.Finde(zid) is { } z)
                {
                    // T-75: versorgte Zimmer hell getönt, gestrichelt wirkt zu unruhig, daher dünner Rand
                    var fz = RaumFlaeche(z.VonM, z.BisM, z.Stockwerk, Raeume.Katalog.RaumhoeheM);
                    DrawRect(fz, WirkFarbe with { A = 0.16f });
                    DrawRect(fz.Grow(1 / Kamera!.Faktor), WirkFarbe, false, 2 / Kamera.Faktor);
                    Text(new Vector2(fz.GetCenter().X, fz.End.Y - 10 / Kamera.Faktor), T("versorgt"), 13, WirkFarbe);
                }
        if (Raeume is not null && RaumAuswahlId is { } id && Raeume.Finde(id) is { } gewaehlt)
            DrawRect(RaumFlaeche(gewaehlt.VonM, gewaehlt.BisM, gewaehlt.Stockwerk, Raeume.Katalog.RaumhoeheM).Grow(2 / Kamera!.Faktor),
                AuswahlFarbe, false, 3 / Kamera.Faktor);
        if (Raeume is not null)
            foreach (int weg in ImWeg)
                if (Raeume.Finde(weg) is { } r)
                {
                    var f0 = RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, Raeume.Katalog.RaumhoeheM);
                    DrawRect(f0, RaumRahmenNein with { A = 0.3f });
                    DrawRect(f0.Grow(2 / Kamera!.Faktor), RaumRahmenNein, false, 3 / Kamera.Faktor);
                }
        if (RaumRahmen is not { } rr || Raeume is null) return;
        var f = RaumFlaeche(rr.VonM, rr.BisM, rr.Stockwerk, Raeume.Katalog.RaumhoeheM);
        var farbe = rr.Ok ? RaumRahmenOk : RaumRahmenNein;
        DrawRect(f, farbe with { A = 0.18f });
        DrawRect(f, farbe, false, 2 / Kamera!.Faktor);
        if (GeldFehltBlinkt && Time.GetTicksMsec() / 250 % 2 == 0)
        {
            DrawRect(f, RaumRahmenNein with { A = 0.3f });
            DrawRect(f.Grow(2 / Kamera.Faktor), RaumRahmenNein, false, 4 / Kamera.Faktor);
        }
        Text(f.GetCenter(), T("{0} m", rr.BisM - rr.VonM), 14, Colors.White);
        ZeichneSonnen(f);
        if (!RaumGriffe) return;
        float k = Kamera.Faktor;
        foreach (float x in new[] { f.Position.X, f.End.X })
        {
            var griff = new Rect2(x - 4 / k, f.GetCenter().Y - f.Size.Y * 0.2f, 8 / k, f.Size.Y * 0.4f);
            DrawRect(griff, Colors.White);
            DrawRect(griff, new Color(0.1f, 0.1f, 0.1f), false, 1.5f / k);
        }
    }

    private void GestricheltUmranden(Rect2 f, Color farbe)
    {
        float k = Kamera!.Faktor;
        var ecken = new[] { f.Position, new Vector2(f.End.X, f.Position.Y), f.End, new Vector2(f.Position.X, f.End.Y), f.Position };
        for (int i = 0; i < 4; i++) DrawDashedLine(ecken[i], ecken[i + 1], farbe, 2 / k, 5 / k);
    }

    /// <summary>Geplante, noch nicht gebaute Teile: blass mit gelbem Geruest-Rahmen; das Teil in Arbeit etwas kraeftiger.</summary>
    private void ZeichneGeplanteTeile()
    {
        if (Baufirma is null) return;
        var aktuell = Baufirma.Auftraege.Count > 0 ? Baufirma.Auftraege[0].Aktuell?.Teil : null;
        foreach (var t in Baufirma.GeplanteTeile)
        {
            bool inArbeit = ReferenceEquals(t, aktuell);
            ZeichneBauteil(t, null, inArbeit ? 0.55f : 0.25f);
            DrawRect(Flaeche(t).Grow(1 / Kamera!.Faktor), Geruest with { A = inArbeit ? 0.95f : 0.5f }, false, 1.5f / Kamera.Faktor);
        }
    }

    /// <summary>Raum im Bau: schraeg gestreift wie ein Bauzaun (Platzhalter fuer Geruest-Grafik).</summary>
    private void ZeichneBaustelle(Rect2 f)
    {
        DrawRect(f, new Color(0.3f, 0.3f, 0.3f, 0.25f));
        float abstand = 12 / Kamera!.Faktor;
        for (float x = f.Position.X - f.Size.Y; x < f.End.X; x += abstand)
        {
            var a = new Vector2(Math.Max(x, f.Position.X), f.End.Y - Math.Max(0, f.Position.X - x));
            var b = new Vector2(Math.Min(x + f.Size.Y, f.End.X), f.Position.Y + Math.Max(0, x + f.Size.Y - f.End.X));
            DrawLine(a, b, Geruest with { A = 0.35f }, 1 / Kamera.Faktor);
        }
        DrawRect(f, Geruest with { A = 0.7f }, false, 1.5f / Kamera.Faktor);
    }

    /// <summary>Kuerzt einen Namen mit „…“, bis er in die Raumbreite (Bildschirmpixel) passt.</summary>
    private static string Passend(string text, float breitePx, int groesse)
    {
        groesse = UiBaukasten.Schrift(groesse);
        var schrift = ThemeDB.FallbackFont;
        if (schrift.GetStringSize(text, HorizontalAlignment.Left, -1, groesse).X <= breitePx) return text;
        for (int n = text.Length - 1; n > 1; n--)
        {
            string kurz = text[..n].TrimEnd() + "…";
            if (schrift.GetStringSize(kurz, HorizontalAlignment.Left, -1, groesse).X <= breitePx) return kurz;
        }
        return "";
    }

    /// <summary>Raum vom Fussboden bis unter die Decke darueber (die Decke haengt 0,5 m von der Stockwerkslinie).</summary>
    public static Rect2 RaumFlaeche(int vonM, int bisM, int stockwerk, int raumhoeheM)
    {
        var unten = Mass.ZuPixel(vonM, stockwerk * raumhoeheM);
        var oben = Mass.ZuPixel(bisM, (stockwerk + 1) * raumhoeheM - DeckeDickeMeter);
        return new Rect2(unten.X, oben.Y, oben.X - unten.X, unten.Y - oben.Y);
    }
}
