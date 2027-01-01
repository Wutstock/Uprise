using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Gaeste;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>Sätze zu Eckzimmer, Terrasse und Überstand (Paket Bauformen, Norman R46/R47-1). Reine Funktionen, nur Darstellung.</summary>
internal static class Bauformtexte
{
    /// <summary>Beim Ziehen und im Fenster „Raum einrichten“: was die Stelle bringt und was sie Nachbarn nimmt; leer = nichts.</summary>
    public static string Vorschau(Bauformbonus b, Bauformbonus.Vorschau v)
    {
        var zeilen = new List<string>();
        if (v.Gewinn.Eckzimmer) zeilen.Add(T("☀ Eckzimmer: +{0} je Nacht, Komfort +{1:0}", Mass.Euro(b.Regeln.Eckzimmer.Euro), b.Regeln.Eckzimmer.Komfort));
        if (v.Gewinn.Terrasse) zeilen.Add(T("☀ Terrasse: +{0} je Nacht, Komfort +{1:0} fürs Zimmer daneben", Mass.Euro(b.Regeln.Terrasse.Euro), b.Regeln.Terrasse.Komfort));
        if (v.VerloreneEckzimmer > 0)
            zeilen.Add(v.VerloreneEckzimmer == 1 ? T("⚠ Baut ein Eckzimmer zu: −{0} je Nacht", Mass.Euro(b.Regeln.Eckzimmer.Euro))
                : T("⚠ Baut {0} Eckzimmer zu: −{1} je Nacht", v.VerloreneEckzimmer, Mass.Euro(v.VerloreneEckzimmer * b.Regeln.Eckzimmer.Euro)));
        return string.Join("\n", zeilen);
    }

    /// <summary>Infofenster: warum dieses Zimmer mehr einbringt, oder was die Terrasse bewirkt.</summary>
    public static string Zeile(Spielwelt w, Raum r)
    {
        if (w.Art != Spielart.Motel || !r.Benutzbar) return "";
        var b = w.Bauformen;
        if (w.Raumplan.Katalog[r.ArtId].IstTerrasse)
            return "\n" + (w.Raumplan.FreiNachOben(r)
                ? T("Gäste im Zimmer daneben zahlen {0} mehr je Nacht, Komfort +{1:0}.", Mass.Euro(b.Regeln.Terrasse.Euro), b.Regeln.Terrasse.Komfort)
                : T("⚠ Über der Terrasse liegt eine Decke: Sie bringt nichts mehr."));
        var g = b.Fuer(r);
        return (g.Eckzimmer ? "\n" + T("Eckzimmer ☀ (+{0}, Komfort +{1:0})", Mass.Euro(b.Regeln.Eckzimmer.Euro), b.Regeln.Eckzimmer.Komfort) : "")
            + (g.Terrasse ? "\n" + T("Mit Terrasse ☀ (+{0}, Komfort +{1:0})", Mass.Euro(b.Regeln.Terrasse.Euro), b.Regeln.Terrasse.Komfort) : "");
    }
}
