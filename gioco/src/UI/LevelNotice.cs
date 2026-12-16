using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Events;

namespace Sanzen.UI;

/// <summary>
/// L'avviso «Livello N» (T-014): compare quando il personaggio di questo PC sale di livello
/// (<see cref="CharacterLeveledUp"/>, che arriva da <see cref="GameEvents"/>) e sparisce allo scadere del
/// timer della scena. Solo presentazione: il livello lo decide Sanzen.Core. Mostra anche altri avvisi brevi (<see cref="ShowText"/>).
/// </summary>
public partial class LevelNotice : CanvasLayer
{
    /// <summary>Il testo dell'avviso, con <c>{level}</c>.</summary>
    public const string TextKey = "hud.level_up";

    private GameEvents? _events;
    private Guid _characterId;

    /// <summary>L'etichetta dell'avviso: visibile solo mentre l'avviso è a schermo.</summary>
    public Label Label => GetNode<Label>("Label");

    private Timer HideTimer => GetNode<Timer>("HideTimer");

    public override void _Ready()
    {
        Label.Visible = false;
        HideTimer.Timeout += OnHideTimeout;
    }

    public override void _ExitTree() => Unbind();

    /// <summary>Da ora l'avviso segue il personaggio <paramref name="characterId"/>.</summary>
    public void Bind(GameEvents events, Guid characterId)
    {
        ArgumentNullException.ThrowIfNull(events);
        Unbind();
        _events = events;
        _characterId = characterId;
        events.CharacterLeveledUp += OnCharacterLeveledUp;
    }

    /// <summary>Mostra «Livello <paramref name="level"/>» e fa ripartire il timer che lo toglie.</summary>
    public void ShowLevel(int level)
    {
        ShowText(TextTemplate.Fill(Tr(TextKey), new Dictionary<string, string>
        {
            ["level"] = level.ToString(CultureInfo.InvariantCulture),
        }));
    }

    /// <summary>Mostra un altro avviso già tradotto, come «Livello N» e per lo stesso tempo (SNZ-130: chi decide in gruppo).</summary>
    public void ShowText(string text)
    {
        Label.Text = text;
        Label.Visible = true;
        HideTimer.Start();
    }

    private void OnCharacterLeveledUp(CharacterLeveledUp leveledUp)
    {
        if (leveledUp.CharacterId == _characterId)
        {
            ShowLevel(leveledUp.Level);
        }
    }

    private void OnHideTimeout() => Label.Visible = false;

    private void Unbind()
    {
        if (_events is not null)
        {
            _events.CharacterLeveledUp -= OnCharacterLeveledUp;
            _events = null;
        }
    }
}
