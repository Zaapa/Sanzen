using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Characters;
using Sanzen.Gameplay;
using Sanzen.UI;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.World;

/// <summary>
/// La scena di prova del movimento (T-004), segnaposto dei luoghi veri. Quando la scena principale le dà il
/// personaggio di questo PC (<see cref="Bind"/>), dice a Sanzen.Core dove si trova a ogni passo di fisica
/// e mostra l'avviso «Livello N» (T-014). Solo qui, e solo in una build di debug (l'editor) o col
/// parametro <see cref="DebugCommandsArgument"/> dopo <c>--</c>, il tasto F9 è un comando di prova:
/// simula un nemico ucciso sul punto del personaggio, con l'esperienza di base di <c>parametri.json</c>,
/// e salva la partita. Nessuna regola: l'esperienza la distribuisce Sanzen.Core.
/// </summary>
public partial class TestPlay : Node3D
{
    /// <summary>Il parametro (dopo <c>--</c>) che accende i comandi di prova anche in una build esportata.</summary>
    public const string DebugCommandsArgument = "--debug-commands";

    /// <summary>Il tasto del comando di prova «nemico ucciso qui».</summary>
    public const Key SimulateKillKey = Key.F9;

    /// <summary>Il personaggio di questo PC, se la scena principale l'ha dato.</summary>
    public LocalPlay? Play { get; private set; }

    /// <summary>Se i comandi di prova sono accesi.</summary>
    public bool DebugCommandsEnabled { get; private set; }

    public PlayerController Player => GetNode<PlayerController>("Player");

    public LevelNotice LevelNotice => GetNode<LevelNotice>("LevelNotice");

    public override void _Ready()
    {
        DebugCommandsEnabled = OS.IsDebugBuild() || OS.GetCmdlineUserArgs().Contains(DebugCommandsArgument);
    }

    /// <summary>Da ora la scena fa giocare il personaggio di <paramref name="play"/>.</summary>
    public void Bind(LocalPlay play)
    {
        Play = play;
        ReportPlace();
        LevelNotice.Bind(play.Events, play.CharacterId);
        GD.Print($"[Sanzen] scena di prova: personaggio {play.CharacterId:D} in {play.LocationId}{(DebugCommandsEnabled ? $", comando di prova {SimulateKillKey}: nemico ucciso qui" : string.Empty)}");
    }

    public override void _PhysicsProcess(double delta) => ReportPlace();

    public override void _UnhandledInput(InputEvent @event)
    {
        if (DebugCommandsEnabled && @event is InputEventKey { Pressed: true, Echo: false } key && key.PhysicalKeycode == SimulateKillKey)
        {
            SimulateKillNearby();
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>
    /// Il comando di prova: un nemico ucciso sul punto del personaggio, con l'esperienza di base
    /// (<c>progression.experiencePerKill</c>), poi il salvataggio. Vero se la partita si è salvata.
    /// </summary>
    public bool SimulateKillNearby()
    {
        if (Play is not { } play)
        {
            GD.Print("[Sanzen] comando di prova: nessun personaggio in partita");
            return false;
        }

        ReportPlace();
        var parameters = play.Simulation.Content.Parameters;
        play.Simulation.Events.Publish(new EnemyKilled(play.LocationId, ToCore(Player.GlobalPosition), parameters.Progression.ExperiencePerKill));

        var progress = play.Simulation.State.Progression.ProgressOf(play.CharacterId);
        var bonus = Progression.Bonus(progress.Level, parameters.Progression);
        var saved = play.Save();
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"[Sanzen] comando di prova: nemico ucciso; livello {progress.Level}, esperienza {progress.Experience}, vita massima {Progression.MaxHealth(progress.Level, parameters.Player, parameters.Progression)}, danno +{bonus.Damage}; {(saved.IsSuccess ? "partita salvata" : $"partita NON salvata ({saved.Errors[0]})")}"));
        return saved.IsSuccess;
    }

    private void ReportPlace()
    {
        if (Play is { } play && IsInsideTree())
        {
            play.Simulation.State.Progression.MoveTo(play.CharacterId, new CharacterPlace(play.LocationId, ToCore(Player.GlobalPosition)));
        }
    }

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);
}
