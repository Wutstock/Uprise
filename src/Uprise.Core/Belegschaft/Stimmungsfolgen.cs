namespace Uprise.Core.Belegschaft;

/// <summary>Was ein Tagesabschluss für eine überlastete Kraft bedeutet.</summary>
public enum Stimmungsfolge { Keine, Warnung, Kuendigung }

/// <summary>
/// Stimmung wirkt (Stufe 0.6, Teil E): überlastete Kräfte arbeiten 20 % schlechter; nach 4 Tagen Überlastung am Stück
/// kommt eine Warnung, nach 7 kündigt die Kraft. Jeder Tag ohne Überlastung setzt den Zähler zurück (Annahme B12).
/// </summary>
public sealed class Stimmungsfolgen
{
    private readonly Stimmungsfolgenregeln _regeln;
    private readonly Dictionary<int, int> _tage = new();

    public Stimmungsfolgen(Stimmungsfolgenregeln regeln) => _regeln = regeln;

    public Stimmungsfolgenregeln Regeln => _regeln;

    /// <summary>Tage am Stück überlastet (für Personalakte und Spielstand).</summary>
    public IReadOnlyDictionary<int, int> Tage => _tage;

    public int TageVon(int mitarbeiterId) => _tage.GetValueOrDefault(mitarbeiterId);

    /// <summary>Arbeitsfaktor: 1, überlastet 0,8.</summary>
    public double Faktor(Stimmung? s) => s == Stimmung.Ueberlastet ? _regeln.UeberlastetFaktor : 1;

    /// <summary>Ein Tag ist vorbei: Zähler weiter oder zurück; liefert, wer gewarnt wird oder kündigt.</summary>
    public IReadOnlyList<(Mitarbeiter Kraft, Stimmungsfolge Folge)> Tagesabschluss(IEnumerable<(Mitarbeiter Kraft, Stimmung? Stimmung)> team)
    {
        var folgen = new List<(Mitarbeiter, Stimmungsfolge)>();
        var da = new HashSet<int>();
        foreach (var (m, s) in team)
        {
            da.Add(m.Id);
            if (s != Stimmung.Ueberlastet)
            {
                _tage.Remove(m.Id);
                continue;
            }
            int t = _tage[m.Id] = TageVon(m.Id) + 1;
            if (t >= _regeln.KuendigungAbTag) folgen.Add((m, Stimmungsfolge.Kuendigung));
            else if (t == _regeln.WarnungAbTag) folgen.Add((m, Stimmungsfolge.Warnung));
        }
        foreach (var id in _tage.Keys.Where(id => !da.Contains(id)).ToList()) _tage.Remove(id);
        return folgen;
    }

    public void Setzen(IEnumerable<KeyValuePair<int, int>> tage)
    {
        _tage.Clear();
        foreach (var (id, t) in tage) if (t > 0) _tage[id] = t;
    }

    public void Leeren() => _tage.Clear();
}
