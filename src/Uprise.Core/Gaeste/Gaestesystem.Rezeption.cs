using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>Gästesystem: Rezeption, Check-in und Gänge der Gäste (ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public sealed partial class Gaestesystem
{
    public int Rezeptionskraefte => _personal().Count(k => k.Rolle == "rezeption");

    /// <summary>Gibt es eine benutzbare, erreichbare Rezeption?</summary>
    public bool RezeptionDa => _plan.Raeume.Any(r => r.ArtId == "rezeption" && r.Benutzbar && _plan.Erreichbar(r));

    /// <summary>Besetzt? Eine Kraft arbeitet 6–22 Uhr, ab zwei Kraeften rund um die Uhr.</summary>
    public bool RezeptionOffen(int stunde) =>
        Rezeptionskraefte >= 2 || Rezeptionskraefte == 1 && stunde >= _regeln.Rezeption.VonStunde && stunde < _regeln.Rezeption.BisStunde;

    /// <summary>Ist die Rezeption gerade besetzt (Uhrzeit jetzt)? Für die Figur am Tresen (T-98).</summary>
    public bool RezeptionJetztOffen => RezeptionOffen(Jetzt.Stunde);

    /// <summary>Grund „nachts zu“ mit den Dienstzeiten einer Kraft (T-98).</summary>
    public string RezeptionZuGrund => T("Rezeption nachts zu ({0}–{1} Uhr besetzt)", _regeln.Rezeption.VonStunde, _regeln.Rezeption.BisStunde);

    /// <summary>Schild am leeren Tresen: „geschlossen · 6–22 Uhr“ (T-98).</summary>
    public string RezeptionNachtsSchild => T("geschlossen · {0}–{1} Uhr", _regeln.Rezeption.VonStunde, _regeln.Rezeption.BisStunde);

    public int CheckinsMoeglich => (int)(Rezeptionskraefte * _regeln.Rezeption.CheckinsJeKraft * RezeptionsFaktor * Arbeitsfaktor("rezeption"));

    private double RezeptionsFaktor =>
        _plan.Raeume.Any(r => r.ArtId == "rezeption" && r.Benutzbar) && !_plan.Raeume.Any(r => r.ArtId == "rezeption" && r.Benutzbar && Versorgt(r))
            ? OhneStromFaktor : 1;

    /// <summary>Gaeste, die gerade an der Rezeption stehen (fuer die Anzeige).</summary>
    public IEnumerable<Gast> AnDerRezeption
    {
        get
        {
            var k = Jetzt;
            double imTag = k.Spielminuten % Kalender.MinutenJeTag;
            return _gaeste.Where(g => g.AnkunftTag == k.Tag && imTag - g.AnkunftMinute < RezeptionMinuten && imTag >= g.AnkunftMinute);
        }
    }

    // ---------- Tag ----------

    /// <summary>Für welchen Tag die Gänge geplant sind (−1 = noch keiner).</summary>
    private int _geplantTag = -1;

    /// <summary>Wann die Rezeptionskräfte heute wieder frei sind (Minute im Tag), Stufe 0.7, Teil D.</summary>
    private readonly List<double> _rezeptionFrei = new();

    /// <summary>
    /// Stufe 0.7, Teil D: Gänge aller Gäste für diesen Tag planen. Jeder Gast hat seinen eigenen Zufall (Startzahl, Tag,
    /// Gast), darum ergibt ein geladener Stand dieselben Gänge. Wer heute abreist, geht nur noch vor der Abreise.
    /// </summary>
    private void GaengePlanen(int tag)
    {
        _andrang.Leeren();
        _geplantTag = tag;
        foreach (var g in _gaeste.OrderBy(g => g.Id)) GaengeEintragen(g, tag);
    }

    private void GaengeEintragen(Gast g, int tag)
    {
        if (_plan.Finde(g.ZimmerId) is not { } zimmer) return;
        var offene = Imbisse.Offene();
        var bad = _markt.BadZuteilung().TryGetValue(zimmer.Id, out int badId) ? _plan.Finde(badId) : null;
        var imbiss = offene.Count == 0 ? null : Imbisse.Fuer(zimmer, offene);
        double ab = g.AnkunftTag == tag ? g.AnkunftMinute + g.Checkinwarte + Checkinminuten : 0;
        double bis = g.AbreiseTag <= tag ? _regeln.AbreiseStunde * 60 : Kalender.MinutenJeTag;
        double anteil = imbiss is null ? 0 : Essensregeln(imbiss.ArtId).Anteil * Arbeitsfaktor(imbiss.ArtId == Imbissreichweite.Restaurant ? "koch" : "imbiss");
        _andrang.Eintragen(g, zimmer, bad, imbiss, anteil, Zufall.Fuer(_startzahl(), tag, 70_000 + g.Id), ab, bis);
    }

    /// <summary>Wie lange ein Check-in dauert (Spielminuten, Bauplan 0.7 Teil C/D: 5).</summary>
    public double Checkinminuten => _regeln.Dienste.TryGetValue("rezeption", out var d) ? d.BedienMinuten : 5;

    /// <summary>Gänge zu Bad und Imbiss heute (für die Figuren, Teil D).</summary>
    public IReadOnlyList<Gang> GaengeHeute
    {
        get
        {
            if (_geplantTag != Jetzt.Tag) GaengePlanen(Jetzt.Tag);
            return _andrang.Ergebnis().Gaenge;
        }
    }

    /// <summary>Wie lange ein Gast, der jetzt ankommt, an der Rezeption warten müsste (alle Kräfte beschäftigt).</summary>
    private double RezeptionWarten(double minute)
    {
        while (_rezeptionFrei.Count < Math.Max(1, Rezeptionskraefte)) _rezeptionFrei.Add(0);
        return Math.Max(0, _rezeptionFrei.Min() - minute);
    }

    private void RezeptionBelegen(double minute, double warte)
    {
        int i = _rezeptionFrei.IndexOf(_rezeptionFrei.Min());
        _rezeptionFrei[i] = minute + warte + Checkinminuten;
    }
}
