using Godot;
using Uprise.Core.Ton;

namespace Uprise.Darstellung;

/// <summary>
/// Spielt das Ton-Grundpaket (Norman 22.12.2026): Effekte über einen kleinen Vorrat an Abspielern auf dem Kanal „Effekte“,
/// Wind und Stimmen als leise Schleifen auf „Umgebung“. Die drei Regler (Gesamt, Effekte, Umgebung) stehen in den Optionen
/// und in der Einstellungsdatei des Spielers. Jeder Knopf klickt. Welche Spielereignisse klingen, entscheidet
/// <see cref="Tonsteuerung"/>; die Werte stehen in <c>Daten/toene.json</c>.
/// </summary>
public partial class Tonanlage : Node
{
    private const string Pfad = "user://einstellungen.cfg";
    public const string Gesamt = "Master", Effekte = "Effekte", Umgebung = "Umgebung", Musik = "Musik";
    private const int Vorrat = 6;
    private const float Glaetten = 1.5f; // Umgebung gleitet in etwa 1 Sekunde auf den neuen Pegel

    private readonly Tonregeln _regeln = Tonregeln.Standard();
    private readonly Taktsperre _sperre;
    private readonly Dictionary<string, AudioStream> _toene = new();
    private readonly List<AudioStreamPlayer> _abspieler = new();
    private readonly Dictionary<string, AudioStreamPlayer> _schleifen = new();
    private readonly Dictionary<string, float> _ziel = new();
    private int _naechster;

    public Tonanlage()
    {
        _sperre = new Taktsperre(_regeln);
        Name = "Tonanlage";
    }

    /// <summary>Zuletzt gespielte Effekte, für die Eingabeprobe.</summary>
    internal List<string> Gespielt { get; } = new();

    public override void _Ready()
    {
        foreach (string kanal in new[] { Effekte, Umgebung, Musik })
            if (AudioServer.GetBusIndex(kanal) < 0)
            {
                AudioServer.AddBus();
                int i = AudioServer.BusCount - 1;
                AudioServer.SetBusName(i, kanal);
                AudioServer.SetBusSend(i, Gesamt);
            }
        foreach (string name in _regeln.Effekte.Keys)
            if (Laden(name) is { } s) _toene[name] = s;
        for (int i = 0; i < Vorrat; i++)
        {
            var p = new AudioStreamPlayer { Bus = Effekte };
            AddChild(p);
            _abspieler.Add(p);
        }
        // Paket „Lebendige Baustelle und Klangwelt“ (Norman 25.12.2026): Küche, Ofen, Technik, Vögel, Grillen dazu.
        foreach (string name in new[] { "wind", "stimmen", "regen" }.Concat(new Uprise.Core.Ton.Klangwelt(Uprise.Core.Ton.Klangweltregeln.Standard()).Schleifen))
        {
            if (Laden(name) is not AudioStreamWav s) continue;
            s.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            s.LoopBegin = 0;
            s.LoopEnd = (int)(s.GetLength() * s.MixRate);
            var p = new AudioStreamPlayer { Stream = s, Bus = Umgebung, VolumeDb = -80 };
            AddChild(p);
            _schleifen[name] = p;
            _ziel[name] = 0;
        }
        if (_regeln.Musik is { } m)
        {
            _musikwahl = new Uprise.Core.Ton.Musikwahl(m);
            _musik = new AudioStreamPlayer { Bus = Musik, VolumeDb = (float)m.LautDb };
            _musik.Finished += () => { _laeuft = null; _seitEnde = 0; };
            AddChild(_musik);
        }
        var datei = new ConfigFile();
        datei.Load(Pfad);
        foreach (var (kanal, standard) in Kanaele())
            Setzen(kanal, (int)datei.GetValue("ton", kanal, standard), speichern: false);
        // Jeder Knopf klickt, auch die, die erst später entstehen.
        GetTree().NodeAdded += KnopfAnmelden;
        Anmelden(GetTree().Root);
    }

    /// <summary>Die vier Regler mit ihren Startwerten (Musik seit R37, 25.12.2026).</summary>
    public IEnumerable<(string Kanal, int Standard)> Kanaele() => new[]
    {
        (Gesamt, _regeln.Lautstaerke.Gesamt), (Effekte, _regeln.Lautstaerke.Effekte), (Umgebung, _regeln.Lautstaerke.Umgebung),
        (Musik, _regeln.Lautstaerke.Musik),
    };

    /// <summary>Aktueller Regler eines Kanals in Prozent.</summary>
    public int Prozent(string kanal) => _prozent.GetValueOrDefault(kanal, 80);
    private readonly Dictionary<string, int> _prozent = new();

    /// <summary>Die Eingabeprobe stellt um, ohne Normans Einstellung zu überschreiben.</summary>
    internal static bool Speichert { get; set; } = true;

