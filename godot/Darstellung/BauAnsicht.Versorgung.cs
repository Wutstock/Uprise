using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Versorgung;

namespace Uprise.Darstellung;

/// <summary>
/// Leitungen und Zwischendecken zeichnen (Bauplan 0.5, Teil B): Strom gelb, Wasser blau, Baustellen halb durchsichtig.
/// Mehrere Leitungen im selben Bauteil liegen leicht versetzt nebeneinander, damit man sie zaehlen kann.
/// Versorgungsansicht (Teil E, DR 4.2): alles andere grau, Leitungen nach Auslastung gefaerbt (gruen bis 70 %, gelb bis
/// 100 %, rot darueber, grau mit Sicherung raus), Hausanschluss als Kasten, Raeume ohne Strom/Wasser/Waerme mit rotem Zeichen.
/// </summary>
public partial class BauAnsicht
{
    private static readonly Color StromFarbe = new(0.95f, 0.78f, 0.25f);
    private static readonly Color WasserFarbe = new(0.30f, 0.60f, 0.95f);
    private static readonly Color ZwischendeckeFarbe = new(0.72f, 0.70f, 0.66f);

    /// <summary>Abstand nebeneinanderliegender Leitungen in Metern.</summary>
    private const float LeitungsAbstand = 0.07f;

    public Leitungsplan? Leitungen { get; set; }

    /// <summary>Leitung, die gerade gezogen wird, als Stuecke (um Ecken, T-177; rot, wenn sie so nicht geht).</summary>
    public IReadOnlyList<Leitung>? LeitungVorschau { get; set; }

    public bool LeitungVorschauErlaubt { get; set; }

    /// <summary>Einrastpunkt des Leitungswerkzeugs.</summary>
    public Punkt? LeitungsFang { get; set; }

    /// <summary>Versorgungsansicht an (Taste T, Ansicht „Versorgung“; springt beim Oeffnen der Gruppe Versorgung an).</summary>
    public bool VersorgungAnsicht { get; set; }

    /// <summary>Netz, Lasten und Hausanschluss fuer die Versorgungsansicht.</summary>
    public Versorgungssystem? Versorgung { get; set; }

    /// <summary>Raeume, die gerade nicht warm sind (fuer das Ofen-Zeichen); null = keine Waermepruefung.</summary>
    public Func<Uprise.Core.Welt.Raum, bool>? Kalt { get; set; }

    /// <summary>Raum braucht Wärme und hat sie gerade (roter Punkt, T-81).</summary>
    public Func<Uprise.Core.Welt.Raum, bool>? Beheizt { get; set; }

    /// <summary>Füllstand der Müll-Sammelstelle (0–1, über 1 = läuft über) für diesen Raum; null = keine Sammelstelle (Stufe 0.6, DR 4.6).</summary>
    public Func<Uprise.Core.Welt.Raum, double?>? Muellstand { get; set; }

    private static readonly Color WaermeFarbe = new("ff6a4a");
    private static readonly Color MuellFarbe = new("5ac85a");

    private static readonly Color Grauschleier = new(0.12f, 0.13f, 0.16f, 0.62f);
    private static readonly Color LastGruen = new(0.35f, 0.85f, 0.40f);
    private static readonly Color LastGelb = new(0.98f, 0.82f, 0.25f);
    private static readonly Color LastRot = new(0.95f, 0.28f, 0.22f);
    private static readonly Color SicherungRaus = new(0.55f, 0.55f, 0.58f);

    /// <summary>Farbe einer Leitung ohne Verbindung zum Netz (für die Legende).</summary>
    public static Color OhneNetz => SicherungRaus;

    /// <summary>Farbe nach Auslastung (0 = leer, 1 = voll).</summary>
    public static Color Lastfarbe(double auslastung) =>
        auslastung > 1 + 1e-9 ? LastRot : auslastung > 0.7 ? LastGelb : LastGruen;

    /// <summary>
    /// Feste Spur je Art (T-122, Norman 11.12.2026): Strom immer oben, Wasser darunter – egal in welcher Reihenfolge gebaut
    /// wurde. Mehrere gleicher Art (Installationswand, Zwischendecke) liegen jeweils zwei Spuren weiter.
    /// </summary>
    private static int Spur(IEnumerable<Leitung> alle, Leitung l)
    {
        int gleicheVorher = alle.Count(x => x.Id < l.Id && x.Medium == l.Medium && x.IstSenkrecht == l.IstSenkrecht && Gemeinsam(x, l));
        return gleicheVorher * 2 + (l.Medium == Medium.Strom ? 0 : 1);
    }

