using static Uprise.Core.Texte.Sprache;
using Godot;

namespace Uprise.Darstellung;

/// <summary>Rueckfrage vor Gefaehrlichem, z. B. einem Abriss, bei dem etwas mit einstuerzt (Bauplan 0.3, A3; UI-Konzept U9).</summary>
public partial class Rueckfrage : ConfirmationDialog
{
    private Action? _ja;

    public Rueckfrage()
    {
        Title = T("Wirklich abreißen?");
        OkButtonText = T("Abreißen");
        CancelButtonText = T("Abbrechen");
        Confirmed += () => { var ja = _ja; _ja = null; ja?.Invoke(); };
        Canceled += () => _ja = null;
    }

    public void Fragen(string text, Action ja)
    {
        _ja = ja;
        DialogText = text;
        PopupCentered();
    }

    /// <summary>Fuer die Eingabeprobe: antworten wie mit den Knoepfen.</summary>
    internal void Beantworten(bool ja)
    {
        if (ja) GetOkButton().EmitSignal(BaseButton.SignalName.Pressed);
        else GetCancelButton().EmitSignal(BaseButton.SignalName.Pressed);
    }
}
