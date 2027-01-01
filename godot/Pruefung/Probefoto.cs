using Godot;
using Uprise.Core;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Pruefhilfe fuer das Team (nicht fuer Spieler): Mit "-- --probefoto=PFAD [--zoom=STUFE] [--beispiel]
/// [--beispielbau=NR] [--motel=STARTZAHL] [--menue] [--pausemenue] [--statik] [--verformung] [--auswahl=ID] [--boden] [--pause] [--raumbau=VON,BIS,STOCK] [--stunden=N] [--bohren=M,M] [--normal] [--geldansicht] [--verwaltung=REITER] [--haltestelle] [--forschen=ID] [--forschung] [--karte] [--stellplaetze=N] [--kontext=X,Y] [--inforeiter=N] [--tipp] [--erforscht=ID] [--baum] [--konten] [--zeige=X0,Y0,X1,Y1] [--geld=EURO]"
/// baut das Spiel ein Beispiel auf, speichert ein Bildschirmfoto und beendet sich. So lassen sich Ansicht und
/// Raster ohne Klicken pruefen.
/// </summary>
public static class Probefoto
{
    /// <summary>Startet Eingabeprobe oder Probefoto, wenn gewuenscht; true = eine Pruefhilfe laeuft (kein Hauptmenue).</summary>
    public static bool StartenFallsGewuenscht(Hauptszene szene, Verlauf verlauf, Kamera kamera)
    {
        var args = OS.GetCmdlineUserArgs();
        string? pfad = args.FirstOrDefault(a => a.StartsWith("--probefoto="))?["--probefoto=".Length..];
        string? bogen = args.FirstOrDefault(a => a.StartsWith("--portraitbogen="))?["--portraitbogen=".Length..];
        if (bogen is not null) { PortraitbogenSpeichern(bogen); szene.GetTree().Quit(); return true; }
        if (Eingabeprobe.Gewuenscht || pfad is not null)
        {
            // Pruefhilfen fassen die Tipps des Spielers nicht an; Tipp-Kaertchen nur mit --tipp.
            szene.Tipps.Pfad = "user://probe_tipps.cfg";
            szene.Tipps.Vergessen();
            szene.Tipps.SetzeAn(args.Contains("--tipp"));
        }
        if (Eingabeprobe.Gewuenscht)
        {
            _ = EingabeprobeUndEnde(szene, pfad);
            return true;
        }
        // --zeichenmessung=Stockwerke: Zeichenzeit bei einem großen Turm messen (Code-Prüfung 0.9, D-03).
        if (int.TryParse(args.FirstOrDefault(a => a.StartsWith("--zeichenmessung="))?["--zeichenmessung=".Length..], out int messStock))
        {
            _ = Zeichenmessung.Laufen(szene, messStock);
            return true;
        }
        if (pfad is null) return false;
        string? motel = args.FirstOrDefault(a => a.StartsWith("--motel="))?["--motel=".Length..];
        if (int.TryParse(motel, out int startzahl)) szene.NeuesMotel(startzahl);
        if (args.Contains("--beispiel")) BeispielBauen(szene, verlauf);
        string? laden = args.FirstOrDefault(a => a.StartsWith("--laden="))?["--laden=".Length..];
        if (laden is not null) Spielstand.Laden(szene.Welt, File.ReadAllText(laden));
        string? beispielbau = args.FirstOrDefault(a => a.StartsWith("--beispielbau="))?["--beispielbau=".Length..];
        if (int.TryParse(beispielbau, out int nummer)) szene.BeispielLaden(nummer);
        // --hochbau=Stockwerke[,kran]: Stahlturm mit Windverbänden neben dem Motel (Paket Hochbau, R45-1).
        if (args.FirstOrDefault(a => a.StartsWith("--hochbau="))?["--hochbau=".Length..].Split(',') is { } hoch)
        {
            szene.Welt.Forschung.AllesFrei = true;
            int etagen = int.Parse(hoch[0]);
            int von = (int)Math.Ceiling(szene.Bauwerk.Bauteile.Max(b => b.Ende.XMeter)) + 1, breite = (30 - von) / 3 * 3;
            Stahlturm.Bauen(szene.Bauwerk, etagen, von, breite, 3, etagen / 2, 1);
            for (int k = 0; k < etagen; k++)
                for (int x = von; x < von + breite; x += 3)
                    if (szene.Welt.Raumplan.Einrichten(k % 4 == 0 && x == von ? "gemeinschaftsbad" : "zimmer_einfach", x, x + 3, k, out _, imBau: true) is { } r)
                        szene.Welt.Raumplan.Fertigstellen(r.Id);
            szene.Welt.Kran.Setzen(hoch.Length > 1);
            szene.ZeigeGanzenBau();
        }
        // --bauformen: verwinkeltes Stahlhaus mit Überständen, Eckzimmern und Terrassen (Paket Bauformen, R47-1).
        if (args.Contains("--bauformen"))
        {
            Bauformenhaus.Bauen(szene.Welt);
            szene.ZeigeGanzenBau();
        }
        if (args.Contains("--pause")) szene.TempoSetzen(0);
        if (args.Contains("--boden")) szene.BodenZeigen(true);
        string? bohren = args.FirstOrDefault(a => a.StartsWith("--bohren="))?["--bohren=".Length..];
        if (bohren is not null)
            foreach (var m in bohren.Split(',')) if (int.TryParse(m, out int meter)) szene.Bauwerk.Grundstueck.Bohren(meter);
        string? graben = args.FirstOrDefault(a => a.StartsWith("--graben="))?["--graben=".Length..];
        if (int.TryParse(graben, out int grube)) szene.Bauwerk.Grundstueck.Graben(grube, grube + 3, 0, 3); // Grube 3 m × 3 m
        if (args.Contains("--haltestelle")) szene.Welt.Aussenanlagen.HaltestelleBauen(out _);
        var erforscht = args.Where(a => a.StartsWith("--erforscht=")).Select(a => a["--erforscht=".Length..]).ToArray();
        if (erforscht.Length > 0)
            szene.Welt.Forschung.Setzen(erforscht, System.Array.Empty<KeyValuePair<string, double>>(),
                System.Array.Empty<KeyValuePair<string, double>>(), System.Array.Empty<string>(), 0);
        // --keller=x,n: Abstellräume 3 m breit ab x, Geschoss −1 bis −n (Paket Welt und Untergrund, Teil C).
        if (args.FirstOrDefault(a => a.StartsWith("--keller=")) is { } keller
            && keller["--keller=".Length..].Split(',') is [var kellerXText, var kellerNText] && int.TryParse(kellerXText, out int kellerX) && int.TryParse(kellerNText, out int kellerN))
            for (int s = -1; s >= -kellerN; s--) if (szene.Welt.Raumplan.Einrichten("abstellraum", kellerX, kellerX + 3, s, out var kellerGrund) is null) GD.Print($"Keller {s}: {kellerGrund}");
        // --funde=n: n Funde (Arten der Reihe nach) liegen schon in der Sammlung (R31 Ausstellungsraum).
        if (args.FirstOrDefault(a => a.StartsWith("--funde=")) is { } fundeArg && int.TryParse(fundeArg["--funde=".Length..], out int fundeZahl))
        {
            var arten = szene.Welt.Funde.Regeln.Arten.Where(a => a.Ausstellbar).ToList();
            szene.Welt.Funde.Setzen(System.Array.Empty<(int, int)>(), System.Array.Empty<Uprise.Core.Welt.Fund>(),
                Enumerable.Range(0, fundeZahl).Select(i => new Uprise.Core.Welt.Fund(i + 1, arten[i % arten.Count].Id, i, -1)), fundeZahl + 1);
        }
        if (args.FirstOrDefault(a => a.StartsWith("--geld=")) is { } geld)
            szene.Welt.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Bau, "Probe", double.Parse(geld["--geld=".Length..]), null);
        foreach (var raumbau in args.Where(a => a.StartsWith("--raumbau=")).Select(a => a["--raumbau=".Length..]))
        {
            // --raumbau=VON,BIS,STOCK[,ART] (0.7b: Keller = Stock −1, z. B. technik_strom)
            var teile = raumbau.Split(',');
            if (teile.Length >= 3)
            {
                var angebot = szene.Welt.Raumbau.Anbieten(teile.Length > 3 ? teile[3] : "zimmer_einfach",
                    int.Parse(teile[0]), int.Parse(teile[1]), int.Parse(teile[2]));
                if (szene.Welt.Raumbau.Bauen(angebot, out var nein) is null) GD.Print($"Probefoto raumbau {raumbau}: {nein}");
            }
        }
        string? stunden = args.FirstOrDefault(a => a.StartsWith("--stunden="))?["--stunden=".Length..];
        if (double.TryParse(stunden, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double h))
            szene.ZeitVorspulen(h);
        // --schilder[=FARBE[,ZUSTAND]]: Paket Fassade (R38), Holzschild, Leuchtkasten und Neon-Dachschrift
        if (args.FirstOrDefault(a => a.StartsWith("--schilder")) is { } schilder)
        {
            var teile = schilder.Contains('=') ? schilder[(schilder.IndexOf('=') + 1)..].Split(',') : Array.Empty<string>();
            szene.SchilderProbe(teile.Length > 0 ? teile[0] : "rot", teile.Length > 1 ? double.Parse(teile[1], System.Globalization.CultureInfo.InvariantCulture) : 1);
        }
        if (args.Contains("--fensterzu")) szene.FensterZu();
        // --staub=X0,X1,TONNEN: Staubwolke wie beim Einsturz (Paket Klangwelt 25.12.2026)
        if (args.FirstOrDefault(a => a.StartsWith("--staub="))?["--staub=".Length..].Split(',').Select(s => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray() is [var sx0, var sx1, var st])
            szene.StaubProbe(sx0, sx1, st);
        if (args.Contains("--statik")) szene.StatikZeigen(true);
        if (args.Contains("--normal")) szene.StatikZeigen(false);
        if (args.Contains("--verformung")) szene.VerformungZeigen(true);
        string? auswahl = args.FirstOrDefault(a => a.StartsWith("--auswahl="))?["--auswahl=".Length..];
        if (int.TryParse(auswahl, out int id)) szene.Auswaehlen(id);
        // --schnee=cm: Schnee auf den Dächern (Paket Wetter, Teil C/F).
        if (args.FirstOrDefault(a => a.StartsWith("--schnee="))?["--schnee=".Length..] is { } schneeArg && double.TryParse(schneeArg, out double cm))
            szene.Welt.Schnee.Setzen(cm);
        // --wetter=regen|schnee|sturm|sonne: feste Wetterlage im Bild (Paket Wetter).
        if (args.FirstOrDefault(a => a.StartsWith("--wetter="))?["--wetter=".Length..] is { } wetterArg
            && System.Enum.TryParse<Uprise.Core.Wetter.Wetterlage>(wetterArg, true, out var lage)) szene.WetterErzwingen(lage);
        // --skylobby: Aufzug bis zum 4. Stock und eine Skylobby darüber, ohne Tragwerk (Norman R32, 22.12.2026).
        if (args.Contains("--skylobby"))
        {
            szene.Welt.Forschung.AllesFrei = true;
            for (int k = 0; k <= 4; k++)
                if (szene.Welt.Raumplan.Einrichten("aufzug", 15, 16, k, out _, imBau: true) is { } a) szene.Welt.Raumplan.Fertigstellen(a.Id);
            if (szene.Welt.Raumplan.Einrichten("skylobby", 16, 24, 4, out var nein, imBau: true) is { } s) szene.Welt.Raumplan.Fertigstellen(s.Id);
            else GD.Print($"Probefoto skylobby: {nein}");
        }
        // --profil=herberge:2[:1]: Profil mit Stufe (und Tagen unter der Grenze) und passenden 7 Tagen Nächten (Paket Spezialisierung).
        if (args.FirstOrDefault(a => a.StartsWith("--profil="))?["--profil=".Length..].Split(':') is { Length: >= 2 } prof && int.TryParse(prof[1], out int profStufe))
        {
            var art = szene.Welt.Profil.Regeln.Finde(prof[0]);
            int zimmer = new[] { 7, 13, 21 }[System.Math.Clamp(profStufe, 1, 3) - 1], andere = profStufe >= 3 ? 1 : 2;
            var tage = Enumerable.Range(1, 7).Select(t => new Uprise.Core.Spezialisierung.Profiltag(t, new System.Collections.Generic.Dictionary<string, int>
                { [art?.Klasse ?? "rucksack"] = zimmer - andere, [art?.Klasse == "standard" ? "rucksack" : "standard"] = andere })).ToList();
            szene.Welt.Profil.Laden(new Uprise.Core.Spezialisierung.Profilstand(art?.Id, profStufe, prof.Length > 2 && int.TryParse(prof[2], out int unter) ? unter : 0, tage));
        }
        // --ausstellen=n: die ersten n Funde aus dem Inventar in freie Plätze legen (Norman 22.12.2026).
        if (args.FirstOrDefault(a => a.StartsWith("--ausstellen=")) is { } ausArg && int.TryParse(ausArg["--ausstellen=".Length..], out int ausZahl))
            foreach (var r in szene.Welt.Raumplan.Raeume.ToList())
                for (int p = 0; p < szene.Welt.Funde.PlaetzeIn(r) && ausZahl > 0; p++, ausZahl--)
                    if (szene.Welt.Funde.Inventar.FirstOrDefault(f => szene.Welt.Funde.Art(f).Ausstellbar) is { } f) szene.Welt.Funde.Einlegen(r, p, f.Nr, out _);
        // --fundpopup=art: ein offener Fund dieser Art, das Pop-up geht auf (Norman 22.12.2026).
        if (args.FirstOrDefault(a => a.StartsWith("--fundpopup="))?["--fundpopup=".Length..] is { } popupArt)
        {
            szene.Welt.Funde.Setzen(System.Array.Empty<(int, int)>(), new[] { new Uprise.Core.Welt.Fund(1, popupArt, 12, -2) },
                System.Array.Empty<Uprise.Core.Welt.Fund>(), 2);
            szene.Ui.FundZeigen(szene.Welt.Funde);
        }
        // --leiste=unten: Bauleiste unten statt rechts; --baumenue: Baumenü aufklappen (Norman 22.12.2026).
        if (args.Contains("--leiste=unten")) szene.Ui.LeisteSetzen(false);
        if (args.Contains("--baumenue")) szene.Ui.Leiste.BaumenueUmschalten();
        // --rubrik=n: Icon n der Seitenleiste drücken (0 Bau, 1 Forschung, 2 Personal; Norman 22.12.2026).
        if (int.TryParse(args.FirstOrDefault(a => a.StartsWith("--rubrik="))?["--rubrik=".Length..], out int rubrik)) szene.Ui.Seite.Rubrik(rubrik);
        string? raum = args.FirstOrDefault(a => a.StartsWith("--raum="))?["--raum=".Length..];
        if (int.TryParse(raum, out int raumId)) szene.RaumAuswaehlen(raumId);
        string? inforeiter = args.FirstOrDefault(a => a.StartsWith("--inforeiter="))?["--inforeiter=".Length..];
        if (int.TryParse(inforeiter, out int ir)) szene.Ui.Info.Reiter = ir;
        string? anbieten = args.FirstOrDefault(a => a.StartsWith("--raumfenster="))?["--raumfenster=".Length..];
        if (anbieten?.Split(',').Select(int.Parse).ToArray() is [var rv, var rb, var rs]) szene.RaumAnbieten(rv, rb, rs);
        string? zoom = args.FirstOrDefault(a => a.StartsWith("--zoom="))?["--zoom=".Length..];
        if (int.TryParse(zoom, out int richtung))
        {
            var ziel = szene.GetViewport().GetVisibleRect().Size / 2;
            kamera.ZoomUm(richtung, ziel);
        }
        // --zeige=X0,Y0,X1,Y1 (Meter): Ausschnitt, z. B. den Keller (0.7b)
        string? zeige = args.FirstOrDefault(a => a.StartsWith("--zeige="))?["--zeige=".Length..];
        if (zeige?.Split(',').Select(double.Parse).ToArray() is [var zx0, var zy0, var zx1, var zy1])
        {
            var a0 = Mass.ZuPixel(zx0, zy1);
            var a1 = Mass.ZuPixel(zx1, zy0);
            kamera.Zeige(new Rect2(a0, a1 - a0));
        }
        // Paket Hochbau: --tragwerk klappt das Tragwerk-Menü auf, --beisturm drückt „Bei Sturm“ in der Statik-Ansicht.
        if (args.Contains("--tragwerk")) szene.WerkzeugSetzen(Werkzeug.Windverband);
        if (args.Contains("--beisturm")) szene.BeiSturmZeigen(true);
        if (args.Contains("--geldansicht")) szene.AnsichtSetzen(Ansicht.Geld);
        if (args.Contains("--zustandansicht")) szene.AnsichtSetzen(Ansicht.Zustand);
        if (args.Contains("--versorgungsansicht")) szene.AnsichtSetzen(Ansicht.Versorgung);
        if (args.Contains("--laermansicht")) szene.AnsichtSetzen(Ansicht.Laerm);
        if (args.Contains("--waermeansicht")) szene.AnsichtSetzen(Ansicht.Waerme);
        if (args.Contains("--naeheansicht")) szene.AnsichtSetzen(Ansicht.NaeheImbiss);
        if (args.Contains("--badansicht")) szene.AnsichtSetzen(Ansicht.NaeheBad);
        if (args.Contains("--schmutz")) // Stufe 0.6: Firma ab, Räume schmutzig, Sammelstelle läuft über
        {
            var w = szene.Welt;
            w.Sauberkeit.FirmaGebucht = false;
            foreach (var r in w.Raumplan.Raeume.Where(r => w.Sauberkeit.Betroffen(r))) w.Sauberkeit.Setzen(r.Id, r.Id % 2 == 0 ? 0.2 : 0.5);
            w.Muell.Setzen(24, 2, w.Kalender.Tag + 1);
            szene.AnsichtSetzen(Ansicht.Normal);
        }
        // Neue Gästeklassen (R39-1): --ruf=3.2 setzt den Ruf, --umbau=zimmer_standard macht ein Zimmer zu dieser Art.
        if (double.TryParse(args.FirstOrDefault(a => a.StartsWith("--ruf="))?["--ruf=".Length..], System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out double ruf))
            szene.Welt.Bewertung.Setzen(ruf, ruf, System.Array.Empty<Uprise.Core.Gaeste.Stimme>());
        foreach (var u in args.Where(a => a.StartsWith("--umbau=")))
            if (szene.Welt.Raumplan.Raeume.Where(r => szene.Welt.Raumplan.Katalog[r.ArtId].IstZimmer && r.ArtId != u["--umbau=".Length..]).OrderBy(r => r.Kaputt).FirstOrDefault() is { } zr)
                szene.Welt.Raumplan.Aendern(zr with { ArtId = u["--umbau=".Length..], Kaputt = false });
        if (args.Contains("--turmgross")) szene.Ui.Turm.GroesseSetzen(Uprise.Core.Oberflaeche.Uebersichtsgroesse.Gross);
        // Paket Heizarten (26.12.2026): --heizung=oel|gas|strom stellt alle Räume mit Wärme-Pflicht um, samt Kessel und Rohren.
        if (args.Contains("--stromnetz")) Stromnetz(szene.Welt);
        if (args.FirstOrDefault(a => a.StartsWith("--heizung="))?["--heizung=".Length..] is { } heizung) Heizen(szene.Welt, heizung);
        if (args.Contains("--erfolge")) // R41-1: drei wartende Belohnungen, Liste unter ★ offen
        {
            foreach (var stein in new[] { "zimmer_5", "stockwerke_2", "sterne_3" })
                szene.Welt.Belohnungen.Bereitlegen(szene.Welt.Meilensteine.Katalog.First(m => m.Id == stein), szene.Welt.Kalender.Tag);
            szene.Ui.Erfolge.Umschalten();
        }
        string? verwaltung = args.FirstOrDefault(a => a.StartsWith("--verwaltung="))?["--verwaltung=".Length..];
        if (int.TryParse(verwaltung, out int reiter)) szene.Ui.Verwaltung.Oeffnen(szene.Welt, reiter);
        if (args.Contains("--konten")) szene.Ui.Verwaltung.KontenZeigen(); // R28-2
        string? akte = args.FirstOrDefault(a => a.StartsWith("--akte="))?["--akte=".Length..]; // T-77
        if (int.TryParse(akte, out int person)) szene.Ui.Personalakte.Zeigen(szene.Welt, person);
        // Norman 30.12.2026: --pfad=ID hebt den Weg zu einer Forschung im Baum hervor.
        foreach (var f in args.Where(a => a.StartsWith("--forschen="))) szene.Welt.Forschung.EinreihenMitPfad(f["--forschen=".Length..], out _);
        if (args.Contains("--forschung")) szene.Ui.Forschung.Oeffnen(szene.Welt);
        if (args.Contains("--baum") != szene.Ui.Forschung.BaumSichtbar) szene.Ui.Forschung.BaumUmschalten();
        if (args.FirstOrDefault(a => a.StartsWith("--pfad="))?["--pfad=".Length..] is { } wegZu) szene.Ui.Forschung.PfadZeigen(wegZu);
        // Nachbargrundstücke (R44): --nachbarland=GEKAUFT öffnet die Karte mit dem nächsten Angebot.
        if (int.TryParse(args.FirstOrDefault(a => a.StartsWith("--nachbarland="))?["--nachbarland=".Length..], out int gekauft))
        {
            for (int i = 0; i < gekauft; i++)
            {
                szene.Welt.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Bau, "Probe", 20000, null);
                szene.Welt.Nachbarland.Kaufen(szene.Welt.Kalender.Tag, out _);
                szene.Welt.Nachbarland.NeuerTag(szene.Welt.Kalender.Tag + 10, new());
            }
            szene.Ui.KarteZeigen(szene.Welt, true);
            szene.Ui.Karte.Waehlen(Kartenansicht.Anlage.Nachbar);
        }
        if (args.Contains("--karte")) szene.Ui.KarteZeigen(szene.Welt, true);
        // Karte der Umgebung (R43): --umgebung=region|nachbarschaft[,Gästenächte]
        if (args.FirstOrDefault(a => a.StartsWith("--umgebung="))?["--umgebung=".Length..].Split(',') is { } umgebung)
        {
            szene.Welt.Umgebung.NeuerTag(szene.Welt.Kalender.Tag, umgebung.Length > 1 ? int.Parse(umgebung[1]) : 0, new());
            if (args.Contains("--anbinden")) szene.Welt.Ortsanbindung.Setzen(szene.Welt.Umgebung.Bekannte.Take(2).Select(o => o.Id));
            szene.Ui.KarteZeigen(szene.Welt, true);
            szene.Ui.Karte.StufeSetzen(umgebung[0] == "region" ? Kartenansicht.Kartenstufe.Region : Kartenansicht.Kartenstufe.Nachbarschaft);
            if (args.Contains("--anbinden") && szene.Welt.Umgebung.Bekannte.LastOrDefault(o => o.Art == Uprise.Core.Umgebung.Ortsart.Stadt) is { } stadt) szene.Ui.Karte.OrtWaehlen(stadt);
        }
        if (args.FirstOrDefault(a => a.StartsWith("--raumart="))?["--raumart=".Length..] is { } raumart) szene.Ui.Leiste.WaehleRaumart(raumart);
        if (args.Contains("--schweben")) // T-74: Anzeigen über Räumen
            foreach (var r in szene.Welt.Raumplan.Raeume.Take(3))
                szene.Welt.Kasse.Buchen(Uprise.Core.Geld.Buchungsgruppe.Zimmer, "Probe", r.Id % 2 == 0 ? 85 : -12, r.Id);
        if (args.Contains("--optionen")) { szene.Ui.Pausemenue.Visible = true; szene.Ui.OptionenZeigen(); } // T-65
        foreach (var s in args.Where(a => a.StartsWith("--stellplaetze="))) for (int i = 0; i < int.Parse(s["--stellplaetze=".Length..]); i++) szene.Welt.Aussenanlagen.StellplaetzeBauen(out _);
        if (args.Contains("--menue")) szene.Ui.Hauptmenue.Zeigen(true);
        if (args.Contains("--pausemenue")) szene.PausemenueOeffnen();
        string? kontext = args.FirstOrDefault(a => a.StartsWith("--kontext="))?["--kontext=".Length..];
        if (kontext?.Split(',').Select(k => double.Parse(k, System.Globalization.CultureInfo.InvariantCulture)).ToArray() is [var kx, var ky])
        {
            _ = KontextUndAufnehmen(szene, kx, ky, pfad);
            return true;
        }
        _ = args.Contains("--ziehbild") ? ZiehenUndAufnehmen(szene, verlauf, pfad) : Aufnehmen(szene, pfad);
        return true;
    }

    /// <summary>Rechtsklick an einer Stelle (Meter), dann das Bild mit offenem Kontextmenue.</summary>
    private static async Task KontextUndAufnehmen(Hauptszene szene, double x, double y, string pfad)
    {
        for (int i = 0; i < 3; i++) await szene.ToSignal(szene.GetTree(), SceneTree.SignalName.ProcessFrame);
        var p = szene.ZuBildschirm(x, y);
        szene.GetViewport().PushInput(new InputEventMouseMotion { Position = p, GlobalPosition = p });
        szene.GetViewport().PushInput(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = MouseButton.Right, Pressed = true });
        await Aufnehmen(szene, pfad);
    }

    /// <summary>Zeigt einen Traeger mitten im Aufziehen: Fangquadrat, Hilfslinie, Auflager-Dreiecke, Hinweis.</summary>
    private static async Task ZiehenUndAufnehmen(Hauptszene szene, Verlauf v, string pfad)
    {
        v.Setzen(BauteilArt.Stuetze, "holz", Punkt.AusMetern(30, 0), Punkt.AusMetern(30, 3), out _);
        v.Setzen(BauteilArt.Stuetze, "holz", Punkt.AusMetern(36, 0), Punkt.AusMetern(36, 3), out _);
        for (int i = 0; i < 3; i++) await szene.ToSignal(szene.GetTree(), SceneTree.SignalName.ProcessFrame);
        void Senden(InputEvent e) => szene.GetViewport().PushInput(e);
        var traeger = szene.Ui.KnopfMitte(Werkzeug.Traeger);
        Senden(new InputEventMouseButton { Position = traeger, ButtonIndex = MouseButton.Left, Pressed = true });
        Senden(new InputEventMouseButton { Position = traeger, ButtonIndex = MouseButton.Left, Pressed = false });
        var a = szene.ZuBildschirm(30.15, 3.1);
        var b = szene.ZuBildschirm(35.85, 3.15);
        Senden(new InputEventMouseMotion { Position = a });
        Senden(new InputEventMouseButton { Position = a, ButtonIndex = MouseButton.Left, Pressed = true });
        Senden(new InputEventMouseMotion { Position = b, ButtonMask = MouseButtonMask.Left });
        await Aufnehmen(szene, pfad);
    }

    private static async Task EingabeprobeUndEnde(Hauptszene szene, string? pfad)
    {
        try { await Eingabeprobe.Ausfuehren(szene); }
        catch (System.Exception ex)
        {
            // Ohne das bliebe die Probe still stehen: Niemand sieht den Fehler, das Spiel läuft endlos weiter.
            GD.Print($"PRUEFUNG FEHLER: abgebrochen – {ex}");
            szene.GetTree().Quit(1);
            return;
        }
        if (pfad is not null) await Aufnehmen(szene, pfad);
        else szene.GetTree().Quit();
    }

    private static async Task Aufnehmen(Hauptszene szene, string pfad)
    {
        // Pop-up: die Auswirkungen kommen erst nach kurzer Wartezeit.
        if (OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--fundpopup=")))
            await szene.ToSignal(szene.GetTree().CreateTimer(1.2), SceneTreeTimer.SignalName.Timeout);
        for (int i = 0; i < 5; i++)
            await szene.ToSignal(szene.GetTree(), SceneTree.SignalName.ProcessFrame);
        if (OS.GetCmdlineUserArgs().Contains("--neuigkeiten")) // T-223: Liste hinter dem Brief, alle Farben
        {
            szene.Ui.Infos.Melden("→ Handwerker zieht ein: Zimmer Einfach", UiBaukasten.Gut, 1, 1);
            szene.Ui.Infos.Melden("← Gast reist ab: Zimmer Standard", UiBaukasten.Textblass, 1, 1);
            szene.Ui.Infos.Melden("✗ Familie zieht weiter: kein Zimmer frei", UiBaukasten.Warnung);
            szene.Ui.Infos.Melden("Elektrik 1 ist erforscht", Infoanzeige.Nachricht);
            szene.Ui.Infos.Umschalten();
            await szene.ToSignal(szene.GetTree(), SceneTree.SignalName.ProcessFrame);
            await szene.ToSignal(szene.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        if (szene.Ui.Karte.Visible) // erst jetzt steht die Seitenleiste an ihrem Platz: Karte wie im Spiel noch einmal öffnen
        {
            var stufe = szene.Ui.Karte.Stufe;
            szene.Ui.KarteZeigen(szene.Welt, false);
            for (int i = 0; i < 3; i++) await szene.ToSignal(szene.GetTree(), SceneTree.SignalName.ProcessFrame);
            szene.Ui.KarteZeigen(szene.Welt, true);
            szene.Ui.Karte.StufeSetzen(stufe);
            for (int i = 0; i < 3; i++) await szene.ToSignal(szene.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        await szene.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var bild = szene.GetViewport().GetTexture().GetImage();
        bild.SavePng(pfad);
        GD.Print("Probefoto gespeichert: " + pfad);
        szene.GetTree().Quit();
    }

    /// <summary>Kleines Holzmotel mit zwei Stockwerken und Dachstuhl, dazu ein Stahl-/Stahlbetonrahmen.</summary>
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
        S(BauteilArt.Stuetze, "holz", M(8, 6), M(8, 8.5));   // steht auf der Decke
        S(BauteilArt.Stuetze, "holz", M(14, 6), M(14, 8.5));
        S(BauteilArt.Traeger, "holz", M(7, 8.5), M(15, 8.5)); // Kragarm 1 m links und rechts
        szene.Auswaehlen(11);
    }

    /// <summary>Emre: alle fünf Aufgaben × 8 Personen (Nr. 6 alt, Nr. 3/7 freundlich, Nr. 5 überlastet/müde) in einem Bild, 4-fach vergrößert.</summary>
    private static void PortraitbogenSpeichern(string pfad)
    {
        string[] rollen = { "rezeption", "hausmeister", "imbiss", "forscher", "reinigung" };
        const int je = 8, z = 4, w = Portraitmaler.Breite, h = Portraitmaler.Hoehe;
        var bild = Image.CreateEmpty(je * (w + 2) * z, rollen.Length * (h + 2) * z, false, Image.Format.Rgba8);
        bild.Fill(new Color("202428"));
        for (int r = 0; r < rollen.Length; r++)
            for (int i = 0; i < je; i++)
            {
                var a = Uprise.Core.Belegschaft.Aussehen.Aus(Uprise.Core.Belegschaft.Personalabteilung.AussehenFuer(r * 37 + i + 1));
                var p = Portraitmaler.Malen(a, rollen[r], i == 6, i == 7 || i == 3, i == 5);
                p.Resize(w * z, h * z, Image.Interpolation.Nearest);
                bild.BlitRect(p, new Rect2I(0, 0, w * z, h * z), new Vector2I(i * (w + 2) * z, r * (h + 2) * z));
            }
        bild.SavePng(pfad);
        GD.Print("Portraitbogen gespeichert: " + pfad);
    }

    /// <summary>Paket Stromnetz: alles erforscht, das Stromkabel im Erdgeschoss aus Starkstrom, eine Trafostation im Keller.</summary>
    private static void Stromnetz(Spielwelt w)
    {
        const int von = 10, bis = 15;
        w.Forschung.AllesFrei = true;
        if (w.Raumplan.Einrichten("trafostation", von, bis, Raumplan.KellerStockwerk, out var nein, imBau: true) is not { } trafo)
        {
            GD.Print($"Probefoto stromnetz: {nein}");
            return;
        }
        w.Raumplan.Fertigstellen(trafo.Id);
        foreach (var l in w.Leitungen.Fertige(Uprise.Core.Versorgung.Medium.Strom).Where(l => !l.IstSenkrecht && l.Start.Y > 0).ToList())
            w.Leitungen.MaterialTauschen(l.Id, "starkstrom");
        int links = w.Raumplan.Raeume.Where(r => r.Stockwerk < 0 && r.Id != trafo.Id).Select(r => r.BisM).DefaultIfEmpty(von).Min();
        w.Leitungen.Hinzufuegen(Uprise.Core.Versorgung.Leitung.Gerade(w.Leitungen.NaechsteId, Uprise.Core.Versorgung.Medium.Strom, "kupfer_dick",
            new Punkt(links * Punkt.ViertelJeMeter, 0), new Punkt(bis * Punkt.ViertelJeMeter, 0)));
    }

    /// <summary>Alle Räume mit Wärme-Pflicht auf Heizkörper, dazu Kessel im Technikraum, Öltank und Heizungsrohre in jeder Decke.</summary>
    private static void Heizen(Spielwelt w, string art)
    {
        w.Forschung.AllesFrei = true;
        var koerper = art == "strom" ? Heizkoerper.Strom : Heizkoerper.Rohr;
        var raeume = w.Raumplan.Raeume.Where(r => w.Heizung.BrauchtWaerme(r.ArtId)).ToList();
        foreach (var r in raeume) w.Raumplan.Aendern(r with { Ofen = false, Heizkoerper = koerper });
        if (koerper == Heizkoerper.Strom || w.Raumplan.Raeume.FirstOrDefault(r => r.ArtId == Einbauplan.Technikraum) is not { } technik) return;
        w.Einbauten.Setzen(technik.Id, new[] { new Einbau(art == "gas" ? "gaskessel" : "oelkessel") });
        int ende = w.Raumplan.Raeume.Max(r => r.BisM);
        if (art != "gas" && w.Raumplan.Einrichten("oeltank", ende, ende + 2, 0, out _, imBau: true) is { } tank) w.Raumplan.Fertigstellen(tank.Id);
        void Rohr(int x0, int y0, int x1, int y1) => w.Leitungen.Hinzufuegen(Uprise.Core.Versorgung.Leitung.Gerade(w.Leitungen.NaechsteId,
            Uprise.Core.Versorgung.Medium.Waerme, "heizrohr_kupfer", new Punkt(x0 * Punkt.ViertelJeMeter, y0 * Punkt.ViertelJeMeter), new Punkt(x1 * Punkt.ViertelJeMeter, y1 * Punkt.ViertelJeMeter)));
        int hoehe = w.Raumplan.Katalog.RaumhoeheM, oben = raeume.Max(r => r.Stockwerk), steig = technik.VonM + 2;
        for (int k = 0; k <= oben; k++)
        {
            Rohr(technik.VonM, (k + 1) * hoehe, raeume.Where(r => r.Stockwerk == k).Select(r => r.BisM).DefaultIfEmpty(ende).Max(), (k + 1) * hoehe);
            Rohr(steig, k * hoehe, steig, (k + 1) * hoehe);
        }
    }
}
