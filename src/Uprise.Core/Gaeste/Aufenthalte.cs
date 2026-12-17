using Uprise.Core.Wege;
using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>Was ein Gast gerade tut (Bauplan 0.7, Teil D).</summary>
public enum Tun { ImZimmer, Unterwegs, Wartet, WirdBedient }

/// <summary>
/// Wo ein Gast gerade ist: was er tut, in welchem Raum (Zimmer, Dienst oder Rezeption; beim Laufen das Ziel), Stelle und
/// Höhe in Metern (beim Laufen auf dem Weg, auf der Treppe schräg), Blickrichtung, Platz in der Schlange und wie lange er
/// schon wartet (Minuten, für die Seufzer-Blase in Teil E).
/// </summary>
public readonly record struct Aufenthalt(int GastId, string KlasseId, Tun Tun, int RaumId, double XM, double HoeheM, bool NachLinks, int Schlangenplatz,
    double WarteMin = 0);

/// <summary>
/// Wo die Gäste zu einer Uhrzeit sind (Bauplan 0.7, Teil D; DR 1.5 „Wohin eine Figur läuft, rechnet das Spiel, nicht das
/// Bild“): Ankunft vom linken Rand zur Rezeption, Schlange, Check-in, Weg aufs Zimmer; Gänge zu Bad und Imbiss mit Weg,
/// Schlange, Bedienung und Rückweg. Rechnet nur aus dem Plan (<see cref="Gang"/>, Ankunftszeit, Wegenetz), speichert nichts.
/// </summary>
public static class Aufenthalte
{
    /// <summary>Stelle links vom Haus, an der Gäste ins Bild kommen.</summary>
    public const double RandAbstandM = 6;

    /// <summary>Abstand in der Schlange (Meter).</summary>
    public const double SchlangenabstandM = 0.6;

    /// <summary>Schräge der Treppe im Bild: so weit verschiebt sich die Figur waagerecht je Stockwerk.</summary>
    public const double TreppeSchraegeM = 1.5;

    public static IReadOnlyList<Aufenthalt> Berechnen(Gaestesystem g, Raumplan plan)
    {
        var jetzt = g.Uhrzeit;
        double minute = jetzt.Spielminuten % Kalender.MinutenJeTag;
        double mpw = g.Regeln.Warten.MinutenJeWegmeter;
        int h = plan.Katalog.RaumhoeheM;
        var rezeption = plan.Raeume.FirstOrDefault(r => r.ArtId == "rezeption" && r.Benutzbar);
        double rand = (plan.Raeume.Any() ? plan.Raeume.Min(r => r.VonM) : 0) - RandAbstandM;
        var gaenge = g.GaengeHeute.ToLookup(x => x.GastId);
        var ergebnis = new List<Aufenthalt>();
        // Schlangenplätze: wer an einem Dienst gerade wartet, nach Ankunftszeit.
        var wartende = new Dictionary<int, List<(int Gast, double Seit)>>();

        foreach (var gast in g.Gaeste)
        {
            if (plan.Finde(gast.ZimmerId) is not { } zimmer) continue;
            var a = Bestimmen(gast, zimmer, rezeption, rand, gaenge[gast.Id], minute, mpw, jetzt.Tag, g.Checkinminuten, plan, h);
            if (a.Tun == Tun.Wartet)
            {
                if (!wartende.TryGetValue(a.RaumId, out var l)) wartende[a.RaumId] = l = new();
                l.Add((gast.Id, a.Schlangenplatz));
            }
            ergebnis.Add(a);
        }
        // Schlange: vor dem Raum nach links aufgereiht, wer zuerst kam, steht vorn.
        for (int i = 0; i < ergebnis.Count; i++)
        {
            var a = ergebnis[i];
            if (a.Tun != Tun.Wartet || plan.Finde(a.RaumId) is not { } dienst) continue;
            int platz = wartende[a.RaumId].OrderBy(w => w.Seit).ThenBy(w => w.Gast).Select(w => w.Gast).ToList().IndexOf(a.GastId);
            ergebnis[i] = a with { XM = dienst.VonM + 0.4 - SchlangenabstandM * platz, HoeheM = dienst.BodenM(h), NachLinks = false, Schlangenplatz = platz };
        }
        return ergebnis;
    }

