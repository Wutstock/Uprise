using Uprise.Core.Versorgung;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>
/// Gerätekarte (T-166, Normans Test 0.8; Leitplanke L15 „viel Info, aber schlank“): was ein Einbau oder Zimmerteil bringt (Plus),
/// was er kostet (Minus) und eine Zeile Ergebnis – für die Karte neben dem Rechtsklick-Menü. Nur Daten, keine Darstellung.
/// </summary>
public sealed record Einbaukarte(string Titel, IReadOnlyList<string> Plus, IReadOnlyList<string> Minus, string Ergebnis, bool Lohnt)
{
    /// <summary>
    /// Karte für <paramref name="art"/> in Stufe <paramref name="stufe"/> (1 = neu einbauen). <paramref name="netz"/> = wie es
    /// im Haus gerade steht (für „reicht für …“ und „lohnt sich jetzt?“); <paramref name="bedarfJeZimmer"/> = was ein Zimmer braucht.
    /// </summary>
    public static Einbaukarte Fuer(Einbauart art, int stufe, Netzbilanz? netz, double bedarfJeZimmer, Func<string, string>? name = null)
    {
        if (art.IstZimmerteil) return Zimmerteil(art, stufe);
        var neu = art.Stufe(stufe);
        string einheit = art.Medium == Medium.Strom ? "kW" : "l/min";
        string was = art.Medium == Medium.Strom ? T("Strom") : T("Wasser");
        var plus = new List<string>();
        var minus = new List<string>();
        double euro = neu?.Euro ?? art.Euro;
        if (stufe <= 1)
        {
            plus.Add(T("+{0:0} {1} {2} fürs Haus", art.Leistung, einheit, was));
            if (bedarfJeZimmer > 0) plus.Add(T("reicht für etwa {0:0} Zimmer", Math.Floor(art.Leistung / bedarfJeZimmer)));
            minus.Add(T("{0:0} € einmalig", euro));
            minus.Add(T("{0:0.#} € am Tag Betrieb", art.KostenIn(1)));
            minus.Add(T("{0} Platz im Technikraum", art.Plaetze));
            if (art.Braucht is { } b) minus.Add(T("braucht zuerst: {0}", name?.Invoke(b) ?? b));
        }
        else
        {
            double vorher = art.KostenIn(stufe - 1), nachher = art.KostenIn(stufe);
            if (nachher < vorher) plus.Add(T("Betrieb {0:0.#} statt {1:0.#} € am Tag", nachher, vorher));
            minus.Add(T("{0:0} € einmalig", euro));
            if (vorher > nachher && euro > 0)
                return new Einbaukarte(neu?.Name ?? art.Name, plus, minus,
                    T("Hat sich nach {0:0} Tagen bezahlt gemacht", Math.Ceiling(euro / (vorher - nachher))), euro / (vorher - nachher) <= 180);
        }
        if (netz is null) return new Einbaukarte(art.Name, plus, minus, "", true);
        bool knapp = netz.Bedarf > netz.Leistung - 1e-9 || netz.ZuWenig > 0;
        string jetzt = T("Jetzt im Haus: {0:0}/{1:0} {2} gebraucht", netz.Bedarf, netz.Leistung, einheit);
        return new Einbaukarte(art.Name, plus, minus,
            knapp ? jetzt + T(" – lohnt sich, es wird knapp") : jetzt + T(" – reicht noch"), knapp);
    }

    private static Einbaukarte Zimmerteil(Einbauart art, int stufe)
    {
        var st = art.Stufe(stufe);
        if (st is null) return new Einbaukarte(art.Name, Array.Empty<string>(), Array.Empty<string>(), T("Schon auf der höchsten Stufe."), false);
        var plus = new List<string> { T("Komfort +{0:0}", st.Komfort), T("Zimmerpreis +{0:0} € je Nacht", st.Preis) };
        var minus = new List<string> { T("{0:0} € einmalig", st.Euro) };
        if (st.Forschung is not null) minus.Add(T("nur wenn das Zimmer frei ist"));
        double naechte = st.Preis > 0 ? Math.Ceiling(st.Euro / st.Preis) : double.PositiveInfinity;
        return new Einbaukarte(st.Name, plus, minus, T("Hat sich nach {0:0} belegten Nächten bezahlt gemacht", naechte), true);
    }
}
