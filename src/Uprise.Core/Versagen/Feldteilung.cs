namespace Uprise.Core.Versagen;

/// <summary>
/// Bricht eine lange Decke oder ein Traeger mit Stuetzen dazwischen, faellt nur das ueberlastete Feld
/// (Norman 11.12.2026, R14-2). Dafuer wird das Teil an seinen Auflagern in einzelne Teile zerlegt; die Statik bleibt
/// gleich, weil Teile in einer Linie ueber einer Stuetze durchlaufend wirken.
/// </summary>
public static class Feldteilung
{
    /// <summary>Ergebnis einer Teilung: das alte Teil, die neuen Stuecke und das Stueck, das brechen soll.</summary>
    public sealed record Teilung(Bauteil Alt, IReadOnlyList<Bauteil> Neu, Bauteil Bricht);

    /// <summary>Zerlegt das Teil in seine Felder; null, wenn es nur ein Feld hat oder nicht teilbar ist.</summary>
    public static Teilung? Teilen(Bauwerk bw, int id)
    {
        if (bw.Finde(id) is not { } alt || bw.Statik.Fuer(id) is not { Felder.Count: > 1 } ergebnis) return null;
        var felder = ergebnis.Felder;
        var schlimmstes = ergebnis.SchlimmstesFeld!;
        double schaden = bw.SchadenVon(id), zustand = bw.ZustandVon(id);
        var neu = new List<Bauteil>();
        Bauteil? bricht = null;
        bw.Entfernen(id);
        try
        {
            foreach (var feld in felder)
            {
                var stueck = alt with
                {
                    Id = bw.NaechsteId,
                    Start = alt.Start with { X = Punkt.AusMetern(feld.VonM, 0).X },
                    Ende = alt.Ende with { X = Punkt.AusMetern(feld.BisM, 0).X },
                };
                bw.Einsetzen(stueck);
                neu.Add(stueck);
                if (feld == schlimmstes) bricht = stueck;
                // Schaden hat nur, wer selbst ueberlastet war; Abnutzung haben alle Stuecke.
                if (feld.Auslastung >= bw.Regeln.WarnungAb) bw.SetzeSchaden(stueck.Id, schaden);
            }
            if (zustand < 1) bw.ZustaendeSetzen(neu.Select(b => (b.Id, zustand)));
            return new Teilung(alt, neu, bricht!);
        }
        catch (InvalidOperationException)
        {
            foreach (var b in neu) bw.Entfernen(b.Id);
            bw.Einsetzen(alt);
            bw.SetzeSchaden(id, schaden);
            if (zustand < 1) bw.ZustandSetzen(id, zustand);
            return null;
        }
    }
}