    private static Aufenthalt Bestimmen(Gast gast, Raum zimmer, Raum? rezeption, double rand, IEnumerable<Gang> gaenge, double minute,
        double mpw, int tag, double checkin, Raumplan plan, int h)
    {
        var imZimmer = new Aufenthalt(gast.Id, gast.KlasseId, Tun.ImZimmer, zimmer.Id, Mitte(zimmer), zimmer.BodenM(h), false, 0);
        // Ankunft heute: vom Rand zur Rezeption, warten, einchecken, aufs Zimmer.
        if (gast.AnkunftTag == tag && rezeption is not null)
        {
            var hin = new Wegenetz.Ort(0, rand);
            var tresen = new Wegenetz.Ort(rezeption.Stockwerk, Mitte(rezeption));
            double zuFuss = (plan.Wege.Wegmeter(hin, tresen) ?? 0) * mpw;
            // Der Gast taucht zur Ankunftszeit am Rand auf und geht erst zum Tresen (im Bild; gerechnet ist der Check-in schon).
            double los = gast.AnkunftMinute, an = los + zuFuss, fertig = an + gast.Checkinwarte + checkin;
            double aufsZimmer = (plan.Wegmeter(rezeption, zimmer) ?? 0) * mpw;
            if (minute < an) return Laufen(gast, rezeption.Id, plan, hin, tresen, (minute - los) / Math.Max(1e-9, zuFuss), h);
            if (minute < an + gast.Checkinwarte)
                return new Aufenthalt(gast.Id, gast.KlasseId, Tun.Wartet, rezeption.Id, 0, 0, true, (int)Math.Round(an), minute - an);
            if (minute < fertig)
                return new Aufenthalt(gast.Id, gast.KlasseId, Tun.WirdBedient, rezeption.Id, rezeption.VonM + 0.25 * rezeption.BreiteM + 0.6,
                    rezeption.BodenM(h), true, 0);
            if (minute < fertig + aufsZimmer)
                return Laufen(gast, zimmer.Id, plan, tresen, Ort(zimmer), (minute - fertig) / Math.Max(1e-9, aufsZimmer), h);
        }
        foreach (var x in gaenge.OrderBy(x => x.Los))
        {
            if (minute < x.Los || plan.Finde(x.DienstId) is not { } dienst) continue;
            double hinweg = x.Ankunft - x.Los;
            double rueck = hinweg;
            if (minute < x.Ankunft)
                return Laufen(gast, dienst.Id, plan, Ort(zimmer), Ort(dienst), (minute - x.Los) / Math.Max(1e-9, hinweg), h);
            if (minute < x.Ankunft + x.Wartezeit)
                return new Aufenthalt(gast.Id, gast.KlasseId, Tun.Wartet, dienst.Id, 0, 0, false, (int)Math.Round(x.Ankunft), minute - x.Ankunft);
            if (minute < x.Fertig)
                return new Aufenthalt(gast.Id, gast.KlasseId, Tun.WirdBedient, dienst.Id, Platz(dienst, gast.Id), dienst.BodenM(h), gast.Id % 2 == 0, 0);
            if (minute < x.Fertig + rueck)
                return Laufen(gast, zimmer.Id, plan, Ort(dienst), Ort(zimmer), (minute - x.Fertig) / Math.Max(1e-9, rueck), h);
        }
        return imZimmer;
    }

    /// <summary>Stelle auf dem Weg nach <paramref name="anteil"/> (0 bis 1) der Strecke; die Treppe ist im Bild schräg.</summary>
    private static Aufenthalt Laufen(Gast gast, int zielId, Raumplan plan, Wegenetz.Ort von, Wegenetz.Ort nach, double anteil, int h)
    {
        var punkte = plan.Wege.Pfad(von, nach);
        if (punkte.Count < 2) return new Aufenthalt(gast.Id, gast.KlasseId, Tun.Unterwegs, zielId, nach.XM, nach.Stockwerk * h, false, 0);
        double treppe = plan.Katalog.TreppeWegmeter;
        var stuecke = new List<(double X1, double Y1, double X2, double Y2, double Laenge)>();
        for (int i = 1; i < punkte.Count; i++)
        {
            var p = punkte[i - 1];
            var q = punkte[i];
            if (p.Stockwerk != q.Stockwerk && plan.Wege.ImAufzug(p, q))
            {
                // Im Aufzug (Bauplan 0.9): erst warten, dann senkrecht im Schacht.
                double fahrt = plan.Wege.Uebergang(p, q), warten = plan.Wege.AufzugWarteWegmeter;
                stuecke.Add((p.XM, p.Stockwerk * h, p.XM, p.Stockwerk * h, warten));
                stuecke.Add((p.XM, p.Stockwerk * h, q.XM, q.Stockwerk * h, fahrt - warten));
            }
            else if (p.Stockwerk != q.Stockwerk)
            {
                // Auf der Treppe: von unten links nach oben rechts (bzw. umgekehrt beim Hinuntergehen).
                bool hoch = q.Stockwerk > p.Stockwerk;
                double xu = p.XM - TreppeSchraegeM / 2, xo = p.XM + TreppeSchraegeM / 2;
                stuecke.Add(hoch ? (xu, p.Stockwerk * h, xo, q.Stockwerk * h, treppe) : (xo, p.Stockwerk * h, xu, q.Stockwerk * h, treppe));
            }
            else stuecke.Add((p.XM, p.Stockwerk * h, q.XM, q.Stockwerk * h, Math.Abs(q.XM - p.XM)));
        }
        double gesamt = stuecke.Sum(s => s.Laenge);
        double rest = Math.Clamp(anteil, 0, 1) * gesamt;
        for (int i = 0; i < stuecke.Count; i++)
        {
            var s = stuecke[i];
            if (rest <= s.Laenge || i == stuecke.Count - 1)
            {
                double t = s.Laenge <= 0 ? 1 : Math.Clamp(rest / s.Laenge, 0, 1);
                return new Aufenthalt(gast.Id, gast.KlasseId, Tun.Unterwegs, zielId, s.X1 + (s.X2 - s.X1) * t, s.Y1 + (s.Y2 - s.Y1) * t, s.X2 < s.X1, 0);
            }
            rest -= s.Laenge;
        }
        var e = stuecke[^1];
        return new Aufenthalt(gast.Id, gast.KlasseId, Tun.Unterwegs, zielId, e.X2, e.Y2, e.X2 < e.X1, 0);
    }

    private static Wegenetz.Ort Ort(Raum r) => new(r.Stockwerk, Mitte(r));

    private static double Mitte(Raum r) => (r.VonM + r.BisM) / 2.0;

    /// <summary>Platz im Dienst (Bank am Imbiss, Waschbecken im Bad): verteilt nach Gast.</summary>
    private static double Platz(Raum dienst, int gastId) => dienst.VonM + 0.5 + (gastId * 0.37 % 1) * Math.Max(0.5, dienst.BreiteM - 1);
}
