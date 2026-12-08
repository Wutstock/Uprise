using Godot;
using Uprise.Core;

namespace Uprise.Darstellung;

/// <summary>
/// Pruefhilfe fuer das Team (nicht fuer Spieler): Mit "-- --probefoto=PFAD [--zoom=STUFE] [--beispiel]"
/// baut das Spiel ein Beispiel auf, speichert ein Bildschirmfoto und beendet sich. So lassen sich Ansicht und
/// Raster ohne Klicken pruefen.
/// </summary>
public static class Probefoto
{
    public static void StartenFallsGewuenscht(Hauptszene szene, Verlauf verlauf, Kamera kamera)
    {
        var args = OS.GetCmdlineUserArgs();
        string? pfad = args.FirstOrDefault(a => a.StartsWith("--probefoto="))?["--probefoto=".Length..];
        if (Eingabeprobe.Gewuenscht)
        {
            _ = EingabeprobeUndEnde(szene, pfad);
            return;
        }
        if (pfad is null) return;
        if (args.Contains("--beispiel")) BeispielBauen(szene, verlauf);
        string? zoom = args.FirstOrDefault(a => a.StartsWith("--zoom="))?["--zoom=".Length..];
        if (int.TryParse(zoom, out int richtung))
        {
            var ziel = szene.GetViewport().GetVisibleRect().Size / 2;
            kamera.ZoomUm(richtung, ziel);
        }
        _ = Aufnehmen(szene, pfad);
    }

    private static async Task EingabeprobeUndEnde(Hauptszene szene, string? pfad)
    {
        await Eingabeprobe.Ausfuehren(szene);
        if (pfad is not null) await Aufnehmen(szene, pfad);
        else szene.GetTree().Quit();
    }

    private static async Task Aufnehmen(Hauptszene szene, string pfad)
    {
        for (int i = 0; i < 5; i++)
            await szene.ToSignal(szene.GetTree(), SceneTree.SignalName.ProcessFrame);
        await szene.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var bild = szene.GetViewport().GetTexture().GetImage();
        bild.SavePng(pfad);
        GD.Print("Probefoto gespeichert: " + pfad);
        szene.GetTree().Quit();
    }

    /// <summary>Kleines Holzmotel mit zwei Stockwerken, ein Stahlteil, ein frei haengender Traeger.</summary>
    private static void BeispielBauen(Hauptszene szene, Verlauf v)
    {
        Punkt M(double x, double y) => Punkt.AusMetern(x, y);
        void S(BauteilArt art, string mat, Punkt a, Punkt b) => v.Setzen(art, mat, a, b, out _);

        S(BauteilArt.Decke, "holz", M(2, 0), M(14, 0));
        foreach (int x in new[] { 2, 8, 14 }) S(BauteilArt.Stuetze, "holz", M(x, 0), M(x, 6));
        S(BauteilArt.Decke, "holz", M(2, 3), M(14, 3));
        S(BauteilArt.Decke, "holz", M(2, 6), M(14, 6));
        S(BauteilArt.Wand, "holz", M(5, 0), M(5, 3));
        S(BauteilArt.Wand, "mauerwerk", M(11, 0), M(11, 3));
        S(BauteilArt.Wand, "holz", M(5, 3), M(5, 6));
        S(BauteilArt.Stuetze, "stahl", M(20, 0), M(20, 9));
        S(BauteilArt.Stuetze, "stahlbeton", M(26, 0), M(26, 9));
        S(BauteilArt.Traeger, "stahl", M(20, 9), M(26, 9));
        S(BauteilArt.Traeger, "holz", M(30, 4.5), M(34, 4.5)); // haengt in der Luft
        szene.Auswaehlen(11);
    }
}
