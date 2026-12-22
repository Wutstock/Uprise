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
    // T-164 (Normans Test 0.8): gestreckt, damit die rechtwinkligen Linien Platz haben; links die Themennamen (T-163).
    private const float Breite = 150, Hoehe = 40, AbstandX = 70, AbstandY = 14, Rand = 130;
    private static readonly Color Laeuft = new("f4d03f");
    private static readonly Color Gesperrt = new("7f7f7f");
    private static readonly Color Linie = new(1, 1, 1, 0.35f);
    private readonly Dictionary<string, Button> _felder = new();
    private IReadOnlyList<Baumfeld> _baum = Array.Empty<Baumfeld>();
    private IReadOnlyList<Themenband> _baender = Array.Empty<Themenband>();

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
        (_baum, _baender) = Forschungsbaum.NachThemen(f.Regeln.Projekte, f.Regeln.Themen);
        foreach (var band in _baender)
        {
            var titel = new Label { Text = band.Name, Position = new Vector2(6, band.ErsteZeile * (Hoehe + AbstandY) + 4), Size = new Vector2(Rand - 12, Hoehe) };
            titel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            SchriftSetzen(titel, 13);
            titel.AddThemeColorOverride("font_color", new Color("d8c9a8"));
            AddChild(titel);
        }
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
            k.Icon = Forschungsbilder.Bild(p.Id); // T-206
            k.TextureFilter = TextureFilterEnum.Nearest;
            var farbe = fertig ? Okgruen : drin ? Laeuft : grund is not null ? Gesperrt : Colors.White;
            if (p.IstMini) farbe = farbe.Lightened(0.25f);
            k.AddThemeColorOverride("font_color", farbe);
            k.AddThemeColorOverride("font_disabled_color", farbe);
            _felder[p.Id] = k;
            AddChild(k);
        }
        int spalten = _baum.Count == 0 ? 0 : _baum.Max(b => b.Spalte) + 1;
        int zeilen = _baum.Count == 0 ? 0 : _baum.Max(b => b.Zeile) + 1;
        CustomMinimumSize = new Vector2(Rand + spalten * (Breite + AbstandX), zeilen * (Hoehe + AbstandY));
        QueueRedraw();
    }

    private static string Passend(string name) => name.Length > 20 ? name[..19] + "…" : name;

    private static Vector2 Ort(Baumfeld f) => new(Rand + f.Spalte * (Breite + AbstandX), f.Zeile * (Hoehe + AbstandY));

    public override void _Draw()
    {
        // Themenbänder abwechselnd leicht hinterlegt, mit Trennlinie (T-163).
        for (int i = 0; i < _baender.Count; i++)
        {
            var b = _baender[i];
            float y = b.ErsteZeile * (Hoehe + AbstandY) - AbstandY / 2, h = b.Zeilen * (Hoehe + AbstandY);
            if (i % 2 == 0) DrawRect(new Rect2(0, y, Size.X, h), new Color(1, 1, 1, 0.04f));
            if (i > 0) DrawLine(new Vector2(0, y), new Vector2(Size.X, y), new Color(1, 1, 1, 0.15f), 1);
        }
        // T-164: Linien rechtwinklig – waagrecht aus der Voraussetzung, im Spalt vor dem Ziel senkrecht, dann waagrecht hinein.
        var nachId = _baum.ToDictionary(b => b.Projekt.Id);
        foreach (var feld in _baum)
            foreach (var v in feld.Projekt.Voraussetzungen)
                if (nachId.TryGetValue(v, out var von))
                {
                    var a = Ort(von) + new Vector2(Breite, Hoehe / 2);
                    var e = Ort(feld) + new Vector2(0, Hoehe / 2);
                    float knick = e.X - AbstandX / 2 + (feld.Zeile % 3 - 1) * 10; // je Ziel eigener Knick, keine Sammelleitung
                    DrawPolyline(new[] { a, new Vector2(knick, a.Y), new Vector2(knick, e.Y), e }, Linie, 2);
                    DrawCircle(e, 3, Linie);
                }
    }

    /// <summary>Eingabeprobe: Mitte eines Felds.</summary>
    internal Vector2 FeldMitte(string id) => _felder[id].GetGlobalRect().GetCenter();
}
