using Godot;
using Uprise.Core;

namespace Uprise.Darstellung;

/// <summary>
/// Zeichnet Himmel-Raster, Boden, Bauteile, Vorschau und Auswahl (Stufe 0.1, F2: einfache Bauteile in
/// Materialfarben der Probe v2 mit dunkler Kontur, keine Verlaeufe). Liest nur aus dem Kern, aendert nichts.
/// </summary>
public partial class BauAnsicht : Node2D
{
    private static readonly Color Kontur = new("2a1d14");
    private static readonly Color Haengend = new("d23a2a");
    private static readonly Color AuswahlFarbe = new("ffd84a");
    private static readonly Color Erde = new("6b4f35");
    private static readonly Color ErdeDunkel = new("4e3926");
    private static readonly Color Grasnarbe = new("5d7a3a");
    private static readonly Color LinieMeter = new(1, 1, 1, 0.32f);
    private static readonly Color LinieStockwerk = new(0.13f, 0.29f, 0.40f, 0.55f);
    private static readonly Color LinieViertel = new(1, 1, 1, 0.15f);
    private static readonly Color AussenSchatten = new(0.1f, 0.15f, 0.2f, 0.18f);

    public Bauwerk? Bauwerk { get; set; }
    public Kamera? Kamera { get; set; }
    public IReadOnlySet<int> HaengendeIds { get; set; } = new HashSet<int>();
    public int? AuswahlId { get; set; }

    /// <summary>Raster nur beim Bauen (Norman 09.12.2026, T-10): mit „Auswahl“ ohne offene Baugruppe ist es aus.</summary>
    public bool RasterZeigen { get; set; } = true;

    /// <summary>Bauteil, das gerade aufgezogen wird (noch nicht gesetzt).</summary>
    public Bauteil? Vorschau { get; set; }
    public bool VorschauErlaubt { get; set; }

    /// <summary>Eingerasteter Punkt unter der Maus beim Bauen, mit Hilfslinien.</summary>
    public Fangergebnis? Fang { get; set; }

    /// <summary>Auflager (X in Viertelmetern) unter dem Traeger/der Decke, die gerade aufgezogen wird.</summary>
    public IReadOnlyCollection<int>? Auflager { get; set; }

    private static readonly Color Hilfslinienfarbe = new(1f, 0.85f, 0.3f, 0.75f);
    private static readonly Color AuflagerFarbe = new("7ee07a");
    private static readonly Color Fadenkreuz = new(1, 1, 1, 0.45f);