    private void ZeichneVersorgungsAnsicht(Rect2 sicht)
    {
        DrawRect(sicht, Grauschleier);
        ZeichneZwischendecken();
        if (Leitungen is null || Kamera is null) return;
        var liste = Leitungen.Alle;
        var tot = new List<Leitung>();
        foreach (var l in liste)
        {
            int platz = Spur(liste, l);
            // T-58: Die Leitung behaelt ihre Medienfarbe (Strom gelb, Wasser blau); die Auslastung zeigt der Rand.
            Color? rand = null, farbe = null;
            if (l.Fertig && Versorgung is not null)
            {
                var e = Versorgung.Ergebnis(l.Medium);
                bool raus = Versorgung.SicherungRaus.Contains(l.Id);
                if (raus) farbe = SicherungRaus;
                rand = raus ? LastRot : Lastfarbe(e.Auslastung.GetValueOrDefault(l.Id));
                // T-189: nicht mit dem Hausanschluss verbunden → grau mit rotem Rand, offene Enden als roter Punkt.
                if (!e.AmNetz.Contains(l.Id))
                {
                    farbe = SicherungRaus;
                    rand = LastRot;
                    tot.Add(l);
                }
            }
            ZeichneLeitung(l, platz, l.Fertig ? 1f : 0.45f, farbe, rand: rand, alle: liste);
        }
        foreach (var l in liste.Where(l => l.Fertig)) ZeichneSorte(l, liste);
        foreach (var l in tot) ZeichneOffeneEnden(l, liste);
        foreach (var v in LeitungVorschau ?? Array.Empty<Leitung>())
            ZeichneLeitung(v, Spur(liste.Append(v), v), 0.8f,
                LeitungVorschauErlaubt ? null : Haengend);
        if (LeitungsFang is { } f) DrawCircle(Mass.ZuPixel(f), 4 / Kamera.Faktor, new Color(1, 0.95f, 0.4f));
        ZeichneStichleitungen();
        ZeichneHausanschluss();
        ZeichneVersorgungsZeichen();
    }

    /// <summary>
    /// Norman 30.12.2026 (T-220): Sorte und Auslastung an der Leitung. Ringe je Meter = Stärke der Sorte (Bleirohr keiner,
    /// verzinkt einer …); passt der Name auf das Stück, steht er mit den Prozent dabei (Strom über, Wasser unter der Leitung).
    /// </summary>
    private void ZeichneSorte(Leitung l, IReadOnlyList<Leitung> alle)
    {
        var material = Leitungen!.Regeln[l.MaterialId];
        int platz = Spur(alle, l), stufe = Leitungen.Regeln.Stufe(material);
        var versatz = Versatz(l, platz);
        float m = Mass.PixelJeMeter, halb = Leitungsbreite(l) / 2 + 0.5f, ring = 0.05f * m;
        var hell = Farbe(l.Medium).Lightened(0.75f);
        for (double i = 0.5; i < l.LaengeMeter; i++)
            for (int n = 0; n < stufe; n++)
            {
                float weg = (float)i * m + (n - (stufe - 1) / 2f) * 2.2f * ring;
                var p = Mass.ZuPixel(l.Start) + versatz + (l.IstSenkrecht ? new Vector2(0, -weg) : new Vector2(weg, 0));
                DrawRect(l.IstSenkrecht ? new Rect2(p.X - halb, p.Y - ring / 2, 2 * halb, ring) : new Rect2(p.X - ring / 2, p.Y - halb, ring, 2 * halb), hell);
            }
        if (l.IstSenkrecht || platz > 1) return;
        double last = Versorgung?.Ergebnis(l.Medium).Auslastung.GetValueOrDefault(l.Id) ?? 0;
        string text = T("{0} · {1:0} % voll", material.Name, Math.Ceiling(last * 100 - 1e-6));
        const int groesse = 12;
        int schrift = UiBaukasten.Schrift(groesse);
        float faktor = Kamera!.Faktor;
        if (ThemeDB.FallbackFont.GetStringSize(text, HorizontalAlignment.Left, -1, schrift).X + 12 > l.LaengeMeter * m * faktor) return;
        var mitte = (Mass.ZuPixel(l.Start) + Mass.ZuPixel(l.Ende)) / 2 + versatz;
        mitte.Y += l.Medium == Medium.Strom ? -halb - 4 / faktor : halb + (schrift + 1) / faktor;
        Text(mitte, text, groesse, last > 1 + 1e-9 ? LastRot.Lightened(0.35f) : Farbe(l.Medium).Lightened(0.5f));
    }

