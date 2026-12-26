using Uprise.Core.Versorgung;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>Baufirma: Leitungen bestellen und erstatten (ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public sealed partial class Baufirma
{
    /// <summary>
    /// T-162 (Normans Test 0.8): Leitungen dürfen schon in Baustellen geplant werden. Wird die Baustelle abgebrochen, fallen sie
    /// mit weg; ihr Preis kommt voll zurück (noch nicht verlegte über ihren eigenen Auftrag).
    /// </summary>
    private void LeitungenErstatten(IReadOnlyList<Leitung> weg)
    {
        if (!_abbruch) return;
        foreach (var l in weg)
        {
            var eigener = _auftraege.FirstOrDefault(a => a.Schritte.Any(s => s.LeitungId == l.Id));
            if (eigener is not null) Abbrechen(eigener.Id);
            else if (l.Fertig) _kasse.Buchen(Buchungsgruppe.Bau, T("Erstattung {0}", _leitungen.Regeln[l.MaterialId].Name), _leitungen.Preis(l));
        }
    }

    /// <summary>
    /// Eine Leitung verlegen (Bauplan 0.5, 4.3): Preis = Meter × Satz, gleich bezahlt; 1 Stunde je 4 m mit Hoehenaufschlag.
    /// Im Sandkasten sofort fertig. null mit Grund, wenn es so nicht geht (Platz, Material, Forschung, Geld).
    /// </summary>
    public Leitung? Leitung(string materialId, Punkt a, Punkt b, out string? grund)
    {
        var neu = _leitungen.Pruefen(materialId, a, b, out grund);
        if (neu is null) return null;
        double preis = _leitungen.Preis(neu);
        string name = _leitungen.Regeln[materialId].Name;
        if (!_kasse.Bezahlen(Buchungsgruppe.Bau, T("Bauauftrag {0}", name), preis, out grund)) return null;
        var l = _leitungen.Hinzufuegen(neu);
        if (Sofort)
        {
            _leitungen.Fertigstellen(l.Id);
            return _leitungen.Finde(l.Id);
        }
        Einreihen(new Bauauftrag(NaechsteAuftragId++, T("{0} ({1} m)", name, l.LaengeMeter),
            new[] { new Bauschritt(null, Stunden(l), preis, LeitungId: l.Id) }));
        return l;
    }

    /// <summary>
    /// Eine Leitung von a nach b verlegen, notfalls um Ecken (T-177): alle Stuecke in einem Auftrag, zusammen bezahlt.
    /// </summary>
    public IReadOnlyList<Leitung>? LeitungsWeg(string materialId, Punkt a, Punkt b, out string? grund)
    {
        var stuecke = _leitungen.Weg(materialId, a, b, out grund);
        if (stuecke is null) return null;
        double preis = stuecke.Sum(_leitungen.Preis);
        string name = _leitungen.Regeln[materialId].Name;
        if (!_kasse.Bezahlen(Buchungsgruppe.Bau, T("Bauauftrag {0}", name), preis, out grund)) return null;
        if (Sofort)
            return stuecke.Select(_leitungen.Hinzufuegen).Select(l => _leitungen.Fertigstellen(l.Id) ? _leitungen.Finde(l.Id)! : l).ToList();
        // T-185 (Normans Test 0.8): Meter für Meter bauen, vom Netz her – was fertig ist, versorgt schon.
        var neu = Meterweise(stuecke).Select(_leitungen.Hinzufuegen).ToList();
        double meter = neu.Sum(l => l.LaengeMeter);
        Einreihen(new Bauauftrag(NaechsteAuftragId++, T("{0} ({1} m)", name, meter),
            neu.Select(l => new Bauschritt(null, Stunden(l), _leitungen.Preis(l), LeitungId: l.Id)).ToArray()));
        return neu;
    }

    /// <summary>
    /// Was es kostet, Leitungen gegen stärkere zu tauschen (Paket Stromnetz): neuer Preis minus Erstattung für die alten
    /// (30 %, wie beim Entfernen). Schon stärkere bleiben, wie sie sind; geht es bei einer nicht, sagt der Grund warum.
    /// </summary>
    public Leitungsaufwertung LeitungenAufwertung(IEnumerable<int> ids, string materialId)
    {
        var alle = ids.Distinct().Select(_leitungen.Finde).OfType<Leitung>().ToList();
        if (alle.Count == 0) return new Leitungsaufwertung(alle, materialId, 0, T("Hier liegt keine Leitung."));
        double kapazitaet = _leitungen.Regeln[materialId].Kapazitaet;
        var alte = alle.Count == 1 ? alle : alle.Where(l => _leitungen.Regeln[l.MaterialId].Kapazitaet < kapazitaet).ToList();
        if (alte.Count == 0) return new Leitungsaufwertung(alte, materialId, 0, T("Der ganze Weg ist schon so stark."));
        string? grund = alte.Any(l => _auftraege.Any(a => a.Schritte.Skip(a.Index).Any(s => s.AufwertenLeitungId == l.Id)))
            ? T("Dafür gibt es schon einen Auftrag.")
            : alte.Select(l => _leitungen.AufwertenGrund(l, materialId)).FirstOrDefault(g => g is not null);
        return new Leitungsaufwertung(alte, materialId, alte.Sum(l => AufwertenPreis(l, materialId)), grund);
    }

    /// <summary>Leitungen aufwerten: bezahlen und einreihen, im Sandkasten sofort. Bis ein Stück fertig ist, versorgt das alte weiter.</summary>
    public bool LeitungenAufwerten(Leitungsaufwertung angebot, out string? grund)
    {
        grund = angebot.Grund;
        if (grund is not null) return false;
        string titel = T("Aufwerten: {0} ({1} m)", _leitungen.Regeln[angebot.MaterialId].Name, angebot.Leitungen.Sum(l => l.LaengeMeter));
        if (!_kasse.Bezahlen(Buchungsgruppe.Bau, T("Bauauftrag {0}", titel), angebot.PreisEuro, out grund)) return false;
        if (Sofort)
        {
            foreach (var l in angebot.Leitungen) _leitungen.MaterialTauschen(l.Id, angebot.MaterialId);
            Geaendert?.Invoke();
            return true;
        }
        Einreihen(new Bauauftrag(NaechsteAuftragId++, titel, angebot.Leitungen.Select(l => new Bauschritt(null, Stunden(l),
            AufwertenPreis(l, angebot.MaterialId), AufwertenMaterial: angebot.MaterialId, AufwertenLeitungId: l.Id)).ToArray()));
        return true;
    }

    private double AufwertenPreis(Leitung alt, string materialId) =>
        Math.Max(0, _leitungen.Preis(alt with { MaterialId = materialId }) - _leitungen.Preis(alt) * _leitungen.Regeln.AbrissErstattung);

    /// <summary>
    /// Teilt einen Leitungsweg in Stücke von 1 m, in Bau-Reihenfolge: vom Ende her, das schon an einer fertigen Leitung
    /// derselben Art hängt (sonst vom Anfang des Wegs). So kommt Strom oder Wasser Stück für Stück weiter (T-185).
    /// </summary>
    private IReadOnlyList<Leitung> Meterweise(IReadOnlyList<Leitung> weg)
    {
        var punkte = Wegpunkte(weg);
        var medium = weg[0].Medium;
        bool AmNetz(Punkt p) => _leitungen.Fertige(medium).Any(l => l.Enthaelt(p));
        if (!AmNetz(punkte[0]) && AmNetz(punkte[^1])) punkte.Reverse();
        var stuecke = new List<Leitung>();
        int schritt = Punkt.ViertelJeMeter;
        for (int i = 1; i < punkte.Count; i++)
        {
            var (a, b) = (punkte[i - 1], punkte[i]);
            int lang = Math.Abs(b.X - a.X) + Math.Abs(b.Y - a.Y), dx = Math.Sign(b.X - a.X), dy = Math.Sign(b.Y - a.Y);
            for (int von = 0; von < lang; von += schritt)
            {
                int bis = Math.Min(lang, von + schritt);
                stuecke.Add(Versorgung.Leitung.Gerade(0, medium, weg[0].MaterialId, new Punkt(a.X + dx * von, a.Y + dy * von),
                    new Punkt(a.X + dx * bis, a.Y + dy * bis), fertig: false));
            }
        }
        return stuecke;
    }

    /// <summary>Die Eckpunkte eines Wegs aus aneinanderhängenden geraden Stücken, vom Anfang zum Ende.</summary>
    private static List<Punkt> Wegpunkte(IReadOnlyList<Leitung> weg)
    {
        if (weg.Count == 1) return new List<Punkt> { weg[0].Start, weg[0].Ende };
        var anfang = weg[1].Enthaelt(weg[0].Start) ? weg[0].Ende : weg[0].Start;
        var punkte = new List<Punkt> { anfang };
        foreach (var l in weg) punkte.Add(l.Start == punkte[^1] ? l.Ende : l.Start);
        return punkte;
    }
}
