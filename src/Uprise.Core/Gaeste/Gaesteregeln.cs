namespace Uprise.Core.Gaeste;

/// <summary>Ein Zimmertyp fuer Gaeste: Grundpreis je Nacht und Grundkomfort (Zahlenpaket 8.1).</summary>
public sealed record Zimmertyp(string Art, double Grundpreis, double Komfort);

/// <summary>Gewichte des Wohlfuehlens, zusammen 100 (Zahlenpaket 9.2).</summary>
public sealed record Gewichte(double Komfort, double Ruhe, double Anbindung, double Internet, double Soziales, double Freizeit,
    double Gesundheit, double PreisLeistung);

/// <summary>Was eine anspruchsvolle Klasse freischaltet (R39-1, Norman 25.12.2026): Ruf und passendes Angebot.</summary>
/// <param name="Zimmer">Mindestens ein fertiges Zimmer einer dieser Arten …</param>
/// <param name="ZimmerAbStockwerk">… auf diesem Stockwerk oder höher (VIP: ab dem 4. Stock).</param>
/// <param name="Raeume">Diese Räume müssen fertig stehen (z. B. Restaurant, Skylobby).</param>
public sealed record Freischaltung(double Ruf, IReadOnlyList<string> Zimmer, int ZimmerAbStockwerk, IReadOnlyList<string> Raeume);

/// <summary>Anreise einer anspruchsvollen Klasse: Gäste je Tag (vor Bewertung, Jahreszeit, Ruf, Wetter) und Ankunftszeit.</summary>
public sealed record Klassenanreise(double JeTag, int VonStunde, int BisStunde);

/// <summary>VIP und Presse (Konzept Gästeklassen 3): Ruf-Änderung bei zufriedener bzw. unzufriedener Abreise.</summary>
public sealed record Presse(double GutAb, double RufPlus, double SchlechtUnter, double RufMinus)
{
    public double Wirkung(double zufriedenheit) => zufriedenheit >= GutAb ? RufPlus : zufriedenheit < SchlechtUnter ? -RufMinus : 0;
}

/// <summary>Eine Gaesteklasse (Zahlenpaket 8.1): Zahlungsbereitschaft je Zimmerart, Aufenthalt, Gewichte.
/// Anspruchsvolle Klassen (Geschäftsreise, Premium, VIP) haben dazu Freischaltung und eigene Anreise.</summary>
public sealed record Gaesteklasse(string Id, string Name, string Mehrzahl, IReadOnlyDictionary<string, double> Faktoren,
    int NaechteMin, int NaechteMax, Gewichte Gewichte, Freischaltung? Freischaltung = null, Klassenanreise? Anreise = null,
    int ZimmerAbStockwerk = 0, Presse? Presse = null)
{
    public double Faktor(string art) => Faktoren.GetValueOrDefault(art);

    /// <summary>Nimmt dieser Gast das Zimmer überhaupt (Faktor > 0, hoch genug)? Bauplan Gästeklassen, Teil D.</summary>
    public bool Nimmt(string art, int stockwerk) => Faktor(art) > 0 && stockwerk >= ZimmerAbStockwerk;

    /// <summary>Kommt nur nach Freischaltung (R39-1).</summary>
    public bool Anspruchsvoll => Freischaltung is not null;
}

/// <summary>Alle Gaeste-Zahlen aus <c>Daten/gaeste.json</c> (Bauplan 0.4, Abschnitt 11).</summary>
public sealed class Gaesteregeln
{
    public IReadOnlyList<Zimmertyp> Zimmer { get; init; } = Array.Empty<Zimmertyp>();
    public double GroesserJeMeter { get; init; } = 0.05;
    public double GroesserHoechstens { get; init; } = 0.25;
    public double KomfortJeMeter { get; init; } = 4;
    public double TiefstpreisAnteil { get; init; } = 0.4;
    public double MangelhaftHoechstens { get; init; } = 30;
    public int ZimmerJeBad { get; init; } = 4;

    /// <summary>Bad nach Größe (Norman 11.12.2026, R14-1): ab dieser Breite <see cref="ZimmerJeBad"/> Zimmer,
    /// je Meter mehr eines mehr, höchstens <see cref="ZimmerJeBadHoechstens"/>.</summary>
    public int BadGrundbreiteM { get; init; } = 3;

    public int ZimmerJeBadHoechstens { get; init; } = 8;

