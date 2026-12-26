using System;
using System.Collections.Generic;

namespace Uprise.Darstellung;

/// <summary>
/// Bündelt Auffrischungen der Anzeige: Was sich in einem Bild hundertmal ändert (Abrechnung um Mitternacht, Laden eines
/// Spielstands), wird danach nur einmal neu gezeichnet (Code-Durchsicht 26.12.2026). Die Spielregeln rechnen weiter sofort;
/// nur das Anzeigen wartet bis zum Ende des Bildes. Wird beim Ausführen etwas neu vorgemerkt, kommt es im nächsten Bild dran.
/// </summary>
internal sealed class Bildbuendel
{
    private List<Action> _offen = new();

    /// <summary>Für Ereignisse: merkt die Auffrischung vor, statt sie sofort auszuführen.</summary>
    public Action Einmal(Action auffrischen) => () => Vormerken(auffrischen);

    public void Vormerken(Action auffrischen)
    {
        if (!_offen.Contains(auffrischen)) _offen.Add(auffrischen);
    }

    /// <summary>Einmal je Bild: alles Vorgemerkte in der Reihenfolge des ersten Vormerkens ausführen.</summary>
    public void Ausfuehren()
    {
        if (_offen.Count == 0) return;
        var jetzt = _offen;
        _offen = new List<Action>();
        foreach (var auffrischen in jetzt) auffrischen();
    }
}
