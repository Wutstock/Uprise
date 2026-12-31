using Uprise.Core.Versorgung;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>Baufirma: welche Aufträge gleichzeitig laufen dürfen, Reihenfolge ändern (ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public sealed partial class Baufirma
{
    /// <summary>Auftraege, an denen gerade gearbeitet wird: der erste, mit zweitem Trupp auch der naechste, der keinem
    /// frueheren Auftrag in die Quere kommt (Abstand mindestens 1 m, damit Stuetzen nicht geteilt werden).</summary>
    public IReadOnlyList<Bauauftrag> InArbeit
    {
        get
        {
            var aktiv = new List<Bauauftrag>();
            for (int i = 0; i < _auftraege.Count && aktiv.Count < Trupps; i++)
            {
                if (Ruht(_auftraege[i])) continue; // Blindgänger: dieser Auftrag wartet (Norman 22.12.2026)
                var (von, bis) = Bereich(_auftraege[i]);
                bool frei = _auftraege.Take(i).All(f => Bereich(f) is var (v, b) && (bis + 1 <= v || von >= b + 1));
                if (i == 0 || frei) aktiv.Add(_auftraege[i]);
                else break;
            }
            return aktiv;
        }
    }

    /// <summary>
    /// Baut <paramref name="oben"/> auf <paramref name="unten"/> auf, so dass <paramref name="oben"/> nicht zuerst gebaut
    /// werden darf? Raum-, Zwischendecken-, Ofen- und Einbau-Aufträge vorsichtshalber immer ja. Bauteile: ja, wenn ein
    /// senkrechtes Teil auf einem waagrechten steht oder ein waagrechtes auf einem senkrechten liegt. Leitungen: ja, wenn
    /// sie in einer geplanten Decke, Wand oder Installationswand von „unten“ liegen (T-179); Bauteile brauchen keine Leitung.
    /// </summary>
    private bool Haengt(Bauauftrag oben, Bauauftrag unten)
    {
        static bool NurTeile(Bauauftrag a) => a.RaumId is null && a.Schritte.All(s => s.Teil is not null);
        static bool NurLeitungen(Bauauftrag a) => a.RaumId is null && a.Schritte.All(s => (s.LeitungId ?? s.AufwertenLeitungId) is not null);
        if (NurTeile(oben) && NurTeile(unten)) return oben.OffeneTeile.Any(a => unten.OffeneTeile.Any(b => SitztAuf(a, b)));
        if (NurTeile(oben) && NurLeitungen(unten)) return false;
        if (NurLeitungen(oben) && NurLeitungen(unten)) return false;
        if (NurLeitungen(oben) && NurTeile(unten))
            return oben.Schritte.Select(s => _leitungen.Finde((s.LeitungId ?? s.AufwertenLeitungId)!.Value)).OfType<Leitung>()
                .Any(l => unten.OffeneTeile.Any(t => LiegtIn(l, t)));
        return true;
    }

    /// <summary>Liegt die Leitung (ein Stück weit) in diesem Bauteil?</summary>
    private static bool LiegtIn(Leitung l, Bauteil t)
    {
        if (l.IstSenkrecht != t.IstSenkrecht || t.IstFundament || t.IstWindverband) return false;
        return l.IstSenkrecht
            ? l.Start.X == t.Start.X && Math.Min(l.Ende.Y, t.Ende.Y) > Math.Max(l.Start.Y, t.Start.Y)
            : l.Start.Y == t.Start.Y && Math.Min(l.Ende.X, t.Ende.X) > Math.Max(l.Start.X, t.Start.X);
    }

    /// <summary>Liegt oder steht <paramref name="oben"/> auf <paramref name="unten"/>?</summary>
    private static bool SitztAuf(Bauteil oben, Bauteil unten)
    {
        static bool Zwischen(int x, int a, int b) => x >= Math.Min(a, b) && x <= Math.Max(a, b);
        if (unten.IstWindverband) return Bauwerk.Ueberlappt(oben, unten); // auf Streben steht nichts
        if (oben.IstWindverband) // braucht seine beiden Stützen
            return unten.IstSenkrecht && (unten.Start.X == oben.Start.X || unten.Start.X == oben.Ende.X)
                && unten.Start.Y <= oben.Start.Y && unten.Ende.Y >= oben.Ende.Y;
        if (oben.IstSenkrecht && !unten.IstSenkrecht)
            return Math.Min(oben.Start.Y, oben.Ende.Y) == unten.Start.Y && Zwischen(oben.Start.X, unten.Start.X, unten.Ende.X);
        if (!oben.IstSenkrecht && unten.IstSenkrecht)
            return Math.Abs(Math.Max(unten.Start.Y, unten.Ende.Y) - oben.Start.Y) <= Punkt.ViertelJeMeter / 2 // Stütze endet unter der Decke
                && Zwischen(unten.Start.X, oben.Start.X, oben.Ende.X);
        return Bauwerk.Ueberlappt(oben, unten);
    }

    /// <summary>Wo ein Auftrag baut (Meter, links bis rechts).</summary>
    private (double Von, double Bis) Bereich(Bauauftrag a)
    {
        var xs = a.Schritte.Where(s => s.Teil is not null).SelectMany(s => new[] { s.Teil!.Start.XMeter, s.Teil.Ende.XMeter }).ToList();
        if (a.RaumId is { } id && _plan.Finde(id) is { } r) xs.AddRange(new double[] { r.VonM, r.BisM });
        foreach (var s in a.Schritte)
        {
            if ((s.LeitungId ?? s.AufwertenLeitungId) is { } lid && _leitungen.Finde(lid) is { } l) xs.AddRange(new[] { l.Start.XMeter, l.Ende.XMeter });
            if (s.AufwertenTeilId is { } tid && _bw.Finde(tid) is { } at) xs.AddRange(new[] { at.Start.XMeter, at.Ende.XMeter });
            if ((s.ZwischendeckeRaumId ?? s.OfenRaumId) is { } zid && _plan.Finde(zid) is { } z) xs.AddRange(new double[] { z.VonM, z.BisM });
        }
        return xs.Count == 0 ? (0, 0) : (xs.Min(), xs.Max());
    }

    /// <summary>
    /// Reihenfolge aendern (Norman 09.12.2026, T-46): Auftrag an <paramref name="platz"/> ziehen, Fortschritt bleibt im Auftrag.
    /// Auftraege am selben Platz (Bereiche naeher als 1 m, wie bei <see cref="InArbeit"/>) behalten ihre Reihenfolge,
    /// wenn einer auf dem anderen aufbaut. Reine Bauteil-Auftraege duerfen sich ueberholen, solange keiner auf dem anderen
    /// steht (Normans Test 0.8, T-178: Stütze vor die Decke ziehen, die auf ihr liegt).
    /// </summary>
    public bool Verschieben(int auftragId, int platz, out string? grund)
    {
        grund = null;
        var auftrag = _auftraege.FirstOrDefault(a => a.Id == auftragId);
        if (auftrag is null) return false;
        var neu = _auftraege.Where(a => a != auftrag).ToList();
        neu.Insert(Math.Clamp(platz, 0, neu.Count), auftrag);
        if (neu.SequenceEqual(_auftraege)) return true;
        var (von, bis) = Bereich(auftrag);
        foreach (var anderer in _auftraege.Where(a => a != auftrag))
        {
            var (v, b) = Bereich(anderer);
            bool gemeinsam = !(bis + 1 <= v || von >= b + 1);
            bool vorher = _auftraege.IndexOf(anderer) < _auftraege.IndexOf(auftrag);
            bool nachher = neu.IndexOf(anderer) < neu.IndexOf(auftrag);
            var (zuerst, danach) = nachher ? (anderer, auftrag) : (auftrag, anderer);
            if (gemeinsam && vorher != nachher && Haengt(zuerst, danach))
            {
                grund = T("Geht nicht: „{0}“ braucht „{1}“ – das muss zuerst fertig sein.", zuerst.Titel, danach.Titel);
                return false;
            }
        }
        _auftraege.Clear();
        _auftraege.AddRange(neu);
        Geaendert?.Invoke();
        return true;
    }
}
