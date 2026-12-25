namespace Uprise.Core.Ton;

/// <summary>Musik (R37, Norman 25.12.2026 „Gut, so ins Spiel“): welches Stück wann, Pause zwischen den Durchläufen, Überblenden.</summary>
public sealed record Musikregeln(string Tag, string Nacht, int TagVon, int NachtVon, double PauseSek, double UeberblendenSek, double LautDb);

/// <summary>
/// Wählt das Musikstück nach der Spielstunde: tagsüber das ruhige Klavierstück, abends und nachts das Nachtstück.
/// Nach jedem Durchlauf eine kurze Pause, damit die Musik nicht dauernd läuft. Zustandslos; die Darstellung spielt nur ab.
/// </summary>
public sealed class Musikwahl
{
    public Musikwahl(Musikregeln regeln) => Regeln = regeln;

    public Musikregeln Regeln { get; }

    /// <summary>Stück zur Stunde (0–23, auch Bruchteile).</summary>
    public string Stueck(double stunde)
    {
        double h = ((stunde % 24) + 24) % 24;
        return h >= Regeln.TagVon && h < Regeln.NachtVon ? Regeln.Tag : Regeln.Nacht;
    }

    /// <summary>Soll jetzt ein neuer Durchlauf beginnen? Erst nach der Pause seit dem Ende des letzten.</summary>
    public bool NeuerDurchlauf(double sekundenSeitEnde) => sekundenSeitEnde >= Regeln.PauseSek;

    /// <summary>Muss das laufende Stück weichen (anderes Stück dran)? Dann wird es ausgeblendet.</summary>
    public bool Wechsel(string? laeuft, double stunde) => laeuft is not null && laeuft != Stueck(stunde);
}