    /// <summary>
    /// T-189: Enden einer toten Leitung, an denen keine andere Leitung derselben Art anschließt, bekommen einen roten Punkt –
    /// dort fehlt das Stück zum Netz.
    /// </summary>
    private void ZeichneOffeneEnden(Leitung l, IReadOnlyList<Leitung> alle)
    {
        float r = Math.Max(3f, 0.12f * Mass.PixelJeMeter);
        var versatz = Versatz(l, Spur(alle, l));
        foreach (var ende in new[] { l.Start, l.Ende })
            if (!alle.Any(o => o.Id != l.Id && o.Fertig && o.Medium == l.Medium && o.Enthaelt(ende)))
            {
                var p = Mass.ZuPixel(ende) + versatz;
                DrawCircle(p, r, LastRot);
                DrawArc(p, r, 0, Mathf.Tau, 16, Colors.White, 1.5f / (Kamera?.Faktor ?? 1));
            }
    }

    /// <summary>
    /// T-81 (Norman 10.12.2026, Spieltest 0.5): kurze senkrechte Stichleitung vom Anschlusspunkt auf der Leitung bis in
    /// den Raum, damit man sieht, welches Kabel welchen Raum versorgt; oben links im Raum je Versorgungsart ein Farbpunkt
    /// (gelb Strom, blau Wasser, rot Wärme; grün Müll kommt mit dem Müll).
    /// </summary>
    private void ZeichneStichleitungen()
    {
        if (Versorgung is null || Raeume is null || Kamera is null) return;
        int hoehe = Raeume.Katalog.RaumhoeheM;
        float dicke = 2 / Kamera.Faktor, punkt = 0.11f * Mass.PixelJeMeter;
        foreach (var r in Raeume.Raeume.Where(r => r.Benutzbar))
        {
            double deckeM = r.BodenM(hoehe) + hoehe - 0.5; // Unterkante der Decke über dem Raum
            // T-133/T-141 (Norman): Füllstand als Schauglas im Raum, auch bei weitem Zoom gut zu sehen.
            var ecke = Mass.ZuPixel(r.VonM + 0.55, r.BodenM(hoehe) + 1.25);
            int n = 0;
            foreach (var m in new[] { Medium.Strom, Medium.Wasser, Medium.Waerme })
            {
                bool erzeugt = Versorgung.Erzeugt(r, m); // Technikraum mit Einbau (0.8)
                if (Versorgung.Bedarf(r, m) <= 0 && !erzeugt || Versorgung.Anschlusspunkt(r, m) is not { } a) continue;
                // Strom und Wasser hängen oft am selben Meter: Wasser leicht versetzt, damit beide Stiche zu sehen sind.
                var oben = Mass.ZuPixel(a) + new Vector2(m switch { Medium.Wasser => punkt * 2, Medium.Waerme => -punkt * 2, _ => 0 }, 0);
                var unten = new Vector2(oben.X, Mass.ZuPixel(0, deckeM).Y);
                DrawLine(oben, unten, Farbe(m), dicke);
                DrawCircle(unten, punkt * 0.6f, Farbe(m));
                // T-93 (Norman 10.12.2026): der Punkt zeigt, wie viel ankommt – voll = alles da, halb gefüllt = halb so
                // viel, leerer Ring = nichts; unter 100 % steht die Zahl daneben.
                double anteil = Math.Clamp(Versorgung.Anteil(r, m), 0, 1);
                Schauglas(ecke, n, Farbe(m), anteil);
                if (anteil < 0.995)
                    Text(OvalUnten(ecke, n), $"{Math.Floor(anteil * 100):0} %", 11,
                        anteil >= (m == Medium.Wasser ? Versorgung.Regeln.WasserMindestens : 1) ? new Color("ffd890") : new Color("ff9080"));
                n++;
            }
            if (r.Heizkoerper != Uprise.Core.Welt.Heizkoerper.Rohr && Beheizt?.Invoke(r) == true) Schauglas(ecke, n++, WaermeFarbe, 1);
            // Müll grün (DR 4.6): der Punkt füllt sich mit der Sammelstelle; voll steht die Zahl daneben, rot wenn es überläuft.
            if (Muellstand?.Invoke(r) is double muell)
            {
                Schauglas(ecke, n, MuellFarbe, Math.Clamp(muell, 0, 1));
                if (muell >= 0.75)
                    Text(OvalUnten(ecke, n), $"{Math.Floor(muell * 100):0} %", 11,
                        muell > 1 ? new Color("ff9080") : new Color("ffd890"));
            }
        }
    }