    /// <summary>Wie viele Zimmer ein Bad dieser Breite versorgt.</summary>
    public int ZimmerFuerBad(int breiteM) => Math.Clamp(ZimmerJeBad + breiteM - BadGrundbreiteM, ZimmerJeBad, ZimmerJeBadHoechstens);
    public IReadOnlyList<Gaesteklasse> Klassen { get; init; } = Array.Empty<Gaesteklasse>();
    public AnreiseDto Anreise { get; init; } = new();
    public RezeptionDto Rezeption { get; init; } = new();
    public int AbreiseStunde { get; init; } = 10;
    public ImbissDto Imbiss { get; init; } = new();

    /// <summary>Restaurant (Bauplan 0.9 Teil C): Anteil, Umsatz, Ware je Gast und Küchenkräfte je Restaurant.</summary>
    public RestaurantDto Restaurant { get; init; } = new();

    /// <summary>Aussicht höherer Zimmer (Bauplan 0.9 Teil D).</summary>
    public Aussicht Aussicht { get; init; } = new();

    /// <summary>Reichweite und Nähe-Bonus je Dienst (Bauplan 0.7, Teil B): Raumart → Werte.</summary>
    public IReadOnlyDictionary<string, NaeheDto> Naehe { get; init; } = new Dictionary<string, NaeheDto>();

    /// <summary>Plätze, Bedienzeit und Stoßzeiten je Dienst (Bauplan 0.7, Teil C): Raumart → Werte.</summary>
    public IReadOnlyDictionary<string, DienstDto> Dienste { get; init; } = new Dictionary<string, DienstDto>();

    /// <summary>Warten und Geduld (Bauplan 0.7, Teil C; Konzept L3).</summary>
    public WartenDto Warten { get; init; } = new();

    /// <summary>Lebenszeichen im Bild: Fensterlicht, Seufzer, sichtbare Schlange (Bauplan 0.7, Teil E).</summary>
    public LebenDto Leben { get; init; } = new();
    public AnbindungDto Anbindung { get; init; } = new();

    public TiefgarageDto Tiefgarage { get; init; } = new();
    public SozialesDto Soziales { get; init; } = new();
    public RufDto Ruf { get; init; } = new();
    public double Neutral { get; init; } = 50;
    public BewertungDto Bewertung { get; init; } = new();
    public double RufJeTag { get; init; } = 0.05;
    public AussenDto Aussenanlagen { get; init; } = new();

    public Zimmertyp? ZimmerVon(string art) => Zimmer.FirstOrDefault(z => z.Art == art);

    public Gaesteklasse Klasse(string id) => Klassen.First(k => k.Id == id);

    public static Gaesteregeln Standard() => AusJson(Datenquelle.Text("gaeste.json"));

    public static Gaesteregeln AusJson(string json)
    {
        var d = Datenquelle.Json<DateiDto>(json);
        return new Gaesteregeln
        {
            Zimmer = d.Zimmer.Select(z => new Zimmertyp(z.Art, z.Grundpreis, z.Komfort)).ToList(),
            GroesserJeMeter = d.GroesserJeMeter,
            GroesserHoechstens = d.GroesserHoechstens,
            KomfortJeMeter = d.KomfortJeMeter,
            TiefstpreisAnteil = d.TiefstpreisAnteil,
            MangelhaftHoechstens = d.MangelhaftHoechstens,
            ZimmerJeBad = d.ZimmerJeBad,
            BadGrundbreiteM = d.BadGrundbreiteM,
            ZimmerJeBadHoechstens = d.ZimmerJeBadHoechstens,
            Klassen = d.Klassen.Select(k => new Gaesteklasse(k.Id, k.Name, k.Mehrzahl, k.Faktoren, k.NaechteMin, k.NaechteMax,
                new Gewichte(k.Gewichte.Komfort, k.Gewichte.Ruhe, k.Gewichte.Anbindung, k.Gewichte.Internet, k.Gewichte.Soziales,
                    k.Gewichte.Freizeit, k.Gewichte.Gesundheit, k.Gewichte.PreisLeistung),
                k.Freischaltung is { } f ? new Freischaltung(f.Ruf, f.Zimmer, f.ZimmerAbStockwerk, f.Raeume) : null,
                k.Anreise is { } a ? new Klassenanreise(a.JeTag, a.VonStunde, a.BisStunde) : null,
                k.Freischaltung?.ZimmerAbStockwerk ?? 0,
                k.Presse is { } p ? new Presse(p.GutAb, p.RufPlus, p.SchlechtUnter, p.RufMinus) : null)).ToList(),
            Anreise = d.Anreise,
            Rezeption = d.Rezeption,
            AbreiseStunde = d.AbreiseStunde,
            Imbiss = d.Imbiss,
            Restaurant = d.Restaurant,
            Aussicht = d.Aussicht,
            Naehe = d.Naehe,
            Dienste = d.Dienste,
            Warten = d.Warten,
            Leben = d.Leben,
            Anbindung = d.Anbindung,
            Tiefgarage = d.Tiefgarage,
            Soziales = d.Soziales,
            Ruf = d.Ruf,
            Neutral = d.Neutral,
            Bewertung = d.Bewertung,
            RufJeTag = d.RufJeTag,
            Aussenanlagen = d.Aussenanlagen,
        };
    }

