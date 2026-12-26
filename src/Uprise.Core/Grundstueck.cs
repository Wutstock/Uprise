using Uprise.Core.Boden;
using Uprise.Core.Versagen;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core;

/// <summary>
/// Das Grundstueck unter dem Bau: Boden mit Probebohrungen, wie weit er eingesunken ist, und Truemmer, die darauf liegen
/// (Bauplan 0.3, Abschnitte 4 und 2.8). Getrennt vom Tragwerk (<see cref="Bauwerk"/>), Code-Richtlinie 3.1, Bauplan 0.4 U4.
/// </summary>
public sealed class Grundstueck
{
    private readonly SortedDictionary<int, Truemmer> _truemmer = new();

    public Grundstueck(Bodenkarte boden) => Boden = boden;

    /// <summary>Wird nach jeder Aenderung ausgeloest (Boden, Einsinken, Truemmer).</summary>
    public event Action? Geaendert;

    /// <summary>Was unter dem Baugelaende liegt.</summary>
    public Bodenkarte Boden { get; private set; }

    /// <summary>Breite in Metern: 64 m im Sandkasten, 30 m im Motel (Bauplan 0.4, Abschnitt 5).</summary>
    public int BreiteMeter => Boden.BreiteMeter;

    /// <summary>Wie weit Fundamente und Fuesse eingesunken sind.</summary>
    public Setzungen Setzungen { get; } = new();

    /// <summary>Truemmer eingestuerzter Teile; behindern nichts, bis sie geraeumt werden.</summary>
    public IEnumerable<Truemmer> Truemmer => _truemmer.Values;

    /// <summary>Naechste freie Truemmer-ID; IDs werden nie wiederverwendet.</summary>
    public int NaechsteTruemmerId { get; private set; } = 1;

    /// <summary>Neuer Boden (Laden, Beispielbauten). Setzt das Einsinken zurueck.</summary>
    public void BodenSetzen(Bodenkarte boden)
    {
        Boden = boden;
        Setzungen.Leeren();
        Geaendert?.Invoke();
    }

    /// <summary>Zugekauftes Land rechts anfügen; Einsinken, Trümmer und Bohrungen bleiben.</summary>
    public void Erweitern(IEnumerable<Bodenabschnitt> neue)
    {
        Boden = Boden.Erweitert(neue);
        Geaendert?.Invoke();
    }

    /// <summary>Probebohrung an diesem Meter (Bauplan 0.3, 4.6); false, wenn dort schon gebohrt wurde.</summary>
    public bool Bohren(int meter, int tiefeM = 10)
    {
        if (!Boden.Bohren(meter, tiefeM)) return false;
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Rand um eine Grube, der beim Graben mit sichtbar wird (Paket Welt und Untergrund, Teil B).</summary>
    public const int GrabenRandM = 1;

    /// <summary>Eine Grube wurde ausgehoben: Sie und 1 m Rand ringsum (seitlich und darunter) sind jetzt bekannt.</summary>
    public void Graben(int vonM, int bisM, int tiefeVonM, int tiefeBisM) =>
        Aufdecken(vonM - GrabenRandM, bisM + GrabenRandM, tiefeVonM, tiefeBisM + GrabenRandM);

    /// <summary>Deckt ein Rechteck im Boden auf (Graben, Gutachten); meldet nur, wenn sich etwas geaendert hat.</summary>
    public int Aufdecken(int vonM, int bisM, int tiefeVonM, int tiefeBisM)
    {
        int neu = Boden.Aufdecken(vonM, bisM, tiefeVonM, tiefeBisM);
        if (neu > 0) Geaendert?.Invoke();
        return neu;
    }

    /// <summary>Nach dem Einsinken: Statik neu rechnen lassen und die Ansicht auffrischen.</summary>
    public void SetzungGeaendert() => Geaendert?.Invoke();

    /// <summary>Ein eingestuerztes Teil wird zum Truemmerhaufen.</summary>
    public Truemmer TruemmerAblegen(Bauteil teil, double tonnen)
    {
        double von, bis;
        if (teil.IstSenkrecht)
        {
            // Ein senkrechtes Teil kippt um und liegt als Haufen neben seinem Fuss.
            double breite = Math.Min(3, Math.Max(1, teil.LaengeMeter / 2));
            von = teil.Start.XMeter - breite / 2;
            bis = teil.Start.XMeter + breite / 2;
        }
        else
        {
            von = teil.Start.XMeter;
            bis = teil.Ende.XMeter;
        }
        var t = new Truemmer(NaechsteTruemmerId++, Math.Max(0, von), Math.Min(BreiteMeter, bis), teil.MaterialId, tonnen);
        _truemmer.Add(t.Id, t);
        Geaendert?.Invoke();
        return t;
    }

    /// <summary>Setzt einen Truemmerhaufen mit seiner ID wieder ein (Laden, Rueckgaengig).</summary>
    public void TruemmerEinsetzen(Truemmer t)
    {
        if (_truemmer.ContainsKey(t.Id)) throw new InvalidOperationException(T("Trümmer Nr. {0} gibt es schon.", t.Id));
        _truemmer.Add(t.Id, t);
        NaechsteTruemmerId = Math.Max(NaechsteTruemmerId, t.Id + 1);
        Geaendert?.Invoke();
    }

    public bool TruemmerRaeumen(int id)
    {
        if (!_truemmer.Remove(id)) return false;
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Raeumt alles weg; gibt zurueck, wie viele Haufen es waren.</summary>
    public int AlleTruemmerRaeumen()
    {
        int anzahl = _truemmer.Count;
        if (anzahl == 0) return 0;
        _truemmer.Clear();
        Geaendert?.Invoke();
        return anzahl;
    }

    /// <summary>Der Truemmerhaufen am Punkt (Meter), wenn dort einer liegt.</summary>
    public Truemmer? TruemmerAm(double xMeter, double yMeter) =>
        yMeter is < -0.5 or > 1.5 ? null : _truemmer.Values.FirstOrDefault(t => xMeter >= t.XVonM - 0.25 && xMeter <= t.XBisM + 0.25);

    /// <summary>Truemmer und Einsinken zuruecksetzen (Laden); ohne Ereignis, das loest das Bauwerk aus.</summary>
    internal void Leeren(int naechsteTruemmerId)
    {
        _truemmer.Clear();
        Setzungen.Leeren();
        NaechsteTruemmerId = naechsteTruemmerId;
    }
}