    private const float OvalBreiteM = 0.36f, OvalHoeheM = 1.4f, OvalAbstandM = 0.55f;

    private static Vector2 OvalMitte(Vector2 start, int nummer) => start + new Vector2(nummer * OvalAbstandM * Mass.PixelJeMeter, 0);

    private static Vector2 OvalUnten(Vector2 start, int nummer) =>
        OvalMitte(start, nummer) + new Vector2(0, (OvalHoeheM / 2 + 0.2f) * Mass.PixelJeMeter);

    /// <summary>
    /// Schauglas (Norman 12.12.2026, Test 0.7, T-141; ersetzt das Oval aus T-133): schmales, hohes Glasrohr, von unten nach
    /// Anteil gefüllt, mit Strichen bei 25, 50 (länger) und 75 %. Voll = alles da, leer = nichts.
    /// </summary>
    private void Schauglas(Vector2 start, int nummer, Color farbe, double fuellung)
    {
        var mitte = OvalMitte(start, nummer);
        float b = GlasBreiteM * Mass.PixelJeMeter, h = OvalHoeheM * Mass.PixelJeMeter;
        float px = 1 / (Kamera?.Faktor ?? 1);
        var glas = new Rect2(mitte.X - b / 2, mitte.Y - h / 2, b, h);
        DrawRect(glas.Grow(2 * px), Kontur);
        DrawRect(glas, farbe.Darkened(0.75f));
        float voll = h * (float)Math.Clamp(fuellung, 0, 1);
        if (voll > 0) DrawRect(new Rect2(glas.Position.X, glas.End.Y - voll, b, voll), farbe);
        // Glanz links, damit es nach Glas aussieht.
        DrawRect(new Rect2(glas.Position.X + 1.5f * px, glas.Position.Y + 2 * px, 1.5f * px, h - 4 * px), new Color(1, 1, 1, 0.25f));
        foreach (var (anteil, lang) in new[] { (0.25f, false), (0.5f, true), (0.75f, false) })
        {
            float y = glas.End.Y - h * anteil;
            DrawRect(new Rect2(glas.End.X - (lang ? b * 0.6f : b * 0.35f), y - 0.5f * px, lang ? b * 0.6f : b * 0.35f, 1.5f * px), Kontur);
        }
    }

    private const float GlasBreiteM = 0.22f;

    private void ZeichneHausanschluss()
    {
        if (Versorgung is null || Kamera is null) return;
        var p = Mass.ZuPixel(Versorgung.Haus.Ort);
        float g = 0.35f * Mass.PixelJeMeter;
        var e = Versorgung.Ergebnis(Medium.Strom);
        var w = Versorgung.Ergebnis(Medium.Wasser);
        var rahmen = new Rect2(p.X - g, p.Y - g, 2 * g, 2 * g);
        DrawRect(rahmen, new Color(0.18f, 0.2f, 0.24f));
        // T-58: links Strom (gelb), rechts Wasser (blau); der Rand jeder Haelfte zeigt die Auslastung, Text am Mauszeiger.
        float r2 = 2 / Kamera.Faktor;
        var strom = new Rect2(rahmen.Position, new Vector2(g, 2 * g)).Grow(-r2);
        var wasser = new Rect2(rahmen.Position + new Vector2(g, 0), new Vector2(g, 2 * g)).Grow(-r2);
        bool raus = Versorgung.SicherungRaus.Contains(Lastergebnis.HausanschlussId);
        DrawRect(strom, raus ? SicherungRaus : StromFarbe);
        DrawRect(strom, raus ? LastRot : Lastfarbe(e.HausanschlussAuslastung), false, 2 * r2);
        DrawRect(wasser, WasserFarbe);
        DrawRect(wasser, Lastfarbe(w.HausanschlussAuslastung), false, 2 * r2);
        DrawRect(rahmen, Kontur, false, 2 / Kamera.Faktor);
    }