    public sealed class AnreiseDto
    {
        public double ZufallsgaesteJeTag { get; set; } = 1;
        public double ZufallsRucksackAnteil { get; set; } = 0.5;
        public List<int> Busse { get; set; } = new() { 8, 12, 16, 20 };
        public List<int> BusseStufe2 { get; set; } = new() { 8, 11, 14, 17, 20 };
        public double JeBus { get; set; } = 0.8;
        public double Stufe2Mehr { get; set; } = 0.1;
        public double BusRucksackAnteil { get; set; } = 0.9;
        public double JeStellplatzUndTag { get; set; } = 0.3;

        /// <summary>Stufe 0.9b (R27, Norman 19.12.2026): Den Turm sieht man von weitem – je Stockwerk ab
        /// <see cref="TurmAbStockwerk"/> mehr Zufallsgäste am Tag, höchstens <see cref="TurmHoechstens"/>.</summary>
        public int TurmAbStockwerk { get; set; } = 2;
        public double TurmJeStockwerk { get; set; } = 0.5;
        public double TurmHoechstens { get; set; } = 15;

        /// <summary>N-3 (Norman 26.12.2026): Ein echtes Hochhaus lockt mehr Gäste – ab diesem Stockwerk zählt jedes
        /// <see cref="TurmHochJeStockwerk"/> statt <see cref="TurmJeStockwerk"/>.</summary>
        public int TurmHochAbStockwerk { get; set; } = 5;
        public double TurmHochJeStockwerk { get; set; } = 2.5;

        /// <summary>Zusätzliche Zufallsgäste am Tag für ein Haus bis zu diesem Stockwerk (0 = Erdgeschoss).</summary>
        public double Turmgaeste(int hoechstesStockwerk)
        {
            int hoch = Math.Max(0, hoechstesStockwerk - TurmHochAbStockwerk + 1);
            int niedrig = Math.Max(0, hoechstesStockwerk - TurmAbStockwerk + 1 - hoch);
            return Math.Min(TurmHoechstens, niedrig * TurmJeStockwerk + hoch * TurmHochJeStockwerk);
        }

        public List<double> Bewertung { get; set; } = new() { 0.6, 0.8, 1.0, 1.25, 1.5 };
        public List<double> Jahreszeit { get; set; } = new() { 1.0, 1.3, 0.9, 0.6 };
    }

    public sealed class RezeptionDto
    {
        public int VonStunde { get; set; } = 6;
        public int BisStunde { get; set; } = 22;
        public int CheckinsJeKraft { get; set; } = 12;
    }

    public class ImbissDto
    {
        public double Anteil { get; set; } = 0.6;
        public double Umsatz { get; set; } = 10;
        public double Wareneinsatz { get; set; } = 5;
    }

    public sealed class RestaurantDto : ImbissDto
    {
        public RestaurantDto()
        {
            Anteil = 0.7;
            Umsatz = 25;
            Wareneinsatz = 9;
        }

        public int KraefteJeRaum { get; set; } = 2;
    }

    /// <summary>Plätze je Meter Breite, Bedienzeit (Spielminuten) und Stoßzeiten als [von, bis] in Stunden.</summary>
    public sealed class DienstDto
    {
        public double PlaetzeJeMeter { get; set; } = 1;
        public double BedienMinuten { get; set; } = 20;
        public List<double[]> Zeiten { get; set; } = new();
    }

    /// <summary>
    /// Warten (Konzept L3): bis <see cref="OkMinuten"/> nichts, bis <see cref="AufgebenMinuten"/> wachsend bis
    /// <see cref="AbzugBis"/> Punkte, danach gibt der Gast auf (<see cref="AufgegebenAbzug"/>). Geduld je Gästeklasse (M6).
    /// </summary>
    public sealed class WartenDto
    {
        public double OkMinuten { get; set; } = 15;
        public double AufgebenMinuten { get; set; } = 45;
        public double AbzugBis { get; set; } = 10;
        public double AufgegebenAbzug { get; set; } = 10;
        public double MinutenJeWegmeter { get; set; } = 0.1;
        public Dictionary<string, double> Geduld { get; set; } = new();

