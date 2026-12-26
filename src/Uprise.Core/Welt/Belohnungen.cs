using Uprise.Core.Versagen;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>Eine Belohnung, die auf das Abholen wartet (seit Spieltag <see cref="Tag"/>).</summary>
public sealed record WartendeBelohnung(string MeilensteinId, string Text, Belohnung Belohnung, int Tag);

/// <summary>Ein laufender Boost (R41-1): +Prozent auf „gaeste“ oder „forschung“ bis einschließlich Spieltag <see cref="BisTag"/>.</summary>
public sealed record Boost(string Art, double Prozent, int BisTag);

/// <summary>
/// Belohnungen der Meilensteine (Norman 25.12.2026, R41-1 „Mischung je Gruppe“): Sie warten im Abzeichen ★ oben, bis der
/// Spieler klickt, und werden nach <see cref="Meilensteine.AbholenNachTagen"/> Spieltagen von selbst abgeholt. Geld und
/// Forschungspunkte zahlt die Spielwelt aus (Konstruktor); Boosts verwaltet diese Klasse selbst. Boosts derselben Art
/// verlängern sich, statt sich zu stapeln (Annahme M-2).
/// </summary>
public sealed class Belohnungen
{
    /// <summary>Art des Boosts, der mehr Gäste anreisen lässt.</summary>
    private const string GaesteBoost = "gaeste";

    private readonly Action<string, double> _geld;
    private readonly Action<double> _fp;
    private readonly List<WartendeBelohnung> _wartend = new();
    private readonly List<Boost> _boosts = new();

    /// <param name="geld">Bucht eine Prämie (Text, Betrag).</param>
    /// <param name="fp">Schreibt Forschungspunkte gut.</param>
    public Belohnungen(Action<string, double> geld, Action<double> fp)
    {
        _geld = geld;
        _fp = fp;
    }

    public IReadOnlyList<WartendeBelohnung> Wartend => _wartend;
    public IReadOnlyList<Boost> Boosts => _boosts;

    /// <summary>Wartende oder Boosts haben sich geändert (Anzeige auffrischen).</summary>
    public event Action? Geaendert;

    /// <summary>Ein Meilenstein ist erreicht: seine Belohnung wartet.</summary>
    public void Bereitlegen(Meilenstein m, int tag)
    {
        if (m.Belohnung is null || _wartend.Any(w => w.MeilensteinId == m.Id)) return;
        _wartend.Add(new WartendeBelohnung(m.Id, m.Text, m.Belohnung, tag));
        Geaendert?.Invoke();
    }

    /// <summary>Abholen (Klick im ★-Abzeichen); gibt den Text für die kurze Rückmeldung zurück, null wenn es nichts gab.</summary>
    /// <remarks>
    /// Die Gäste von heute sind um Mitternacht schon geplant. „Mehr Gäste“ zählt darum ab morgen, sonst ginge ein Tag
    /// verloren (Norman 26.12.2026). Forschung wirkt sofort.
    /// </remarks>
    public string? Abholen(string meilensteinId, int heute) => Einloesen(meilensteinId, heute, ersterGaestetag: heute + 1);

    private string? Einloesen(string meilensteinId, int heute, int ersterGaestetag)
    {
        var w = _wartend.FirstOrDefault(x => x.MeilensteinId == meilensteinId);
        if (w is null) return null;
        _wartend.Remove(w);
        var b = w.Belohnung;
        if (b.Geld > 0) _geld(T("Prämie: {0}", w.Text), b.Geld);
        if (b.Fp > 0) _fp(b.Fp);
        if (b.Boost is { } art && b.Tage > 0)
        {
            var alt = _boosts.FirstOrDefault(x => x.Art == art);
            int erster = art == GaesteBoost ? ersterGaestetag : heute;
            int bis = Math.Max(alt?.BisTag ?? 0, erster - 1) + b.Tage;
            if (alt is not null) _boosts.Remove(alt);
            _boosts.Add(new Boost(art, Math.Max(alt?.Prozent ?? 0, b.Prozent), bis));
        }
        Geaendert?.Invoke();
        return T("Belohnung abgeholt: {0}", b.Beschreiben());
    }

    /// <summary>Alles Wartende auf einmal abholen.</summary>
    public void AlleAbholen(int heute)
    {
        foreach (var w in _wartend.ToList()) Abholen(w.MeilensteinId, heute);
    }

    /// <summary>Neuer Spieltag: Liegengelassenes nach der Frist automatisch abholen, abgelaufene Boosts entfernen.</summary>
    public void NeuerTag(int heute, List<Meldung> meldungen)
    {
        foreach (var w in _wartend.Where(w => heute - w.Tag >= Meilensteine.AbholenNachTagen).ToList())
            if (Einloesen(w.MeilensteinId, heute, ersterGaestetag: heute) is { } text) // heute wird gleich danach geplant
                meldungen.Add(new Meldung(Meldungsart.Hinweis, text));
        if (_boosts.RemoveAll(b => b.BisTag < heute) > 0) Geaendert?.Invoke();
    }

    /// <summary>Faktor für „gaeste“ oder „forschung“ am Spieltag (1 ohne Boost).</summary>
    public double Faktor(string art, int tag) =>
        _boosts.Where(b => b.Art == art && b.BisTag >= tag).Select(b => 1 + b.Prozent / 100).DefaultIfEmpty(1).Max();

    public void Leeren()
    {
        _wartend.Clear();
        _boosts.Clear();
        Geaendert?.Invoke();
    }

    /// <summary>Aus dem Spielstand.</summary>
    public void Setzen(IEnumerable<WartendeBelohnung> wartend, IEnumerable<Boost> boosts)
    {
        _wartend.Clear();
        _wartend.AddRange(wartend);
        _boosts.Clear();
        _boosts.AddRange(boosts);
        Geaendert?.Invoke();
    }
}
