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

/// <summary>Ein Spielstand passt nicht (kaputt, falsche Version). Fuehrt zu einer Meldung, nie zum Absturz (L8).</summary>
public sealed class SpielstandFehler : Exception
{
    public SpielstandFehler(string meldung, Exception? ursache = null) : base(meldung, ursache) { }
}

/// <summary>
/// Speichern und Laden des Sandkastens als JSON mit Formatnummer (Vorgabe allgemeine Akte).
/// Koordinaten in Viertelmetern. Spaetere Stufen erhoehen die Formatnummer und ergaenzen eine Migration.
/// </summary>
public static partial class Spielstand
{
    public const int AktuellesFormat = 1;

    private static readonly JsonSerializerOptions Optionen = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Ein ganzes Spiel speichern (Stufe 0.4): Bau, Grundstueck, Uhr und Spielart.</summary>
    public static string Speichern(Spielwelt welt)
    {
        var dto = Dto(welt.Bauwerk, welt.Art, welt.Raumplan, welt.Baufirma);
        dto.Spiel = welt.SpielKennung;
        dto.Leitungen = LeitungenDto.Von(welt.Leitungen, welt.Versorgung);
        foreach (var r in dto.Raeume ?? new()) r.Einbauten = EinbautenDto(welt, r.Id);
        if (welt.Art == Spielart.Motel)
        {
            dto.Geld = GeldDto.Von(welt);
            dto.Gaeste = GaesteDto.Von(welt);
            dto.Personal = PersonalDto.Von(welt);
            dto.Forschung = ForschungDto.Von(welt);
            dto.Meilensteine = MeilensteineDto.Von(welt);
            dto.Betrieb = BetriebDto.Von(welt);
            dto.Funde = FundeDto.Von(welt.Funde);
            dto.Profil = ProfilDto.Von(welt.Profil);
            dto.Schilder = SchildDto.Von(welt.Reklame);
            dto.Umgebung = UmgebungDto.Von(welt);
            dto.SchneeCm = welt.Schnee.HoeheCm > 0.05 ? Math.Round(welt.Schnee.HoeheCm, 2) : null; // Paket Wetter; das Wetter selbst folgt aus der Startzahl
            dto.Hochbau = new HochbauDto { Kran = welt.Kran.Steht, SchonhoeheM = welt.Wind.SchonhoeheM };
        }
        return JsonSerializer.Serialize(dto, Optionen);
    }