        /// <summary>Abzug für eine Wartezeit (schon durch die Geduld geteilt).</summary>
        public double Abzug(double minuten) => minuten <= OkMinuten ? 0
            : AbzugBis * Math.Min(1, (minuten - OkMinuten) / Math.Max(1e-9, AufgebenMinuten - OkMinuten));
    }

    /// <summary>
    /// Lebenszeichen (Bauplan 0.7, Abschnitt 8) und Tag und Nacht (OF-079, Norman R4-2): Sonnenauf- und -untergang je
    /// Jahreszeit; belegte Zimmer leuchten ab kurz vor Sonnenuntergang, gehen zwischen <see cref="SchlafenVon"/> und
    /// <see cref="SchlafenBis"/> Uhr schlafen (nur <see cref="NachtAnAnteil"/> bleibt gedimmt an), wachen in den
    /// <see cref="AufwachenVorAufgang"/> Stunden vor Sonnenaufgang auf. Seufzer ab den OK-Minuten des Wartens;
    /// höchstens <see cref="SchlangeSichtbar"/> Wartende im Bild, der Rest als „+N“.
    /// </summary>
    public sealed class LebenDto
    {
        public Dictionary<string, double> Aufgang { get; set; } = new() { ["fruehling"] = 6.5, ["sommer"] = 5, ["herbst"] = 7, ["winter"] = 8 };
        public Dictionary<string, double> Untergang { get; set; } = new() { ["fruehling"] = 19.5, ["sommer"] = 21.5, ["herbst"] = 18.5, ["winter"] = 16.5 };
        public double Daemmerung { get; set; } = 1;
        public double NachtDunkel { get; set; } = 0.55;
        public double SchlafenVon { get; set; } = 22;
        public double SchlafenBis { get; set; } = 25;
        public double NachtAnAnteil { get; set; } = 0.15;
        public double AufwachenVorAufgang { get; set; } = 2;
        public int SchlangeSichtbar { get; set; } = 6;

        /// <summary>Paket Figuren und Zimmer (R41-2): Abschiedsgeste ab/unter dieser Zufriedenheit, so lange sichtbar (Annahme Z-2).</summary>
        public double FreuenAb { get; set; } = 65;
        public double AergernUnter { get; set; } = 40;
        public double GesteSekunden { get; set; } = 4;

        /// <summary>Ansicht „Nähe“ (Teil F): ab diesem Anteil grün bzw. gelb, darunter rot.</summary>
        public double NaeheNah { get; set; } = 0.66;
        public double NaeheMittel { get; set; } = 0.33;
    }

    /// <summary>Reichweite eines Dienstes in Wegmetern: Grundwert in Mindestbreite, je Meter mehr dazu; Bonus bei voller Nähe.</summary>
    public sealed class NaeheDto
    {
        public double GrundWegmeter { get; set; }
        public double JeMeter { get; set; }
        public double Bonus { get; set; }
    }

    public sealed class AnbindungDto
    {
        public double Ohne { get; set; } = 20;
        public double Haltestelle { get; set; } = 50;
        public double HaltestelleStufe2 { get; set; } = 65;
        public double Parkplatz { get; set; } = 15;

        /// <summary>Stellplatz in der Tiefgarage (Paket Welt und Untergrund, Teil E): zählt mehr als einer draußen.</summary>
        public double Tiefgarage { get; set; } = 25;
    }

    /// <summary>Tiefgarage (Teil E): ein Stellplatz je 2 m, Parkservice hebt den Komfort aller Gäste.</summary>
    public sealed class TiefgarageDto
    {
        public double MeterJeStellplatz { get; set; } = 2;
        public double ParkserviceKomfort { get; set; } = 5;
    }

    /// <summary>Ruf wirkt (Stufe 0.6, Teil J): mehr Gäste und höhere Zahlungsbereitschaft bei gutem Ruf.</summary>
    public sealed class RufDto
    {
        public double Mitte { get; set; } = 2.5;
        public double JeHalberStern { get; set; } = 0.05;
        public double BereitschaftAb { get; set; } = 3;
        public double BereitschaftJeStern { get; set; } = 0.05;

        /// <summary>Faktor auf die Zahl der Gäste: Ruf 4 → 1,15; Ruf 2 → 0,95.</summary>
        public double Gaeste(double ruf) => Math.Max(0, 1 + JeHalberStern * (ruf - Mitte) / 0.5);

