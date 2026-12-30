using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;
using Uprise.Core.Wissen;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Tech-Baum im Forschungsfenster (Bauplan 0.7b Teil E, Emre + Felix): Spalten nach Voraussetzungen (<see cref="Forschungsbaum"/>),
/// Linien von der Voraussetzung zum Projekt. Erforscht grün, eingereiht gelbbraun mit Platznummer, noch nicht möglich blass;
/// Mini-Techs kleiner. Klick auf ein Feld = einreihen (samt fehlender Voraussetzungen) bzw. abbrechen. Überfahren hebt den
/// ganzen Weg dorthin hervor, alles andere tritt zurück (Norman 30.12.2026).
/// </summary>
public partial class Forschungsbaumansicht : Control
{
    // T-164 (Normans Test 0.8): gestreckt, damit die rechtwinkligen Linien Platz haben; links die Themennamen (T-163).
    private const float Breite = 172, Hoehe = 40, AbstandX = 64, AbstandY = 14, Rand = 130;
    private static readonly Color Laeuft = Stilthema.Warnung;
    private static readonly Color Linie = new(0.42f, 0.27f, 0.12f, 0.45f);
    private static readonly Color Pfadlinie = new("c0442e");
    private const float Zurueckgetreten = 0.4f;
    private readonly Dictionary<string, Button> _felder = new();
    private IReadOnlyList<Baumfeld> _baum = Array.Empty<Baumfeld>();
    private Forschungsregeln? _regeln;
    /// <summary>Überfahrene Forschung und alles, was man dafür braucht.</summary>
    private string? _ziel;
    private HashSet<string> _pfad = new();
    private IReadOnlyList<Themenband> _baender = Array.Empty<Themenband>();

    /// <summary>Einreihen (true) oder abbrechen (false).</summary>
    public event Action<string, bool>? Gewuenscht;

    public void Zeigen(Spielwelt w)
    {
        string? ziel = _ziel; // beim Neuaufbau bleibt der Weg unter der Maus hervorgehoben
        foreach (var c in GetChildren())
        {
            RemoveChild(c);
            c.QueueFree();
        }
        _felder.Clear();
        var f = w.Forschung;
        _regeln = f.Regeln;
        var schlange = f.Schlange.ToList();
        (_baum, _baender) = Forschungsbaum.NachThemen(f.Regeln.Projekte, f.Regeln.Themen);
        foreach (var band in _baender)
        {
            var titel = new Label { Text = band.Name, Position = new Vector2(6, band.ErsteZeile * (Hoehe + AbstandY) + 4), Size = new Vector2(Rand - 12, Hoehe) };
            titel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            SchriftSetzen(titel, 13);
            titel.AddThemeColorOverride("font_color", Textblass);
            AddChild(titel);
        }
        foreach (var feld in _baum)
        {
            var p = feld.Projekt;
            int platz = schlange.IndexOf(p.Id);
            bool drin = platz >= 0, fertig = f.Erforscht(p.Id);
            string? grund = fertig || drin ? null : f.GrundMitPfad(p.Id);
            var k = Knopf(Passend(drin ? T("{0}. {1}", platz + 1, p.Name) : p.Name),
                $"{Forschungsfenster.Stand(w, p)}\n{p.Bringt}" + (fertig || drin ? "" : Forschungsfenster.PfadText(f, p.Id)) + (grund is null ? "" : "\n" + grund),
                () => Gewuenscht?.Invoke(p.Id, !drin));
            k.Disabled = fertig || grund is not null;
            float h = p.IstMini ? Hoehe * 0.75f : Hoehe;
            k.Position = Ort(feld);
            k.ClipText = true;
            k.Icon = Forschungsbilder.Bild(p.Id); // T-206
            k.TextureFilter = TextureFilterEnum.Nearest;
            k.Size = new Vector2(Breite, h); // zuletzt: ohne ClipText wäre die Mindestbreite der ganze Name
            var farbe = fertig ? Gut : drin ? Laeuft : grund is not null ? Textblass : Stilthema.Text;
            k.AddThemeColorOverride("font_color", farbe);
            k.AddThemeColorOverride("font_disabled_color", farbe);
            k.AddThemeColorOverride("icon_disabled_color", new Color(1, 1, 1, 0.85f));
            string id = p.Id;
            k.MouseEntered += () => Hervorheben(id);
            k.MouseExited += () => { if (_ziel == id) Hervorheben(null); };
            _felder[p.Id] = k;
            AddChild(k);
        }
        int spalten = _baum.Count == 0 ? 0 : _baum.Max(b => b.Spalte) + 1;
        int zeilen = _baum.Count == 0 ? 0 : _baum.Max(b => b.Zeile) + 1;
        CustomMinimumSize = new Vector2(Rand + spalten * (Breite + AbstandX), zeilen * (Hoehe + AbstandY));
        Hervorheben(ziel);
    }