    /// <summary>Rotes Schild in jedem benutzbaren Raum, dem Strom, Wasser oder Waerme fehlt („fehlt: Strom, Wasser“).</summary>
    private void ZeichneVersorgungsZeichen()
    {
        if (Versorgung is null || Raeume is null || Kamera is null) return;
        var schrift = ThemeDB.FallbackFont;
        int groesse = Math.Max(8, (int)(0.32f * Mass.PixelJeMeter));
        int hoehe = Raeume.Katalog.RaumhoeheM;
        foreach (var r in Raeume.Raeume.Where(r => r.Benutzbar))
        {
            var fehlt = new List<string>();
            var warum = new List<string>();
            // T-189: zweite Zeile mit kurzem Grund, damit man sieht, ob die Leitung fehlt oder nur nicht mit dem Netz verbunden ist.
            foreach (var m in new[] { Medium.Strom, Medium.Wasser })
                if (Versorgung.FehltWeil(r, m) is { } grund)
                {
                    fehlt.Add(m == Medium.Strom ? T("Strom") : T("Wasser"));
                    if (!warum.Contains(grund)) warum.Add(grund);
                }
            if (Kalt?.Invoke(r) == true)
            {
                fehlt.Add(T("Wärme"));
                if (r.Heizkoerper == Uprise.Core.Welt.Heizkoerper.Rohr && Versorgung.FehltWeil(r, Medium.Waerme) is { } kalt && !warum.Contains(kalt)) warum.Add(kalt);
            }
            if (fehlt.Count == 0) continue;
            var zeilen = new List<string> { T("fehlt: {0}", string.Join(", ", fehlt)) };
            if (warum.Count > 0) zeilen.Add(string.Join(", ", warum));
            // Schrift so klein, dass das Schild in den Raum passt (sonst überdecken sich die Schilder nebeneinander).
            float platz = (r.BisM - r.VonM) * Mass.PixelJeMeter - 6;
            int g = groesse;
            float breit = zeilen.Max(z => schrift.GetStringSize(z, HorizontalAlignment.Left, -1, g).X);
            if (breit > platz) g = Math.Max(6, (int)(g * platz / breit));
            breit = zeilen.Max(z => schrift.GetStringSize(z, HorizontalAlignment.Left, -1, g).X);
            float zeile = g * 1.25f;
            var mitte = Mass.ZuPixel((r.VonM + r.BisM) / 2.0, r.BodenM(hoehe) + hoehe / 2.0);
            var rect = new Rect2(mitte.X - breit / 2 - 3, mitte.Y - zeile * zeilen.Count / 2 - 2, breit + 6, zeile * zeilen.Count + 4);
            DrawRect(rect, LastRot with { A = 0.9f });
            for (int i = 0; i < zeilen.Count; i++)
                DrawString(schrift, new Vector2(rect.Position.X + 3, rect.Position.Y + 2 + zeile * i + g), zeilen[i], HorizontalAlignment.Left, -1, g, Colors.White);
        }
    }

    public static Color Farbe(Medium m) => m switch { Medium.Strom => StromFarbe, Medium.Wasser => WasserFarbe, _ => WaermeFarbe };

    private void ZeichneZwischendecken()
    {
        if (Raeume is null) return;
        int hoehe = Raeume.Katalog.RaumhoeheM;
        var kachel = Grafik?.Versorgung("zwischendecke");
        foreach (var r in Raeume.Raeume.Where(r => r.Zwischendecke))
        {
            var a = Mass.ZuPixel(r.VonM, r.DeckeM(hoehe) - 0.25);
            var e = Mass.ZuPixel(r.BisM, r.DeckeM(hoehe) - 0.25);
            if (kachel is not null)
            {
                var oben = Mass.ZuPixel(r.VonM, r.DeckeM(hoehe));
                Gekachelt(kachel, a.X, e.X, oben.Y, a.Y - oben.Y);
                continue;
            }
            float d = 0.08f * Mass.PixelJeMeter;
            DrawRect(new Rect2(a.X, a.Y - d / 2, e.X - a.X, d), ZwischendeckeFarbe);
            DrawLine(new Vector2(a.X, a.Y + d / 2), new Vector2(e.X, e.Y + d / 2), ZwischendeckeFarbe.Darkened(0.4f), -1);
        }
    }

    private void ZeichneLeitungen()
    {
        if (Leitungen is null || Kamera is null) return;
        var liste = Leitungen.Alle;
        foreach (var l in liste)
        {
            int platz = Spur(liste, l);
            ZeichneLeitung(l, platz, l.Fertig ? 0.6f : 0.3f, null, duenn: true, alle: liste); // normale Ansicht: nur angedeutet (Bauplan 9)
        }
        foreach (var v in LeitungVorschau ?? Array.Empty<Leitung>())
            ZeichneLeitung(v, Spur(liste.Append(v), v), 0.8f,
                LeitungVorschauErlaubt ? null : Haengend);
        if (LeitungsFang is { } f)
        {
            var p = Mass.ZuPixel(f);
            DrawCircle(p, 4 / Kamera.Faktor, new Color(1, 0.95f, 0.4f));
        }
        ZeichneHauskasten();
    }

