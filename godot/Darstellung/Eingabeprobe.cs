using Godot;
using Uprise.Core;

namespace Uprise.Darstellung;

/// <summary>
/// Pruefhilfe fuer das Team: "-- --eingabeprobe" spielt Mausklicks und Tasten wie ein Mensch ab
/// (ueber die echten Knoepfe und Eingaben) und prueft das Ergebnis. Ausgabe: PRUEFUNG OK / FEHLER.
/// </summary>
public static class Eingabeprobe
{
    private static int _fehler;

    public static bool Gewuenscht => OS.GetCmdlineUserArgs().Contains("--eingabeprobe");

    public static async Task Ausfuehren(Hauptszene s)
    {
        s.SpeicherDatei = "user://saves/eingabeprobe.json";
        await Bild(s, 3);

        // 1. Zwei Stuetzen aufziehen (Standardwerkzeug), Ende knapp neben 3 m -> rastet auf 3 m.
        await Ziehen(s, (4, 0), (4.1, 3.05));
        Pruefe("Stütze gesetzt", s.Bauwerk.Anzahl == 1 && s.Bauwerk.Finde(1) is { Art: BauteilArt.Stuetze } st
            && st.Start == Punkt.AusMetern(4, 0) && st.Ende == Punkt.AusMetern(4, 3));
        // Zweite Stuetze: Hilfslinie richtet den Kopf auf 3 m aus, obwohl die Maus bei 2,9 m ist.
        await Ziehen(s, (9, 0), (9, 2.9));
        Pruefe("zweite Stütze per Hilfslinie auf 3 m", s.Bauwerk.Finde(2) is { } st2 && st2.Ende == Punkt.AusMetern(9, 3));

        // 2. Traeger ueber Knopf waehlen; Maus nur ungefaehr an die Stuetzenkoepfe -> faengt genau.
        await Klick(s, s.Ui.KnopfMitte(Werkzeug.Traeger));
        await Ziehen(s, (4.2, 3.1), (8.85, 2.9));
        Pruefe("Träger fängt an beiden Stützenköpfen und steht", s.Bauwerk.Finde(3) is { Art: BauteilArt.Traeger } t
            && t.Start == Punkt.AusMetern(4, 3) && t.Ende == Punkt.AusMetern(9, 3)
            && Tragpruefung.HaengendeBauteile(s.Bauwerk.Bauteile).Count == 0);

        // 3. Traeger frei in der Luft wird gar nicht erst gesetzt.
        await Ziehen(s, (12, 6), (15, 6));
        Pruefe("freier Träger wird abgelehnt", s.Bauwerk.Anzahl == 3);

        // 4. Strg+Z und Strg+Y.
        await Taste(s, Key.Z, strg: true);
        Pruefe("Strg+Z nimmt zurück", s.Bauwerk.Anzahl == 2);
        await Taste(s, Key.Y, strg: true);
        Pruefe("Strg+Y stellt wieder her", s.Bauwerk.Anzahl == 3 && s.Bauwerk.Finde(3) is not null);

        // 5. Mauerwerk ist fuer Traeger gesperrt.
        Pruefe("Mauerwerk für Träger gesperrt", s.Ui.MaterialGesperrt("mauerwerk") && !s.Ui.MaterialGesperrt("holz"));

        // 6. Speichern; tragende Stuetze laesst sich nicht abreissen, der Traeger schon.
        await Taste(s, Key.S, strg: true);
        await Klick(s, s.Ui.KnopfMitte(Werkzeug.Auswahl));
        await Klick(s, s.ZuBildschirm(4.05, 1.5));
        Pruefe("Stütze ausgewählt", s.AuswahlId == 1);
        await Taste(s, Key.Delete);
        Pruefe("tragende Stütze bleibt stehen", s.Bauwerk.Finde(1) is not null);
        await Klick(s, s.ZuBildschirm(6.5, 3.05));
        await Taste(s, Key.Delete);
        Pruefe("Träger mit Entf abgerissen", s.Bauwerk.Finde(3) is null);

        // 7. Laden stellt den gespeicherten Stand her.
        string gespeichert = File.ReadAllText(ProjectSettings.GlobalizePath(s.SpeicherDatei));
        var ladenKnopf = s.Ui.FindChildren("*", "Button", true, false).OfType<Button>().First(b => b.Text == "Laden");
        await Klick(s, ladenKnopf.GetGlobalRect().GetCenter());
        Pruefe("Laden ergibt gespeicherten Bau", Spielstand.Speichern(s.Bauwerk) == gespeichert && s.Bauwerk.Anzahl == 3);

        // 8. Stuetze auf dem Traeger: Start faengt auf dem Traeger.
        await Klick(s, s.Ui.KnopfMitte(Werkzeug.Stuetze));
        await Ziehen(s, (6.6, 3.2), (6.6, 6));
        Pruefe("Stütze steht auf dem Träger", s.Bauwerk.Bauteile.Any(b => b.Art == BauteilArt.Stuetze
            && b.Start == Punkt.AusMetern(6.5, 3) && b.Ende == Punkt.AusMetern(6.5, 6))
            && Tragpruefung.HaengendeBauteile(s.Bauwerk.Bauteile).Count == 0);

        // 9. Wand aus Mauerwerk: Werkzeug und Material ueber Knoepfe, rastet auf 1 m.
        await Klick(s, s.Ui.KnopfMitte(Werkzeug.Wand));
        await Klick(s, s.Ui.KnopfMitte("mauerwerk"));
        await Ziehen(s, (20.3, 0), (20.3, 3.4));
        Pruefe("Mauerwerkswand auf 1-m-Raster", s.Bauwerk.Bauteile.Any(b => b.Art == BauteilArt.Wand && b.MaterialId == "mauerwerk"
            && b.Start == Punkt.AusMetern(20, 0) && b.Ende == Punkt.AusMetern(20, 3)));

        // 10. Abriss-Werkzeug.
        await Klick(s, s.Ui.KnopfMitte(Werkzeug.Abriss));
        int vorher = s.Bauwerk.Anzahl;
        await Klick(s, s.ZuBildschirm(20, 1.5));
        Pruefe("Abriss-Werkzeug entfernt", s.Bauwerk.Anzahl == vorher - 1);

        // ---- Stufe 0.2: Statik ----
        // 11. Taste T schaltet die Statik-Ansicht ein; jedes stehende Teil hat ein Ergebnis.
        await Taste(s, Key.T);
        Pruefe("T schaltet Statik ein", s.StatikAn && s.Bauwerk.Statik.Berechnet
            && s.Bauwerk.Bauteile.All(b => s.Bauwerk.Statik.Fuer(b.Id) is not null));

        // 12. Testlast 5 t ueber den Knopf waehlen und auf den Traeger klicken: Auslastung steigt.
        double ohneLast = s.Bauwerk.Statik.Fuer(3)!.Auslastung;
        await Klick(s, s.Ui.LastKnopfMitte(5));
        await Klick(s, s.ZuBildschirm(5.05, 3.1));
        Pruefe("Testlast liegt auf dem Träger", s.Bauwerk.Testlasten.SingleOrDefault() is { Tonnen: 5 } last
            && last.Ort == Punkt.AusMetern(5, 3));
        Pruefe("Auslastung des Trägers steigt", s.Bauwerk.Statik.Fuer(3)!.Auslastung > ohneLast);

        // 13. Klick auf die Sandsaecke nimmt sie wieder weg.
        await Klick(s, s.ZuBildschirm(5, 3.4));
        Pruefe("Testlast weggenommen", !s.Bauwerk.Testlasten.Any());

        // 14. V zeigt die Verformung, Statik-Knopf schaltet die Ansicht wieder aus.
        await Taste(s, Key.V);
        Pruefe("V schaltet Verformung ein", s.VerformungAn);
        await Klick(s, s.Ui.StatikKnopfMitte);
        Pruefe("Statik-Knopf schaltet aus", !s.StatikAn);

        // 15. Beispielbau mit ueberlasteter Stuetze.
        s.BeispielLaden(5);
        Pruefe("Beispiel 6 zeigt Überlastung", s.StatikAn && s.Bauwerk.Statik.Teile.Values.Any(t => t.Auslastung > 1));

        GD.Print(_fehler == 0 ? "PRUEFUNG OK" : $"PRUEFUNG FEHLER: {_fehler}");
    }

