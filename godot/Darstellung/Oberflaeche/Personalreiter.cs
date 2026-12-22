using Godot;
using Uprise.Core.Belegschaft;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Darstellung;

/// <summary>
/// Reiter „Personal“ im Infofenster eines Serviceraums (Normans Test 0.9, T-192): je Arbeitsplatz ein Bild der Kraft; ein
/// leerer Platz ist ein gestricheltes Rechteck mit Plus. Klick aufs Plus öffnet die Bewerber genau dieser Rolle.
/// </summary>
public partial class Personalreiter : VBoxContainer
{
    private readonly Label _kopf = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly HFlowContainer _plaetze = new();
    private readonly List<Button> _plus = new();

    /// <summary>Plus gedrückt: Bewerber dieser Rolle zeigen.</summary>
    public event Action<string>? EinstellenGewuenscht;

    /// <summary>Personalakte öffnen (Id).</summary>
    public event Action<int>? AkteGewuenscht;

    public Personalreiter(float breite)
    {
        Name = T("Personal");
        CustomMinimumSize = new Vector2(breite, 0);
        AddChild(_kopf);
        AddChild(_plaetze);
    }

    internal Vector2? PlusMitte => _plus.Count > 0 && _plus[0].IsInsideTree() ? _plus[0].GetGlobalRect().GetCenter() : null;

    public void Setzen(Besetzung? b, Personalregeln regeln)
    {
        foreach (var c in _plaetze.GetChildren())
        {
            _plaetze.RemoveChild(c);
            c.QueueFree();
        }
        _plus.Clear();
        if (b is null) return;
        string rolle = regeln.Rolle(b.Platz.Rolle).Name;
        _kopf.Text = b.Fehlen > 0
            ? T("{0}: {1} von {2} Plätzen besetzt. ⚠ Es fehlt Personal – Plus drücken, um jemanden einzustellen.", rolle, b.Da.Count, b.Da.Count + b.Fehlen)
            : T("{0}: alle {1} Plätze besetzt.", rolle, b.Da.Count);
        foreach (var m in b.Da)
        {
            var bild = new TextureButton
            {
                TextureNormal = Portraitmaler.Bild(m), CustomMinimumSize = new Vector2(48, 60), IgnoreTextureSize = true,
                StretchMode = TextureButton.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.Nearest,
                TooltipText = T("{0} – Personalakte öffnen", m.Name), MouseDefaultCursorShape = CursorShape.PointingHand,
            };
            int id = m.Id;
            bild.Pressed += () => AkteGewuenscht?.Invoke(id);
            _plaetze.AddChild(bild);
        }
        for (int i = 0; i < b.Fehlen; i++)
        {
            var plus = new LeererPlatz { Text = "+", CustomMinimumSize = new Vector2(48, 60), TooltipText = T("{0} einstellen: Bewerbungen zeigen", rolle) };
            string r = b.Platz.Rolle;
            plus.Pressed += () => EinstellenGewuenscht?.Invoke(r);
            _plus.Add(plus);
            _plaetze.AddChild(plus);
        }
    }

    /// <summary>Knopf ohne Rahmen, mit gestricheltem Rechteck an der Stelle des Bildes.</summary>
    internal partial class LeererPlatz : Button
    {
        public LeererPlatz()
        {
            Flat = true;
            MouseDefaultCursorShape = CursorShape.PointingHand;
            AddThemeFontSizeOverride("font_size", 28);
        }

        public override void _Draw()
        {
            var farbe = IsHovered() ? new Color("f0d060") : new Color(1, 1, 1, 0.55f);
            var r = new Rect2(Vector2.One * 2, Size - Vector2.One * 4);
            Strich(r.Position, r.Position + new Vector2(r.Size.X, 0), farbe);
            Strich(r.Position + new Vector2(0, r.Size.Y), r.End, farbe);
            Strich(r.Position, r.Position + new Vector2(0, r.Size.Y), farbe);
            Strich(r.Position + new Vector2(r.Size.X, 0), r.End, farbe);
        }

        private void Strich(Vector2 a, Vector2 b, Color farbe) => DrawDashedLine(a, b, farbe, 2, 5);

        public override void _Notification(int what)
        {
            if (what is (int)NotificationMouseEnter or (int)NotificationMouseExit) QueueRedraw();
        }
    }
}
