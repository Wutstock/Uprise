using System.Text.Json;
using System.Text.Json.Serialization;
using Uprise.Core.Belegschaft;
using Uprise.Core.Boden;
using Uprise.Core.Gaeste;
using Uprise.Core.Geld;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core;

/// <summary>Spielstand: Baufirma, Leitungen, Räume, Einbauten (aus Spielstand.cs ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public static partial class Spielstand
{
    private sealed class BaufirmaDto
    {
        public int NaechsteId { get; set; }
        public int NaechsteGeplanteId { get; set; }
        public List<AuftragDto> Auftraege { get; set; } = new();

        public static BaufirmaDto Von(Baufirma f) => new()
        {
            NaechsteId = f.NaechsteAuftragId,
            NaechsteGeplanteId = f.NaechsteGeplanteId,
            Auftraege = f.Auftraege.Select(a => new AuftragDto
            {
                Id = a.Id,
                Titel = a.Titel,
                RaumId = a.RaumId,
                Index = a.Index,
                Stunden = a.StundenImSchritt,
                Schritte = a.Schritte.Select(s => new SchrittDto
                {
                    Stunden = s.Stunden,
                    Preis = s.PreisEuro,
                    Teil = s.Teil is { } t ? BauteilDto.Von(t) : null,
                    Leitung = s.LeitungId,
                    Zwischendecke = s.ZwischendeckeRaumId,
                    Ofen = s.OfenRaumId,
                    Heizkoerper = s.Heizkoerper,
                    Aufwerten = s.AufwertenTeilId,
                    AufwertenMaterial = s.AufwertenMaterial,
                    AufwertenLeitung = s.AufwertenLeitungId,
                }).ToList(),
            }).ToList(),
        };
    }

    private sealed class AuftragDto
    {
        public int Id { get; set; }
        public string Titel { get; set; } = "";

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? RaumId { get; set; }

        public int Index { get; set; }
        public double Stunden { get; set; }
        public List<SchrittDto> Schritte { get; set; } = new();

        public Bauauftrag Auftrag() => new(Id, Titel, Schritte.Select(s => new Bauschritt(s.Teil?.Teil(), s.Stunden, s.Preis, s.Leitung, s.Zwischendecke, s.Ofen, s.Aufwerten, s.AufwertenMaterial, s.Heizkoerper, s.AufwertenLeitung)).ToList(), RaumId);
    }

    private sealed class SchrittDto
    {
        public double Stunden { get; set; }
        public double Preis { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public BauteilDto? Teil { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Leitung { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? AufwertenLeitung { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Zwischendecke { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Ofen { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public Heizkoerper Heizkoerper { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Aufwerten { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? AufwertenMaterial { get; set; }
    }

    /// <summary>Strom- und Wasserleitungen (Stufe 0.5). Unbekannte Materialien werden beim Laden uebergangen.</summary>
    private sealed class LeitungenDto
    {
        public int NaechsteId { get; set; } = 1;
        public List<LeitungDto> Liste { get; set; } = new();

        /// <summary>Hausanschluss-Stufen und ausgeloeste Sicherungen.</summary>
        public int HausStrom { get; set; }
        public int HausWasser { get; set; }
        public List<int>? SicherungRaus { get; set; }

        public static LeitungenDto? Von(Leitungsplan plan, Versorgungssystem v) =>
            plan.Alle.Count == 0 && v.Haus.StufeStrom == 0 && v.Haus.StufeWasser == 0 ? null : new LeitungenDto
        {
            HausStrom = v.Haus.StufeStrom,
            HausWasser = v.Haus.StufeWasser,
            SicherungRaus = v.SicherungRaus.Count == 0 ? null : v.SicherungRaus.ToList(),
            NaechsteId = plan.NaechsteId,
            Liste = plan.Alle.Select(l => new LeitungDto
            {
                Id = l.Id, Medium = l.Medium, Material = l.MaterialId, X1 = l.Start.X, Y1 = l.Start.Y, X2 = l.Ende.X, Y2 = l.Ende.Y,
                Zustand = l.Zustand, Fertig = l.Fertig,
            }).ToList(),
        };

        /// <summary>
        /// Laden: Hausanschluss an seinen Ort, Leitungen und Sicherungen einsetzen. Ein Motel-Stand aus 0.4 (ohne Leitungen)
        /// bekommt die alten Leitungen des Startmotels als Uebergang (PruefFall 58).
        /// </summary>
        public static void Laden(LeitungenDto? dto, Spielwelt welt, Spielart art)
        {
            welt.Versorgung.Haus.Setzen(art == Spielart.Motel ? Startmotel.HausanschlussOrt(welt.Start)
                : new Punkt(0, Raster.StockwerkMeter * Punkt.ViertelJeMeter), dto?.HausStrom ?? 0, dto?.HausWasser ?? 0);
            if (dto is not null) dto.Einsetzen(welt.Leitungen);
            else
            {
                welt.Leitungen.Leeren();
                if (art == Spielart.Motel)
                {
                    Startmotel.LeitungenVerlegen(welt.Leitungen, welt.Start);
                    welt.Heizung.OefenEinbauen(); // Stand aus 0.4: jeder Raum, der Waerme braucht, hat einen Ofen
                }
            }
            welt.Leitungen.Aufraeumen();
            welt.Versorgung.SicherungenSetzen(dto?.SicherungRaus ?? new List<int>());
        }

        public void Einsetzen(Leitungsplan plan)
        {
            plan.Leeren(Math.Max(1, NaechsteId));
            foreach (var l in Liste)
            {
                if (!plan.Regeln.Materialien.Any(m => m.Id == l.Material) || (l.X1 != l.X2 && l.Y1 != l.Y2)) continue;
                plan.Einsetzen(Leitung.Gerade(l.Id, l.Medium, l.Material!, new Punkt(l.X1, l.Y1), new Punkt(l.X2, l.Y2),
                    Math.Clamp(l.Zustand, 0, 1), l.Fertig));
            }
        }
    }

    private sealed class LeitungDto
    {
        public int Id { get; set; }
        public Medium Medium { get; set; }
        public string? Material { get; set; }
        public int X1 { get; set; }
        public int Y1 { get; set; }
        public int X2 { get; set; }
        public int Y2 { get; set; }
        public double Zustand { get; set; } = 1;
        public bool Fertig { get; set; } = true;
    }

    private sealed class RaumDto
    {
        public int Id { get; set; }
        public string? Art { get; set; }
        public int Von { get; set; }
        public int Bis { get; set; }
        public int Stockwerk { get; set; }
        public double Zustand { get; set; } = 1;
        public bool Kaputt { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool ImBau { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool Zwischendecke { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool Ofen { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool Gesperrt { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool Ueberflutet { get; set; }

        /// <summary>Heizkörper statt Ofen (Paket Heizarten); fehlt bei alten Ständen = keiner.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public Heizkoerper Heizkoerper { get; set; }

        /// <summary>Einbauten und aufgerüstete Zimmerteile (Stufe 0.8), z. B. „generator:2“.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<string>? Einbauten { get; set; }
    }

    /// <summary>
    /// Ältere Stände (0.7b) kannten zwei Technikräume; ab 0.8 gibt es einen Technikraum mit Einbauten (Annahme P5).
    /// </summary>
    private static (string Art, string? Einbau) AlteArt(string? art) => art switch
    {
        "technik_strom" => (Einbauplan.Technikraum, "generator"),
        "technik_wasser" => (Einbauplan.Technikraum, "wassertank"),
        _ => (art ?? "", null),
    };

    private static List<string>? EinbautenDto(Spielwelt w, int raumId)
    {
        var l = w.Einbauten.Von(raumId);
        return l.Count == 0 ? null : l.Select(e => $"{e.ArtId}:{e.Stufe}").ToList();
    }

    private static void EinbautenLaden(DateiDto dto, Spielwelt w)
    {
        w.Einbauten.Leeren();
        foreach (var r in dto.Raeume ?? new())
        {
            var liste = (r.Einbauten ?? new()).Select(t => t.Split(':'))
                .Where(t => w.Einbauten.Regeln.Finde(t[0]) is not null)
                .Select(t => new Einbau(t[0], t.Length > 1 && int.TryParse(t[1], out var s) ? s : 1)).ToList();
            if (AlteArt(r.Art).Einbau is { } alt) liste.Add(new Einbau(alt));
            if (liste.Count > 0 && w.Raumplan.Finde(r.Id) is not null) w.Einbauten.Setzen(r.Id, liste);
        }
    }
}
