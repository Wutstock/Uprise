using Godot;
using Uprise.Core.Oberflaeche;

namespace Uprise.Darstellung;

/// <summary>
/// Merkt sich die Größe der Turmübersicht (zugeklappt, klein, groß) in der Einstellungsdatei des Spielers, nicht im Spielstand.
/// </summary>
internal sealed class Turmgroesse
{
    private const string Pfad = "user://einstellungen.cfg";

    public Turmgroesse(Turmuebersicht turm)
    {
        var datei = new ConfigFile();
        if (datei.Load(Pfad) == Error.Ok && Enum.TryParse((string)datei.GetValue("anzeige", "turmuebersicht", ""), out Uebersichtsgroesse g))
            turm.GroesseSetzen(g);
        turm.GroesseGewaehlt += Speichern;
    }

    private static void Speichern(Uebersichtsgroesse g)
    {
        if (!Leistenort.Speichert) return; // Eingabeprobe: Normans Einstellung bleibt
        var datei = new ConfigFile();
        datei.Load(Pfad); // andere Einstellungen behalten
        datei.SetValue("anzeige", "turmuebersicht", g.ToString());
        datei.Save(Pfad);
    }
}