    /// <summary>Hausanschlusskasten aussen an der Wand, gleich unter der Decke (Pixelgrafik; ohne Grafik ein grauer Kasten).</summary>
    private void ZeichneHauskasten()
    {
        if (Versorgung is null) return;
        var ort = Versorgung.Haus.Ort;
        var oben = Mass.ZuPixel(ort.XMeter - 0.7, ort.YMeter - 0.3);
        var groesse = new Vector2(0.625f, 0.875f) * Mass.PixelJeMeter;
        var flaeche = new Rect2(oben, groesse);
        if (Grafik?.Versorgung("hausanschluss") is { } bild) DrawTextureRect(bild, flaeche, false);
        else DrawRect(flaeche, new Color(0.35f, 0.37f, 0.4f));
    }

    /// <summary>Liegen zwei Leitungen auf derselben Linie und ueberschneiden sich?</summary>
    private static bool Gemeinsam(Leitung a, Leitung b) => a.IstSenkrecht
        ? a.Start.X == b.Start.X && a.Start.Y < b.Ende.Y && b.Start.Y < a.Ende.Y
        : a.Start.Y == b.Start.Y && a.Start.X < b.Ende.X && b.Start.X < a.Ende.X;

    /// <summary>Stärkere Leitungen sind dicker gezeichnet (Paket Stromnetz): je schwächerem Material derselben Art 35 % mehr.</summary>
    private float Leitungsbreite(Leitung l) => Math.Max(2f, 0.05f * Mass.PixelJeMeter)
        * (Leitungen is not { } plan ? 1 : 1 + 0.35f * plan.Regeln.Stufe(plan.Regeln[l.MaterialId]));

    private void ZeichneLeitung(Leitung l, int platz, float deckkraft, Color? farbe, bool duenn = false, Color? rand = null,
        IReadOnlyList<Leitung>? alle = null)
    {
        var versatz = Versatz(l, platz);
        var a = Mass.ZuPixel(l.Start) + versatz;
        var e = Mass.ZuPixel(l.Ende) + versatz;
        if (alle is not null)
        {
            a += Eckstueck(l, l.Start, alle);
            e += Eckstueck(l, l.Ende, alle);
        }
        float m = Mass.PixelJeMeter;
        var f = (farbe ?? Farbe(l.Medium)) with { A = deckkraft };
        float breite = duenn ? Math.Max(1f, 0.03f * m) : Leitungsbreite(l);
        float randBreite = (rand is null ? 2 : 4) / (Kamera?.Faktor ?? 1);
        DrawLine(a, e, (rand ?? f.Darkened(0.5f)) with { A = deckkraft }, breite + randBreite);
        DrawLine(a, e, f, breite);
    }

    /// <summary>Wo die Leitung neben ihrer Traegerlinie liegt (Spur), in Pixeln.</summary>
    private static Vector2 Versatz(Leitung l, int platz)
    {
        float m = Mass.PixelJeMeter;
        if (l.IstSenkrecht) return new Vector2((-0.1f + platz * LeitungsAbstand) * m, 0);
        if (l.Start.Y % Punkt.ViertelJeMeter == 0) return new Vector2(0, (0.1f + platz * LeitungsAbstand) * m); // in der Decke (haengt nach unten)
        return new Vector2(0, (-0.03f + platz * 0.03f) * m); // Zwischendecke
    }

    /// <summary>
    /// Ecke (Normans Test 0.8, T-181): Trifft am Ende eine quer laufende Leitung derselben Art, laeuft der Strich bis zu
    /// deren Spur weiter – sonst bleibt durch den Versatz eine kleine Luecke, und es sieht nicht verbunden aus.
    /// </summary>
    private static Vector2 Eckstueck(Leitung l, Punkt ende, IReadOnlyList<Leitung> alle)
    {
        foreach (var o in alle)
            if (o.Id != l.Id && o.Medium == l.Medium && o.IstSenkrecht != l.IstSenkrecht && o.Enthaelt(ende))
            {
                var v = Versatz(o, Spur(alle, o));
                return l.IstSenkrecht ? new Vector2(0, v.Y) : new Vector2(v.X, 0);
            }
        return Vector2.Zero;
    }
}
