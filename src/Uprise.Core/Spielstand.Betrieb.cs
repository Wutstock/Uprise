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

/// <summary>Spielstand: Personal, Forschung, Meilensteine, Betrieb (aus Spielstand.cs ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public static partial class Spielstand
{
    /// <summary>Team und Bewerber (seit Teil F der Stufe 0.4).</summary>
    private sealed class PersonalDto
    {
        public int NaechsteId { get; set; } = 1;
        public List<MitarbeiterDto>? Team { get; set; }
        public List<MitarbeiterDto>? Bewerber { get; set; }

        public static PersonalDto Von(Spielwelt w) => new()
        {
            NaechsteId = w.Personal.NaechsteId,
            Team = w.Personal.Team.Select(MitarbeiterDto.Von).ToList(),
            Bewerber = w.Personal.Bewerber.Select(MitarbeiterDto.Von).ToList(),
        };
    }

    private sealed class MitarbeiterDto
    {
        public int Id { get; set; }
        public string? Rolle { get; set; }
        public string? Name { get; set; }
        public int Stufe { get; set; } = 1;

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Eigenschaft { get; set; }
        public double Lohn { get; set; }

        /// <summary>Personalakte (T-77); ältere Stände haben 0 und bekommen Ersatzwerte.</summary>
        public int Alter { get; set; }
        public int Seit { get; set; }
        public int Aussehen { get; set; }

        public static MitarbeiterDto Von(Mitarbeiter m) => new()
        {
            Id = m.Id, Rolle = m.Rolle, Name = m.Name, Stufe = m.Stufe, Eigenschaft = m.Eigenschaft, Lohn = m.LohnJeTag,
            Alter = m.Alter, Seit = m.SeitTag, Aussehen = m.Aussehen,
        };
    }

    /// <summary>Forschung (seit Teil F der Stufe 0.4).</summary>
    private sealed class ForschungDto
    {
        public List<string>? Fertig { get; set; }
        public Dictionary<string, double>? Punkte { get; set; }
        public Dictionary<string, double>? Boost { get; set; }
        public List<string>? Schlange { get; set; }
        public double LetzteRate { get; set; }
        /// <summary>R41-1: noch nicht verbrauchte Belohnungs-FP.</summary>
        public double Gutschrift { get; set; }

        public static ForschungDto Von(Spielwelt w) => new()
        {
            Fertig = w.Forschung.Fertig.OrderBy(x => x, StringComparer.Ordinal).ToList(),
            Punkte = w.Forschung.Punkte.OrderBy(x => x.Key, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.Value),
            Boost = w.Forschung.Boost.OrderBy(x => x.Key, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.Value),
            Schlange = w.Forschung.Schlange.ToList(),
            LetzteRate = w.Forschung.LetzteRate,
            Gutschrift = w.Forschung.Gutschrift,
        };
    }

    /// <summary>Bestwerte und Meilensteine (Spieltest 0.5, T-71).</summary>
    private sealed class MeilensteineDto
    {
        public List<RekordDto>? Rekorde { get; set; }
        public Dictionary<string, int>? Erreicht { get; set; }
        /// <summary>R41-1: wartende Belohnungen [Meilenstein, Tag], laufende Boosts, letzter Einsturz; fehlen in älteren Ständen.</summary>
        public Dictionary<string, int>? Wartend { get; set; }
        public List<BoostDto>? Boosts { get; set; }
        public int? LetzterEinsturzTag { get; set; }

        public static MeilensteineDto Von(Spielwelt w) => new()
        {
            Rekorde = w.Meilensteine.Rekorde.OrderBy(r => r.Key, StringComparer.Ordinal)
                .Select(r => new RekordDto { Wert = r.Key, Hoechst = r.Value.Hoechst, Tag = r.Value.Tag }).ToList(),
            Erreicht = w.Meilensteine.Erreicht.OrderBy(e => e.Key, StringComparer.Ordinal).ToDictionary(e => e.Key, e => e.Value),
            Wartend = w.Belohnungen.Wartend.ToDictionary(x => x.MeilensteinId, x => x.Tag),
            Boosts = w.Belohnungen.Boosts.Select(b => new BoostDto { Art = b.Art, Prozent = b.Prozent, BisTag = b.BisTag }).ToList(),
            LetzterEinsturzTag = w.LetzterEinsturzTag,
        };

        public static void Laden(MeilensteineDto? m, Spielwelt w)
        {
            w.LetzterEinsturzTag = m?.LetzterEinsturzTag ?? 0;
            var katalog = w.Meilensteine.Katalog.ToDictionary(k => k.Id);
            w.Belohnungen.Setzen(
                (m?.Wartend ?? new()).Where(x => katalog.TryGetValue(x.Key, out var k) && k.Belohnung is not null)
                    .Select(x => new WartendeBelohnung(x.Key, katalog[x.Key].Text, katalog[x.Key].Belohnung!, x.Value)),
                (m?.Boosts ?? new()).Select(b => new Boost(b.Art ?? "", b.Prozent, b.BisTag)));
        }
    }

    private sealed class BoostDto
    {
        public string? Art { get; set; }
        public double Prozent { get; set; }
        public int BisTag { get; set; }
    }

    /// <summary>Betrieb (Stufe 0.6): Sauberkeit je Raum, Reinigungsfirma. Ältere Stände: alles sauber, Firma gebucht.</summary>
    private sealed class BetriebDto
    {
        public Dictionary<int, double>? Sauberkeit { get; set; }
        public bool? Reinigungsfirma { get; set; }
        public double Muell { get; set; }
        public int? AbfuhrAlleTage { get; set; }
        public int? NaechsteAbfuhr { get; set; }
        public Dictionary<int, int>? Ueberlastet { get; set; }

        /// <summary>Räume, deren Ofen heute kalt bleibt; fehlt in Ständen vor dem 26.12.2026.</summary>
        public List<int>? KalteOefen { get; set; }

        public static BetriebDto Von(Spielwelt w) => new()
        {
            Muell = w.Muell.Saecke,
            AbfuhrAlleTage = w.Muell.AlleTage,
            NaechsteAbfuhr = w.Muell.NaechsteAbfuhrTag,
            Ueberlastet = w.Stimmungsfolgen.Tage.Count == 0 ? null : w.Stimmungsfolgen.Tage.OrderBy(e => e.Key).ToDictionary(e => e.Key, e => e.Value),
            Sauberkeit = w.Sauberkeit.Werte.Count == 0 ? null : w.Sauberkeit.Werte.OrderBy(e => e.Key).ToDictionary(e => e.Key, e => e.Value),
            Reinigungsfirma = w.Sauberkeit.FirmaGebucht ? null : false,
            KalteOefen = w.Heizung.Kalt.Count == 0 ? null : w.Heizung.Kalt.OrderBy(id => id).ToList(),
        };

        public static void Laden(BetriebDto? dto, Spielwelt w)
        {
            w.Heizung.KaltSetzen(dto?.KalteOefen ?? new()); // auch leer setzen: sonst bleiben die kalten Öfen des vorigen Spiels
            w.Reinigung.Leeren();
            w.Sauberkeit.Leeren();
            w.Sauberkeit.FirmaGebucht = dto?.Reinigungsfirma ?? true;
            foreach (var (id, wert) in dto?.Sauberkeit ?? new()) w.Sauberkeit.Setzen(id, wert);
            w.Stimmungsfolgen.Setzen(dto?.Ueberlastet ?? new());
            int heute = w.Kalender.Tag;
            w.Muell.Setzen(dto?.Muell ?? 0, dto?.AbfuhrAlleTage ?? w.Muell.Regeln.AbfuhrAlleTage,
                dto?.NaechsteAbfuhr ?? heute + w.Muell.Regeln.AbfuhrAlleTage);
        }
    }

    private sealed class RekordDto
    {
        public string? Wert { get; set; }
        public double Hoechst { get; set; }
        public int Tag { get; set; }
    }
}
