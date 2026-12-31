using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Gaeste;
using Uprise.Core.Welt;

namespace Uprise.Core.Belegschaft;

/// <summary>
/// Team und Bewerberpool (Bauplan 0.4, Abschnitt 12; Zahlenpaket 10): zu jeder Jahreszeit 3 neue Bewerber, einstellen und
/// entlassen. Die Bewerber haengen fest an Startzahl und Jahreszeit. Aufstieg, Zufriedenheit und Kuendigung ⏸ bis 0.6.
/// </summary>
public sealed class Personalabteilung
{
    private readonly List<Mitarbeiter> _team = new();
    private readonly List<Mitarbeiter> _bewerber = new();
    private readonly Func<int> _startzahl;

    public Personalabteilung(Personalregeln regeln, Func<int> startzahl)
    {
        Regeln = regeln;
        _startzahl = startzahl;
    }

    public Personalregeln Regeln { get; }

    /// <summary>Wer im Motel arbeitet (die Liste lebt: Kosten und Gaeste lesen immer den aktuellen Stand).</summary>
    public IReadOnlyList<Mitarbeiter> Team => _team;

    public IReadOnlyList<Mitarbeiter> Bewerber => _bewerber;

    public int NaechsteId { get; private set; } = 1;

    public event Action? Geaendert;

    public int Anzahl(string rolle) => _team.Count(m => m.Rolle == rolle);

    /// <summary>Grundforschung: jede Person 0,5 Forschungspunkte am Tag (Zahlenpaket 11).</summary>
    public double Grundforschung => _team.Count * Regeln.GrundforschungJeKopf;

    /// <summary>Forscher im Planungsbuero: die besten, so viele wie Arbeitsplaetze da sind.</summary>
    public double Bueroforschung(int plaetze) => _team.Where(m => m.Rolle == "forscher").Select(Regeln.ForscherPunkte)
        .OrderByDescending(p => p).Take(Math.Max(0, plaetze)).Sum();

    /// <summary>Forscher ohne Arbeitsplatz (fuer den Hinweis „Planungsbüro zu klein“).</summary>
    public int ForscherOhnePlatz(int plaetze) => Math.Max(0, Anzahl("forscher") - Math.Max(0, plaetze));

    public void Startteam(IEnumerable<Startkraft> start)
    {
        _team.Clear();
        foreach (var k in start)
        {
            var (name, eigenschaft, alter) = Regeln.Startteam.TryGetValue(k.Rolle, out var s) ? s : (k.Name, null, 40);
            int id = NaechsteId++;
            _team.Add(new Mitarbeiter(id, k.Rolle, name, 1, eigenschaft, k.LohnJeTag, alter, 1, AussehenFuer(id)));
        }
        Geaendert?.Invoke();
    }

    /// <summary>Zu Beginn jeder Jahreszeit: der alte Pool geht, 3 neue Bewerber kommen.</summary>
    public void NeueBewerber(Kalender k)
    {
        _bewerber.Clear();
        var z = Zufall.Fuer(_startzahl(), k.Tag, -77);
        // Eigener Zufall fuer Alter und Aussehen (T-77), damit Rolle, Stufe und Eigenschaft der Bewerber gleich bleiben.
        var akte = Zufall.Fuer(_startzahl(), k.Tag, -78);
        for (int i = 0; i < Regeln.BewerberJeJahreszeit; i++)
        {
            // Die ersten drei decken nach Moeglichkeit verschiedene Aufgaben ab.
            var offen = Regeln.Rollen.Where(Offen).ToList();
            var rollen = offen.Where(r => _bewerber.All(b => b.Rolle != r.Id)).ToList();
            if (rollen.Count == 0) rollen = offen;
            string rolle = rollen[z.Next(rollen.Count)].Id;
            int stufe = z.NextDouble() < Regeln.Stufe2Anteil ? 2 : 1;
            string? eigenschaft = z.NextDouble() < Regeln.OhneEigenschaftAnteil || Regeln.Eigenschaften.Count == 0
                ? null : Regeln.Eigenschaften[z.Next(Regeln.Eigenschaften.Count)].Id;
            string name = $"{Regeln.Vornamen[z.Next(Regeln.Vornamen.Count)]} {Regeln.Nachnamen[z.Next(Regeln.Nachnamen.Count)]}";
            _bewerber.Add(new Mitarbeiter(NaechsteId++, rolle, name, stufe, eigenschaft, Regeln.Lohn(rolle, stufe, eigenschaft),
                akte.Next(Regeln.AlterVon, Regeln.AlterBis + 1), k.Tag, akte.Next()));
        }
        var mehr = Zufall.Fuer(_startzahl(), k.Tag, -80); // eigener Zufall: die ersten Bewerber bleiben gleich
        for (int i = 0; i < Regeln.Zusatz.Anzahl(Zimmerzahl()); i++) _bewerber.Add(NeuerBewerber(Regeln.Zusatz.Rollen[i % Regeln.Zusatz.Rollen.Count], mehr, k));
        Geaendert?.Invoke();
    }

