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

/// <summary>Spielstand: Gäste, Ankünfte, Belegung (aus Spielstand.cs ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public static partial class Spielstand
{
    /// <summary>Gaeste, Bewertung, Ruf, Haltestelle und Parkplatz (seit Teil E der Stufe 0.4).</summary>
    private sealed class GaesteDto
    {
        public double Bewertung { get; set; } = 2.0;
        public double Ruf { get; set; } = 2.0;
        public int Haltestelle { get; set; }
        public int Stellplaetze { get; set; }
        public bool Stufe2Erlaubt { get; set; }
        public int NaechsteId { get; set; } = 1;
        public int CheckinsHeute { get; set; }
        /// <summary>R28-1: heute schon gebuchte Essen [Tag, Imbiss, Restaurant]; fehlt in älteren Ständen.</summary>
        public List<int>? Essen { get; set; }
        public List<GastDto>? Gaeste { get; set; }
        public List<AnkunftDto>? Plan { get; set; }
        /// <summary>Neue Gästeklassen (R39-1): schon gemeldete Freischaltungen; fehlt in älteren Ständen.</summary>
        public List<string>? KlassenFrei { get; set; }
        public List<StimmeDto>? Stimmen { get; set; }
        public Dictionary<string, int>? Weitergezogen { get; set; }
        public List<BelegungDto>? Belegung { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, double>? Preise { get; set; }

        public static GaesteDto Von(Spielwelt w) => new()
        {
            Preise = w.Gaeste.Markt.Preise.Count == 0 ? null
                : w.Gaeste.Markt.Preise.OrderBy(p => p.Key, StringComparer.Ordinal).ToDictionary(p => p.Key, p => p.Value),
            Bewertung = w.Bewertung.Bewertung,
            Ruf = w.Bewertung.Ruf,
            Haltestelle = w.Aussenanlagen.HaltestelleStufe,
            Stellplaetze = w.Aussenanlagen.Stellplaetze,
            Stufe2Erlaubt = w.Aussenanlagen.Stufe2Erlaubt,
            NaechsteId = w.Gaeste.NaechsteId,
            CheckinsHeute = w.Gaeste.CheckinsHeute,
            Essen = new() { w.Gaeste.EssenGebucht.Tag, w.Gaeste.EssenGebucht.Imbiss, w.Gaeste.EssenGebucht.Restaurant },
            Gaeste = w.Gaeste.Gaeste.Select(g => new GastDto
            {
                Id = g.Id, Klasse = g.KlasseId, Zimmer = g.ZimmerId, Ankunft = g.AnkunftTag, Abreise = g.AbreiseTag, Preis = g.PreisJeNacht,
                Bereitschaft = g.Bereitschaft, Mangelhaft = g.Mangelhaft, Art = g.Art, Minute = g.AnkunftMinute, Warte = g.Warteabzug, Checkin = g.Checkinwarte,
                Bezahlt = g.Bezahlt,
            }).ToList(),
            Plan = w.Gaeste.Ankuenfte.Select(a => new AnkunftDto { Minute = a.Minute, Klasse = a.KlasseId, Art = a.Art }).ToList(),
            KlassenFrei = w.KlassenGemeldet.OrderBy(k => k).ToList(),
            Stimmen = w.Bewertung.Stimmen.Select(s => new StimmeDto { Tag = s.Tag, Wert = s.Zufriedenheit }).ToList(),
            Weitergezogen = w.Gaeste.Weitergezogen.ToDictionary(x => x.Key, x => x.Value),
            Belegung = w.Gaeste.Belegung.Select(b => new BelegungDto { Tag = b.Tag, Belegt = b.Belegt, Zimmer = b.Zimmer }).ToList(),
        };
    }

    private sealed class GastDto
    {
        public int Id { get; set; }
        public string? Klasse { get; set; }
        public int Zimmer { get; set; }
        public int Ankunft { get; set; }
        public int Abreise { get; set; }
        public double Preis { get; set; }
        public double Bereitschaft { get; set; }
        public bool Mangelhaft { get; set; }
        public Anreiseart Art { get; set; }
        public double Minute { get; set; }
        /// <summary>Warteabzug bisher (Stufe 0.7, Teil C); fehlt in älteren Ständen = 0.</summary>
        public double Warte { get; set; }
        /// <summary>Wartezeit an der Rezeption bei der Ankunft (Stufe 0.7, Teil D).</summary>
        public double Checkin { get; set; }
        /// <summary>R28-1: schon laufend bezahlt; fehlt in älteren Ständen = 0 (alles bei der Abreise).</summary>
        public double Bezahlt { get; set; }
    }

    private sealed class AnkunftDto
    {
        public double Minute { get; set; }
        public string? Klasse { get; set; }
        public Anreiseart Art { get; set; }
    }

    private sealed class StimmeDto
    {
        public int Tag { get; set; }
        public double Wert { get; set; }
    }

    private sealed class BelegungDto
    {
        public int Tag { get; set; }
        public int Belegt { get; set; }
        public int Zimmer { get; set; }
    }
}
