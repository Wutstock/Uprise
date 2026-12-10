using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Hilfe;

/// <summary>Eine Zeile der Klapp-Übersicht; <paramref name="Anteil"/> 0 bis 1 fuer einen Fortschrittsbalken, null = ohne.</summary>
/// <summary>Eine Zeile der Übersicht; PersonId = Klick öffnet die Personalakte (T-77).</summary>
public sealed record Laufzeile(string Text, double? Anteil = null, int? PersonId = null);

/// <summary>
/// Inhalt der Klapp-Übersicht rechts (Norman 09.12.2026, R7-1, T-44): was gerade gebaut wird, was geforscht wird, wer im
/// Team ist. Nur Texte und Anteile; die Darstellung zeichnet sie.
/// </summary>
public static class Laufendes
{
    public static IReadOnlyList<Laufzeile> Bau(Spielwelt w) => w.Baufirma.Auftraege
        .Select(a => new Laufzeile(T("{0} · noch {1:0} Std.", a.Titel, Math.Ceiling(a.RestStunden)), a.Fortschritt)).ToList();

    public static IReadOnlyList<Laufzeile> Forschung(Spielwelt w) => w.Forschung.Schlange
        .Select(id => (Projekt: w.Forschung.Regeln.Finde(id)!, Tage: w.Forschung.TageBisFertig(id, w.Forschungsrate)))
        .Select(x => new Laufzeile(x.Tage is { } t ? T("{0} · noch {1:0} Tage", x.Projekt.Name, t) : T("{0} · steht still", x.Projekt.Name),
            Math.Clamp(w.Forschung.PunkteVon(x.Projekt.Id) / x.Projekt.Fp, 0, 1))).ToList();

    public static IReadOnlyList<Laufzeile> Personal(Spielwelt w) => w.Personal.Team
        .Select(m => new Laufzeile(T("{0} · {1}", m.Name, w.Personal.Regeln.Rolle(m.Rolle).Name), PersonId: m.Id)).ToList();
}
