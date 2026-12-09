using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Versagen;

namespace Uprise.Core.Geld;

/// <summary>
/// Zaehlt die Tage im Minus (Zahlenpaket 7.2): Warnung am 1. Tag, 3 Tage und 1 Tag vor Schluss (bei 7 Tagen: 1., 4., 6.);
/// nach der Frist ist das Motel pleite, ausser „ohne Pleite“ ist gewaehlt.
/// </summary>
public sealed class Pleitewaechter
{
    private readonly Kasse _kasse;

    public Pleitewaechter(Kasse kasse) => _kasse = kasse;

    public Schwierigkeit Grad { get; set; } = Schwierigkeit.Normal();

    /// <summary>„Ohne Pleite“ (bei „Entspannt“ vorausgewaehlt).</summary>
    public bool OhnePleite { get; set; }

    public int TageImMinus { get; set; }

    public bool Pleite { get; private set; }

    public event Action? PleiteGegangen;

    public int RestTage => Math.Max(0, Grad.PleiteTage - TageImMinus);

    /// <summary>Am Tagesende, nach den laufenden Kosten.</summary>
    public void Tagesabschluss(List<Meldung> meldungen)
    {
        if (Pleite) return;
        if (!_kasse.ImMinus)
        {
            TageImMinus = 0;
            return;
        }
        TageImMinus++;
        if (OhnePleite)
        {
            if (TageImMinus == 1) meldungen.Add(new Meldung(Meldungsart.Warnung, T("Das Motel ist im Minus. Bauaufträge gehen erst wieder mit Geld.")));
            return;
        }
        int frist = Grad.PleiteTage;
        if (TageImMinus >= frist)
        {
            Pleite = true;
            meldungen.Add(new Meldung(Meldungsart.Einsturz, T("Pleite: {0} Tage im Minus. Die Bank übernimmt das Motel.", frist)));
            PleiteGegangen?.Invoke();
        }
        else if (TageImMinus == 1 || TageImMinus == frist - 3 || TageImMinus == frist - 1)
            meldungen.Add(new Meldung(Meldungsart.Warnung, RestTage == 1
                ? T("Im Minus! Noch 1 Tag bis zur Pleite. Kredit aufnehmen oder Kosten senken.")
                : T("Im Minus! Noch {0} Tage bis zur Pleite. Kredit aufnehmen oder Kosten senken.", RestTage)));
    }

    /// <summary>Stand wiederherstellen (Laden).</summary>
    public void Setzen(int tageImMinus, bool pleite, bool ohnePleite)
    {
        TageImMinus = Math.Max(0, tageImMinus);
        Pleite = pleite;
        OhnePleite = ohnePleite;
    }

    public void Zuruecksetzen()
    {
        TageImMinus = 0;
        Pleite = false;
    }
}