    /// <summary>Spiel laden; bei einem Fehler bleibt alles unveraendert. Staende ohne Spielart sind Sandkasten.</summary>
    public static void Laden(Spielwelt welt, string json)
    {
        // T-190: Ringleitungen erst, wenn alle gespeicherten Leitungen da sind (Geladen schaltet wieder ein).
        welt.Technik.Aktiv = false;
        DateiDto dto;
        try { dto = Uebernehmen(welt.Bauwerk, json, welt.Raumplan, welt.Baufirma); }
        catch
        {
            welt.Technik.Aktiv = true; // Stand unverändert, also wieder wie vorher
            throw;
        }
        var art = dto.Spielart ?? Spielart.Sandkasten;
        welt.SpielKennungSetzen(dto.Spiel);
        EinbautenLaden(dto, welt);
        LeitungenDto.Laden(dto.Leitungen, welt, art);
        var geld = dto.Geld;
        var grad = Schwierigkeit.Finde(geld?.Grad ?? "normal");
        if (art == Spielart.Motel) welt.HotelnameSetzen(geld?.Hotelname); // vor Geladen: Neubeginn zeigt den Namen oben (T-174)
        welt.Geladen(art, grad, geld?.Fundament ?? false);
        if (art != Spielart.Motel) return;
        welt.Kasse.Unbegrenzt = false;
        welt.Kasse.Setzen(geld?.Kontostand ?? grad.Startgeld,
            (geld?.Buchungen ?? new()).Select(b => new Buchung(b.Tag, b.Gruppe, b.Text ?? "", b.Betrag, b.Raum)));
        welt.Kredit.Setzen(geld?.Schuld ?? 0);
        welt.Pleite.Setzen(geld?.TageImMinus ?? 0, geld?.Pleite ?? false, geld?.OhnePleite ?? grad.OhnePleite);
        welt.Berichte.Setzen((geld?.Berichte ?? new()).Select(b => new Bericht(b.Jahr, b.Jahreszeit, b.Von, b.Bis,
            b.Summen ?? new(), b.Kontostand, b.Schuld, b.Belegung, b.Bewertung)));
        var g = dto.Gaeste;
        welt.Aussenanlagen.Setzen(g?.Haltestelle ?? 0, g?.Stellplaetze ?? 0, g?.Stufe2Erlaubt ?? false);
        welt.Bewertung.Setzen(g?.Bewertung ?? 2.0, g?.Ruf ?? 2.0, (g?.Stimmen ?? new()).Select(s => new Stimme(s.Tag, s.Wert)));
        welt.KlassenGemeldet.Clear();
        welt.KlassenGemeldet.UnionWith(g?.KlassenFrei ?? new());
        if (g is not null)
        {
            var klassen = welt.Gaeste.Regeln.Klassen.Select(k => k.Id).ToHashSet();
            welt.Gaeste.Setzen(
                (g.Gaeste ?? new()).Where(x => klassen.Contains(x.Klasse ?? "") && welt.Raumplan.Finde(x.Zimmer) is not null)
                    .Select(x => new Gast(x.Id, x.Klasse!, x.Zimmer, x.Ankunft, x.Abreise, x.Preis, x.Bereitschaft, x.Mangelhaft, x.Art, x.Minute, x.Warte, x.Checkin, x.Bezahlt)),
                (g.Plan ?? new()).Where(a => klassen.Contains(a.Klasse ?? "")).Select(a => new Ankunft(a.Minute, a.Klasse!, a.Art)),
                g.NaechsteId, g.CheckinsHeute, g.Weitergezogen ?? new(),
                (g.Belegung ?? new()).Select(b => new Belegungstag(b.Tag, b.Belegt, b.Zimmer)));
            welt.Gaeste.Markt.PreiseSetzen(g.Preise ?? new());
            welt.Gaeste.EssenGebucht = g.Essen is { Count: 3 } e ? (e[0], e[1], e[2]) : (-1, 0, 0);
        }
        welt.Baufirma.TruppsSetzen(geld?.Bautrupps ?? 1);
        if (dto.Personal is { } p)
        {
            var rollen = welt.Personal.Regeln.Rollen.Select(r => r.Id).ToHashSet();
            IEnumerable<Mitarbeiter> Liste(List<MitarbeiterDto>? l) => (l ?? new()).Where(m => rollen.Contains(m.Rolle ?? ""))
                .Select(m => new Mitarbeiter(m.Id, m.Rolle!, m.Name ?? "", Math.Clamp(m.Stufe, 1, 5), m.Eigenschaft, m.Lohn,
                    m.Alter > 0 ? m.Alter : 40, Math.Max(1, m.Seit), m.Aussehen != 0 ? m.Aussehen : Personalabteilung.AussehenFuer(m.Id)));
            welt.Personal.Setzen(Liste(p.Team), Liste(p.Bewerber), p.NaechsteId);
        }
        var f = dto.Forschung;
        welt.Forschung.Setzen(f?.Fertig ?? new(), f?.Punkte ?? new(), f?.Boost ?? new(), f?.Schlange ?? new(), f?.LetzteRate ?? 0);
        welt.Forschung.Gutschrift = f?.Gutschrift ?? 0;
        if (welt.Forschung.Erforscht("haltestelle2")) welt.Aussenanlagen.Stufe2Erlaubt = true;
        // Bestwerte und Meilensteine (T-71); ältere Stände haben keine und fangen bei null an.
        var m = dto.Meilensteine;
        welt.Meilensteine.Uebernehmen(
            (m?.Rekorde ?? new()).Select(r => KeyValuePair.Create(r.Wert ?? "", new Rekord(r.Hoechst, r.Tag))),
            m?.Erreicht ?? new());
        MeilensteineDto.Laden(m, welt); // R41-1: Belohnungen und Boosts
        BetriebDto.Laden(dto.Betrieb, welt);
        FundeDto.Laden(dto.Funde, welt.Funde);
        ProfilDto.Laden(dto.Profil, welt.Profil); // ältere Stände: noch kein Profil
        SchildDto.Laden(dto.Schilder, welt.Reklame); // ältere Stände: noch keine Schilder
        UmgebungDto.Laden(dto.Umgebung, welt); // ältere Stände: nur der Umkreis am Anfang
        welt.Schnee.Setzen(dto.SchneeCm ?? 0); // ältere Stände: kein Schnee
        welt.Kran.Setzen(dto.Hochbau?.Kran ?? false);
        if (dto.Hochbau is { } hb) welt.Wind.SchonhoeheM = hb.SchonhoeheM;
        else welt.Wind.BestandSchuetzen(); // ältere Stände: hohe Häuser bleiben ohne Wind, bis der Spieler höher baut
        welt.Wind.NachAenderung(new List<Versagen.Meldung>());
    }

