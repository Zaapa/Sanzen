using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Common.Commands;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.UI;

/// <summary>
/// La console dei comandi di prova (SNZ-213), solo coi comandi di prova accesi: <see cref="IsToggle"/> apre in basso una riga nello stile
/// Forgia; Invio esegue, Esc (o di nuovo il tasto) chiude, freccia su e giù richiamano i comandi di prima (<see cref="CommandHistory"/>),
/// Tab completa il nome. Mentre la riga ha il focus il personaggio sta fermo, come con ogni schermata. I comandi e chi li esegue non sono
/// qui: la console scrive, mostra gli esiti e basta.
/// </summary>
public partial class DebugConsole : CanvasLayer
{
    public const string Scene = "res://scenes/ui/debug_console.tscn";

    /// <summary>Il segnaposto della riga vuota.</summary>
    public const string PromptKey = "debug.console.prompt";

    // Quante righe di esito restano a schermo.
    private const int ShownLines = 8;

    private static readonly StringName DoneVariation = "HudLabel";
    private static readonly StringName FailedVariation = "WarningLabel";
    private static readonly StringName EchoVariation = "CodeLabel";

    private readonly CommandHistory _history = new();

    /// <summary>Chi esegue: una riga, e l'esito subito, o <c>null</c> se arriverà dopo con <see cref="Show"/>.</summary>
    public Func<string, DebugCommandOutcome?>? Submit { get; set; }

    /// <summary>Chi completa col Tab.</summary>
    public Func<string, CommandCompletion>? Complete { get; set; }

    public LineEdit Field => GetNode<LineEdit>("Panel/Box/Field");

    public VBoxContainer Output => GetNode<VBoxContainer>("Panel/Box/Output");

    /// <summary>Se la console è aperta.</summary>
    public bool IsOpen => Visible;

    /// <summary>I testi a schermo, dal più vecchio.</summary>
    public IEnumerable<string> Lines => Output.GetChildren().OfType<Label>().Select(label => label.Text);

    /// <summary>
    /// Il tasto della console: quello sotto Esc, a sinistra dell'1, che sulla tastiera italiana è <c>\</c>, su quella spagnola <c>º</c> e su
    /// quella americana il backtick; e <c>\</c> dove sta altrove.
    /// </summary>
    public static bool IsToggle(InputEvent @event) =>
        @event is InputEventKey { Pressed: true, Echo: false } key && (key.PhysicalKeycode == Key.Quoteleft || key.Keycode == Key.Backslash);

    public override void _Ready()
    {
        Visible = false;
        Field.PlaceholderText = PromptKey;
        Field.TextSubmitted += OnSubmitted;
    }

    /// <summary>Apre la console col cursore nella riga.</summary>
    public void Open()
    {
        Visible = true;
        Field.GrabFocus();
    }

    /// <summary>Chiude la console: il personaggio torna a muoversi.</summary>
    public void Close()
    {
        Field.ReleaseFocus();
        Visible = false;
    }

    /// <summary>Un esito, nella lingua di questo PC.</summary>
    public void Show(DebugCommandOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);
        var text = TextTemplate.Fill(Tr(outcome.Key), outcome.Values);
        Write(text, outcome.Done ? DoneVariation : FailedVariation);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!IsOpen && IsToggle(@event))
        {
            GetViewport().SetInputAsHandled();
            Open();
        }
    }

    // Prima della riga: i tasti della console non diventano lettere né spostano il focus.
    public override void _Input(InputEvent @event)
    {
        if (!IsOpen || @event is not InputEventKey { Pressed: true } key)
        {
            return;
        }

        if (!key.Echo && (IsToggle(key) || key.Keycode == Key.Escape))
        {
            Close();
        }
        else if (key.Keycode == Key.Up)
        {
            Recall(_history.Previous(Field.Text));
        }
        else if (key.Keycode == Key.Down)
        {
            Recall(_history.Next());
        }
        else if (key.Keycode == Key.Tab && Complete is { } complete)
        {
            var completion = complete(Field.Text);
            Recall(completion.Line);
            if (completion.Choices.Count > 0)
            {
                Write(string.Join("  ", completion.Choices), DoneVariation);
            }
        }
        else
        {
            return;
        }

        GetViewport().SetInputAsHandled();
    }

    /// <summary>Esegue la riga come se fosse stata scritta e confermata con Invio.</summary>
    public void Enter(string line) => OnSubmitted(line);

    private void OnSubmitted(string line)
    {
        Field.Clear();
        if (string.IsNullOrWhiteSpace(line))
        {
            return;
        }

        _history.Add(line);
        Write("> " + line.Trim(), EchoVariation);
        if (Submit?.Invoke(line) is { } outcome)
        {
            Show(outcome);
        }
    }

    private void Recall(string line)
    {
        Field.Text = line;
        Field.CaretColumn = line.Length;
    }

    private void Write(string text, StringName variation)
    {
        var output = Output;
        output.AddChild(new Label
        {
            Text = text,
            ThemeTypeVariation = variation,
            AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        while (output.GetChildCount() > ShownLines)
        {
            var oldest = output.GetChild(0);
            output.RemoveChild(oldest);
            oldest.QueueFree();
        }
    }
}