    private static void Pruefe(string name, bool ok)
    {
        if (!ok) _fehler++;
        GD.Print((ok ? "  ok     " : "  FEHLER ") + name);
    }

    private static async Task Bild(Node s, int anzahl = 1)
    {
        for (int i = 0; i < anzahl; i++)
            await s.ToSignal(s.GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private static async Task Senden(Hauptszene s, InputEvent e)
    {
        s.GetViewport().PushInput(e);
        await Bild(s);
    }

    private static async Task Klick(Hauptszene s, Vector2 punkt)
    {
        await Senden(s, new InputEventMouseMotion { Position = punkt, GlobalPosition = punkt });
        await Senden(s, new InputEventMouseButton { Position = punkt, GlobalPosition = punkt, ButtonIndex = MouseButton.Left, Pressed = true, ButtonMask = MouseButtonMask.Left });
        await Senden(s, new InputEventMouseButton { Position = punkt, GlobalPosition = punkt, ButtonIndex = MouseButton.Left, Pressed = false });
    }

    private static async Task Ziehen(Hauptszene s, (double X, double Y) von, (double X, double Y) bis)
    {
        var a = s.ZuBildschirm(von.X, von.Y);
        var b = s.ZuBildschirm(bis.X, bis.Y);
        await Senden(s, new InputEventMouseMotion { Position = a, GlobalPosition = a });
        await Senden(s, new InputEventMouseButton { Position = a, GlobalPosition = a, ButtonIndex = MouseButton.Left, Pressed = true, ButtonMask = MouseButtonMask.Left });
        await Senden(s, new InputEventMouseMotion { Position = (a + b) / 2, GlobalPosition = (a + b) / 2, ButtonMask = MouseButtonMask.Left });
        await Senden(s, new InputEventMouseMotion { Position = b, GlobalPosition = b, ButtonMask = MouseButtonMask.Left });
        await Senden(s, new InputEventMouseButton { Position = b, GlobalPosition = b, ButtonIndex = MouseButton.Left, Pressed = false });
    }

    private static async Task Taste(Hauptszene s, Key taste, bool strg = false)
    {
        await Senden(s, new InputEventKey { Keycode = taste, Pressed = true, CtrlPressed = strg });
        await Senden(s, new InputEventKey { Keycode = taste, Pressed = false, CtrlPressed = strg });
    }
}