    public static string Speichern(Bauwerk bauwerk, Spielart art = Spielart.Sandkasten, Raumplan? raeume = null, Baufirma? firma = null) =>
        JsonSerializer.Serialize(Dto(bauwerk, art, raeume, firma), Optionen);

    private static DateiDto Dto(Bauwerk bauwerk, Spielart art, Raumplan? raeume, Baufirma? firma)
    {
        var dto = new DateiDto
        {
            Format = AktuellesFormat,
            Stufe = art == Spielart.Motel ? "0.4" : "0.3",
            Spielart = art == Spielart.Motel ? art : null,
            NaechsteRaumId = raeume is { Anzahl: > 0 } ? raeume.NaechsteId : null,
            Raeume = raeume is { Anzahl: > 0 }
                ? raeume.Raeume.Select(r => new RaumDto { Id = r.Id, Art = r.ArtId, Von = r.VonM, Bis = r.BisM, Stockwerk = r.Stockwerk, Zustand = r.Zustand, Kaputt = r.Kaputt, ImBau = r.ImBau, Zwischendecke = r.Zwischendecke, Ofen = r.Ofen, Gesperrt = r.Gesperrt, Ueberflutet = r.Ueberflutet, Heizkoerper = r.Heizkoerper }).ToList()
                : null,
            Baufirma = firma is { Auftraege.Count: > 0 } ? BaufirmaDto.Von(firma) : null,
            Spielminuten = bauwerk.Spielminuten,
            Boden = new BodenDto
            {
                Startzahl = bauwerk.Boden.Startzahl,
                Abschnitte = bauwerk.Boden.Abschnitte.Select(a => new AbschnittDto
                {
                    Von = a.VonMeter,
                    Bis = a.BisMeter,
                    Schichten = a.Schichten.Select(x => new SchichtDto { Art = x.ArtId, Bis = x.BisTiefeM }).ToList(),
                }).ToList(),
                Gebohrt = bauwerk.Boden.Gebohrt.Count > 0 ? bauwerk.Boden.Gebohrt.ToList() : null,
                Aufgedeckt = bauwerk.Boden.AllesAufgedeckt ? null : new Dictionary<int, ulong>(bauwerk.Boden.Aufgedeckt),
                Grundwasser = bauwerk.Boden.GrundwasserTiefeM,
            },
            Setzungen = SetzungenDto.Von(bauwerk),
            Schaden = bauwerk.Schaden.Any(kv => bauwerk.Finde(kv.Key) is not null)
                ? bauwerk.Schaden.Where(kv => bauwerk.Finde(kv.Key) is not null)
                    .OrderBy(kv => kv.Key).Select(kv => new SchadenDto { Id = kv.Key, Anteil = kv.Value }).ToList()
                : null,
            Zustand = bauwerk.Zustaende.Any(kv => bauwerk.Finde(kv.Key) is not null)
                ? bauwerk.Zustaende.Where(kv => bauwerk.Finde(kv.Key) is not null)
                    .OrderBy(kv => kv.Key).Select(kv => new SchadenDto { Id = kv.Key, Anteil = kv.Value }).ToList()
                : null,
            Truemmer = bauwerk.Grundstueck.Truemmer.Any()
                ? bauwerk.Grundstueck.Truemmer.Select(t => new TruemmerDto { Id = t.Id, Von = t.XVonM, Bis = t.XBisM, Material = t.MaterialId, Tonnen = t.Tonnen }).ToList()
                : null,
            NaechsteLastId = bauwerk.NaechsteLastId,
            Testlasten = bauwerk.Testlasten.Any()
                ? bauwerk.Testlasten.Select(t => new TestlastDto { Id = t.Id, X = t.Ort.X, Y = t.Ort.Y, Tonnen = t.Tonnen }).ToList()
                : null,
            NaechsteId = bauwerk.NaechsteId,
            Bauteile = bauwerk.Bauteile.Select(BauteilDto.Von).ToList(),
        };
        return dto;
    }

