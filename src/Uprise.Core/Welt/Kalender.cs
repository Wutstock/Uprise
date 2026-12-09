using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

public enum Jahreszeit
{
    Fruehling,
    Sommer,
    Herbst,
    Winter,
}

/// <summary>
/// Kalender des Motels (Designreferenz 1.7, Bauplan 0.4 Abschnitt 5): 1 Tag = 24 Stunden, 1 Jahreszeit = 7 Tage,
/// 1 Jahr = 28 Tage, Start im Fruehling. Rechnet nur aus den Spielminuten seit Tag 1, 0:00.
/// </summary>
public readonly record struct Kalender(double Spielminuten)
{
    public const int TageJeJahreszeit = 7;
    public const int MinutenJeTag = 24 * 60;

    /// <summary>Tag seit Spielbeginn, ab 1.</summary>
    public int Tag => (int)(Spielminuten / MinutenJeTag) + 1;

    public Jahreszeit Jahreszeit => (Jahreszeit)((Tag - 1) / TageJeJahreszeit % 4);

    /// <summary>Tag innerhalb der Jahreszeit, 1 bis 7.</summary>
    public int TagDerJahreszeit => (Tag - 1) % TageJeJahreszeit + 1;

    /// <summary>Jahr seit Spielbeginn, ab 1.</summary>
    public int Jahr => (Tag - 1) / (4 * TageJeJahreszeit) + 1;

    public int Stunde => (int)(Spielminuten % MinutenJeTag) / 60;

    public int Minute => (int)(Spielminuten % MinutenJeTag) % 60;

    /// <summary>„Frühling · Tag 3/7 · 14:20“ fuer die Statusleiste.</summary>
    public string Anzeige => T("{0} · Tag {1}/{2} · {3:00}:{4:00}", Name(Jahreszeit), TagDerJahreszeit, TageJeJahreszeit, Stunde, Minute);

    public static string Name(Jahreszeit j) => j switch
    {
        Jahreszeit.Fruehling => T("Frühling"),
        Jahreszeit.Sommer => T("Sommer"),
        Jahreszeit.Herbst => T("Herbst"),
        _ => T("Winter"),
    };
}