    public override void _Draw()
    {
        if (Bauwerk is null || Kamera is null) return;
        long beginn = System.Diagnostics.Stopwatch.GetTimestamp();
        WarntGerade = false;
        var sicht = SichtbarerBereich();
        _sicht = sicht;
        ZeichneUmgebung(sicht);
        ZeichneBodenschichten(sicht);
        if (RasterZeigen) ZeichneRaster(sicht);
        ZeichneKran();
        ZeichneRaeume();
        ZeichneTechnik();
        ZeichneEinbauten();
        ZeichneBetrieb();
        ZeichneBelegt();
        ZeichneZimmerspuren(); // R41-2: Gepäck, zerwühlte Betten
        ZeichnePersonal();
        ZeichneGaeste();
        // Fundamente zuerst (im Boden), Decken zuletzt, damit Stuetzen darunter hinter der Deckenplatte verschwinden.
        foreach (var b in Bauwerk.Bauteile.OrderBy(t => t.IstFundament ? 0 : t.IstWindverband ? 1 : t.Art == BauteilArt.Decke ? 3 : 2))
        {
            if (!_sicht.Intersects(Flaeche(b))) continue; // außerhalb des Bildes (D-03); die Sicht hat schon 1 m Rand
            Versetzen(b);
            if (StatikAnsicht)
            {
                ZeichneStatikTeil(b);
                ZeichneBruchwarnung(b);
            }
            else
            {
                ZeichneBauteil(b, HaengendeIds.Contains(b.Id) ? Haengend : null, 1f);
                ZeichneVorwarnung(b);
                if (ZustandAnsicht && b.IstWindverband) ZeichneStreben(b, Zustandsfarbe(Bauwerk.ZustandVon(b.Id)) with { A = 0.7f });
                else if (ZustandAnsicht && !b.IstFundament) DrawRect(Flaeche(b), Zustandsfarbe(Bauwerk.ZustandVon(b.Id)) with { A = 0.7f });
            }
            Zuruecksetzen();
        }
        ZeichneBauarbeiter(); // Paket „Lebendige Baustelle“ (Norman 25.12.2026)
        if (VersorgungAnsicht) ZeichneVersorgungsAnsicht(sicht);
        else if (!StatikAnsicht)
        {
            ZeichneZwischendecken();
            ZeichneLeitungen();
        }
        ZeichneTruemmer();
        if (VerformungZeigen) ZeichneVerformung();
        if (StatikAnsicht) ZeichneBodenkraefte();
        ZeichneTestlasten();
        ZeichneSchneeAufDaechern();
        ZeichneRauchUndStaub();
        ZeichneReklame();
        ZeichneNacht(sicht);
        ZeichneLichterketten();
        ZeichneReklameLicht(); // Leuchtschilder über dem Nachtschleier
        ZeichneFunken(); // leuchten auch nachts
        ZeichneWetter(sicht);
        if (AuswahlId is { } id && Bauwerk.Finde(id) is { } auswahl)
            DrawRect(Flaeche(auswahl).Grow(2 / Kamera.Faktor), AuswahlFarbe, false, 2 / Kamera.Faktor);
        if (Vorschau is not null)
        {
            ZeichneBauteil(Vorschau, VorschauErlaubt ? null : Haengend, 0.6f);
        }
        if (Vorschau is { IstWaagerecht: true } v && Auflager is { } auflager)
        {
            // Kleine gruene Dreiecke dort, wo der Traeger aufliegt.
            float g = 8 / Kamera.Faktor;
            foreach (int ax in auflager)
            {
                var p = Mass.ZuPixel(new Punkt(ax, v.Start.Y)) + new Vector2(0, Flaeche(v).Size.Y / 2);
                var dreieck = new[] { p, p + new Vector2(-g, g * 1.4f), p + new Vector2(g, g * 1.4f) };
                DrawColoredPolygon(dreieck, AuflagerFarbe);
                DrawPolyline(new[] { dreieck[0], dreieck[1], dreieck[2], dreieck[0] }, Kontur, 1 / Kamera.Faktor);
            }
        }
        ZeichneGeplanteTeile();
        ZeichneRaumRahmen();
        ZeichneWeglinie();
        if (Fang is { } fang) ZeichneFang(fang, sicht);
        ZeichneHervorhebung();
        Zeichenzeit.Merken(System.Diagnostics.Stopwatch.GetElapsedTime(beginn).TotalMilliseconds);
    }

    private void ZeichneFang(Fangergebnis fang, Rect2 sicht)
    {
        float k = Kamera!.Faktor;
        // Hilfslinien: gestrichelt ueber den ganzen Bildschirm, durch den Endpunkt des Bezugsteils.
        foreach (var h in fang.Hilfslinien)
        {
            var bezug = Mass.ZuPixel(h.Bezug);
            if (h.Senkrecht)
                DrawDashedLine(new Vector2(bezug.X, sicht.Position.Y), new Vector2(bezug.X, sicht.End.Y), Hilfslinienfarbe, 1 / k, 6 / k);
            else
                DrawDashedLine(new Vector2(sicht.Position.X, bezug.Y), new Vector2(sicht.End.X, bezug.Y), Hilfslinienfarbe, 1 / k, 6 / k);
            DrawCircle(bezug, 3 / k, Hilfslinienfarbe);
        }
        var p = Mass.ZuPixel(fang.Punkt);
        // Fadenkreuz durch den Fangpunkt ueber den ganzen Bildschirm (zarte Hilfslinien zum Ausrichten).
        DrawDashedLine(new Vector2(sicht.Position.X, p.Y), new Vector2(sicht.End.X, p.Y), Fadenkreuz, 1 / k, 4 / k);
        DrawDashedLine(new Vector2(p.X, sicht.Position.Y), new Vector2(p.X, Math.Min(sicht.End.Y, 0)), Fadenkreuz, 1 / k, 4 / k);
        float r = 6 / k;
        switch (fang.Art)
        {
            case FangArt.Endpunkt: // Quadrat: genau am Ende eines Teils
                DrawRect(new Rect2(p - new Vector2(r, r), new Vector2(2 * r, 2 * r)), AuswahlFarbe, false, 2 / k);
                break;
            case FangArt.AufBauteil: // Raute: auf einem Teil
                DrawPolyline(new[] { p + new Vector2(0, -r), p + new Vector2(r, 0), p + new Vector2(0, r), p + new Vector2(-r, 0), p + new Vector2(0, -r) }, AuswahlFarbe, 2 / k);
                break;
            default: // Kreuz: Raster oder Hilfslinie
                DrawLine(p + new Vector2(-r, 0), p + new Vector2(r, 0), AuswahlFarbe, 1 / k);
                DrawLine(p + new Vector2(0, -r), p + new Vector2(0, r), AuswahlFarbe, 1 / k);
                break;
        }
    }