    /// <summary>Den Weg zu dieser Forschung hervorheben; null = nichts.</summary>
    internal void Hervorheben(string? id)
    {
        _ziel = id;
        _pfad = id is null || _regeln is null ? new() : Forschungsbaum.Pfad(_regeln, id).Select(p => p.Id).ToHashSet();
        foreach (var (feld, k) in _felder) k.Modulate = _pfad.Count == 0 || _pfad.Contains(feld) ? Colors.White : new Color(1, 1, 1, Zurueckgetreten);
        QueueRedraw();
    }

    internal IReadOnlySet<string> Pfad => _pfad;

    private static string Passend(string name) => name.Length > 20 ? name[..19] + "…" : name;

    private static Vector2 Ort(Baumfeld f) => new(Rand + f.Spalte * (Breite + AbstandX), f.Zeile * (Hoehe + AbstandY));

    public override void _Draw()
    {
        // Themenbänder abwechselnd leicht hinterlegt, mit Trennlinie (T-163).
        for (int i = 0; i < _baender.Count; i++)
        {
            var b = _baender[i];
            float y = b.ErsteZeile * (Hoehe + AbstandY) - AbstandY / 2, h = b.Zeilen * (Hoehe + AbstandY);
            if (i % 2 == 0) DrawRect(new Rect2(0, y, Size.X, h), new Color(0.42f, 0.27f, 0.12f, 0.06f));
            if (i > 0) DrawLine(new Vector2(0, y), new Vector2(Size.X, y), new Color(0.42f, 0.27f, 0.12f, 0.3f), 1);
        }
        // T-164: Linien rechtwinklig – waagrecht aus der Voraussetzung, im Spalt vor dem Ziel senkrecht, dann waagrecht hinein.
        LinienZeichnen(false);
        LinienZeichnen(true); // der hervorgehobene Weg liegt über allen anderen Linien
        if (_pfad.Count == 0) return;
        foreach (var feld in _baum)
        {
            var platz = new Rect2(Ort(feld), _felder[feld.Projekt.Id].Size);
            if (_pfad.Contains(feld.Projekt.Id)) DrawRect(platz.Grow(3), Pfadlinie);
            else DrawRect(platz, Stilthema.Seitenfarbe); // Linien scheinen nicht durch zurückgetretene Felder
        }
    }

    private void LinienZeichnen(bool imPfad)
    {
        var nachId = _baum.ToDictionary(b => b.Projekt.Id);
        var farbe = imPfad ? Pfadlinie : _pfad.Count > 0 ? Linie with { A = 0.2f } : Linie;
        foreach (var feld in _baum)
            foreach (var v in feld.Projekt.Voraussetzungen)
                if (imPfad == (_pfad.Contains(feld.Projekt.Id) && _pfad.Contains(v)) && nachId.TryGetValue(v, out var von))
                {
                    var a = Ort(von) + new Vector2(Breite, Hoehe / 2);
                    var e = Ort(feld) + new Vector2(0, Hoehe / 2);
                    float knick = e.X - AbstandX / 2 + (feld.Zeile % 3 - 1) * 10; // je Ziel eigener Knick, keine Sammelleitung
                    DrawPolyline(new[] { a, new Vector2(knick, a.Y), new Vector2(knick, e.Y), e }, farbe, imPfad ? 4 : 2);
                    DrawCircle(e, imPfad ? 5 : 3, farbe);
                }
    }

    /// <summary>Eingabeprobe: Mitte eines Felds.</summary>
    internal Vector2 FeldMitte(string id) => _felder[id].GetGlobalRect().GetCenter();
}