    /// <summary>Ersetzt den Inhalt des Bauwerks durch den Spielstand und gibt die Spielart zurueck.
    /// Bei einem Fehler bleibt das Bauwerk unveraendert.</summary>
    public static Spielart Laden(Bauwerk bauwerk, string json, Raumplan? raeume = null, Baufirma? firma = null) =>
        Uebernehmen(bauwerk, json, raeume, firma).Spielart ?? Spielart.Sandkasten;

    private static DateiDto Uebernehmen(Bauwerk bauwerk, string json, Raumplan? raeume, Baufirma? firma)
    {
        DateiDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<DateiDto>(json, Optionen);
        }
        catch (JsonException ex)
        {
            throw new SpielstandFehler(T("Der Spielstand ist beschädigt und kann nicht gelesen werden."), ex);
        }
        if (dto is null)
            throw new SpielstandFehler(T("Der Spielstand ist leer."));
        if (dto.Format > AktuellesFormat)
            throw new SpielstandFehler(T("Der Spielstand stammt aus einer neueren Fassung (Format {0}).", dto.Format));
        if (dto.Format < 1)
            throw new SpielstandFehler(T("Der Spielstand hat keine gültige Formatnummer."));

        // Erst in einem Probe-Bauwerk pruefen, dann uebernehmen: so bleibt der alte Bau bei Fehlern erhalten.
        var probe = new Bauwerk(bauwerk.Katalog, bauwerk.Regeln);
        var teile = new List<Bauteil>();
        var roh = (dto.Bauteile ?? new()).Select(t => t.Teil()).ToList();
        foreach (var original in roh)
        {
            // T-119: Stuetzen, die an der Unterkante einer Decke enden, tragen ab jetzt (aeltere Staende).
            var teil = Deckenanschluss.Anschliessen(original, roh);
            try
            {
                try { probe.Einsetzen(teil); }
                catch (InvalidOperationException) when (teil != original)
                {
                    teil = original;
                    probe.Einsetzen(teil);
                }
            }
            catch (InvalidOperationException ex)
            {
                throw new SpielstandFehler(T("Der Spielstand enthält ein ungültiges Bauteil: {0}", ex.Message), ex);
            }
            teile.Add(teil);
        }

        var lasten = new List<Uprise.Core.Statik.Testlast>();
        foreach (var t in dto.Testlasten ?? new())
        {
            var last = new Uprise.Core.Statik.Testlast(t.Id, new Punkt(t.X, t.Y), t.Tonnen);
            try
            {
                probe.TestlastEinsetzen(last);
            }
            catch (InvalidOperationException ex)
            {
                throw new SpielstandFehler(T("Der Spielstand enthält eine ungültige Testlast: {0}", ex.Message), ex);
            }
            lasten.Add(last);
        }

        // Stufe 0.3: Boden (aeltere Spielstaende bekommen den festen Standardboden mit Startzahl 0), Einsinken, Schaeden, Truemmer.
        Bodenkarte boden;
        try
        {
            boden = dto.Boden?.Abschnitte is { Count: > 0 } abschnitte
                ? new Bodenkarte(abschnitte.Select(a => new Bodenabschnitt(a.Von, a.Bis,
                    (a.Schichten ?? new()).Select(x => new Schicht(PruefeArt(x.Art, bauwerk.Regeln), x.Bis)).ToList())),
                    dto.Boden.Startzahl, dto.Boden.Gebohrt, dto.Boden.Aufgedeckt,
                    allesAufgedeckt: dto.Boden.Aufgedeckt is null, // W3: alte Staende kennen ihren Boden
                    grundwasserTiefeM: dto.Boden.Grundwasser)
                : Bodenkarte.Zufall(0, bauwerk.Regeln);
        }
        catch (ArgumentException ex)
        {
            throw new SpielstandFehler(T("Der Spielstand enthält einen ungültigen Boden: {0}", ex.Message), ex);
        }