    /// <summary>Sichtbarer Ausschnitt des aktuellen Bildes; Räume außerhalb werden nicht gezeichnet (Code-Prüfung 0.9, D-03).</summary>
    private Rect2 _sicht;

    private bool ImBild(Uprise.Core.Welt.Raum r) =>
        _sicht.Intersects(RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, Raeume!.Katalog.RaumhoeheM));

    private Rect2 SichtbarerBereich()
    {
        var groesse = GetViewportRect().Size / Kamera!.Faktor;
        return new Rect2(Kamera.Position - groesse / 2, groesse).Grow(Mass.PixelJeMeter);
    }

    private void ZeichneUmgebung(Rect2 sicht)
    {
        // Erde unter der Bodenlinie, mit etwas Grasnarbe und Schichtstreifen.
        float links = sicht.Position.X, rechts = sicht.End.X;
        if (ZeichneUmgebungGrafik(sicht)) { }
        else if (sicht.End.Y > 0)
        {
            DrawRect(new Rect2(links, 0, rechts - links, sicht.End.Y), Erde);
            for (float y = Mass.PixelJeMeter * 2; y < sicht.End.Y; y += Mass.PixelJeMeter * 3)
                DrawRect(new Rect2(links, y, rechts - links, 4), ErdeDunkel);
            DrawRect(new Rect2(links, 0, rechts - links, 4), Grasnarbe);
        }
        // Ausserhalb des Baugelaendes leicht abgedunkelt.
        float breite = Bauwerk!.Grundstueck.BreiteMeter * Mass.PixelJeMeter;
        float hoehe = Raster.BaugelaendeHoeheMeter * Mass.PixelJeMeter;
        float oben = Math.Min(sicht.Position.Y, -hoehe);
        if (links < 0) DrawRect(new Rect2(links, oben, -links, -oben), AussenSchatten);
        if (rechts > breite) DrawRect(new Rect2(breite, oben, rechts - breite, -oben), AussenSchatten);
        if (sicht.Position.Y < -hoehe) DrawRect(new Rect2(0, sicht.Position.Y, breite, -hoehe - sicht.Position.Y), AussenSchatten);
    }

    private void ZeichneRaster(Rect2 sicht)
    {
        bool viertel = Kamera!.Faktor >= 2f;
        int maxX = Bauwerk!.Grundstueck.BreiteMeter * Punkt.ViertelJeMeter, maxY = Raster.MaxY;
        int x0 = Math.Max(0, (int)Math.Floor(sicht.Position.X / Mass.PixelJeMeter * 4));
        int x1 = Math.Min(maxX, (int)Math.Ceiling(sicht.End.X / Mass.PixelJeMeter * 4));
        int y0 = Math.Max(0, (int)Math.Floor(-sicht.End.Y / Mass.PixelJeMeter * 4));
        int y1 = Math.Min(maxY, (int)Math.Ceiling(-sicht.Position.Y / Mass.PixelJeMeter * 4));
        float oben = -maxY / 4f * Mass.PixelJeMeter, unten = 0, links = 0, rechts = maxX / 4f * Mass.PixelJeMeter;

        for (int x = x0; x <= x1; x++)
        {
            Color? farbe = x % 4 == 0 ? LinieMeter : viertel ? LinieViertel : null;
            if (farbe is { } f)
            {
                float px = x / 4f * Mass.PixelJeMeter;
                DrawLine(new Vector2(px, oben), new Vector2(px, unten), f, -1);
            }
        }
        for (int y = y0; y <= y1; y++)
        {
            bool stockwerk = y % (4 * Raster.StockwerkMeter) == 0;
            Color? farbe = stockwerk ? LinieStockwerk
                : y % 4 == 0 ? LinieMeter : viertel ? LinieViertel : null;
            if (farbe is { } f)
            {
                float py = -y / 4f * Mass.PixelJeMeter;
                // Stockwerkslinien 2 Bildschirmpixel stark, damit man die Geschosse sofort sieht.
                DrawLine(new Vector2(links, py), new Vector2(rechts, py), f, stockwerk ? 2 / Kamera.Faktor : -1);
            }
        }
    }

    /// <summary>
    /// Dicke im Bild: Stuetze und Traeger 0,2 m (Balken), Wand 0,25 m, Decke/Boden 0,5 m mit Zwischenboden fuer die
    /// Grundversorgung (Norman 08.12.2026). Die Decke haengt von der Stockwerkslinie nach unten: Oberkante = Fussboden.
    /// </summary>
    public const float DeckeDickeMeter = 0.5f;

    public static float DickeMeter(BauteilArt art) => art switch
    {
        BauteilArt.Decke => DeckeDickeMeter,
        BauteilArt.Wand => 0.25f,
        BauteilArt.Installationswand => 0.5f,
        _ => 0.2f,
    };

    /// <summary>Wie <see cref="DickeMeter(BauteilArt)"/>; starke Stahlstützen sind sichtbar dicker (0,3 m).</summary>
    public static float DickeMeter(Bauteil b) => b.MaterialId == "stahl_stark" ? 0.3f : DickeMeter(b.Art);

    /// <summary>Rechteck eines Bauteils in Pixeln, mittig auf seiner Linie; beim Windverband das ganze Feld.</summary>
    public static Rect2 Flaeche(Bauteil b)
    {
        float d = DickeMeter(b) * Mass.PixelJeMeter;
        var a = Mass.ZuPixel(b.Start);
        var e = Mass.ZuPixel(b.Ende);
        if (b.IstWindverband) return new Rect2(a.X, e.Y, e.X - a.X, a.Y - e.Y);
        if (b.IstFundament) return new Rect2(a.X, a.Y, e.X - a.X, Math.Max(1, b.TiefeMeter) * Mass.PixelJeMeter);
        if (b.IstSenkrecht) return new Rect2(a.X - d / 2, e.Y, d, a.Y - e.Y);
        return b.Art == BauteilArt.Decke
            ? new Rect2(a.X, a.Y, e.X - a.X, d)
            : new Rect2(a.X, a.Y - d / 2, e.X - a.X, d);
    }

    private void ZeichneBauteil(Bauteil b, Color? warnFarbe, float deckkraft)
    {
        if (Bauwerk is null || !Bauwerk.Katalog.Gibt(b.MaterialId)) return;
        var material = Bauwerk.Katalog[b.MaterialId];
        var grund = new Color(material.Farbe) with { A = deckkraft };
        if (Bauwerk.ZustandVon(b.Id) < 0.4) grund = grund.Darkened(0.35f); // Platzhalter fuer Moos und Farbe (OF-041)
        if (b.IstWindverband)
        {
            ZeichneStreben(b, (warnFarbe ?? grund) with { A = deckkraft });
            return;
        }
        var r = b.Art == BauteilArt.Installationswand ? AnWandGerueckt(b, Flaeche(b)) : Flaeche(b);
        if (!ZeichneBauteilKachel(b, r, deckkraft, Bauwerk.ZustandVon(b.Id) < 0.4))
        {
            DrawRect(r, grund);
            if (b.Art == BauteilArt.Decke) ZeichneDeckenaufbau(r, grund, deckkraft);
            else ZeichneMuster(b, r, grund);
        }
        if (warnFarbe is { } warn)
        {
            // Haengt in der Luft: rot schraffiert mit kraeftigem Rand (anders als jedes Material).
            DrawRect(r, warn with { A = 0.35f * deckkraft });
            ZeichneSchraffur(b, r, new Color(1, 0.93f, 0.85f, 0.9f * deckkraft));
            DrawRect(r, warn with { A = deckkraft }, false, 2 / Kamera!.Faktor);
            return;
        }
        DrawRect(r, Kontur with { A = deckkraft }, false, -1);
    }

    /// <summary>
    /// Decke/Boden von oben nach unten: heller Belag, tragende Platte (0,15 m), Zwischenboden fuer Leitungen (0,25 m,
    /// dunkel mit Balkenlage), Deckenverkleidung (0,1 m).
    /// </summary>
    private void ZeichneDeckenaufbau(Rect2 r, Color grund, float deckkraft)
    {
        float m = Mass.PixelJeMeter;
        float platte = 0.15f * m, zwischen = 0.25f * m;
        DrawRect(new Rect2(r.Position, new Vector2(r.Size.X, 3)), new Color("d9c7a0") with { A = deckkraft });
        var hohlraum = new Rect2(r.Position.X, r.Position.Y + platte, r.Size.X, zwischen);
        DrawRect(hohlraum, new Color("2b2622") with { A = 0.85f * deckkraft });
        // Kleine Balkenlage im Zwischenboden alle 1 m – dazwischen ist Platz fuer Leitungen (Stufe 0.5).
        for (float x = r.Position.X + m / 2; x < r.End.X - 2; x += m)
            DrawRect(new Rect2(x - 2, hohlraum.Position.Y, 4, hohlraum.Size.Y), grund.Darkened(0.2f));
        DrawLine(new Vector2(r.Position.X, hohlraum.Position.Y), new Vector2(r.End.X, hohlraum.Position.Y), grund.Darkened(0.4f), -1);
        DrawLine(new Vector2(r.Position.X, hohlraum.End.Y), new Vector2(r.End.X, hohlraum.End.Y), grund.Darkened(0.4f), -1);
    }

    private void ZeichneSchraffur(Bauteil b, Rect2 r, Color farbe)
    {
        float d = DickeMeter(b.Art) * Mass.PixelJeMeter;
        if (b.IstSenkrecht)
            for (float y = r.Position.Y; y + d <= r.End.Y; y += d)
                DrawLine(new Vector2(r.Position.X, y + d), new Vector2(r.End.X, y), farbe, -1);
        else
            for (float x = r.Position.X; x + d <= r.End.X; x += d)
                DrawLine(new Vector2(x, r.End.Y), new Vector2(x + d, r.Position.Y), farbe, -1);
    }

    /// <summary>Kleines Muster je Material, damit man es auch ohne Farbe erkennt.</summary>
    private void ZeichneMuster(Bauteil b, Rect2 r, Color grund)
    {
        var hell = grund.Lightened(0.18f);
        var dunkel = grund.Darkened(0.25f);
        float m = Mass.PixelJeMeter;
        switch (b.MaterialId)
        {
            case "holz":
                // Maserung: Streifen entlang des Bauteils.
                if (b.IstSenkrecht) DrawLine(new Vector2(r.Position.X + 3, r.Position.Y), new Vector2(r.Position.X + 3, r.End.Y), hell, -1);
                else DrawLine(new Vector2(r.Position.X, r.Position.Y + 3), new Vector2(r.End.X, r.Position.Y + 3), hell, -1);
                if (Bauteil.IstWandArt(b.Art))
                    for (float y = r.Position.Y + m / 2; y < r.End.Y; y += m / 2)
                        DrawLine(new Vector2(r.Position.X, y), new Vector2(r.End.X, y), dunkel, -1);
                break;
            case "mauerwerk":
                // Fugen: alle 0,25 m eine Lagerfuge.
                for (float y = r.Position.Y + m / 4; y < r.End.Y; y += m / 4)
                    DrawLine(new Vector2(r.Position.X, y), new Vector2(r.End.X, y), hell, -1);
                break;
            case "stahl":
            case "stahl_stark":
                // Steg in der Mitte (wie ein I-Profil von der Seite).
                if (b.IstSenkrecht) DrawLine(new Vector2(r.GetCenter().X, r.Position.Y), new Vector2(r.GetCenter().X, r.End.Y), dunkel, -1);
                else DrawLine(new Vector2(r.Position.X, r.GetCenter().Y), new Vector2(r.End.X, r.GetCenter().Y), dunkel, -1);
                break;
            case "stahlbeton":
                // Schalungsstoesse alle 1 m.
                if (b.IstSenkrecht)
                    for (float y = r.End.Y - m; y > r.Position.Y; y -= m)
                        DrawLine(new Vector2(r.Position.X, y), new Vector2(r.End.X, y), dunkel, -1);
                else
                    for (float x = r.Position.X + m; x < r.End.X; x += m)
                        DrawLine(new Vector2(x, r.Position.Y), new Vector2(x, r.End.Y), dunkel, -1);
                break;
        }
    }
}
