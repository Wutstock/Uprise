using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;
using Uprise.Core.Wissen;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Tech-Baum im Forschungsfenster (Bauplan 0.7b Teil E, Emre + Felix): Spalten nach Voraussetzungen (<see cref="Forschungsbaum"/>),
/// Linien von der Voraussetzung zum Projekt. Erforscht grün, läuft gelb, gesperrt grau; Mini-Techs kleiner und heller.
/// Klick auf ein Feld = einreihen bzw. abbrechen (gleicher Weg wie in der Liste).
/// </summary>
public partial class Forschungsbaumansicht : Control
{
    private const float Breite = 150, Hoehe = 40, AbstandX = 40, AbstandY = 10;
    private static readonly Color Laeuft = new("f4d03f");
    private static readonly Color Gesperrt = new("7f7f7f");
    private static readonly Color Linie = new(1, 1, 1, 0.35f);
    private readonly Dictionary<string, Button> _felder = new();
    private IReadOnlyList<Baumfeld> _baum = Array.Empty<Baumfeld>();

    /// <summary>Einreihen (true) oder abbrechen (false).</summary>
    public event Action<string, bool>? Gewuenscht;

    public void Zeigen(Spielwelt w)
    {
        foreach (var c in GetChildren())
        {
            RemoveChild(c);
            c.QueueFree();
        }
        _felder.Clear();
        var f = w.Forschung;
        _baum = Forschungsbaum.Anordnen(f.Regeln.Projekte);
        foreach (var feld in _baum)
        {
            var p = feld.Projekt;
            bool drin = f.Schlange.Contains(p.Id), fertig = f.Erforscht(p.Id);
            string? grund = fertig || drin ? null : f.Grund(p.Id);
            var k = Knopf(Passend(p.Name), $"{Forschungsfenster.Stand(w, p)}\n{p.Bringt}" + (grund is null ? "" : "\n" + grund),
                () => Gewuenscht?.Invoke(p.Id, !drin));
            k.Disabled = fertig || grund is not null;
            float h = p.IstMini ? Hoehe * 0.75f : Hoehe;
            k.Position = Ort(feld);
            k.Size = new Vector2(Breite, h);
            k.ClipText = true;
            var farbe = fertig ? Okgruen : drin ? Laeuft : grund is not null ? Gesperrt : Colors.White;
            if (p.IstMini) farbe = farbe.Lightened(0.25f);
            k.AddThemeColorOverride("font_color", farbe);
            k.AddThemeColorOverride("font_disabled_color", farbe);
            _felder[p.Id] = k;
            AddChild(k);
        }
        int spalten = _baum.Count == 0 ? 0 : _baum.Max(b => b.Spalte) + 1;
        int zeilen = _baum.Count == 0 ? 0 : _baum.Max(b => b.Zeile) + 1;
        CustomMinimumSize = new Vector2(spalten * (Breite + AbstandX), zeilen * (Hoehe + AbstandY));
        QueueRedraw();
    }

    private static string Passend(string name) => name.Length > 20 ? name[..19] + "…" : name;

    private static Vector2 Ort(Baumfeld f) => new(f.Spalte * (Breite + AbstandX), f.Zeile * (Hoehe + AbstandY));

    public override void _Draw()
    {
        var nachId = _baum.ToDictionary(b => b.Projekt.Id);
        foreach (var feld in _baum)
            foreach (var v in feld.Projekt.Voraussetzungen)
                if (nachId.TryGetValue(v, out var von))
                {
                    var a = Ort(von) + new Vector2(Breite, Hoehe / 2);
                    var e = Ort(feld) + new Vector2(0, Hoehe / 2);
                    DrawLine(a, e, Linie, 2); // gerade Linie: gemeinsame Knicke sähen aus wie eine Sammelleitung
                    DrawCircle(e, 3, Linie);
                }
    }

    /// <summary>Eingabeprobe: Mitte eines Felds.</summary>
    internal Vector2 FeldMitte(string id) => _felder[id].GetGlobalRect().GetCenter();
}