        bauwerk.Leeren(Math.Max(dto.NaechsteId, probe.NaechsteId), Math.Max(dto.NaechsteLastId, probe.NaechsteLastId));
        bauwerk.Grundstueck.BodenSetzen(boden);
        foreach (var teil in teile) bauwerk.Einsetzen(teil);
        foreach (var last in lasten) bauwerk.TestlastEinsetzen(last);
        foreach (var f in dto.Setzungen?.Fundamente ?? new())
            if (bauwerk.Finde(f.Id) is { IstFundament: true }) bauwerk.Setzungen.SetzeFundament(f.Id, f.Links, f.Rechts);
        foreach (var f in dto.Setzungen?.Fuesse ?? new()) bauwerk.Setzungen.SetzeFuss(f.X, f.Meter);
        foreach (var x in dto.Schaden ?? new())
            if (bauwerk.Finde(x.Id) is not null) bauwerk.SetzeSchaden(x.Id, Math.Clamp(x.Anteil, 0, 0.999));
        bauwerk.ZustaendeSetzen((dto.Zustand ?? new()).Select(x => (x.Id, x.Anteil)));
        foreach (var t in dto.Truemmer ?? new())
            bauwerk.Grundstueck.TruemmerEinsetzen(new Truemmer(t.Id, t.Von, t.Bis, t.Material ?? "", t.Tonnen));
        bauwerk.Spielminuten = Math.Max(0, dto.Spielminuten ?? bauwerk.Regeln.StartStunde * 60);
        if (raeume is not null)
        {
            raeume.Leeren(dto.NaechsteRaumId ?? 1);
            foreach (var r in dto.Raeume ?? new())
                if (AlteArt(r.Art).Art is var artId && raeume.Katalog.Gibt(artId))
                    raeume.Einsetzen(new Raum(r.Id, artId, r.Von, r.Bis, r.Stockwerk, Math.Clamp(r.Zustand, 0, 1), r.Kaputt, r.ImBau, r.Zwischendecke, r.Ofen, r.Gesperrt, r.Ueberflutet, r.Heizkoerper));
        }
        if (firma is not null)
        {
            firma.Leeren(dto.Baufirma?.NaechsteId ?? 1, dto.Baufirma?.NaechsteGeplanteId ?? -1);
            foreach (var a in dto.Baufirma?.Auftraege ?? new()) firma.Einsetzen(a.Auftrag(), a.Index, a.Stunden);
        }
        bauwerk.Grundstueck.SetzungGeaendert();
        return dto;
    }

    private static string PruefeArt(string? art, Regelwerk regeln) =>
        art is not null && regeln.GibtBodenart(art) ? art : throw new ArgumentException(T("Bodenart „{0}“ gibt es nicht.", art));

    private sealed class HochbauDto
    {
        public bool Kran { get; set; }
        public double SchonhoeheM { get; set; }
    }

    private sealed class DateiDto
    {
        public int Format { get; set; }

        /// <summary>Kennung des Spiels (T-131); fehlt in aelteren Staenden.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Spiel { get; set; }
        public string? Stufe { get; set; }

        /// <summary>Seit Stufe 0.4; fehlt im Sandkasten und in aelteren Staenden.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Spielart? Spielart { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public BaufirmaDto? Baufirma { get; set; }

        /// <summary>Seit Stufe 0.5; fehlt in aelteren Staenden.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public LeitungenDto? Leitungen { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public GeldDto? Geld { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public GaesteDto? Gaeste { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PersonalDto? Personal { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ForschungDto? Forschung { get; set; }
        public MeilensteineDto? Meilensteine { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public BetriebDto? Betrieb { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public FundeDto? Funde { get; set; }

        public ProfilDto? Profil { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<SchildDto>? Schilder { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public UmgebungDto? Umgebung { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? SchneeCm { get; set; }

        /// <summary>Seit 0.10.0 (Paket Hochbau); fehlt in älteren Ständen.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public HochbauDto? Hochbau { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? NaechsteRaumId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<RaumDto>? Raeume { get; set; }
        public int NaechsteId { get; set; } = 1;
        public List<BauteilDto>? Bauteile { get; set; }
        public int NaechsteLastId { get; set; } = 1;

        /// <summary>Seit Stufe 0.2, optional: aeltere Spielstaende haben keine Testlasten.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<TestlastDto>? Testlasten { get; set; }

        /// <summary>Seit Stufe 0.3, alle optional.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Spielminuten { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public BodenDto? Boden { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SetzungenDto? Setzungen { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<SchadenDto>? Schaden { get; set; }

        /// <summary>Zustand der Teile unter 100 % (seit Stufe 0.4); Anteil = Zustand 0 bis 1.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<SchadenDto>? Zustand { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<TruemmerDto>? Truemmer { get; set; }
    }
}
