using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Gaeste;

namespace Uprise.Darstellung;

/// <summary>
/// Gaeste als Pixelfiguren (Bauplan 0.4, Abschnitt 11.2; Grafik aus dem Grafiksatz, sonst Platzhalter): wer wohnt, steht in seinem Zimmer;
/// wer gerade ankommt, steht kurz an der Rezeption. Laufwege kommen spaeter (Annahme E-A5).
/// </summary>
public partial class BauAnsicht
{
    private static readonly Color Rucksackfarbe = new("e0a040");
    private static readonly Color Standardfarbe = new("5aa0e0");
    private static readonly Color Hautfarbe = new("f0c8a0");
    private static readonly float[] Plaetze = { 0.72f, 0.5f, 0.35f, 0.6f };

    public Gaestesystem? Gaeste { get; set; }

    /// <summary>Wie viele Kräfte einer Rolle angestellt sind (Personal sichtbar am Arbeitsplatz, T-76).</summary>
    public Func<string, int>? PersonalZahl { get; set; }

    /// <summary>Millisekunden, bis ein Gast im Zimmer den Platz wechselt (Norman 10.12.2026, T-80).</summary>
    private const double Platzwechsel = 5000;

    /// <summary>Uhr der Spielfeld-Bewegungen in Millisekunden: steht bei Pause, läuft bei 2×/4× schneller (T-99).</summary>
    private double _spielfeldMs;

    /// <summary>Takt für Platzwechsel der Figuren (alle 5 s bei 1×).</summary>
    private long Spielfeldtakt => (long)(_spielfeldMs / Platzwechsel);

    /// <summary>Arbeitsplätze: Raumart → Rolle des Personals, das dort steht (T-76).</summary>
    private static readonly Dictionary<string, (string Rolle, Color Farbe)> Arbeitsplaetze = new()
    {
        ["rezeption"] = ("rezeption", new Color("b03a2e")),
        ["imbiss"] = ("imbiss", new Color("e8e8e8")),
        ["planungsbuero"] = ("forscher", new Color("3a7a4a")),
    };

    /// <summary>
    /// Personal steht sichtbar an seinem Arbeitsplatz (Norman 10.12.2026, T-76): Ist eine Kraft angestellt, steht sie dort,
    /// sonst steht „unbesetzt“ im Raum. Die Figuren bewegen sich nicht. Bis Emre eigene Figuren zeichnet, tragen sie die
    /// Gästefigur in Dienstfarbe.
    /// </summary>
    private void ZeichnePersonal()
    {
        if (Gaeste is not { Aktiv: true } || Raeume is null || PersonalZahl is null || Kamera is null) return;
        int h = Raeume.Katalog.RaumhoeheM;
        foreach (var r in Raeume.Raeume.Where(r => r.Benutzbar && Arbeitsplaetze.ContainsKey(r.ArtId)))
        {
            var (rolle, farbe) = Arbeitsplaetze[r.ArtId];
            var f = RaumFlaeche(r.VonM, r.BisM, r.Stockwerk, h);
            if (rolle == "rezeption" && PersonalZahl(rolle) > 0 && !Gaeste.RezeptionJetztOffen)
                // Eine Kraft arbeitet nur tagsüber: nachts ist der Tresen leer (T-98).
                Text(new Vector2(f.GetCenter().X, f.End.Y - 10 / Kamera.Faktor), Gaeste.RezeptionNachtsSchild, 11, new Color("ffd890"));
            else if (PersonalZahl(rolle) > 0)
            {
                var boden = new Vector2(f.Position.X + f.Size.X * 0.15f, f.End.Y);
                if (!ZeichneGastBild(boden, "standard", r.Id * 31, false, farbe)) Figur(boden, farbe);
            }
            else
                Text(new Vector2(f.GetCenter().X, f.End.Y - 10 / Kamera.Faktor), T("unbesetzt"), 11, new Color("ffb0a0"));
        }
    }

    private void ZeichneGaeste()
    {
        if (Gaeste is not { Aktiv: true } || Raeume is null) return;
        int h = Raeume.Katalog.RaumhoeheM;
        var rezeption = Raeume.Raeume.FirstOrDefault(r => r.ArtId == "rezeption" && r.Benutzbar);
        var amTresen = Gaeste.AnDerRezeption.Select(g => g.Id).ToHashSet();
        int nebeneinander = 0;
        foreach (var g in Gaeste.Gaeste)
        {
            Rect2 f;
            float versatz;
            if (amTresen.Contains(g.Id) && rezeption is not null)
            {
                f = RaumFlaeche(rezeption.VonM, rezeption.BisM, rezeption.Stockwerk, h);
                versatz = 0.25f + 0.18f * nebeneinander++;
            }
            else if (Raeume.Finde(g.ZimmerId) is { } zimmer)
            {
                f = RaumFlaeche(zimmer.VonM, zimmer.BisM, zimmer.Stockwerk, h);
                // T-80: mal am Bett, mal am Fenster, mal in der Mitte; wechselt alle paar Sekunden.
                versatz = Plaetze[(int)((Spielfeldtakt + g.Id) % Plaetze.Length)];
            }
            else continue;
            var boden = new Vector2(f.Position.X + f.Size.X * Math.Min(0.9f, versatz), f.End.Y);
            // Am Tresen schauen die Gaeste nach links (zur Rezeption hin), im Zimmer je nach Nummer mal so, mal so.
            bool links = amTresen.Contains(g.Id) || (g.Id + Spielfeldtakt) % 2 == 1;
            if (!ZeichneGastBild(boden, g.KlasseId, g.Id, links))
                Figur(boden, g.KlasseId == "rucksack" ? Rucksackfarbe : Standardfarbe);
        }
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
