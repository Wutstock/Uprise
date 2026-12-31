using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Belegschaft;
using Uprise.Core.Boden;
using Uprise.Core.Gaeste;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using Uprise.Core.Versorgung;
using Uprise.Core.Wissen;

namespace Uprise.Core.Welt;

/// <summary>Spielwelt: neues Motel, Sandkasten, Laden, Hotelname, Spielkennung (ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public sealed partial class Spielwelt
{
    /// <summary>Neues Motelspiel: 30-m-Grundstueck mit Moorlinse, Startmotel, Fruehling Tag 1, 8:00, Startgeld nach Schwierigkeit.</summary>
    /// <param name="name">Name des Hauses aus dem Hauptmenue; leer = Zufallsvorschlag (T-40).</param>
    /// <param name="fundament">Fundament-Modus (Norman 11.12.2026, T-118): kein eigenes Speichern und Laden.</param>
    public void NeuesMotel(int startzahl, Schwierigkeit? grad = null, string? name = null, bool fundament = false)
    {
        Leeren();
        FundamentModus = fundament;
        SpielKennung = NeueKennung();
        Hotelname = Welt.Hotelname.Bereinigen(name, NamensVorschlag(startzahl));
        GradSetzen(grad ?? Schwierigkeit.Normal());
        Kasse.Leeren(Schwierigkeit.Startgeld, unbegrenzt: false);
        Pleite.OhnePleite = Schwierigkeit.OhnePleite;
        Bauwerk.Grundstueck.BodenSetzen(Startmotel.Grundstueck(_start, startzahl));
        Startmotel.Bauen(Bauwerk, _start);
        Startmotel.Abnutzen(Bauwerk, _start);
        Startmotel.RaeumeEinrichten(Raumplan, _start);
        Versorgung.Haus.Setzen(Startmotel.HausanschlussOrt(_start));
        Startmotel.LeitungenVerlegen(Leitungen, _start);
        Heizung.OefenEinbauen();
        Personal.Startteam(_start.Startteam);
        Personal.NeueBewerber(Kalender);
        Beginnen(Spielart.Motel);
        Gaeste.Beginnen();
    }

    /// <summary>Zufallsvorschlag fuer den Namen („Pension Seeblick“).</summary>
    public string NamensVorschlag(int zahl) => Welt.Hotelname.Vorschlag(_start, zahl);

    /// <summary>Name nach dem Laden setzen (alte Staende ohne Namen heissen „Motel“).</summary>
    public void HotelnameSetzen(string? name) => Hotelname = Welt.Hotelname.Bereinigen(name, Welt.Hotelname.Ohne);

    /// <summary>Leerer Bau-Sandkasten wie in Stufe 0.3 (64 m, Fels).</summary>
    public void Sandkasten()
    {
        Leeren();
        SpielKennung = NeueKennung();
        Bauwerk.Grundstueck.BodenSetzen(Bodenkarte.Einheitlich(Bauwerk.Regeln.Bodenarten[^1].Id));
        Kasse.Leeren(0, unbegrenzt: true);
        Versorgung.Haus.Setzen(new Punkt(0, Raster.StockwerkMeter * Punkt.ViertelJeMeter));
        Beginnen(Spielart.Sandkasten);
    }

    /// <summary>Nach dem Laden eines Spielstands (<see cref="Spielstand"/>).</summary>
    public void Geladen(Spielart art, Schwierigkeit grad, bool fundament = false)
    {
        GradSetzen(grad);
        FundamentModus = fundament && art == Spielart.Motel;
        if (art == Spielart.Motel)
        {
            Personal.Startteam(_start.Startteam); // aeltere Staende ohne Personal; Spielstand setzt danach das echte Team
            Personal.NeueBewerber(Kalender);
        }
        Beginnen(art);
        Gaeste.Beginnen();
        Technik.Neu();
    }

    private void GradSetzen(Schwierigkeit grad)
    {
        Schwierigkeit = grad;
        Kredit.Grad = grad;
        Betriebskosten.Grad = grad;
        Pleite.Grad = grad;
        Gaeste.Zahlungsfaktor = grad.Zahlungsbereitschaft;
        Gaeste.Ansprueche = grad.Ansprueche;
    }

    /// <summary>
    /// Fundament-Modus (Norman 11.12.2026, T-118): Das Spiel speichert nur selbst, der Spieler kann weder speichern noch
    /// einen alten Stand laden – jede Entscheidung bleibt stehen. Nur im Motelspiel.
    /// </summary>
    public bool FundamentModus { get; private set; }

    public void SpielKennungSetzen(string? kennung) => SpielKennung = string.IsNullOrWhiteSpace(kennung) ? "alt" : kennung;

    private static string NeueKennung() => Guid.NewGuid().ToString("N")[..6];

    private void Leeren()
    {
        FundamentModus = false;
        Warnungen.Leeren();
        Bauwerk.Leeren(1, 1, 1);
        Raumplan.Leeren();
        Baufirma.Leeren();
        Leitungen.Leeren();
        Versorgung.SicherungenSetzen(Array.Empty<int>());
        Heizung.KaltSetzen(Array.Empty<int>());
        Sauberkeit.Leeren();
        Reinigung.Leeren();
        Muell.Leeren();
        Stimmungsfolgen.Leeren();
        Verlauf.Leeren();
        Kredit.Setzen(0);
        Pleite.Zuruecksetzen();
        Berichte.Leeren();
        Personal.Leeren();
        Forschung.Leeren();
        Gaeste.Leeren();
        Meilensteine.Zuruecksetzen();
        Raumanzeigen.Zuruecksetzen();
        Gaeste.Markt.PreiseSetzen(Array.Empty<KeyValuePair<string, double>>());
        Bewertung.Leeren();
        Profil.Laden(null);
        Reklame.Setzen(Array.Empty<Schild>());
        Umgebung.Laden(null);
        Nachbarland.Laden(null);
        Ortsanbindung.Setzen(Array.Empty<int>());
        KlassenGemeldet.Clear(); // Neue Gästeklassen (R39-1)
        Belohnungen.Leeren(); // R41-1
        LetzterEinsturzTag = 1;
        Kran.Setzen(false); // Paket Hochbau
        Wind.SchonhoeheM = 0;
        Aussenanlagen.Setzen(0, 0, false);
        Bauwerk.Spielminuten = Bauwerk.Regeln.StartStunde * 60;
    }

    private void Beginnen(Spielart art)
    {
        Art = art;
        Gaeste.Aktiv = art == Spielart.Motel;
        Gaeste.RufWirkt = art == Spielart.Motel;
        Forschung.AllesFrei = art != Spielart.Motel;
        Raumplan.PauschalSetzen(art == Spielart.Sandkasten);
        Baufirma.Sofort = art == Spielart.Sandkasten;
        Zeit.Zuruecksetzen();
        Zeit.SetzeTempo(0);
        Zeit.NachAenderung();
        Neubeginn?.Invoke();
    }
}
