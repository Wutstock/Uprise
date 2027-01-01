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
        Pruefe("Spiel startet in Pause", s.Zeit.Pausiert);
        s.NeueStartzahl = () => 99; // jedes Mal dasselbe Grundstück und Wetter
        Tastenbelegung.Speichert = false; // T-109: Normans eigene Tasten bleiben
        Leistenort.Speichert = false; // Normans Wahl „Bauleiste rechts/unten“ bleibt
        Tonanlage.Speichert = false; // Normans Lautstärke bleibt
        // Eigener Ordner, damit Normans Spielstände bleiben; jedes Mal leer (T-116).
        s.SpeicherOrdner = "user://saves_eingabeprobe";
        string probeOrdner = ProjectSettings.GlobalizePath(s.SpeicherOrdner);
        if (Directory.Exists(probeOrdner)) Directory.Delete(probeOrdner, true);
        await Bild(s, 3);
        s.TempoSetzen(0); // Uhr steht, damit gespeicherter und geladener Stand gleich sind

        // 1. Zwei Stuetzen aufziehen (Standardwerkzeug), Ende knapp neben 3 m -> rastet auf 3 m.
        await Ziehen(s, (4, 0), (4.1, 3.05));
        Pruefe("Stütze gesetzt", s.Bauwerk.Anzahl == 1 && s.Bauwerk.Finde(1) is { Art: BauteilArt.Stuetze } st
            && st.Start == Punkt.AusMetern(4, 0) && st.Ende == Punkt.AusMetern(4, 3));
        // Zweite Stuetze: Hilfslinie richtet den Kopf auf 3 m aus, obwohl die Maus bei 2,9 m ist.
        await Ziehen(s, (9, 0), (9, 2.9));
        Pruefe("zweite Stütze per Hilfslinie auf 3 m", s.Bauwerk.Finde(2) is { } st2 && st2.Ende == Punkt.AusMetern(9, 3));

        // 2. Traeger ueber Knopf waehlen; Maus nur ungefaehr an die Stuetzenkoepfe -> faengt genau.
        await WerkzeugKlick(s, Werkzeug.Traeger);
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
        await WerkzeugKlick(s, Werkzeug.Auswahl);
        await Klick(s, s.ZuBildschirm(4.05, 1.5));
        Pruefe("Linksklick wählt nichts aus (T-175)", s.AuswahlId is null);
        await Rechtsklick(s, s.ZuBildschirm(4.05, 1.5));
        if (!s.Ui.Kontextmenue.Visible) await Rechtsklick(s, s.ZuBildschirm(4.05, 1.5)); // erst schließt er die offene Baugruppe
        await Klick(s, s.Ui.Kontextmenue.EintragMitte("Info"));
        Pruefe("Stütze per Rechtsklick → Info ausgewählt (T-175)", s.AuswahlId == 1);
        await Taste(s, Key.Delete);
        Pruefe("tragende Stütze: Rückfrage (Träger stürzt mit ein)", s.Ui.RueckfrageOffen);
        s.Ui.RueckfrageBeantworten(false);
        await Bild(s, 2);
        Pruefe("Abbrechen: Stütze bleibt stehen", s.Bauwerk.Finde(1) is not null && !s.Ui.RueckfrageOffen);
        // Das Infofenster der Stütze schließen: mit der Pixelschrift (OF-093) ist es breiter und läge über dem Träger.
        await Taste(s, Key.Escape);
        if (s.Ui.Pausemenue.Visible) await Taste(s, Key.Escape);
        await Rechtsklick(s, s.ZuBildschirm(6.5, 3.05));
        if (!s.Ui.Kontextmenue.Visible) await Rechtsklick(s, s.ZuBildschirm(6.5, 3.05));
        await Klick(s, s.Ui.Kontextmenue.EintragMitte("Info"));
        await Taste(s, Key.Delete);
        Pruefe("Träger mit Entf abgerissen", s.Bauwerk.Finde(3) is null);

        // 7. Laden stellt den gespeicherten Stand her.
        string sandkastenDatei = Path.Combine(s.SpielOrdner, "Sandkasten.json"); // je Spiel ein Ordner (T-131)
        string gespeichert = File.ReadAllText(sandkastenDatei);
        s.PausemenueOeffnen();
        await Bild(s, 2);
        await Klick(s, Menue.Mitte(s.Ui.Pausemenue.Laden));
        Pruefe("Laden … zeigt die Spielstände mit Namen (T-116)", s.Ui.Speicherfenster.Visible && !s.Ui.Pausemenue.Visible
            && s.Ui.Speicherfenster.Eintraege.Count == 1 && s.Ui.Speicherfenster.Eintraege[0].Text.StartsWith("Sandkasten"));
        if (s.Ui.Speicherfenster.Eintraege.Count > 0) await Klick(s, Menue.Mitte(s.Ui.Speicherfenster.Eintraege[0]));
        Pruefe("Laden ergibt gespeicherten Bau, Menüs zu", Spielstand.Speichern(s.Welt) == gespeichert && s.Bauwerk.Anzahl == 3
            && !s.Ui.Speicherfenster.Visible && !s.Ui.Pausemenue.Visible);
        s.TempoSetzen(0);
        await Taste(s, Key.F9);
        Pruefe("F9 speichert schnell (T-117, vorher F5)", File.Exists(Path.Combine(s.SpielOrdner, "schnellspeicher.json")));
        // T-129: gleicher Name -> erst Rückfrage, dann überschrieben.
        var sandVorher = File.GetLastWriteTimeUtc(sandkastenDatei);
        s.PausemenueOeffnen();
        await Bild(s, 2);
        await Klick(s, Menue.Mitte(s.Ui.Pausemenue.Speichern));
        await Klick(s, Menue.Mitte(s.Ui.Speicherfenster.SpeichernKnopf));
        bool frage = s.Ui.Speicherfenster.RueckfrageOffen && File.GetLastWriteTimeUtc(sandkastenDatei) == sandVorher;
        await Klick(s, Menue.Mitte(s.Ui.Speicherfenster.UeberschreibenKnopf));
        Pruefe("Gleicher Name: erst Rückfrage, dann überschrieben (T-129)", frage && !s.Ui.Speicherfenster.Visible
            && File.GetLastWriteTimeUtc(sandkastenDatei) > sandVorher);
        if (s.Ui.Pausemenue.Visible) await Taste(s, Key.Escape);
        s.TempoSetzen(0);

        // 8. Stuetze auf dem Traeger: Start faengt auf dem Traeger.
        await WerkzeugKlick(s, Werkzeug.Stuetze);
        await Ziehen(s, (6.6, 3.2), (6.6, 6));
        Pruefe("Stütze steht auf dem Träger", s.Bauwerk.Bauteile.Any(b => b.Art == BauteilArt.Stuetze
            && b.Start == Punkt.AusMetern(6.5, 3) && b.Ende == Punkt.AusMetern(6.5, 6))
            && Tragpruefung.HaengendeBauteile(s.Bauwerk.Bauteile).Count == 0);

        // 9. Wand aus Mauerwerk: Werkzeug und Material ueber Knoepfe, rastet auf 1 m.
        await WerkzeugKlick(s, Werkzeug.Wand);
        await Klick(s, s.Ui.KnopfMitte("mauerwerk"));
        await Ziehen(s, (20.3, 0), (20.3, 3.4));
        Pruefe("Mauerwerkswand auf 1-m-Raster", s.Bauwerk.Bauteile.Any(b => b.Art == BauteilArt.Wand && b.MaterialId == "mauerwerk"
            && b.Start == Punkt.AusMetern(20, 0) && b.Ende == Punkt.AusMetern(20, 3)));

        // 10. Abriss-Werkzeug.
        await WerkzeugKlick(s, Werkzeug.Abriss);
        int vorher = s.Bauwerk.Anzahl;
        await Klick(s, s.ZuBildschirm(20, 1.5));
        Pruefe("Abriss-Werkzeug entfernt", s.Bauwerk.Anzahl == vorher - 1);

        // ---- Stufe 0.2: Statik ----
        // 11. Taste T schaltet die Statik-Ansicht ein; jedes stehende Teil hat ein Ergebnis.
        await Taste(s, Key.Q);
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
        Pruefe("Knopf „Ansicht ▾“ öffnet die Liste Normal/Statik", s.Ui.Kontextmenue.Visible
            && s.Ui.Kontextmenue.Texte.SequenceEqual(new[] { "Normal", "Statik ✓", "Versorgung" }));
        await Klick(s, s.Ui.Kontextmenue.EintragMitte("Normal"));
        Pruefe("„Normal“ schaltet die Statik aus", !s.StatikAn && !s.Ui.Kontextmenue.Visible);
        await Senden(s, new InputEventKey { Keycode = Key.Q, Pressed = true });
        for (int i = 0; i < 600 && !s.Ui.Kontextmenue.Visible; i++) await Bild(s);
        await Senden(s, new InputEventKey { Keycode = Key.Q, Pressed = false });
        Pruefe("T gedrückt halten öffnet die Ansichten-Liste, Loslassen schaltet nichts um", s.Ui.Kontextmenue.Visible && !s.StatikAn);
        await Taste(s, Key.Escape);

        // 15. Beispielbau mit ueberlasteter Stuetze.
        s.BeispielLaden(5);
        Pruefe("Beispiel 6 zeigt Überlastung", s.StatikAn && s.Bauwerk.Statik.Teile.Values.Any(t => t.Auslastung > 1));

        // ---- Stufe 0.3: Zeit, Fundament, Bohrung, Abriss mit Rueckfrage, Einsturz ----
        // 16. Taste ^ pausiert (T-108), 3 = 4×, Knopf 1× stellt zurueck (Start in Pause: Norman 09.12.2026).
        s.TempoSetzen(1);
        await TastePlatz(s, Key.Quoteleft);
        Pruefe("Taste ^ pausiert", s.Zeit.Pausiert);
        string uhr = s.Zeit.Uhrzeit;
        await Bild(s, 3);
        Pruefe("in der Pause steht die Uhr", s.Zeit.Uhrzeit == uhr);
        await Taste(s, Key.Key3);
        Pruefe("Taste 3 = 4×", s.Zeit.Tempo == 4);
        await Klick(s, s.Ui.TempoKnopfMitte(1));
        Pruefe("Knopf 1×", s.Zeit.Tempo == 1);
        await TastePlatz(s, Key.Quoteleft);
        Pruefe("Taste ^ pausiert wieder", s.Zeit.Pausiert);
        await Bild(s, 2);

        // 17. Leerer Bau: Fundament 2 m tief, Material springt auf Mauerwerk.
        s.BeispielLaden(14); // „23 · Halb Fels, halb Moor“: Boden mit zwei Arten
        await Klick(s, s.Ui.Leiste.GruppeMitte(Baugruppe.Tragwerk));
        await Klick(s, s.Ui.TiefeKnopfMitte(2));
        Pruefe("Tiefe-Knopf wählt Fundament", s.Ui.MaterialGesperrt("holz") && !s.Ui.MaterialGesperrt("mauerwerk"));
        await Ziehen(s, (50, 0.2), (53, -0.1));
        Pruefe("Fundament 2 m tief auf der Bodenlinie", s.Bauwerk.Bauteile.Any(b => b.IstFundament && b.TiefeMeter == 2
            && b.Start == Punkt.AusMetern(50, 0) && b.Ende == Punkt.AusMetern(53, 0) && b.MaterialId != "holz"));

        // 18. Probebohrung deckt einen Meter auf.
        await WerkzeugKlick(s, Werkzeug.Bohrung);
        await Klick(s, s.ZuBildschirm(51.5, -1));
        Pruefe("Probebohrung bei 51 m", s.Bauwerk.Boden.IstGebohrt(51) && !s.Bauwerk.Boden.IstGebohrt(55));

        // 19. Abriss einer Stuetze unter einem Traeger: Rueckfrage, Nein, Ja, Strg+Z.
        await WerkzeugKlick(s, Werkzeug.Stuetze);
        await Klick(s, s.Ui.KnopfMitte("holz"));
        await Ziehen(s, (60, 0), (60, 3));
        await Ziehen(s, (64, 0), (64, 3));
        await WerkzeugKlick(s, Werkzeug.Traeger);
        await Ziehen(s, (60, 3), (64, 3));
        int teile = s.Bauwerk.Anzahl;
        await WerkzeugKlick(s, Werkzeug.Abriss);
        await Klick(s, s.ZuBildschirm(60, 1.5));
        Pruefe("Rückfrage vor Abriss mit Einsturz", s.Ui.RueckfrageOffen && s.Bauwerk.Anzahl == teile);
        s.Ui.RueckfrageBeantworten(false);
        await Bild(s, 2);
        Pruefe("Abbrechen lässt alles stehen", s.Bauwerk.Anzahl == teile);
        await Klick(s, s.ZuBildschirm(60, 1.5));
        s.Ui.RueckfrageBeantworten(true);
        await Bild(s, 2);
        Pruefe("Abriss nimmt den Träger mit", s.Bauwerk.Anzahl == teile - 2);
        Pruefe("Trümmer liegen, Meldung „Krach“", s.Bauwerk.Grundstueck.Truemmer.Any() && s.Ui.WarnungText.Contains("Krach"));
        await Taste(s, Key.Z, strg: true);
        Pruefe("Strg+Z holt beides zurück, Trümmer weg", s.Bauwerk.Anzahl == teile && !s.Bauwerk.Grundstueck.Truemmer.Any());
        await Taste(s, Key.Y, strg: true);
        await Klick(s, s.ZuBildschirm(62, 0.2));
        Pruefe("Abriss-Werkzeug räumt Trümmer", !s.Bauwerk.Grundstueck.Truemmer.Any());

        // ---- Stufe 0.5, Teil B: Leitungen bauen ----
        // 19b. Gruppe „Versorgung“: Kabel in die Decke, Rohr in die Wand, dickes Kabel nicht in die normale Wand, Installationswand.
        s.Kamera.Zentriere(Mass.ZuPixel(43, 2));
        await Bild(s, 2);
        await WerkzeugKlick(s, Werkzeug.Wand);
        await Ziehen(s, (40.2, 0), (40.2, 3));
        await Ziehen(s, (46.2, 0), (46.2, 3));
        await WerkzeugKlick(s, Werkzeug.Decke);
        await Ziehen(s, (40, 3), (46, 3));
        await WerkzeugKlick(s, Werkzeug.Stromkabel);
        Pruefe("Gruppe Versorgung mit Stromkabel, Wasserrohr, Installationswand, Zwischendecke",
            s.Ui.Leiste.Gruppe == Baugruppe.Versorgung && s.Ui.Leiste.WerkzeugSichtbar(Werkzeug.Wasserrohr)
            && s.Ui.Leiste.WerkzeugSichtbar(Werkzeug.Installationswand) && s.Ui.Leiste.WerkzeugSichtbar(Werkzeug.Zwischendecke)
            && s.Ui.Leiste.WerkzeugSichtbar(Werkzeug.Holzofen));
        Pruefe("Gruppe Versorgung schaltet die Versorgungsansicht ein (Teil E)", s.VersorgungAn);
        await Ziehen(s, (40.6, 3.1), (45.4, 3.2));
        Pruefe("Stromkabel in der Decke, rastet auf 1 m", s.Welt.Leitungen.Alle.Any(l => l.Medium == Uprise.Core.Versorgung.Medium.Strom
            && l.Start == Punkt.AusMetern(41, 3) && l.Ende == Punkt.AusMetern(45, 3) && l.Fertig));
        await WerkzeugKlick(s, Werkzeug.Wasserrohr);
        await Ziehen(s, (40.1, 0.2), (40.1, 2.9));
        Pruefe("Wasserrohr senkrecht in der Wand", s.Welt.Leitungen.Alle.Any(l => l.Medium == Uprise.Core.Versorgung.Medium.Wasser && l.IstSenkrecht));
        await WerkzeugKlick(s, Werkzeug.Stromkabel);
        int leitungen = s.Welt.Leitungen.Alle.Count;
        await Ziehen(s, (46.1, 0.2), (46.1, 2.9));
        await WerkzeugKlick(s, Werkzeug.Stromkabel);
        await Ziehen(s, (46.1, 0.2), (46.1, 2.9));
        Pruefe("Normale Wand fasst nur eine Leitung (zweite abgelehnt)", s.Welt.Leitungen.Alle.Count == leitungen + 1);
        await WerkzeugKlick(s, Werkzeug.Installationswand);
        await Ziehen(s, (43.2, 0), (43.2, 3));
        Pruefe("Installationswand gebaut", s.Bauwerk.Bauteile.Any(b => b.Art == BauteilArt.Installationswand && b.Start == Punkt.AusMetern(43, 0)));
        // T-221: „Aufwerten“ in der Gruppe Versorgung wirkt auf Kabel und Rohre.
        await WerkzeugKlick(s, Werkzeug.Stromkabel);
        await Klick(s, s.Ui.Leiste.KnopfMitte(Werkzeug.Aufwerten));
        Pruefe("„Aufwerten“ steht auch unter Versorgung, die Ansicht und ihre Legende bleiben an", s.Ui.Leiste.Gruppe == Baugruppe.Versorgung && s.VersorgungAn && s.Ui.Versorgungslegende.Visible);
        await Klick(s, s.ZuBildschirm(42, 3.1));
        Pruefe("Klick auf das Kabel bietet die stärkeren Sorten an", s.Ui.Kontextmenue.Visible && s.Ui.Kontextmenue.Titel.StartsWith("Kupferkabel")
            && s.Ui.Kontextmenue.Texte.Any(t => t.StartsWith("Aufwerten: Kupferkabel dick")));
        await Klick(s, s.Ui.Kontextmenue.EintragMitte("Aufwerten: Kupferkabel dick"));
        Pruefe("Das Kabel ist danach dick", s.Welt.Leitungen.Alle.Any(l => l.MaterialId == "kupfer_dick"));
        // 19c. Teil E: Rechtsklick schliesst erst die Gruppe (Ansicht zurueck auf Normal); die Decke mit Kabel bietet die
        // Versorgungsansicht an; dort hat das Kabel ein eigenes Kontextmenue mit Info und Entfernen.
        await Rechtsklick(s, s.ZuBildschirm(42, 3.1));
        Pruefe("Gruppe zu: Versorgungsansicht wieder aus", s.Ui.Leiste.Gruppe is null && !s.VersorgungAn);
        await Rechtsklick(s, s.ZuBildschirm(42, 3.1));
        Pruefe("Decke mit Kabel: Eintrag „Versorgungsansicht“", s.Ui.Kontextmenue.Visible && s.Ui.Kontextmenue.Texte.Any(t => t.StartsWith("Versorgungsansicht")));
        await Klick(s, s.Ui.Kontextmenue.EintragMitte("Versorgungsansicht"));
        Pruefe("… schaltet die Versorgungsansicht ein", s.VersorgungAn);
        await Rechtsklick(s, s.ZuBildschirm(42, 3.1));
        Pruefe("Kabel in der Versorgungsansicht: Info und Entfernen…", s.Ui.Kontextmenue.Visible
            && s.Ui.Kontextmenue.Titel.StartsWith("Kupferkabel") && s.Ui.Kontextmenue.Texte.Contains("Entfernen…"));
        await Klick(s, s.Ui.Kontextmenue.EintragMitte("Info"));
        Pruefe("Kabel-Info zeigt die Last", s.Ui.Info.Visible && s.Ui.Info.Text.Contains("Last"));
        s.Kamera.Zentriere(Mass.ZuPixel(3, 2));
        await Bild(s, 2);
        await Rechtsklick(s, s.ZuBildschirm(0, 3));
        Pruefe("Hausanschluss: Info und Vergrößern", s.Ui.Kontextmenue.Visible && s.Ui.Kontextmenue.Titel == "Hausanschluss"
            && s.Ui.Kontextmenue.Texte.Any(t => t.StartsWith("Strom vergrößern")));
        s.Ui.Kontextmenue.Schliessen();
        await Taste(s, Key.Q);
        Pruefe("T antippen: zurück zu Normal", !s.VersorgungAn);
        await WerkzeugKlick(s, Werkzeug.Abriss);
        var wand = s.Bauwerk.Bauteile.First(b => b.Art == BauteilArt.Wand && b.Start == Punkt.AusMetern(40, 0));
        await Klick(s, s.ZuBildschirm(40, 1.5));
        Pruefe("Abriss fragt nach den Leitungen in der Wand", s.Ui.RueckfrageOffen);
        s.Ui.RueckfrageBeantworten(true);
        await Bild(s, 2);
        Pruefe("Rohr mit der Wand abgerissen", s.Bauwerk.Finde(wand.Id) is null
            && !s.Welt.Leitungen.Alle.Any(l => l.Medium == Uprise.Core.Versorgung.Medium.Wasser));

        // 20. Ueberlastete Stuetze (Beispiel 6) knarzt und bricht nach etwa 11 Spielstunden (R15-1: Haltezeit x4).
        s.BeispielLaden(5);
        s.TempoSetzen(4);
        await Bild(s, 3);
        Pruefe("Überlastete Stütze knarzt", s.Zeit.Gewarnt.Count > 0);
        Pruefe("Überlastete Stütze blinkt rot mit Restzeit am Teil (T-37)", s.WarntGerade);
        s.ZeitVorspulen(12);
        await Bild(s, 2);
        Pruefe("nach 12 Stunden eingestürzt, Meldung und Bremse", s.Ui.WarnungText.Contains("Krach") && s.Zeit.Tempo == 1
            && s.Bauwerk.Grundstueck.Truemmer.Any());

        // 21. Leertaste springt zur letzten Meldung (Einsturz der Stuetze aus Beispiel 6).
        var ziel = s.Bauwerk.Grundstueck.Truemmer.First();
        s.Kamera.Zentriere(Mass.ZuPixel(ziel.XBisM + 40, 20));
        await Taste(s, Key.Space);
        var mitte = Mass.ZuMeter(s.Kamera.Position);
        Pruefe("Leertaste zentriert auf die Meldung", mitte.X >= ziel.XVonM - 1.5 && mitte.X <= ziel.XBisM + 1.5 && Math.Abs(mitte.Y) < 6);
        Pruefe("und lässt die Stelle kurz blinken (T-09)", s.HebtHervor);
        Pruefe("Sprung zum Einsturz pausiert das Spiel (T-132)", s.Zeit.Pausiert);

        await MenueUndMotel(s);

        GD.Print(_fehler == 0 ? "PRUEFUNG OK" : $"PRUEFUNG FEHLER: {_fehler}");
    }

    /// <summary>Stufe 0.4, Teil B: Pause-Menü mit Esc, Hauptmenü, neues Motelspiel, Speichern und Laden, zurück in den Sandkasten.</summary>
    private static async Task MenueUndMotel(Hauptszene s)
    {
        // 22. Esc ohne Auswahl und ohne Aufziehen oeffnet das Pause-Menue; die Zeit steht, Esc schliesst wieder.
        s.Auswaehlen(null);
        s.TempoSetzen(2);
        await Bild(s);
        Pruefe("Nur ein Tempo-Knopf leuchtet, auch wenn das Spiel das Tempo setzt (T-34)", s.Ui.GedrueckteTempoKnoepfe == 1);
        // Zweiter Spieltest (T-35): Bei offener Baugruppe schliesst Esc zuerst die Gruppe.
        if (s.Ui.Leiste.Gruppe is null) await Klick(s, s.Ui.Leiste.GruppeMitte(Baugruppe.Tragwerk));
        bool warOffen = s.Ui.Leiste.Gruppe is not null;
        await Taste(s, Key.Escape);
        Pruefe("Esc schließt zuerst die offene Baugruppe, kein Pause-Menü (T-35)", warOffen && s.Ui.Leiste.Gruppe is null && !s.Ui.Pausemenue.Visible);
        await Taste(s, Key.Escape);
        Pruefe("Esc öffnet das Pause-Menü und hält die Zeit an", s.Ui.Pausemenue.Visible && s.Zeit.Pausiert);
        // T-65 (Norman 10.12.2026): „Optionen“ mit Reitern; Schriftgröße als Schieberegler in 5-%-Schritten (T-39).
        int grundSchrift = ThemeDB.FallbackFontSize;
        await Klick(s, Menue.Mitte(s.Ui.Pausemenue.Optionen));
        var opt = s.Ui.Optionen;
        Pruefe("„Optionen“ öffnet das Fenster mit 5 Reitern (T-65, Tasten T-109)", opt.Visible && opt.Reiter.GetTabCount() == 5 && opt.Reiter.CurrentTab == 0);
        var bahn = opt.Schrift.GetGlobalRect();
        await Klick(s, new Vector2(bahn.Position.X + bahn.Size.X * 0.8f, bahn.GetCenter().Y));
        Pruefe("Klick rechts auf den Regler macht nur die Schrift größer, in 5-%-Schritten (T-39, T-65)",
            opt.Schrift.Value > 100 && (int)opt.Schrift.Value % 5 == 0 && opt.Wert(opt.Schrift) == $"{(int)opt.Schrift.Value} %"
            && ThemeDB.FallbackFontSize > grundSchrift);
        opt.Schrift.Value = 100;
        Pruefe("zurück auf 100 %", ThemeDB.FallbackFontSize == grundSchrift);
        // T-109: Taste für „Pause“ (erste Zeile) auf T legen, dann alles zurücksetzen.
        opt.Reiter.CurrentTab = 3;
        await Bild(s, 2);
        await Klick(s, Menue.Mitte(opt.TastenKnopf(Tastenbelegung.Pause)));
        Pruefe("Klick auf die Taste wartet auf die neue (T-109)", opt.WartetAufTaste);
        await Taste(s, Key.T);
        Pruefe("Pause liegt jetzt auf T", Tastenbelegung.Name(Tastenbelegung.Pause) == "T" && !opt.WartetAufTaste && opt.Visible);
        await Klick(s, Menue.Mitte(opt.TastenStandard));
        Pruefe("„Alle zurücksetzen“: wieder ^", Tastenbelegung.Name(Tastenbelegung.Pause) == "^");
        opt.Reiter.CurrentTab = 0;
        await Taste(s, Key.Escape);
        Pruefe("Esc schließt erst die Optionen, das Pause-Menü bleibt", !opt.Visible && s.Ui.Pausemenue.Visible);
        await Taste(s, Key.Key3);
        Pruefe("Tempotasten wirken nicht, solange das Menü offen ist", s.Zeit.Pausiert);
        await Taste(s, Key.Escape);
        Pruefe("Esc schließt das Pause-Menü, das Tempo kommt zurück", !s.Ui.Pausemenue.Visible && s.Zeit.Tempo == 2);

        // 23. Ueber das Pause-Menue ins Hauptmenue, dort ein neues Spiel.
        await Taste(s, Key.Escape);
        await Klick(s, Menue.Mitte(s.Ui.Pausemenue.Hauptmenue));
        Pruefe("Pause-Menü führt ins Hauptmenü", s.Ui.Hauptmenue.Visible && !s.Ui.Pausemenue.Visible);
        Pruefe("Hauptmenü zeigt die Versionsnummer", s.Ui.Hauptmenue.Version.IsVisibleInTree() && s.Ui.Hauptmenue.Version.Text.Contains(Uprise.Core.Spielversion.Aktuell().Nummer));
        await Klick(s, Menue.Mitte(s.Ui.Hauptmenue.NeuesSpiel));
        Pruefe("„Neues Spiel …“ öffnet erst die Einstellungen (T-128)", s.Ui.NeuesSpiel.Visible && !s.Ui.Hauptmenue.Visible);
        Pruefe("Neues Spiel schlägt einen Namen fürs Haus vor (T-40)", s.Ui.NeuesSpiel.NamensFeld.Text.Length > 3);
        var kameraVorNamen = s.Kamera.Position;
        Input.ActionPress(Tastenbelegung.KameraRechts); // T-126: Tippen im Namensfeld bewegt die Karte nicht
        await Bild(s, 6);
        Input.ActionRelease(Tastenbelegung.KameraRechts);
        Pruefe("Tippen im Namen bewegt die Karte nicht (T-126)", s.Kamera.Position == kameraVorNamen);
        s.Ui.NeuesSpiel.NamensFeld.Text = "Pension Probe";
        await Klick(s, Menue.Mitte(s.Ui.NeuesSpiel.Starten));
        Pruefe("Der Name steht oben links (T-40)", s.Welt.Hotelname == "Pension Probe" && s.Ui.KopfTitel == "Pension Probe");
        // T-45: Warnsymbol oben, Liste, Rechtsklick blendet einen Tag aus, Esc schliesst.
        await Bild(s);
        s.Warnungen.Auffrischen();
        int warnVorher = s.Welt.Warnungen.Aktuell(Uprise.Core.Hilfe.Problemliste.Alle(s.Welt), s.Bauwerk.Spielminuten).Count;
        Pruefe("Warnsymbol oben zeigt die Zahl der dringenden Probleme (T-45)", warnVorher > 0 && s.Ui.WarnKnopfText == $"{warnVorher}");
        await Klick(s, s.Ui.WarnKnopfMitte);
        Pruefe("Klick öffnet die Liste mit den Problemen", s.Ui.Warnungen.Visible && s.Ui.Warnungen.Texte.Count == warnVorher);
        await Rechtsklick(s, s.Ui.Warnungen.EintragMitte(0));
        await Bild(s);
        Pruefe("Rechtsklick blendet den Eintrag einen Spieltag aus", s.Ui.Warnungen.Texte.Count == warnVorher - 1
            && s.Ui.WarnKnopfText == $"{warnVorher - 1}" && !s.Ui.Kontextmenue.Visible);
        if (warnVorher > 1)
        {
            await Taste(s, Key.Escape);
            Pruefe("Esc schließt die Liste, nicht das Pause-Menü", !s.Ui.Warnungen.Visible && !s.Ui.Pausemenue.Visible);
        }
        else Pruefe("Steht nichts mehr an, gehen Liste und ⚠ von selbst zu (T-83)", !s.Ui.Warnungen.Visible && s.Ui.WarnKnopfText == "0");
        s.Welt.Warnungen.Leeren();
        // T-44: Klapp-Übersicht rechts, zum Start zugeklappt; Klick klappt „Personal“ auf.
        // Norman 22.12.2026: Statt der Lasche (T-66) steht rechts eine Symbolleiste; das Icon „Personal“ klappt genau diese Rubrik aus.
        s.Ui.Seite.Auffrischen();
        s.Ui.Seitenleiste.Auffrischen();
        await Bild(s);
        Pruefe("Übersicht ist versteckt, rechts stehen die Rubrik-Icons und darunter das Baumenü", !s.Ui.Seite.Visible && s.Ui.Seitenleiste.RubrikSichtbar(2)
            && s.Ui.Leiste.GruppeSichtbar(Baugruppe.Raeume));
        await Klick(s, s.Ui.Seitenleiste.RubrikMitte(2));
        await Bild(s);
        s.Ui.Seite.Auffrischen();
        Pruefe("Icon „Personal“ klappt die Übersicht mit „Personal“ auf, eine Zeile je Person", s.Ui.Seite.Visible && s.Ui.Seite.Offen(2) && !s.Ui.Seite.Offen(0)
            && s.Ui.Seite.KopfText(2).Contains($"({s.Welt.Personal.Team.Count})") && s.Ui.Seite.Zeilen(2) == s.Welt.Personal.Team.Count);
        await Klick(s, s.Ui.Seitenleiste.RubrikMitte(2));
        await Bild(s);
        Pruefe("zweiter Klick aufs Icon klappt die Übersicht wieder zu", !s.Ui.Seite.Visible);
        Pruefe("Neues Spiel: Motel auf 30 m mit Startmotel, in Pause, Frühling", !s.Ui.Hauptmenue.Visible
            && s.Welt.Art == Uprise.Core.Welt.Spielart.Motel && s.Bauwerk.Grundstueck.BreiteMeter == 30
            && s.Bauwerk.Anzahl == 7 && s.Zeit.Pausiert && s.Welt.Uhrzeit.StartsWith("Frühling · Tag 1/7"));
        Pruefe("Motel startet ohne offene Baugruppe: Auswahl, kein Raster (Baumodus)", s.Ui.Leiste.Gruppe is null && !s.RasterAn);
        Pruefe("Statusleiste zeigt 3.000 € und die Hochrechnung für heute (T-95)", s.Ui.GeldText.StartsWith("3.000 €") && s.Ui.GeldText.Contains("≈"));
        // Norman 22.12.2026: Ton-Grundpaket. Knöpfe klicken, Umgebung läuft im Motel, Regler 0 % = stumm.
        s.Tonanlage.Gespielt.Clear();
        await Klick(s, s.Ui.Seitenleiste.RubrikMitte(0));
        await Klick(s, s.Ui.Seitenleiste.RubrikMitte(0));
        await Bild(s, 40);
        Pruefe("Ton: Knopf klickt, Wind läuft leise", s.Tonanlage.Gespielt.Contains("klick") && s.Tonanlage.Pegel("wind") > 0);
        // Musikwechsel und Überblenden laufen nach echter Zeit, nicht nach Bildern: darauf warten statt eine feste Bildzahl.
        string stueck = new Uprise.Core.Ton.Musikwahl(Uprise.Core.Ton.Tonregeln.Standard().Musik!).Stueck(s.Welt.Kalender.Stunde);
        var musikUhr = System.Diagnostics.Stopwatch.StartNew();
        while (s.Tonanlage.LaufendesStueck != stueck && musikUhr.Elapsed.TotalSeconds < 30) await Bild(s);
        Pruefe("Musik: Stück passend zur Stunde läuft (R37)", s.Tonanlage.LaufendesStueck == stueck);
        int gesamtVorher = s.Tonanlage.Prozent(Tonanlage.Gesamt);
        s.Ui.Optionen.Ton[Tonanlage.Gesamt].Value = 0;
        Pruefe("Ton: Regler „Gesamt“ auf 0 % schaltet stumm", AudioServer.IsBusMute(AudioServer.GetBusIndex(Tonanlage.Gesamt)) && s.Ui.Optionen.Ton.Count == 4); // Gesamt, Effekte, Umgebung, Musik (R37)
        s.Ui.Optionen.Ton[Tonanlage.Gesamt].Value = gesamtVorher;
        // Norman 22.12.2026: F-Tasten für die Menüs; Baumenü klappt rechts neben den Icons auf; Leiste wahlweise unten.
        await Taste(s, Key.F2);
        await Bild(s, 3);
        var klappe = s.Ui.Leiste.Klappe.GetGlobalRect();
        Pruefe("F2 öffnet das Baumenü, die Einträge klappen links neben den Icons auf", s.Ui.Leiste.Gruppe is not null && s.Ui.Leiste.Klappe.Visible
            && klappe.End.X <= s.Ui.Seitenleiste.GetGlobalRect().Position.X + 1 && klappe.HasPoint(s.Ui.Leiste.RaumartMitte(Uprise.Core.Welt.Raumkatalog.Gaestezimmer)));
        await Taste(s, Key.F5);
        await Bild(s, 3);
        Pruefe("F5 klappt die Übersicht auf und das Baumenü am selben Platz zu", s.Ui.Seite.Visible && s.Ui.Seite.Offen(0) && s.Ui.Leiste.Gruppe is null && !s.Ui.Leiste.Klappe.Visible);
        await Taste(s, Key.F5);
        await Taste(s, Key.F1);
        Pruefe("F5 wieder zu, F1 öffnet die Firma (Verwaltung)", !s.Ui.Seite.Visible && s.Ui.Verwaltung.Visible);
        await Taste(s, Key.F6);
        Pruefe("F6 springt zum Inventar", s.Ui.Verwaltung.Visible && s.Ui.Verwaltung.Reiter == Verwaltung.InventarReiter);
        await Taste(s, Key.F6);
        Pruefe("F6 noch einmal schließt es", !s.Ui.Verwaltung.Visible);
        s.Ui.LeisteSetzen(false);
        await Taste(s, Key.F2);
        await Bild(s, 3);
        Pruefe("Leiste unten: Icons und Einträge in der Hauptleiste, keine Klappe rechts", s.Ui.Leiste.BauenSichtbar && !s.Ui.Leiste.Klappe.Visible
            && s.Ui.Leiste.GruppeMitte(Baugruppe.Raeume).Y > s.Ui.Leiste.GetGlobalRect().Position.Y);
        Pruefe("Leiste unten: auch Karte, Verwaltung, Forschung stehen wieder unten rechts (T-216)", s.Ui.Leiste.KarteMitte.Y > s.Ui.Leiste.GetGlobalRect().Position.Y);
        await Taste(s, Key.F2);
        s.Ui.LeisteSetzen(true);
        await Bild(s, 3);
        Pruefe("Leiste wieder rechts, Baumenü zu", s.Ui.Leiste.Gruppe is null && s.Ui.Leiste.GruppeMitte(Baugruppe.Raeume).X > s.Ui.Seitenleiste.GetGlobalRect().Position.X);
        s.Tipps.SetzeAn(true);
        s.Tipps.Jetzt();
        await Bild(s, 2);
        Pruefe("Tipp-Kärtchen vom Hausmeister erscheint beim neuen Spiel", s.Ui.Tipp.Visible && s.Ui.Tipp.Text.Contains("Erwin"));
        await Klick(s, s.Ui.Tipp.VerstandenMitte);
        Pruefe("„Verstanden“ schließt es", !s.Ui.Tipp.Visible);
        s.Tipps.Vergessen();
        s.Tipps.Jetzt();
        await Bild(s, 2);
        await Klick(s, s.Ui.Tipp.AusMitte);
        Pruefe("„Tipps aus“ schaltet sie ab, die Optionen zeigen es", !s.Ui.Tipp.Visible && !s.Tipps.An
            && !s.Ui.Optionen.Tipps.ButtonPressed);
        Pruefe("Testlast gibt es im Motel nicht (nur im Sandkasten)", !s.Ui.TestlastSichtbar);
        Pruefe("Hauptleiste im Motel: Gruppen Räume, Tragwerk, Wege, Werkzeuge", s.Ui.Leiste.GruppeSichtbar(Baugruppe.Raeume) && s.Ui.Leiste.GruppeSichtbar(Baugruppe.Wege));
        Pruefe("Statusleiste zeigt 2 Sterne und 1 vermietbares Zimmer", s.Ui.GaesteText.StartsWith("★★☆☆☆") && s.Ui.GaesteText.EndsWith("/1 belegt"));

        // 24. Hinter 30 m wird nicht gebaut; die Zeit laeuft ueber Mitternacht in Tag 2.
        await WerkzeugKlick(s, Werkzeug.Stuetze);
        s.Kamera.Zentriere(Mass.ZuPixel(25, 3));
        await Bild(s);
        await Ziehen(s, (29, 0), (29, 3));
        await Ziehen(s, (31, 0), (31, 3));
        Pruefe("im Motel geht die Stütze an die Baufirma, hinter 30 m wird nicht gebaut",
            s.Bauwerk.Anzahl == 7 && s.Welt.Baufirma.Auftraege.Count == 1 && s.Ui.Baustellen.Visible);
        Pruefe("die Stütze ist beim Beauftragen bezahlt", s.Welt.Kasse.Kontostand == 3000 - s.Welt.Baufirma.Auftraege[0].PreisEuro);
        s.ZeitVorspulen(20);
        Pruefe("Kalender zählt in Tag 2, die Stütze steht", s.Welt.Uhrzeit.StartsWith("Frühling · Tag 2/7")
            && s.Bauwerk.Anzahl == 8 && !s.Ui.Baustellen.Visible);
        Pruefe("um Mitternacht sind die laufenden Kosten gebucht", s.Ui.GeldText.Contains("▼")
            && s.Welt.Kasse.Tagesbilanz(1) < -40); // Tag 1 ab 8 Uhr: 4/6 der Kosten, Gast zahlt anteilig

        // 24a. Raum oben auf der Motel-Decke (Baumodus, Norman 09.12.2026): erst Raumart unten waehlen, dann Rahmen ziehen.
        await RaumartKlick(s, "imbiss");
        Pruefe("Gruppe „Räume“: ein Eintrag „Gästezimmer“ statt drei Zimmerstufen, ohne Treppe (T-38); nur die Gruppe Betrieb aufgeklappt (T-161)",
            s.Ui.Leiste.Gruppe == Baugruppe.Raeume && s.Ui.Leiste.HatRaumart(Uprise.Core.Welt.Raumkatalog.Gaestezimmer)
            && !s.Ui.Leiste.RaumartSichtbar(Uprise.Core.Welt.Raumkatalog.Gaestezimmer) && s.Ui.Leiste.RaumartSichtbar("rezeption")
            && !s.Ui.Leiste.HatRaumart("zimmer_einfach") && s.RasterAn);
        await Klick(s, s.Ui.Leiste.RaumgruppeMitte("technikraum"));
        await Bild(s, 2);
        Pruefe("Gruppe „Technik“: die Räume stehen eingerückt darunter, nicht rechts daneben (T-222)", s.Ui.Leiste.RaumartSichtbar("technikraum")
            && s.Ui.Leiste.RaumartMitte("technikraum").Y > s.Ui.Leiste.RaumgruppeKopf("technikraum").End.Y);
        await Klick(s, s.Ui.Leiste.RaumgruppeMitte("rezeption"));
        Pruefe("Kopfzeile: alle Texte auf einer Grundlinie (T-217)", s.Ui.Grundlinien.Max() - s.Ui.Grundlinien.Min() <= 1);
        await Ziehen(s, (1, 4), (4, 4));
        Pruefe("Imbiss mit 3 m ist zu schmal: Rahmen rot, kein Fenster", !s.Ui.Raumfenster.Visible && s.Welt.Raumplan.Anzahl == 5);
        await Ziehen(s, (1, 4), (5, 4));
        Pruefe("Rahmen mit gewählter Art öffnet „Raum einrichten“ nur für diese Art",
            s.Ui.Raumfenster.Visible && !s.Ui.Raumfenster.Gesperrt("imbiss") && s.Ui.Raumfenster.Arten.SequenceEqual(new[] { "imbiss" }));
        await Taste(s, Key.Escape);
        await RaumartKlick(s, Uprise.Core.Welt.Raumkatalog.Gaestezimmer);
        await Ziehen(s, (1, 4), (5, 4));
        Pruefe("„Gästezimmer“: nach dem Ziehen Einfach, Standard, Komfort; Komfort grau mit Grund darunter (T-38)",
            s.Ui.Raumfenster.Visible && s.Ui.Raumfenster.Arten.SequenceEqual(new[] { "zimmer_einfach", "zimmer_standard", "zimmer_komfort" })
            && !s.Ui.Raumfenster.Gesperrt("zimmer_einfach") && s.Ui.Raumfenster.Gesperrt("zimmer_komfort")
            && s.Ui.Raumfenster.GrundText("zimmer_komfort").Length > 0 && s.Ui.Raumfenster.GrundText("zimmer_einfach").Length == 0);
        await Taste(s, Key.Escape);
        Pruefe("Esc schließt „Raum einrichten“ ohne Raum", !s.Ui.Raumfenster.Visible && s.Welt.Raumplan.Anzahl == 5 && !s.Ui.Pausemenue.Visible);
        // Testrückmeldung 0.4 (T-02 bis T-04): Rechtsklick bricht ab, roter Rahmen öffnet nichts, Stockwerk nach Rahmenmitte.
        await Ziehen(s, (1, 4), (5, 4));
        await Rechtsklick(s, s.ZuBildschirm(24, 4.5));
        Pruefe("Rechtsklick bricht „Raum einrichten“ samt Rahmen ab, ohne Kontextmenü (T-02)",
            !s.Ui.Raumfenster.Visible && !s.Ui.Kontextmenue.Visible && s.RaumRahmen is null);
        await Ziehen(s, (20, 7), (24, 7));
        Pruefe("Rahmen ohne Decke darunter: kein Fenster, Grund als Meldung (T-03)", !s.Ui.Raumfenster.Visible && s.RaumRahmen is null);
        await Ziehen(s, (1, 6.1), (5, 3.4));
        Pruefe("von links oben nach rechts unten gezogen: Stockwerk nach der Rahmenmitte (T-04)",
            s.Ui.Raumfenster.Visible && s.RaumRahmen is { Stockwerk: 1, Ok: true });
        await Taste(s, Key.Escape);
        Pruefe("Esc räumt auch den Rahmen weg", s.RaumRahmen is null && !s.Ui.Raumfenster.Visible);
        // T-14 (Norman 09.12.2026): Nach dem Ziehen lassen sich die Raender des Rahmens noch mit Griffen anpassen.
        // Bild nach rechts schieben, damit das Fenster „Raum einrichten“ (oben links) die Raender nicht verdeckt – nicht zu weit,
        // rechts steht die Baumenü-Klappe (Norman 22.12.2026).
        var kameraT14 = s.Kamera.Position;
        s.Kamera.Position -= new Vector2(450, 0);
        await Bild(s);
        await Ziehen(s, (9, 4), (12, 4));
        await Ziehen(s, (12, 4), (13, 4));
        Pruefe("rechten Rand des offenen Rahmens gezogen: 9–13 m, Fenster bleibt offen (T-14)",
            s.Ui.Raumfenster.Visible && s.RaumRahmen is { VonM: 9, BisM: 13, Stockwerk: 1 });
        await Ziehen(s, (9, 4.2), (10, 5.9));
        Pruefe("linken Rand gezogen: 10–13 m, Stockwerk bleibt", s.Ui.Raumfenster.Visible && s.RaumRahmen is { VonM: 10, BisM: 13, Stockwerk: 1 });
        var vorT32 = s.RaumRahmen;
        await Ziehen(s, (15, 4.2), (17, 4.2)); // neuer Rahmen rechts daneben
        string t32 = s.Ui.MeldungText;
        Pruefe("neuer Rahmen über offenem: Meldung „verworfen“ oder alter bleibt offen (T-32a) [" + t32 + "]",
            (t32.Contains("verworfen") && s.RaumRahmen is { VonM: 15, BisM: 17 })
            || (t32.Contains("vorige Rahmen bleibt offen") && s.RaumRahmen == vorT32 && s.Ui.Raumfenster.Visible));
        await Taste(s, Key.Escape);
        s.Kamera.Position = kameraT14;
        await Bild(s);
        await Ziehen(s, (1, 4), (5, 4));
        await Klick(s, s.Ui.Raumfenster.StuetzeDazuMitte);
        Pruefe("„+ Stütze“ rechnet das Angebot mit einer Mittelstütze neu", s.Ui.Raumfenster.Visible
            && s.RaumVorschau is { } mitte && mitte.Stuetzenplan.Positionen.SequenceEqual(new[] { 1, 3, 5 }));
        await Taste(s, Key.Escape);
        await Ziehen(s, (1, 4), (5, 4));
        Pruefe("neuer Rahmen beginnt wieder mit dem Standard", s.RaumVorschau is { } neu && neu.Stuetzenplan.IstStandard);
        await Klick(s, s.Ui.Raumfenster.KnopfMitte("zimmer_einfach"));
        Pruefe("Zimmer oben ist Baustelle der Baufirma, noch ohne Last",
            s.Welt.Raumplan.Anzahl == 6 && s.Bauwerk.Nutzlasten.Count == 0 && s.Bauwerk.Anzahl == 8 && s.Welt.Baufirma.Auftraege.Count == 1);
        s.ZeitVorspulen(s.Welt.Baufirma.Auftraege[0].RestStunden + 0.1);
        Pruefe("nach der Bauzeit: 2 Stützen und Dach stehen, die Motel-Decke trägt das Zimmer",
            s.Bauwerk.Nutzlasten.Count == 4 && s.Bauwerk.Anzahl == 11 && s.Welt.Baufirma.Auftraege.Count == 0);

        // 24c. Eine Stuetze beauftragen und ueber die Baustellenliste wieder abbrechen.
        await WerkzeugKlick(s, Werkzeug.Stuetze);
        await Ziehen(s, (27, 0), (27, 3));
        int auftrag = s.Welt.Baufirma.Auftraege.Single().Id;
        // T-46: zweiten Auftrag weiter weg, per Ziehen nach vorn, dann wieder weg.
        var zweite = s.Welt.Baufirma.Teil(BauteilArt.Stuetze, "holz", Punkt.AusMetern(30, 0), Punkt.AusMetern(30, 3), out var zweiteGrund);
        s.ZeigeBaustellen();
        if (zweite is not null)
        {
            int zweiterAuftrag = s.Welt.Baufirma.Auftraege[1].Id;
            s.Ui.Baustellen.Ziehen(1, 0);
            Pruefe("Baustellenliste: Auftrag per Ziehen nach vorn (T-46)", s.Welt.Baufirma.Auftraege[0].Id == zweiterAuftrag);
            s.ZeigeBaustellen();
            s.Ui.Baustellen.Pfeil(0, +1, umschalt: true);
            Pruefe("Pfeil ▼ mit Umschalt legt ihn ans Ende (T-87)", s.Welt.Baufirma.Auftraege[^1].Id == zweiterAuftrag);
            s.Welt.Baufirma.Abbrechen(zweiterAuftrag);
        }
        else Pruefe("zweite Stütze für den Zieh-Test beauftragt: " + zweiteGrund, false);
        s.ZeigeBaustellen();
        // T-68: Die Bauliste steht in der Übersicht unter „Wird gebaut“.
        if (!s.Ui.Seite.Ausgeklappt) s.Ui.Seite.Ausklappen(true);
        if (!s.Ui.Seite.Offen(0)) await Klick(s, s.Ui.Seite.KopfMitte(0));
        await Bild(s, 6); // ausgeklappte Liste erst fertig anordnen lassen (unter Last brauchte das mehr als 2 Bilder)
        // T-179 (Normans Test 0.8, Teil 3): Pfeil ▲ mit echtem Mausklick.
        var dritte = s.Welt.Baufirma.Teil(BauteilArt.Stuetze, "holz", Punkt.AusMetern(30, 0), Punkt.AusMetern(30, 3), out _);
        s.ZeigeBaustellen();
        await Bild(s, 6);
        if (dritte is not null)
        {
            int dritterAuftrag = s.Welt.Baufirma.Auftraege[1].Id;
            s.TempoSetzen(1); // bei laufendem Spiel, wie bei Norman (Bauliste wird dabei laufend aufgefrischt)
            await Bild(s, 2);
            await LangsamKlick(s, s.Ui.Baustellen.PfeilMitte(1, -1));
            s.TempoSetzen(0);
            Pruefe("Pfeil ▲ per Mausklick schiebt den Auftrag nach vorn (T-179)", s.Welt.Baufirma.Auftraege[0].Id == dritterAuftrag);
            s.Welt.Baufirma.Abbrechen(dritterAuftrag);
            s.ZeigeBaustellen();
            await Bild(s, 6);
        }
        await Klick(s, s.Ui.Baustellen.AbbrechenMitte(auftrag));
        Pruefe("„✕“ in der Baustellenliste bricht den Auftrag ab", s.Welt.Baufirma.Auftraege.Count == 0 && s.Bauwerk.Anzahl == 11);

        // 24b. Das kaputte Zimmer anklicken und ueber das Infofenster reparieren.
        var kaputt = s.Welt.Raumplan.Raeume.Single(r => r.Kaputt);
        s.RaumAuswaehlen(kaputt.Id);
        await Bild(s);
        await Klick(s, s.Ui.ReparierenMitte);
        Pruefe("„Reparieren“ macht das kaputte Zimmer wieder benutzbar", s.Welt.Raumplan.Finde(kaputt.Id) is { Kaputt: false, Zustand: 1 });
        await Klick(s, s.Ui.Info.ReiterMitte(Infofenster.BauReiter));
        Pruefe("Infofenster eines Raums hat Reiter; „Bau“ zeigt das Tragwerk", s.Ui.Info.Reiter == Infofenster.BauReiter
            && s.Ui.Info.ReiterText(Infofenster.BauReiter).Contains("Tragwerk dieses Raums") && s.Ui.Info.ReiterText(Infofenster.BauReiter).Contains("Stütze"));
        await Klick(s, s.Ui.Info.ReiterMitte(Infofenster.GeldReiter));
        Pruefe("„Geld“ zeigt Einnahmen und Kosten des Raums", s.Ui.Info.Reiter == Infofenster.GeldReiter
            && s.Ui.Info.ReiterText(Infofenster.GeldReiter).Contains("Einnahmen heute") && s.Ui.Info.ReiterText(Infofenster.GeldReiter).Contains("Reparaturen"));
        if (s.Welt.Gaeste.Regeln.ZimmerVon(kaputt.ArtId) is not null)
        {
            await Klick(s, s.Ui.Info.ReiterMitte(Infofenster.ZufriedenReiter));
            Pruefe("„Zufriedenheit“ zeigt jedes Bedürfnis mit ✔/✘ (T-47)", s.Ui.Info.Reiter == Infofenster.ZufriedenReiter
                && s.Ui.Info.ReiterText(Infofenster.ZufriedenReiter).Contains("Komfort")
                && (s.Ui.Info.ReiterText(Infofenster.ZufriedenReiter).Contains("✔") || s.Ui.Info.ReiterText(Infofenster.ZufriedenReiter).Contains("✘")));
            await Klick(s, s.Ui.Info.ReiterMitte(Infofenster.GeldReiter));
        }
        await Klick(s, s.Ui.Info.ReiterMitte(Infofenster.VersorgungReiter));
        Pruefe("Reiter „Versorgung“ zeigt Strom, Wasser, Wärme (Stufe 0.5)", s.Ui.Info.Reiter == Infofenster.VersorgungReiter
            && s.Ui.Info.ReiterText(Infofenster.VersorgungReiter).Contains("Strom:") && s.Ui.Info.ReiterText(Infofenster.VersorgungReiter).Contains("Wärme:"));
        var unten = s.RaumImBild(kaputt.Id);
        var stelle = new Vector2(unten.Position.X + 12, unten.End.Y - 12);
        await Rechtsklick(s, stelle);
        if (!s.Ui.Kontextmenue.Visible) await Rechtsklick(s, stelle); // erst schloss der Rechtsklick die offene Baugruppe
        Pruefe("Kontextmenü Zimmer: „Holzofen ausbauen…“ (Startmotel hat Öfen)", s.Ui.Kontextmenue.Visible
            && s.Ui.Kontextmenue.Texte.Contains("Holzofen ausbauen…"));
        s.Ui.Kontextmenue.Schliessen();
        await Klick(s, s.Ui.Info.ReiterMitte(Infofenster.GeldReiter));
        await Klick(s, s.Ui.Info.AnheftenMitte);
        Pruefe("„Anheften“ legt eine Kopie daneben (gleicher Reiter)", s.Ui.Angeheftet.Visible
            && s.Ui.Angeheftet.Reiter == Infofenster.GeldReiter && s.Ui.Angeheftet.Text == s.Ui.Info.Text);
        var anderer = s.Welt.Raumplan.Raeume.First(r => r.Id != kaputt.Id && !r.ImBau);
        s.RaumAuswaehlen(anderer.Id);
        await Bild(s);
        Pruefe("angeheftetes Fenster bleibt beim nächsten Raum stehen, beide überdecken sich nicht", s.Ui.Angeheftet.Visible && s.Ui.Info.Visible
            && !s.Ui.Angeheftet.GetGlobalRect().Intersects(s.Ui.Info.GetGlobalRect()));
        await Klick(s, s.Ui.Info.SchliessenMitte);
        Pruefe("„×“ schließt das Infofenster und hebt die Auswahl auf (T-05)", !s.Ui.Info.Visible && s.RaumAuswahl is null && s.Ui.Angeheftet.Visible);
        s.Ui.Angeheftet.Visible = false;
        s.Ui.Info.Reiter = Infofenster.UeberblickReiter;
        s.RaumAuswaehlen(anderer.Id);
        await Bild(s);
        Pruefe("Infofenster öffnet sich schräg über dem Raum (T-05)", s.Ui.Info.GetGlobalRect().Grow(60).Intersects(s.RaumImBild(anderer.Id)));
        await WerkzeugKlick(s, Werkzeug.Stuetze);
        await Klick(s, s.ZuBildschirm(28.5, 20));
        Pruefe("Linksklick daneben schließt das Infofenster (T-05)", !s.Ui.Info.Visible && s.RaumAuswahl is null);
        await Rechtsklick(s, s.ZuBildschirm(28.5, 20));
        Pruefe("Rechtsklick schließt zuerst die offene Baugruppe, kein Kontextmenü (T-35)", s.Ui.Leiste.Gruppe is null && !s.Ui.Kontextmenue.Visible);
        s.Auswaehlen(null);
        s.TempoSetzen(0);
        await Bild(s);
        Pruefe("Pause ist groß oben zu sehen (T-08)", s.Ui.PauseSichtbar);

        // 24e. Rechtsklick-Menue (UI-Konzept 4): Raum, freie Flaeche; Esc und Klick daneben schliessen; Abriss fragt nach.
        var oben = s.Welt.Raumplan.Raeume.First(r => r.Stockwerk == 1 && !r.ImBau);
        await Rechtsklick(s, s.ZuBildschirm(oben.VonM + 0.5, 4.5));
        var menue = s.Ui.Kontextmenue;
        Pruefe("Rechtsklick auf ein Zimmer: Info, Preis…, Heizkörper, Holzofen, Aufrüsten…, Gleichen Raum daneben bauen, Abreißen… ganz unten", menue.Visible
            && menue.Texte.Count == 7 && menue.Texte[0] == "Info" && menue.Texte[1] == "Preis…" && menue.Texte.Contains("Gleichen Raum daneben bauen")
            && menue.Texte.Contains("Aufrüsten…") && menue.Texte.Any(t => t.StartsWith("Holzofen")) && menue.Texte[6] == "Abreißen…" && menue.Texte.Any(t => t.StartsWith("Heizkörper einbauen"))); // neue Raeume haben den Ofen schon (A21): „ausbauen…“ steht bei den gefaehrlichen Eintraegen unten
        // Bauplan 0.8 Teil C: „Aufrüsten…“ öffnet die Zimmerteile; ohne Forschung grau (Grund im Tipp).
        await Klick(s, menue.EintragMitte("Aufrüsten…"));
        Pruefe("Aufrüsten… zeigt Bett, Bad, Heizung, Boden, Wand (0.8)", menue.Visible && menue.Titel.Contains("aufrüsten")
            && menue.Texte.Count == 5 && menue.Texte.Any(t => t.Contains("Gutes Bett")));
        await Taste(s, Key.Escape);
        await Rechtsklick(s, s.ZuBildschirm(oben.VonM + 0.5, 4.5));
        await Taste(s, Key.Escape);
        Pruefe("Esc schließt das Menü, nicht das Pause-Menü", !menue.Visible && !s.Ui.Pausemenue.Visible);
        await Rechtsklick(s, s.ZuBildschirm(oben.VonM + 0.5, 4.5));
        int raeumeVorher = s.Welt.Raumplan.Anzahl;
        await Klick(s, menue.EintragMitte("Abreißen"));
        Pruefe("„Abreißen…“ fragt erst nach", s.Ui.RueckfrageOffen && s.Welt.Raumplan.Anzahl == raeumeVorher);
        s.Ui.RueckfrageBeantworten(false);
        await Bild(s);
        Pruefe("„Nein“ lässt das Zimmer stehen", s.Welt.Raumplan.Anzahl == raeumeVorher);
        await Rechtsklick(s, s.ZuBildschirm(oben.VonM + 0.5, 4.5));
        await Klick(s, menue.EintragMitte("Gleichen Raum"));
        Pruefe("„Gleichen Raum daneben bauen“ öffnet „Raum einrichten“", s.Ui.Raumfenster.Visible);
        await Taste(s, Key.Escape);
        await Rechtsklick(s, s.ZuBildschirm(20.5, 7.5));
        Pruefe("Rechtsklick auf freie Fläche: „Raum hier bauen“", menue.Visible && menue.Texte.SequenceEqual(new[] { "Raum hier bauen" }));
        await Klick(s, s.ZuBildschirm(12, 12));
        Pruefe("Klick daneben schließt das Menü und baut nichts", !menue.Visible && s.Welt.Baufirma.Auftraege.Count == 0);
        var kameraVorher = s.Kamera.Position;
        await Klick(s, s.Ui.Turm.Bild.GlobalVon(3, 1));
        Pruefe("Turmübersicht rechts: Klick springt dorthin", s.Ui.Turm.Visible && s.Kamera.Position.X < kameraVorher.X - 100);
        // Paket Minikarte Teil A (Norman R42-2, 26.12.2026): drei Größen, nichts verdeckt sich, Ziehen nimmt die Kamera mit.
        var turm = s.Ui.Turm;
        var klein = turm.GetGlobalRect();
        Pruefe("Turmübersicht klein: Leiste steht darunter, die Kopfleiste passt ins Bild", s.Ui.Seitenleiste.GetGlobalRect().Position.Y >= klein.End.Y
            && s.Ui.Seitenleiste.GetGlobalRect().End.Y < s.Ui.Leiste.GetGlobalRect().Position.Y + 1 && s.Ui.KopfBreite <= s.GetViewportRect().Size.X + 1);
        await Klick(s, turm.ZoomMitte);
        await Bild(s);
        Pruefe("+ macht die Turmübersicht groß, links neben der Leiste", turm.Size.X > klein.Size.X * 2 && turm.GetGlobalRect().End.X <= s.Ui.Seitenleiste.GetGlobalRect().Position.X);
        var vorZug = s.Kamera.Position;
        await ZiehenPx(s, turm.Bild.GlobalVon(3, 1), turm.Bild.GlobalVon(20, 1));
        Pruefe("Rahmen ziehen nimmt die Kamera mit", s.Kamera.Position.X > vorZug.X + 100);
        await Klick(s, turm.KlappenMitte);
        await Bild(s);
        Pruefe("▴ klappt die Turmübersicht zu", !turm.Bild.Visible && turm.Size.Y < 60);
        await Klick(s, turm.KlappenMitte);
        await Klick(s, turm.ZoomMitte);
        await Bild(s);
        Pruefe("▾ klappt sie wieder auf, − macht sie klein", turm.Bild.Visible && Mathf.Abs(turm.Size.X - klein.Size.X) < 2);

        // 24d. Verwaltung mit O: Kredit aufnehmen; am Ende des Fruehlings kommt der Bericht; Esc schliesst die Verwaltung.
        await Taste(s, Key.O);
        Pruefe("O öffnet die Verwaltung mit dem Kontostand", s.Ui.Verwaltung.Visible && s.Ui.Verwaltung.Text(Verwaltung.UebersichtReiter).Contains("Kontostand"));
        await Bild(s);
        var sprung = s.Ui.Verwaltung.SprungMitten;
        Pruefe("Übersicht zeigt die dringendsten Probleme mit „Zur Stelle“ (Zimmer oben ohne Treppe)", sprung.Count > 0);
        if (sprung.Count > 0)
        {
            s.Kamera.Zentriere(Mass.ZuPixel(28, 20));
            await Bild(s);
            var vorSprung = s.Kamera.Position;
            await Klick(s, sprung[0]);
            Pruefe("„Zur Stelle“ schließt die Verwaltung und springt hin", !s.Ui.Verwaltung.Visible && s.Kamera.Position != vorSprung);
            await Taste(s, Key.O);
        }
        await Taste(s, Key.Escape);
        Pruefe("Esc schließt die Verwaltung, nicht das Pause-Menü", !s.Ui.Verwaltung.Visible && !s.Ui.Pausemenue.Visible);
        await Klick(s, s.Ui.GeldMitte);
        s.Ui.Verwaltung.Oeffnen(s.Welt, Verwaltung.BerichteReiter);
        await Bild(s);
        Pruefe("Reiter „Berichte“ sagt am Anfang, wann der erste kommt", s.Ui.Verwaltung.Text(Verwaltung.BerichteReiter).Contains("Noch kein Bericht"));
        s.Ui.Verwaltung.Oeffnen(s.Welt, Verwaltung.FinanzenReiter);
        await Bild(s);
        double vorKredit = s.Welt.Kasse.Kontostand;
        await Klick(s, s.Ui.Verwaltung.KreditKnopfMitte);
        Pruefe("„+1.000 € Kredit“ bucht Geld und Schuld", s.Welt.Kredit.Schuld == 1000 && s.Welt.Kasse.Kontostand == vorKredit + 1000);
        await Bild(s);
        string finanzen = s.Ui.Verwaltung.Text(Verwaltung.FinanzenReiter);
        Pruefe("Finanzen als GuV: Erträge links, Aufwendungen rechts, Ergebnis, Bilanz mit Eigenkapital (T-48)",
            finanzen.Contains("Erträge") && finanzen.Contains("Aufwendungen") && finanzen.Contains("Ergebnis") && !finanzen.Contains("Kredit aufnehmen"));
        string konten = s.Ui.Verwaltung.Konten.Text;
        Pruefe("Unterreiter Konten: Aktiva mit Gebäude, Passiva mit Eigenkapital und Kredit (R28-2)",
            konten.Contains("Aktiva") && konten.Contains("Gebäude") && konten.Contains("Eigenkapital") && konten.Contains("Kredit") && konten.Contains("Erfolgskonten"));
        s.Ui.Verwaltung.Schliessen();
        await Taste(s, Key.M);
        await Bild(s);
        Pruefe("M öffnet die Karte, die Bauleiste verschwindet", s.Ui.Karte.Visible && !s.Ui.MaterialKnopfSichtbar && !s.Ui.Leiste.GruppeSichtbar(Baugruppe.Raeume));
        await Klick(s, s.Ui.Karte.Mitte(Kartenansicht.Anlage.Haltestelle));
        Pruefe("Klick auf die Haltestelle zeigt Preis und Wirkung", s.Ui.Karte.PopupOffen && s.Ui.Karte.PopupText.Contains("4 Busse"));
        await Klick(s, s.Ui.Karte.BauenKnopfMitte);
        Pruefe("„Bauen“ stellt die Bushaltestelle für 400 € auf", s.Welt.Aussenanlagen.HaltestelleStufe == 1
            && s.Welt.Kasse.Buchungen.Any(b => b.Betrag == -400));
        await Taste(s, Key.Escape);
        Pruefe("Esc führt von der Karte zurück zum Turm", !s.Ui.Karte.Visible && s.Ui.Leiste.GruppeSichtbar(Baugruppe.Raeume) && !s.Ui.Pausemenue.Visible);
        var karteVorher = s.Ui.Leiste.KarteMitte;
        Pruefe("Karte, Verwaltung, Forschung stehen rechts als eigene Gruppe unter dem Baumenü (T-216)", s.Ui.Seitenleiste.GetGlobalRect().HasPoint(karteVorher)
            && karteVorher.Y > s.Ui.Leiste.GruppeMitte(Baugruppe.Deko).Y + 44);
        await Klick(s, karteVorher);
        Pruefe("Knopf „Karte“ rechts öffnet die Karte, „Turm“ steht danach an derselben Stelle (T-216)", s.Ui.Karte.Visible && s.Ui.Leiste.Ebenenspalte.IsVisibleInTree()
            && s.Ui.Leiste.KarteMitte.DistanceTo(karteVorher) < 3);
        // Karte der Umgebung (Norman R43, 26.12.2026): Mausrad zoomt hinaus, Klick in den Nebel, Ausflug losschicken.
        var karte = s.Ui.Karte;
        await Senden(s, new InputEventMouseButton { ButtonIndex = MouseButton.WheelDown, Pressed = true, Position = new Vector2(800, 600), GlobalPosition = new Vector2(800, 600) });
        await Senden(s, new InputEventMouseButton { ButtonIndex = MouseButton.WheelDown, Pressed = false, Position = new Vector2(800, 600), GlobalPosition = new Vector2(800, 600) });
        Pruefe("Mausrad auf der Karte zeigt die Nachbarschaft", karte.Stufe == Kartenansicht.Kartenstufe.Nachbarschaft && karte.Umgebungsbild.Visible);
        await Klick(s, karte.StufeMitte(Kartenansicht.Kartenstufe.Region));
        await Bild(s);
        Pruefe("Knopf „Region“ zeigt die ganze Umgebung, das Haus ist eingezeichnet", karte.Stufe == Kartenansicht.Kartenstufe.Region && karte.Tafel.Text.Contains("Dorf") && !karte.Tafel.LosMoeglich);
        double vorAusflug = s.Welt.Kasse.Kontostand;
        await Klick(s, karte.Umgebungsbild.GlobalPosition + karte.Umgebungsbild.Punkt(9, 3));
        await Bild(s);
        Pruefe("Klick in den Nebel: Ausflug ist möglich", karte.Tafel.LosMoeglich);
        await Klick(s, karte.Tafel.LosMitte);
        await Bild(s);
        Pruefe("„Ausflug losschicken“ kostet 200 € und ist unterwegs", s.Welt.Umgebung.Unterwegs is not null && s.Welt.Kasse.Kontostand == vorAusflug - 200
            && karte.Tafel.Text.Contains("unterwegs") && !karte.Tafel.LosMoeglich);
        // Ort anbinden (R43-2): das nahe Dorf ist von Anfang an bekannt.
        var dorf = s.Welt.Umgebung.Bekannte.First();
        await Klick(s, karte.Umgebungsbild.GlobalPosition + karte.Umgebungsbild.Punkt(dorf.XKm, dorf.YKm));
        Pruefe("Klick auf ein Dorf zeigt Gäste und Preis", karte.Tafel.Text.Contains(dorf.Name) && karte.Tafel.Text.Contains("am Tag") && karte.Tafel.LosMoeglich);
        double vorAnbindung = s.Welt.Kasse.Kontostand;
        await Klick(s, karte.Tafel.LosMitte);
        await Bild(s);
        Pruefe("„Anbinden“ kostet einmal 300 €, danach ist der Knopf aus", s.Welt.Ortsanbindung.IstAngebunden(dorf)
            && s.Welt.Kasse.Kontostand == vorAnbindung - 300 && !karte.Tafel.LosMoeglich);
        await Klick(s, karte.StufeMitte(Kartenansicht.Kartenstufe.Grundstueck));
        Pruefe("Knopf „Grundstück“ führt zurück zur Draufsicht", !karte.Umgebungsbild.Visible);
        // Nachbargrundstück (R10, R44): unter 3 Sternen gesperrt, danach wächst das Grundstück nach rechts.
        double ruf = s.Welt.Bewertung.Bewertung, geldVorher = s.Welt.Kasse.Kontostand;
        s.Welt.Bewertung.Setzen(2, 2, s.Welt.Bewertung.Stimmen.ToArray());
        await Klick(s, karte.Mitte(Kartenansicht.Anlage.Nachbar));
        await Klick(s, karte.BauenKnopfMitte);
        Pruefe("Nachbargrundstück: unter 3 Sternen steht der Grund da, kaufen geht nicht",
            karte.PopupOffen && karte.PopupText.Contains("3 Sternen") && s.Welt.Nachbarland.Gekauft == 0);
        s.Welt.Bewertung.Setzen(3, 3, s.Welt.Bewertung.Stimmen.ToArray());
        s.Welt.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Bau, "Probe", 5000, null);
        await Klick(s, karte.Mitte(Kartenansicht.Anlage.Nachbar));
        await Klick(s, karte.BauenKnopfMitte);
        Pruefe("Ab 3 Sternen lässt sich das Nachbargrundstück kaufen", s.Welt.Nachbarland.Gekauft == 1
            && (s.Welt.Nachbarland.FreiAbTag is not null || s.Bauwerk.Grundstueck.BreiteMeter == 40));
        s.Welt.Bewertung.Setzen(ruf, ruf, s.Welt.Bewertung.Stimmen.ToArray());
        s.Welt.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Bau, "Probe", geldVorher - s.Welt.Kasse.Kontostand, null);
        await Klick(s, s.Ui.Leiste.KarteMitte);
        Pruefe("Knopf „Turm“ führt zurück", !s.Ui.Karte.Visible);
        Pruefe("Nach der Karte steht die Seitenleiste sofort wieder vollständig da", s.Ui.Seitenleiste.RubrikSichtbar(0));
        await Klick(s, s.Ui.Leiste.GruppeMitte(Baugruppe.Wege));
        Pruefe("Gruppe „Wege“ zeigt Treppe und Flur und wählt die Treppe", s.Ui.Leiste.Gruppe == Baugruppe.Wege
            && s.Ui.Leiste.WerkzeugSichtbar(Werkzeug.Treppe) && s.Ui.Leiste.WerkzeugSichtbar(Werkzeug.Flur)
            && !s.Ui.Leiste.WerkzeugSichtbar(Werkzeug.Stuetze));
        // T-15 (Norman 09.12.2026): Treppe in bestehende Raeume gezogen: die Raeume im Weg werden rot markiert.
        await ZiehenHalten(s, (2, 1.5), (5, 1.5));
        Pruefe("Treppen-Rahmen über Motel-Räumen markiert die Räume im Weg (T-15)", s.ImWeg.Count == 2 && s.RaumRahmen is { Ok: false });
        await Rechtsklick(s, s.ZuBildschirm(4, 1.5));
        Pruefe("Abbrechen nimmt die rote Markierung wieder weg", s.ImWeg.Count == 0 && s.RaumRahmen is null);
        await Klick(s, s.Ui.Leiste.GruppeMitte(Baugruppe.Tragwerk));
        Pruefe("Gruppe „Tragwerk“ kehrt zur zuletzt benutzten Stütze zurück", s.Ui.Leiste.WerkzeugSichtbar(Werkzeug.Stuetze)
            && s.Ui.Leiste.Gruppe == Baugruppe.Tragwerk);
        await Klick(s, s.Ui.Leiste.GruppeMitte(Baugruppe.Tragwerk));
        Pruefe("zweiter Klick auf die offene Gruppe schließt sie: Auswahl, kein Raster", s.Ui.Leiste.Gruppe is null && !s.RasterAn
            && !s.Ui.Leiste.WerkzeugSichtbar(Werkzeug.Stuetze));
        // T-13 (Norman 09.12.2026): Maus eine halbe Sekunde auf einem Raum: Kringel, dann kleine Karte passend zur Ansicht.
        var ueberZimmer = s.ZuBildschirm(6, 1.5);
        await Senden(s, new InputEventMouseMotion { Position = ueberZimmer, GlobalPosition = ueberZimmer });
        await Bild(s, 2);
        Pruefe("Maus auf einem Raum: erst noch keine Karte (Kringel füllt sich)", !s.Ui.Kurzinfo.KarteOffen);
        await KurzinfoAbwarten(s);
        Pruefe("nach einer halben Sekunde klappt die Karte auf: Raum, Zustand (T-13)", s.Ui.Kurzinfo.KarteOffen
            && s.Ui.Kurzinfo.Text.Contains("Zimmer") && s.Ui.Kurzinfo.Text.Contains("Zustand"));
        s.AnsichtSetzen(Ansicht.Geld);
        await Bild(s, 2);
        Pruefe("in der Geldansicht zeigt die Karte Geld mit Grund", s.Ui.Kurzinfo.Text.Contains("Im Schnitt am Tag"));
        s.AnsichtSetzen(Ansicht.Zustand);
        await Bild(s, 2);
        Pruefe("Ansicht „Zustand“: Karte nennt den Reparaturpreis (T-21)", s.Ansichten.Aktuell == Ansicht.Zustand
            && s.Ui.Kurzinfo.Text.Contains("Reparieren kostet"));
        s.AnsichtSetzen(Ansicht.Normal);
        await Klick(s, s.Ui.Leiste.GruppeMitte(Baugruppe.Tragwerk));
        await Bild(s, 2);
        Pruefe("mit offener Baugruppe keine Karte am Mauszeiger", !s.Ui.Kurzinfo.KarteOffen);
        s.Ui.Verwaltung.Oeffnen(s.Welt, Verwaltung.PersonalReiter);
        await Bild(s);
        var bewerber = s.Welt.Personal.Bewerber[0];
        await Klick(s, s.Ui.Verwaltung.Personal.KnopfMitte(bewerber.Id));
        Pruefe("„Einstellen“ im Reiter Personal holt den Bewerber ins Team", s.Welt.Personal.Team.Any(m => m.Id == bewerber.Id && m.SeitTag == s.Welt.Kalender.Tag)
            && s.Welt.Personal.Bewerber.Count == 2);
        // T-77: Klick auf den Namen öffnet die Personalakte; Esc schließt nur sie.
        var doris = s.Welt.Personal.Team.First(m => m.Rolle == "rezeption");
        s.Ui.Verwaltung.Auffrischen();
        await Bild(s, 2);
        await Klick(s, s.Ui.Verwaltung.Personal.NameMitte(doris.Id));
        Pruefe("Klick auf „Doris Klingel“ öffnet ihre Personalakte mit Alter, Erfahrung und „angestellt seit“ (T-77)",
            s.Ui.Personalakte.Visible && s.Ui.Personalakte.PersonId == doris.Id && s.Ui.Personalakte.Text.Contains("54 Jahre")
            && s.Ui.Personalakte.Text.Contains("Stufe 1 von 5") && s.Ui.Personalakte.Text.Contains("Angestellt seit Tag 1"));
        await Taste(s, Key.Escape);
        Pruefe("Esc schließt die Akte, die Verwaltung bleibt", !s.Ui.Personalakte.Visible && s.Ui.Verwaltung.Visible);
        // T-89: auch das Bild öffnet die Akte.
        await Klick(s, s.Ui.Verwaltung.Personal.BildMitte(doris.Id) ?? Vector2.Zero);
        Pruefe("Klick aufs Bild öffnet die Personalakte (T-89)", s.Ui.Personalakte.Visible && s.Ui.Personalakte.PersonId == doris.Id);
        await Taste(s, Key.Escape);
        // T-91: Mausrad über der Verwaltung zoomt nicht das Spielfeld.
        float zoomVorher = s.Kamera.Faktor;
        var vMitte = s.Ui.Verwaltung.GetGlobalRect().GetCenter();
        await Senden(s, new InputEventMouseButton { Position = vMitte, GlobalPosition = vMitte, ButtonIndex = MouseButton.WheelUp, Pressed = true });
        await Senden(s, new InputEventMouseButton { Position = vMitte, GlobalPosition = vMitte, ButtonIndex = MouseButton.WheelUp, Pressed = false });
        Pruefe("Mausrad über der Verwaltung zoomt nicht das Spielfeld (T-91)", s.Kamera.Faktor == zoomVorher);
        s.Ui.Verwaltung.Oeffnen(s.Welt, Verwaltung.PreiseReiter);
        await Bild(s);
        await Klick(s, s.Ui.Verwaltung.Preise.TeurerMitte("zimmer_einfach"));
        Pruefe("Preise sind vor „Buchhaltung 1“ fest", s.Welt.Gaeste.Markt.PreisVon("zimmer_einfach") == 40);
        s.Ui.Verwaltung.Oeffnen(s.Welt, Verwaltung.DienstleisterReiter);
        await Bild(s);
        await Klick(s, s.Ui.Verwaltung.Dienstleister.TruppKnopfMitte);
        Pruefe("„Zweiten Bautrupp mieten“ im Reiter Dienstleister", s.Welt.Baufirma.Trupps == 2);
        await Klick(s, s.Ui.Verwaltung.Dienstleister.TruppKnopfMitte);
        Pruefe("und wieder abbestellen", s.Welt.Baufirma.Trupps == 1);
        await Klick(s, s.Ui.Verwaltung.Dienstleister.ReinigungKnopfMitte);
        Pruefe("Reinigungsfirma abbestellen (0.6 Teil A)", !s.Welt.Sauberkeit.FirmaGebucht);
        await Klick(s, s.Ui.Verwaltung.Dienstleister.ReinigungKnopfMitte);
        Pruefe("und wieder buchen", s.Welt.Sauberkeit.FirmaGebucht);
        await Klick(s, s.Ui.Verwaltung.Dienstleister.AbfuhrKnopfMitte);
        Pruefe("Müllabfuhr-Rhythmus ändern (0.6 Teil C)", s.Welt.Muell.AlleTage == 3);
        await Klick(s, s.Ui.Verwaltung.Dienstleister.AbfuhrKnopfMitte);
        await Klick(s, s.Ui.Verwaltung.Dienstleister.AbfuhrKnopfMitte);
        Pruefe("und zurück auf alle 2 Tage", s.Welt.Muell.AlleTage == 2);
        s.Ui.Verwaltung.Schliessen();
        await WerkzeugKlick(s, Werkzeug.Stuetze);
        Pruefe("Mauerwerk-Stützen im Motel erst nach der Forschung", s.Ui.MaterialGesperrt("mauerwerk") && !s.Ui.MaterialGesperrt("holz"));
        await Taste(s, Key.R);
        await Bild(s);
        Pruefe("Forschung öffnet mit dem Baum (T-205)", s.Ui.Forschung.BaumSichtbar);
        s.Ui.Forschung.BaumUmschalten();
        await Bild(s, 3);
        await Klick(s, s.Ui.Forschung.KnopfMitte("statik"));
        Pruefe("Einreihen fragt erst nach (T-207)", s.Ui.RueckfrageOffen && !s.Welt.Forschung.Schlange.Contains("statik"));
        s.Ui.RueckfrageBeantworten(true);
        await Bild(s);
        Pruefe("R öffnet die Forschung, „Einreihen“ startet Statik-Grundlagen", s.Ui.Forschung.Visible
            && s.Welt.Forschung.Schlange.Contains("statik") && s.Ui.Forschung.ZeilenText("statik").Contains("läuft"));
        if (s.Welt.Forschung.Einreihen("buchhaltung1", out _))
        {
            s.Ui.Forschung.Auffrischen();
            s.Ui.Forschung.Ziehen(1, 0);
            Pruefe("Forschung: Warteschlange per Ziehen umsortiert (T-46)", s.Welt.Forschung.Schlange[0] == "buchhaltung1");
            s.Welt.Forschung.Abbrechen("buchhaltung1");
            s.Ui.Forschung.Auffrischen();
        }
        else Pruefe("Buchhaltung 1 für den Zieh-Test eingereiht", false);
        // Norman 30.12.2026: Überfahren hebt den Weg hervor, ein Klick reiht fehlende Voraussetzungen davor ein.
        s.Welt.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Bau, "Probe", 5000, null);
        if (!s.Ui.Forschung.BaumSichtbar) s.Ui.Forschung.BaumUmschalten();
        s.Ui.Forschung.Auffrischen();
        await Bild(s);
        await Klick(s, s.Ui.Forschung.FeldMitte("elektrik3"));
        Pruefe("Forschung: Überfahren hebt den Weg zu Elektrik 3 hervor", s.Ui.Forschung.Pfad.SetEquals(new[] { "elektrik1", "elektrik2", "elektrik3" }));
        s.Ui.RueckfrageBeantworten(true);
        await Bild(s);
        Pruefe("Forschung: Klick auf Elektrik 3 reiht Elektrik 1 und 2 davor ein",
            s.Welt.Forschung.Schlange.SequenceEqual(new[] { "statik", "elektrik1", "elektrik2", "elektrik3" }));
        s.Welt.Forschung.Abbrechen("elektrik1");
        s.Welt.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Bau, "Probe", -5000, null);
        await Taste(s, Key.Escape);
        Pruefe("Esc schließt die Forschung", !s.Ui.Forschung.Visible && !s.Ui.Pausemenue.Visible);
        s.ZeitVorspulen(24 * 6);
        Pruefe("in sechs Tagen mit Haltestelle haben Gäste gewohnt und bezahlt",
            s.Welt.Kasse.Buchungen.Any(b => b.Gruppe == Uprise.Core.Geld.Buchungsgruppe.Zimmer) && s.Welt.Gaeste.Belegung.Any(b => b.Belegt > 0));
        Pruefe("nach Tag 7 liegt der Bericht „Frühling“ in der Verwaltung", s.Ui.Verwaltung.Visible
            && s.Ui.Verwaltung.Reiter == Verwaltung.BerichteReiter && s.Ui.Verwaltung.Text(Verwaltung.BerichteReiter).Contains("Frühling, Jahr 1")
            && s.Welt.Kasse.Buchungen.Any(b => b.Gruppe == Uprise.Core.Geld.Buchungsgruppe.Kredit));
        // T-71: Reiter „Turm“ mit Rohdaten, Bestwerten und Meilensteinen.
        s.Ui.Verwaltung.Oeffnen(s.Welt, Verwaltung.TurmReiter);
        await Bild(s);
        Pruefe("Verwaltung, Reiter „Turm“: Bauteile, Bestwert Gäste, Meilenstein „Der erste Gast“ erreicht (T-71)",
            s.Ui.Verwaltung.Turm.Text.Contains("Bauteile: ") && s.Ui.Verwaltung.Turm.Text.Contains("Gäste gleichzeitig: ")
            && s.Ui.Verwaltung.Turm.Text.Contains("✅ Der erste Gast"));
        // T-92: Reiter „Grafiken“ nach sieben Spieltagen mit Linien und Kuchen.
        s.Ui.Verwaltung.Oeffnen(s.Welt, Verwaltung.GrafikReiter);
        await Bild(s);
        var g = s.Ui.Verwaltung.Grafiken;
        Pruefe("Verwaltung, Reiter „Grafiken“: Geld je Tag, Ausgaben-Kuchen, Belegung und Löhne (T-92)",
            g.Geld.Punkte >= 12 && g.Wofuer.Stuecke >= 2 && g.Gaeste.Punkte >= 6 && g.Loehne.Stuecke >= 1);
        // T-94: kurze Meldungen hinter dem ℹ-Knopf; Klick öffnet die Liste darunter, Rechtsklick löscht alle.
        s.Ui.Verwaltung.Schliessen();
        s.Ui.Infos.AlleLoeschen();
        s.Ui.Infos.Melden("Probe: Gast zieht weiter", UiBaukasten.Warnung);
        await Bild(s);
        Pruefe("ℹ-Knopf erscheint mit „ℹ 1“ (T-94)", s.Ui.Infos.Knopf.Visible && s.Ui.Infos.Anzahl == 1);
        await Klick(s, s.Ui.Infos.KnopfMitte);
        Pruefe("Klick auf ℹ öffnet die Liste direkt darunter (T-83)", s.Ui.Infos.Visible && !s.Ui.Warnungen.Visible
            && s.Ui.Infos.GetGlobalRect().Position.Y > s.Ui.Infos.Knopf.GetGlobalRect().End.Y - 1);
        await Rechtsklick(s, s.Ui.Infos.KnopfMitte);
        Pruefe("Rechtsklick auf ℹ löscht alle, der Knopf verschwindet (T-94)", s.Ui.Infos.Anzahl == 0 && !s.Ui.Infos.Knopf.Visible
            && !s.Ui.Infos.Visible && !s.Ui.Kontextmenue.Visible);
        // R41-1 (Norman 25.12.2026): ★ Erfolge links neben dem ⚠; Klick auf eine Zeile holt die Belohnung ab.
        s.Welt.Belohnungen.Leeren(); // was die Probe bisher erreicht hat, zählt hier nicht
        var lohnStein = s.Welt.Meilensteine.Katalog.First(x => x.Belohnung?.Geld > 0);
        s.Welt.Belohnungen.Bereitlegen(lohnStein, s.Welt.Kalender.Tag);
        await Bild(s);
        Pruefe("★ Erfolge erscheint links neben dem Warnsymbol, mit Icon", s.Ui.Erfolge.Knopf.Visible && s.Ui.Erfolge.Anzahl == 1
            && s.Ui.Erfolge.Knopf.Icon is not null && s.Ui.Erfolge.KnopfMitte.X < s.Ui.Infos.KnopfMitte.X);
        await Klick(s, s.Ui.Erfolge.KnopfMitte);
        Pruefe("Klick auf ★ öffnet die Liste der Belohnungen", s.Ui.Erfolge.Visible && !s.Ui.Infos.Visible);
        double kasseVorLohn = s.Welt.Kasse.Kontostand;
        await Klick(s, s.Ui.Erfolge.ZeileMitte(0));
        await Bild(s);
        Pruefe("Klick auf die Zeile holt die Belohnung ab, ★ verschwindet", s.Welt.Belohnungen.Wartend.Count == 0
            && System.Math.Abs(s.Welt.Kasse.Kontostand - kasseVorLohn - lohnStein.Belohnung!.Geld) < 0.01 && !s.Ui.Erfolge.Knopf.Visible);
        // T-74: Geld für einen Raum steigt als „+85 €“ über ihm auf; in den Optionen abschaltbar.
        int schwebRaum = s.Welt.Raumplan.Raeume.First().Id;
        s.Ui.Optionen.Schwebend.ButtonPressed = true;
        s.Welt.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Zimmer, "Probe", 85, schwebRaum);
        await Bild(s, 2);
        bool schwebt = s.Ui.Schwebetexte.Anzahl > 0;
        s.Ui.Optionen.Schwebend.ButtonPressed = false;
        for (int i = 0; i < 600 && s.Ui.Schwebetexte.Anzahl > 0; i++) await Bild(s); // alte verblassen lassen
        s.Welt.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Zimmer, "Probe", -85, schwebRaum);
        await Bild(s, 2);
        Pruefe("Schwebende Anzeige über dem Raum, abschaltbar in den Optionen (T-74)", schwebt && s.Ui.Schwebetexte.Anzahl == 0);
        s.Ui.Optionen.Schwebend.ButtonPressed = true;
        await Taste(s, Key.Escape);

        // 25. Speichern und ueber das Pause-Menue laden: wieder Motel mit derselben Uhr.
        string uhr = s.Welt.Uhrzeit;
        await Taste(s, Key.S, strg: true);
        string motelName = s.Welt.Hotelname;
        s.NeuesMotel(99);
        await Taste(s, Key.Escape);
        await Klick(s, Menue.Mitte(s.Ui.Pausemenue.Laden));
        if (s.Ui.Speicherfenster.Eintraege.FirstOrDefault(b => b.Text.StartsWith(motelName)) is { } motelStand)
            await Klick(s, Menue.Mitte(motelStand));
        Pruefe("geladenes Motel hat Uhr und Bau zurück", s.Welt.Art == Uprise.Core.Welt.Spielart.Motel
            && s.Welt.Uhrzeit == uhr && s.Bauwerk.Anzahl == 11 && s.Welt.Raumplan.Anzahl == 6 && !s.Ui.Pausemenue.Visible);

        // 25b. Fundament-Modus (T-118): kein eigenes Speichern und Laden, das Spiel legt seine Datei selbst an.
        s.NeuesMotel(98, name: "Probe Fels", fundament: true);
        await Bild(s, 2);
        await Taste(s, Key.Escape);
        Pruefe("Fundament-Modus: Speichern und Laden im Menü gesperrt", s.Ui.Pausemenue.Speichern.Disabled && s.Ui.Pausemenue.Laden.Disabled);
        await Taste(s, Key.Escape);
        await Taste(s, Key.F9);
        Pruefe("Fundament-Modus: eigene Datei, F9 speichert nichts Neues", File.Exists(Path.Combine(s.SpielOrdner, "fundament.json"))
            && !File.Exists(Path.Combine(s.SpielOrdner, "schnellspeicher.json")));

        // 26. Zurueck in den Sandkasten ueber das Hauptmenue.
        await Taste(s, Key.Escape);
        await Klick(s, Menue.Mitte(s.Ui.Pausemenue.Hauptmenue));
        await Klick(s, Menue.Mitte(s.Ui.Hauptmenue.Sandkasten));
        Pruefe("Sandkasten: leer, 64 m, ohne Jahreszeit", s.Welt.Art == Uprise.Core.Welt.Spielart.Sandkasten
            && s.Bauwerk.Anzahl == 0 && s.Bauwerk.Grundstueck.BreiteMeter == 64 && s.Welt.Uhrzeit.StartsWith("Tag 1"));
        await Hochbau(s);
        await Bauformen(s);
    }

    /// <summary>28. Paket Bauformen (R47-1): Zimmer über die Kante ziehen, Sonnen sehen, Terrasse daneben bauen.</summary>
    private static async Task Bauformen(Hauptszene s)
    {
        s.NeuesMotel(3);
        await Bild(s, 3);
        Bauformenhaus.Bauen(s.Welt);
        s.Welt.Baufirma.Sofort = true;
        s.ZeigeGanzenBau();
        s.Kamera.Zentriere(Mass.ZuPixel(35, 7)); // Haus nach links: rechts verdeckt die Raumauswahl die Baustelle
        await Bild(s, 2);
        await RaumartKlick(s, Uprise.Core.Welt.Raumkatalog.Gaestezimmer);
        await Ziehen(s, (24, 7.5), (27, 7.5));
        Pruefe("Zimmer über die Kante gezogen: Fenster offen, Sonne nur rechts (links ist die Treppe)",
            s.Ui.Raumfenster.Visible && s.RaumRahmen is { Ok: true, VonM: 24, BisM: 27, Stockwerk: 2 } && s.Sonnen is { Links: false, Rechts: true });
        await Klick(s, s.Ui.Raumfenster.KnopfMitte("zimmer_einfach"));
        var zimmer = s.Welt.Raumplan.RaumAm(25, 7.5);
        Pruefe("… das Zimmer steht frei über dem Boden und nichts hängt in der Luft", zimmer is { ImBau: false }
            && Tragpruefung.HaengendeBauteile(s.Bauwerk.Bauteile).Count == 0);
        await RaumartKlick(s, "terrasse");
        await Ziehen(s, (28, 13.5), (30, 13.5));
        Pruefe("Terrasse ohne Zimmer daneben: kein Fenster, Grund als Meldung", !s.Ui.Raumfenster.Visible && s.Ui.MeldungText.Contains("Gästezimmer"));
        await Taste(s, Key.Escape);
    }

    /// <summary>27. Paket Hochbau mit Stahl (R45-1): Windverband setzen, „Bei Sturm“, Baukran.</summary>
    private static async Task Hochbau(Hauptszene s)
    {
        Stahlturm.Bauen(s.Bauwerk, 12, 20, 12, 3, 12, -1);
        s.Kamera.Zentriere(Mass.ZuPixel(26, 6));
        await Bild(s, 2);
        await WerkzeugKlick(s, Werkzeug.Windverband);
        var mitte = s.ZuBildschirm(24.2, 4.2);
        await Senden(s, new InputEventMouseMotion { Position = mitte, GlobalPosition = mitte });
        double vorher = s.Bauwerk.StatikBeiSturm.Teile.Values.Max(t => t.Auslastung);
        await Klick(s, mitte);
        var kreuz = s.Bauwerk.Bauteile.FirstOrDefault(b => b.IstWindverband);
        Pruefe("Windverband: ein Klick füllt das Feld zwischen zwei Stützen", kreuz is { } k && k.Start == Punkt.AusMetern(23, 3) && k.Ende == Punkt.AusMetern(26, 6));
        await Klick(s, mitte);
        Pruefe("… ein zweiter Klick setzt kein zweites Kreuz", s.Bauwerk.Bauteile.Count(b => b.IstWindverband) == 1);
        double jetzt = s.Bauwerk.Statik.Teile.Values.Max(t => t.Auslastung);
        s.StatikZeigen(true);
        await Bild(s, 3);
        Pruefe("Statik-Ansicht zeigt am Hochhaus den Knopf „Bei Sturm“", s.Ui.Statiklegende.BeiSturmSichtbar);
        await Klick(s, s.Ui.Statiklegende.BeiSturmMitte);
        Pruefe("„Bei Sturm“ zeigt die höhere Belastung", s.GezeigteStatik is { } st && st.Teile.Values.Max(t => t.Auslastung) > jetzt && vorher > jetzt);
        await Klick(s, s.Ui.Statiklegende.BeiSturmMitte);
        Pruefe("… und noch ein Klick wieder die jetzige", ReferenceEquals(s.GezeigteStatik, s.Bauwerk.Statik));
        s.StatikZeigen(false);

        s.NeuesMotel(5);
        await Bild(s, 3);
        await WerkzeugKlick(s, Werkzeug.Windverband);
        Pruefe("Motel: Windverband und Baukran vor der Forschung gesperrt", s.Ui.Leiste.KranGesperrt && s.Welt.FehlendeForschung("stahl", BauteilArt.Windverband) is not null);
        s.Welt.Forschung.AllesFrei = true;
        s.Welt.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Bau, "Probe", 10000);
        s.Ui.Leiste.KranZeigen(s.Welt.Kran);
        await Bild(s, 2);
        double geld = s.Welt.Kasse.Kontostand;
        await Klick(s, s.Ui.Leiste.KranKnopfMitte);
        Pruefe("Baukran fragt vorher nach", s.Ui.RueckfrageOffen && !s.Welt.Kran.Steht);
        s.Ui.RueckfrageBeantworten(true);
        await Bild(s, 2);
        Pruefe("Baukran steht und kostet 6.000 €", s.Welt.Kran.Steht && s.Welt.Kasse.Kontostand == geld - 6000);
        await Klick(s, s.Ui.Leiste.KranKnopfMitte);
        s.Ui.RueckfrageBeantworten(true);
        await Bild(s, 2);
        Pruefe("Baukran wieder abgebaut, die Miete endet", !s.Welt.Kran.Steht && s.Welt.Kran.EuroJeTag == 0);
        s.Welt.Forschung.AllesFrei = false;
    }

    private static void Pruefe(string name, bool ok)
    {
        if (!ok) _fehler++;
        GD.Print((ok ? "  ok     " : "  FEHLER ") + name);
    }

    /// <summary>Warten, bis die Karte am Mauszeiger aufklappt (hoechstens 3 s).</summary>
    private static async Task KurzinfoAbwarten(Hauptszene s)
    {
        for (int i = 0; i < 180 && !s.Ui.Kurzinfo.KarteOffen; i++) await Bild(s);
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

    /// <summary>Werkzeug in der Hauptleiste waehlen: erst die Gruppe, falls es gerade nicht zu sehen ist.</summary>
    private static async Task WerkzeugKlick(Hauptszene s, Werkzeug wz)
    {
        if (!s.Ui.Leiste.WerkzeugSichtbar(wz)) await Klick(s, s.Ui.Leiste.GruppeMitte(Werkzeugleiste.GruppeVon(wz)));
        await Klick(s, s.Ui.KnopfMitte(wz));
    }

    /// <summary>Raumart in der Gruppe „Räume“ waehlen: erst die Gruppe, falls sie nicht offen ist.</summary>
    private static async Task RaumartKlick(Hauptszene s, string art)
    {
        if (s.Ui.Leiste.Gruppe != Baugruppe.Raeume) await Klick(s, s.Ui.Leiste.GruppeMitte(Baugruppe.Raeume));
        if (!s.Ui.Leiste.RaumartSichtbar(art)) await Klick(s, s.Ui.Leiste.RaumgruppeMitte(art)); // T-161: erst die Untergruppe
        await Klick(s, s.Ui.Leiste.RaumartMitte(art));
    }

    private static async Task Klick(Hauptszene s, Vector2 punkt)
    {
        await Senden(s, new InputEventMouseMotion { Position = punkt, GlobalPosition = punkt });
        await Senden(s, new InputEventMouseButton { Position = punkt, GlobalPosition = punkt, ButtonIndex = MouseButton.Left, Pressed = true, ButtonMask = MouseButtonMask.Left });
        await Senden(s, new InputEventMouseButton { Position = punkt, GlobalPosition = punkt, ButtonIndex = MouseButton.Left, Pressed = false });
    }

    /// <summary>Klick wie von Hand: zwischen Drücken und Loslassen vergehen einige Bilder (T-179).</summary>
    private static async Task LangsamKlick(Hauptszene s, Vector2 punkt)
    {
        await Senden(s, new InputEventMouseMotion { Position = punkt, GlobalPosition = punkt });
        await Senden(s, new InputEventMouseButton { Position = punkt, GlobalPosition = punkt, ButtonIndex = MouseButton.Left, Pressed = true, ButtonMask = MouseButtonMask.Left });
        await Bild(s, 8);
        await Senden(s, new InputEventMouseButton { Position = punkt, GlobalPosition = punkt, ButtonIndex = MouseButton.Left, Pressed = false });
    }

    private static async Task Rechtsklick(Hauptszene s, Vector2 punkt)
    {
        await Senden(s, new InputEventMouseMotion { Position = punkt, GlobalPosition = punkt });
        await Senden(s, new InputEventMouseButton { Position = punkt, GlobalPosition = punkt, ButtonIndex = MouseButton.Right, Pressed = true, ButtonMask = MouseButtonMask.Right });
        await Senden(s, new InputEventMouseButton { Position = punkt, GlobalPosition = punkt, ButtonIndex = MouseButton.Right, Pressed = false });
    }

    /// <summary>Wie <see cref="Ziehen"/>, aber die Maustaste bleibt unten (Rahmen noch in der Hand).</summary>
    private static async Task ZiehenHalten(Hauptszene s, (double X, double Y) von, (double X, double Y) bis)
    {
        var a = s.ZuBildschirm(von.X, von.Y);
        var b = s.ZuBildschirm(bis.X, bis.Y);
        await Senden(s, new InputEventMouseMotion { Position = a, GlobalPosition = a });
        await Senden(s, new InputEventMouseButton { Position = a, GlobalPosition = a, ButtonIndex = MouseButton.Left, Pressed = true, ButtonMask = MouseButtonMask.Left });
        await Senden(s, new InputEventMouseMotion { Position = b, GlobalPosition = b, ButtonMask = MouseButtonMask.Left });
    }

    /// <summary>Ziehen zwischen zwei Bildschirmpunkten (für Fenster statt Spielfeld).</summary>
    private static async Task ZiehenPx(Hauptszene s, Vector2 von, Vector2 bis)
    {
        await Senden(s, new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = von, GlobalPosition = von, ButtonMask = MouseButtonMask.Left });
        await Senden(s, new InputEventMouseMotion { Position = bis, GlobalPosition = bis, ButtonMask = MouseButtonMask.Left });
        await Senden(s, new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = bis, GlobalPosition = bis });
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

    /// <summary>Taste nach Platz auf der Tastatur (^ links neben der 1, T-108).</summary>
    private static async Task TastePlatz(Hauptszene s, Key platz)
    {
        await Senden(s, new InputEventKey { PhysicalKeycode = platz, Pressed = true });
        await Senden(s, new InputEventKey { PhysicalKeycode = platz, Pressed = false });
    }

    private static async Task Taste(Hauptszene s, Key taste, bool strg = false)
    {
        await Senden(s, new InputEventKey { Keycode = taste, Pressed = true, CtrlPressed = strg });
        await Senden(s, new InputEventKey { Keycode = taste, Pressed = false, CtrlPressed = strg });
    }
}