    public void Setzen(string kanal, int prozent, bool speichern = true)
    {
        prozent = Tonregeln.Regler.Gueltig(prozent);
        _prozent[kanal] = prozent;
        int bus = AudioServer.GetBusIndex(kanal);
        if (bus >= 0)
        {
            var db = Tonregeln.Dezibel(prozent);
            AudioServer.SetBusMute(bus, db is null);
            AudioServer.SetBusVolumeDb(bus, (float)(db ?? 0));
        }
        if (!speichern || !Speichert) return;
        var datei = new ConfigFile();
        datei.Load(Pfad); // andere Einstellungen behalten
        datei.SetValue("ton", kanal, prozent);
        datei.Save(Pfad);
    }

    /// <summary>Ein Geräusch abspielen, wenn sein Abstand (toene.json) um ist.</summary>
    public void Spielen(string name)
    {
        if (!_sperre.Darf(name, Time.GetTicksMsec() / 1000.0)) return;
        Gespielt.Add(name);
        if (Gespielt.Count > 50) Gespielt.RemoveAt(0);
        if (!_toene.TryGetValue(name, out var s)) return;
        var p = _abspieler[_naechster];
        _naechster = (_naechster + 1) % _abspieler.Count;
        p.Stream = s;
        p.VolumeDb = (float)_regeln.Effekte[name].LautDb;
        p.Play();
    }

    /// <summary>Umgebung: Pegel 0–1 je Schleife (Wind, Stimmen).</summary>
    public void Umgebungspegel(string name, double pegel) => _ziel[name] = (float)Math.Clamp(pegel, 0, 1);

    internal float Pegel(string name) => _ziel.GetValueOrDefault(name);

    // Musik (R37): Stück nach Spielstunde, nach jedem Durchlauf eine Pause, beim Wechsel ausblenden.
    private Uprise.Core.Ton.Musikwahl? _musikwahl;
    private AudioStreamPlayer? _musik;
    private string? _laeuft;
    private double _seitEnde = 1e9, _ausblenden;

    /// <summary>Spielstunde für die Musikwahl (Tonsteuerung setzt sie); null = keine Musik (z. B. Sandkasten).</summary>
    public double? MusikStunde { get; set; }

    /// <summary>Welches Stück gerade läuft (für die Eingabeprobe).</summary>
    internal string? LaufendesStueck => _laeuft;

    private void MusikWeiter(double delta)
    {
        if (_musikwahl is null || _musik is null) return;
        var m = _musikwahl.Regeln;
        if (_laeuft is not null && (MusikStunde is not double h0 || _musikwahl.Wechsel(_laeuft, h0)))
        {
            _ausblenden += delta;
            _musik.VolumeDb = (float)(m.LautDb + Mathf.LinearToDb((float)Math.Max(0.001, 1 - _ausblenden / m.UeberblendenSek)));
            if (_ausblenden < m.UeberblendenSek) return;
            _musik.Stop();
            _laeuft = null;
            _seitEnde = m.PauseSek; // anderes Stück gleich danach, ohne lange Pause
        }
        if (_laeuft is not null || MusikStunde is not double h) return;
        _seitEnde += delta;
        if (!_musikwahl.NeuerDurchlauf(_seitEnde)) return;
        string stueck = _musikwahl.Stueck(h);
        if (!ResourceLoader.Exists($"res://musik/{stueck}.ogg")) return;
        _musik.Stream = GD.Load<AudioStream>($"res://musik/{stueck}.ogg");
        _musik.VolumeDb = (float)m.LautDb;
        _ausblenden = 0;
        _laeuft = stueck;
        _musik.Play();
    }

    public override void _Process(double delta)
    {
        MusikWeiter(delta);
        foreach (var (name, p) in _schleifen)
        {
            float ziel = _ziel[name];
            float jetzt = Mathf.DbToLinear(p.VolumeDb);
            float neu = Mathf.MoveToward(jetzt, ziel, (float)delta / Glaetten);
            p.VolumeDb = neu <= 0.001f ? -80 : Mathf.LinearToDb(neu);
            if (ziel > 0 && !p.Playing) p.Play();
            else if (ziel <= 0 && neu <= 0.001f && p.Playing) p.Stop();
        }
    }

    private static AudioStream? Laden(string name) => ResourceLoader.Exists($"res://ton/{name}.wav") ? GD.Load<AudioStream>($"res://ton/{name}.wav") : null;

    private void Anmelden(Node knoten)
    {
        KnopfAnmelden(knoten);
        foreach (var kind in knoten.GetChildren()) Anmelden(kind);
    }

    private void KnopfAnmelden(Node knoten)
    {
        if (knoten is BaseButton k && !k.HasMeta("ton"))
        {
            k.SetMeta("ton", true);
            k.Pressed += () => Spielen("klick");
        }
    }
}
