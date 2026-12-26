using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Gaeste;

namespace Uprise.Darstellung;

/// <summary>
/// Gaeste als Pixelfiguren (Bauplan 0.4, Abschnitt 11.2; Grafik aus dem Grafiksatz, sonst Platzhalter): wer wohnt, steht in seinem Zimmer;
/// seit Stufe 0.7 (Teil D) laufen sie über Gänge und Treppen, stehen in der Schlange und warten an der Rezeption.
/// </summary>
public partial class BauAnsicht
{
    private static readonly Color Rucksackfarbe = new("e0a040");
    private static readonly Color Standardfarbe = new("5aa0e0");
    private static readonly Color Hautfarbe = new("f0c8a0");
    private static readonly double[] Plaetze = { 0.72, 0.5, 0.35, 0.6 };

    public Gaestesystem? Gaeste { get; set; }

    /// <summary>Wie viele Kräfte einer Rolle angestellt sind (Personal sichtbar am Arbeitsplatz, T-76).</summary>
    public Func<string, int>? PersonalZahl { get; set; }

    /// <summary>Millisekunden, bis ein Gast im Zimmer den Platz wechselt (Norman 10.12.2026, T-80).</summary>
    private const double Platzwechsel = 5000;

    /// <summary>Uhr der Spielfeld-Bewegungen in Millisekunden: steht bei Pause, läuft bei 2×/4× schneller (T-99).</summary>
    private double _spielfeldMs;

    /// <summary>Takt für Platzwechsel der Figuren (alle 5 s bei 1×).</summary>
    private long Spielfeldtakt => (long)(_spielfeldMs / Platzwechsel);

    /// <summary>Arbeitsplätze: Raumart → Rolle des Personals, Ersatzfarbe ohne Grafik, Plätze, zwischen denen es hin und her geht (T-76).</summary>
    private static readonly Dictionary<string, (string Rolle, Color Farbe, double[] Plaetze)> Arbeitsplaetze = new()
    {
        ["rezeption"] = ("rezeption", new Color("b03a2e"), new[] { 0.12, 0.22 }),
        ["imbiss"] = ("imbiss", new Color("e8e8e8"), new[] { 0.15, 0.4 }),
        ["restaurant"] = ("koch", new Color("e8e8e8"), new[] { 0.12, 0.3 }),
        ["planungsbuero"] = ("forscher", new Color("3a7a4a"), new[] { 0.15, 0.45 }),
    };

    /// <summary>Der Hausmeister läuft im Raum hin und her, den er gerade ausbessert.</summary>
    private static readonly double[] HausmeisterPlaetze = { 0.15, 0.85 };

    /// <summary>
    /// Figur an ihrem Platz im Raum zeichnen (DR 1.5): wohin sie läuft, rechnet <see cref="Figurenweg"/>; das Bild ist ein
    /// Daumenkino aus dem Figurenbogen. Ohne Grafik: Platzhalterfigur.
    /// </summary>
    private void FigurImRaum(Rect2 f, double breiteM, string klasse, int nummer, IReadOnlyList<double> plaetze, Color ersatz, bool arbeitet = false)
    {
        var s = Figurenweg.Berechnen(_spielfeldMs, nummer, plaetze, breiteM, Grafik?.Laufbilder ?? 0);
        var boden = new Vector2(f.Position.X + f.Size.X * (float)Math.Min(0.9, s.Anteil), f.End.Y);
        // R41-2: Hausmeister und Reinigung arbeiten, wenn sie stehen (reparieren, wischen).
        string? haltung = arbeitet && !s.Laeuft ? Arbeitsbild(nummer) : null;
        if (!ZeichneGastBild(boden, klasse, nummer, s.NachLinks, null, s.Laeuft ? s.Bild : null, haltung)) Figur(boden, ersatz);
    }

