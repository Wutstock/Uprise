using Uprise.Core;
using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>
/// Reparieren aus dem Infofenster und direkt aus dem Rechtsklick-Menü (Normans Test 0.8, T-187): bezahlen, Meldung zeigen;
/// bei einem Raum bestellt die Spielwelt eine fehlende Decke darüber gleich mit.
/// </summary>
public static class Reparatur
{
    public static void Ausfuehren(Spielwelt welt, Oberflaeche ui, int? teilId, int? raumId)
    {
        double euro;
        string? grund, hinweis = null;
        if (teilId is { } id && welt.Bauwerk.Finde(id) is { } teil) euro = welt.Instandhaltung.Reparieren(teil, out grund);
        else if (raumId is { } rid) euro = welt.RaumReparieren(rid, out grund, out hinweis);
        else return;
        if (euro < 0)
        {
            ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
            return;
        }
        string text = T("Repariert für {0}. Wieder wie neu.", Mass.Euro(euro));
        ui.Meldung(hinweis is null ? text : text + " " + hinweis);
    }
}