        /// <summary>Faktor auf die Zahlungsbereitschaft: Ruf 4 → 1,05; bis 3 Sterne 1.</summary>
        public double Bereitschaft(double ruf) => 1 + BereitschaftJeStern * Math.Max(0, ruf - BereitschaftAb);
    }

    public sealed class SozialesDto
    {
        public double OhneImbiss { get; set; } = 35;
        public double MitImbiss { get; set; } = 75;
        public double MitRestaurant { get; set; } = 90;
    }

    public sealed class BewertungDto
    {
        public List<double> Zufriedenheit { get; set; } = new() { 0, 30, 50, 65, 80, 100 };
        public List<double> Sterne { get; set; } = new() { 1, 2, 3, 4, 5, 5 };
        public int Tage { get; set; } = 3;
        public double Start { get; set; } = 2.0;
    }

    public sealed class AussenDto
    {
        public double Haltestelle { get; set; } = 400;
        public double HaltestelleStufe2 { get; set; } = 800;
        public double HaltestelleUnterhalt { get; set; } = 2;
        public double ParkplatzErste4 { get; set; } = 300;
        public double ParkplatzJe4 { get; set; } = 200;
        public int ParkplatzHoechstens { get; set; } = 20;
        public double StellplatzUnterhalt { get; set; } = 0.5;
    }

    private sealed class DateiDto
    {
        public List<ZimmerDto> Zimmer { get; set; } = new();
        public double GroesserJeMeter { get; set; } = 0.05;
        public double GroesserHoechstens { get; set; } = 0.25;
        public double KomfortJeMeter { get; set; } = 4;
        public double TiefstpreisAnteil { get; set; } = 0.4;
        public double MangelhaftHoechstens { get; set; } = 30;
        public int ZimmerJeBad { get; set; } = 4;
        public int BadGrundbreiteM { get; set; } = 3;
        public int ZimmerJeBadHoechstens { get; set; } = 8;
        public List<KlasseDto> Klassen { get; set; } = new();
        public AnreiseDto Anreise { get; set; } = new();
        public RezeptionDto Rezeption { get; set; } = new();
        public int AbreiseStunde { get; set; } = 10;
        public ImbissDto Imbiss { get; set; } = new();
        public RestaurantDto Restaurant { get; set; } = new();
        public Aussicht Aussicht { get; set; } = new();
        public Dictionary<string, NaeheDto> Naehe { get; set; } = new();
        public Dictionary<string, DienstDto> Dienste { get; set; } = new();
        public WartenDto Warten { get; set; } = new();
        public LebenDto Leben { get; set; } = new();
        public AnbindungDto Anbindung { get; set; } = new();
        public TiefgarageDto Tiefgarage { get; set; } = new();
        public SozialesDto Soziales { get; set; } = new();
        public RufDto Ruf { get; set; } = new();
        public double Neutral { get; set; } = 50;
        public BewertungDto Bewertung { get; set; } = new();
        public double RufJeTag { get; set; } = 0.05;
        public AussenDto Aussenanlagen { get; set; } = new();
    }

    private sealed class ZimmerDto
    {
        public string Art { get; set; } = "";
        public double Grundpreis { get; set; }
        public double Komfort { get; set; }
    }

    private sealed class KlasseDto
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Mehrzahl { get; set; } = "";
        public Dictionary<string, double> Faktoren { get; set; } = new();
        public int NaechteMin { get; set; } = 1;
        public int NaechteMax { get; set; } = 3;
        public GewichteDto Gewichte { get; set; } = new();
        public FreischaltungDto? Freischaltung { get; set; }
        public KlassenanreiseDto? Anreise { get; set; }
        public PresseDto? Presse { get; set; }
    }

    private sealed class FreischaltungDto
    {
        public double Ruf { get; set; }
        public List<string> Zimmer { get; set; } = new();
        public int ZimmerAbStockwerk { get; set; }
        public List<string> Raeume { get; set; } = new();
    }

    private sealed class KlassenanreiseDto
    {
        public double JeTag { get; set; }
        public int VonStunde { get; set; } = 9;
        public int BisStunde { get; set; } = 21;
    }

    private sealed class PresseDto
    {
        public double GutAb { get; set; } = 65;
        public double RufPlus { get; set; } = 0.05;
        public double SchlechtUnter { get; set; } = 50;
        public double RufMinus { get; set; } = 0.1;
    }

    private sealed class GewichteDto
    {
        public double Komfort { get; set; }
        public double Ruhe { get; set; }
        public double Anbindung { get; set; }
        public double Internet { get; set; }
        public double Soziales { get; set; }
        public double Freizeit { get; set; }
        public double Gesundheit { get; set; }
        public double PreisLeistung { get; set; }
    }
}