    /// <summary>
    /// T-165 (Normans Test 0.8): Personal an Rezeption, Imbiss und im Büro steht hinter dem Tresen und dreht sich nur ab und zu
    /// nach links oder rechts – es läuft nicht durch den Raum, sonst sieht es aus wie ein Gast. Hausmeister und Reinigung laufen weiter.
    /// </summary>
    private void FigurAmTresen(Rect2 f, string klasse, int nummer, double platz, Color ersatz, bool arbeitet = false)
    {
        const long DrehenMs = 4000;
        // R41-2: wer arbeitet (tippen, kochen, forschen), schaut zum Tresen und bewegt den Arm; sonst wie bisher.
        string? haltung = arbeitet ? Arbeitsbild(nummer) : null;
        bool nachLinks = haltung is null && ((long)(_spielfeldMs / DrehenMs) + nummer) % 3 == 0; // meist zum Raum hin, ab und zu zur anderen Seite
        var boden = new Vector2(f.Position.X + f.Size.X * (float)platz, f.End.Y);
        if (!ZeichneGastBild(boden, klasse, nummer, nachLinks, null, null, haltung)) Figur(boden, ersatz);
    }

    /// <summary>
    /// Personal steht sichtbar an seinem Arbeitsplatz (Norman 10.12.2026, T-76): Ist eine Kraft angestellt, steht sie dort,
    /// sonst steht „unbesetzt“ im Raum. Die Figuren bewegen sich nicht. Bis Emre eigene Figuren zeichnet, tragen sie die
    /// Gästefigur in Dienstfarbe.
    /// </summary>
    private void ZeichnePersonal()
    {
        if (Gaeste is not { Aktiv: true } || Raeume is null || PersonalZahl is null || Kamera is null) return;
        int h = Raeume.Katalog.RaumhoeheM;
        var bedient = AufenthalteJetzt().Where(a => a.Tun == Tun.WirdBedient).Select(a => a.RaumId).ToHashSet();
        foreach (var r in Raeume.Raeume.Where(r => r.Benutzbar && Arbeitsplaetze.ContainsKey(r.ArtId) && ImBild(r)))
        {
            var (rolle, farbe, plaetze) = Arbeitsplaetze[r.ArtId];
            var f = RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, h);
            if (rolle == "rezeption" && PersonalZahl(rolle) > 0 && !Gaeste.RezeptionJetztOffen)
                // Eine Kraft arbeitet nur tagsüber: nachts ist der Tresen leer (T-98).
                Text(new Vector2(f.GetCenter().X, f.End.Y - 10 / Kamera.Faktor), Gaeste.RezeptionNachtsSchild, 11, new Color("ffd890"));
            else if (PersonalZahl(rolle) > 0)
            {
                bool arbeitet = rolle switch
                {
                    "rezeption" => true,
                    "forscher" => ForschungLaeuft?.Invoke() ?? false,
                    _ => bedient.Contains(r.Id), // Imbiss und Küche kochen, wenn Gäste essen
                };
                FigurAmTresen(f, rolle == "koch" ? "imbiss" : rolle, r.Id * 31, plaetze[0], farbe, arbeitet);
            }
            else
                Text(new Vector2(f.GetCenter().X, f.End.Y - 10 / Kamera.Faktor), T("unbesetzt"), 11, new Color("ffb0a0"));
        }
        // Hausmeister: im Raum, den er als Nächstes ausbessert (der schlechteste, wie im Kern).
        if (PersonalZahl("hausmeister") > 0
            && Raeume.Raeume.Where(r => r.Benutzbar && r.Zustand < 1).MinBy(r => r.Zustand) is { } baustelle)
            FigurImRaum(RaumFlaeche(baustelle.VonM, baustelle.BisM, baustelle.Stockwerk, h), baustelle.BreiteM,
                "hausmeister", baustelle.Id * 17, HausmeisterPlaetze, new Color("3a5a8a"), arbeitet: true);
        // Reinigung (Stufe 0.6): mit dem Putzwagen in dem Raum, den sie gerade putzt.
        if (PersonalZahl("reinigung") > 0 && Putzraum?.Invoke() is { } putz)
            FigurImRaum(RaumFlaeche(putz.VonM, putz.BisM, putz.Stockwerk, h), putz.BreiteM, "reinigung", putz.Id * 13, HausmeisterPlaetze,
                new Color("3f8f8a"), arbeitet: true);
    }

    /// <summary>
    /// Stufe 0.7, Teil D (DR 1.5): Wo jeder Gast ist, rechnet der Kern (<see cref="Aufenthalte"/>): im Zimmer wie bisher mal am
    /// Bett, mal am Fenster; unterwegs auf dem Weg über Gang und Treppe; in der Schlange vor dem Dienst; beim Dienst drinnen.
    /// </summary>
    private void ZeichneGaeste()
    {
        if (Gaeste is not { Aktiv: true } || Raeume is null) return;
        int h = Raeume.Katalog.RaumhoeheM;
        int laufbilder = Grafik?.Laufbilder ?? 0;
        int schritt = laufbilder == 0 ? 0 : (int)(_spielfeldMs / Figurenweg.MsJeBild) % laufbilder;
        var aufenthalte = AufenthalteJetzt();
        var jetzt = Gaeste.Uhrzeit;
        var schlafzimmer = new HashSet<int>();
        foreach (var a in aufenthalte)
        {
            // Teil E: höchstens sechs Wartende im Bild, der Rest steht als „+N“ darüber.
            if (!Gaeste.Leben.Sichtbar(a)) continue;
            var farbe = a.KlasseId == "rucksack" ? Rucksackfarbe : Standardfarbe;
            if (a.Tun == Tun.ImZimmer && Raeume.Finde(a.RaumId) is { } zimmer)
            {
                // R41-2: Nachts liegt der Gast im Bett; über dem Kopfende steigen Zzz auf (einmal je Zimmer).
                if (Gaeste.Leben.Schlaeft(zimmer.Id, true, jetzt))
                {
                    if (schlafzimmer.Add(zimmer.Id)) ZeichneSchlaf(zimmer, RaumFlaeche(zimmer.VonM, zimmer.BisM, zimmer.Stockwerk, h));
                    continue;
                }
                // T-80 + DR 1.5: mal am Bett, mal am Fenster, mal in der Mitte; dazwischen läuft der Gast hin.
                FigurImRaum(RaumFlaeche(zimmer.VonM, zimmer.BisM, zimmer.Stockwerk, h), zimmer.BreiteM, a.KlasseId, a.GastId, Plaetze, farbe);
                continue;
            }
            var boden = Mass.ZuPixel(a.XM, a.HoeheM);
            bool laeuft = a.Tun == Tun.Unterwegs;
            // R41-2: Beim Essen sitzen die Gäste (Imbiss, Restaurant).
            string? haltung = a.Tun == Tun.WirdBedient && Raeume.Finde(a.RaumId)?.ArtId is "imbiss" or "restaurant" ? "sitzen" : null;
            if (!ZeichneGastBild(boden, a.KlasseId, a.GastId, a.NachLinks, null, laeuft ? (schritt + a.GastId) % Math.Max(1, laufbilder) : null, haltung))
                Figur(boden, farbe);
            if (Gaeste.Leben.Seufzt(a)) ZeichneSeufzer(boden);
        }
        ZeichneMehrWartende(aufenthalte);
        ZeichneGesten();
    }

    /// <summary>Kleine Figur, Fuesse auf <paramref name="boden"/>: Beine, Koerper, Kopf (1,7 m hoch).</summary>
    private void Figur(Vector2 boden, Color farbe)
    {
        float m = Mass.PixelJeMeter;
        float b = 0.45f * m;
        DrawRect(new Rect2(boden.X - b / 2, boden.Y - 0.8f * m, b, 0.8f * m), farbe.Darkened(0.45f));
        DrawRect(new Rect2(boden.X - b / 2, boden.Y - 1.4f * m, b, 0.65f * m), farbe);
        DrawCircle(new Vector2(boden.X, boden.Y - 1.58f * m), 0.2f * m, Hautfarbe);
    }
}