    /// <summary>Gästezimmer im Haus; davon hängt ab, wie viele sich zusätzlich bewerben (Paket Hochbau).</summary>
    public Func<int> Zimmerzahl { get; set; } = () => 0;

    /// <summary>Ist eine Forschung fertig? Rollen mit Forschung (Reinigung) kommen erst danach in den Bewerberpool.</summary>
    public Func<string, bool> Erforscht { get; set; } = _ => true;

    private bool Offen(Rolle r) => r.Forschung is null || Erforscht(r.Forschung);

    /// <summary>Neue Rolle frei geworden (Forschung fertig): sofort eine Bewerbung dafür, statt bis zur nächsten Jahreszeit zu warten.</summary>
    public void BewerberDazu(string rolle, Kalender k)
    {
        _bewerber.Add(NeuerBewerber(rolle, Zufall.Fuer(_startzahl(), k.Tag, -79), k));
        Geaendert?.Invoke();
    }

    private Mitarbeiter NeuerBewerber(string rolle, Random z, Kalender k)
    {
        string? eigenschaft = z.NextDouble() < Regeln.OhneEigenschaftAnteil || Regeln.Eigenschaften.Count == 0
            ? null : Regeln.Eigenschaften[z.Next(Regeln.Eigenschaften.Count)].Id;
        string name = $"{Regeln.Vornamen[z.Next(Regeln.Vornamen.Count)]} {Regeln.Nachnamen[z.Next(Regeln.Nachnamen.Count)]}";
        return new Mitarbeiter(NaechsteId++, rolle, name, 1, eigenschaft, Regeln.Lohn(rolle, 1, eigenschaft),
            z.Next(Regeln.AlterVon, Regeln.AlterBis + 1), k.Tag, z.Next());
    }

    /// <summary>Einstellen; heute = Spieltag (steht als „angestellt seit“ in der Personalakte).</summary>
    public bool Einstellen(int bewerberId, out string? grund, int heute = 1)
    {
        grund = null;
        var b = _bewerber.FirstOrDefault(x => x.Id == bewerberId);
        if (b is null)
        {
            grund = T("Diese Bewerbung gibt es nicht mehr.");
            return false;
        }
        _bewerber.Remove(b);
        _team.Add(b with { SeitTag = heute });
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Entlassen (die Rueckfrage stellt die Oberflaeche, U9). Kein Abfindungsgeld in 0.4.</summary>
    public bool Entlassen(int id)
    {
        int weg = _team.RemoveAll(m => m.Id == id);
        if (weg > 0) Geaendert?.Invoke();
        return weg > 0;
    }

    public void Leeren()
    {
        _team.Clear();
        _bewerber.Clear();
        NaechsteId = 1;
        Geaendert?.Invoke();
    }

    public void Setzen(IEnumerable<Mitarbeiter> team, IEnumerable<Mitarbeiter> bewerber, int naechsteId)
    {
        // Erst festhalten: Die Aufrufer reichen oft die eigenen Listen (Team.Append(...)) herein.
        var neuesTeam = team.ToList();
        var neueBewerber = bewerber.ToList();
        _team.Clear();
        _team.AddRange(neuesTeam);
        _bewerber.Clear();
        _bewerber.AddRange(neueBewerber);
        NaechsteId = naechsteId;
        Geaendert?.Invoke();
    }

    /// <summary>Feste Zahl fürs Aussehen aus der Kennung (Startteam, alte Spielstände).</summary>
    public static int AussehenFuer(int id) => unchecked(id * 7919 + 104729) & 0x7fffffff;
}
