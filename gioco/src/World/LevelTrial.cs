using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Levels;
using Sanzen.Gameplay.Interactions;
using Sanzen.Net;
using Sanzen.UI;

namespace Sanzen.World;

/// <summary>
/// Un luogo qualsiasi di <c>gioco/livelli</c> da provare (SNZ-131): coi comandi di prova, e solo per chi gioca da solo,
/// <c>--luogo=&lt;nome&gt;</c> dopo <c>--</c> costruisce quel luogo, quella stanza o quell'edificio quando si apre la scena di
/// prova, e ci porta il personaggio, al marcatore <c>inizio</c> o in un punto calpestabile (<see cref="LevelEntry"/>), con
/// l'ambiente e la luce del luogo; un edificio, che non ne ha, tiene quelli della scena di prova. Il luogo sta lontano dalla
/// scena di prova e dai campioni (<see cref="StyleSamples"/>), oltre ciò che la camera disegna. Un nome che non c'è scrive
/// nel registro quali ci sono, e si resta nella scena di prova. Le regole sono di Sanzen.Core: qui si costruisce e si mostra.
/// <para>Lo usa anche il comando «vai» della console di prova (SNZ-213, <see cref="DebugCommands"/>): in gruppo lo esegue l'ospite, che va nel
/// luogo e ci porta tutti (<see cref="MatchSync.Gather"/>); il client lo costruisce e poi ci va (<see cref="Follow"/>).</para>
/// </summary>
public partial class LevelTrial : Node
{
    /// <summary>Il parametro, dopo <c>--</c>: <c>--luogo=casa</c>.</summary>
    public const string Argument = "--luogo=";

    // L'angolo del luogo: un luogo è largo al più 512 m, quindi resta tutto oltre CoveredBelow.
    private const float CornerX = -2000f;

    private const float CoveredBelow = -1000f;

    // Il percorso una volta sola: l'invito lo chiede a ogni fotogramma, e un testo diventerebbe ogni volta un NodePath nuovo (SNZ-34, la prova del dash).
    internal static readonly NodePath PointerControlPath = "PointerControl";

    private TestPlay Place => GetParent<TestPlay>();

    /// <summary>
    /// Se impostato prima che la scena entri nell'albero, è il nome chiesto al posto della riga di comando: serve alla prova
    /// di livello 2.
    /// </summary>
    public string? RequestedOverride { get; set; }

    /// <summary>Il luogo aperto, con l'ambiente, se ce n'è uno.</summary>
    public Node3D? Shown { get; private set; }

    /// <summary>Il luogo aperto, costruito dal suo <c>.livello</c>.</summary>
    public LevelPlace? Level { get; private set; }

    /// <summary>Dove è arrivato il personaggio, nella scena di prova.</summary>
    public Vector3? Arrival { get; private set; }

    /// <summary>
    /// Se un punto della scena di prova sta dove si aprono i luoghi da provare: lì, senza il parametro, non c'è niente, e chi
    /// riprende la partita da lì ricomincia dal punto d'inizio.
    /// </summary>
    public static bool Covers(float x) => x < CoveredBelow;

    /// <summary>I nomi dei luoghi che si possono aprire: i <c>.livello</c> del gioco, letti all'avvio da tutte le cartelle di <c>gioco/livelli</c>.</summary>
    public IReadOnlyCollection<string> Names => Place.Levels is { } levels ? [.. levels.All.Select(level => level.Name)] : [];

    /// <summary>Il nome chiesto dalla riga di comando, o <c>null</c>.</summary>
    public static string? Requested(IEnumerable<string> arguments) =>
        arguments.Where(argument => argument.StartsWith(Argument, StringComparison.Ordinal) && argument.Length > Argument.Length)
            .Select(argument => argument[Argument.Length..].Trim()).LastOrDefault();

    public override void _Ready() => Callable.From(ArriveIfAsked).CallDeferred();

    /// <summary>
    /// Apre il luogo <paramref name="name"/> e ci porta il personaggio. Se non c'è, dice quali ci sono e non fa
    /// nient'altro: il messaggio è il valore restituito, che è <c>null</c> se il luogo si è aperto.
    /// </summary>
    public string? Go(string name)
    {
        var levels = Place.Levels ?? throw new InvalidOperationException("La scena di prova non ha i luoghi.");
        if (!levels.All.Any(level => level.Name == name))
        {
            var known = string.Join(", ", levels.All.Select(level => level.Name).Order(StringComparer.Ordinal));
            var message = $"[luogo] nessun luogo «{name}» in gioco/livelli; ci sono: {known}";
            GD.PrintErr(message);
            return message;
        }

        // In gruppo l'ospite ci porta anche gli altri, ognuno al suo posto accanto a lui; da soli e su un client Gather non fa niente.
        void Open()
        {
            Show(levels, name);
            Place.GetNodeOrNull<MatchSync>("Match")?.Gather(name, Arrival!.Value);
        }

        if (Place.UnderLoading is { } underLoading)
        {
            underLoading(Open);
        }
        else
        {
            Open();
        }

        return null;
    }

    /// <summary>
    /// Sul client (SNZ-213): l'ospite porta il gruppo nel luogo <paramref name="name"/>. Lo si costruisce sotto «Caricamento…», se non c'è
    /// già, e poi <paramref name="arrive"/> mette il personaggio al suo posto. Falso se il luogo qui non c'è.
    /// </summary>
    public bool Follow(string name, Action arrive)
    {
        ArgumentNullException.ThrowIfNull(arrive);
        if (Place.Levels is not { } levels || !levels.All.Any(level => level.Name == name))
        {
            return false;
        }

        void Enter()
        {
            if (Level?.Plan.Level.Name != name || Shown is null)
            {
                Show(levels, name);
            }

            arrive();
        }

        if (Place.UnderLoading is { } underLoading)
        {
            underLoading(Enter);
        }
        else
        {
            Enter();
        }

        return true;
    }

    // Dopo che la scena principale ha messo il personaggio dov'era: lo stesso fotogramma in cui apre la scena di prova.
    private void ArriveIfAsked()
    {
        if (!IsInsideTree() || !Place.DebugCommandsEnabled || (RequestedOverride ?? Requested(OS.GetCmdlineUserArgs())) is not { } name)
        {
            return;
        }

        // In una partita ospitata o unita il posto del personaggio è della partita di tutti.
        if (Place.GetNodeOrNull<MatchSync>("Match") is { IsHost: true } or { IsClient: true })
        {
            GD.PrintErr($"[luogo] {Argument}{name} vale solo per chi gioca da solo");
            return;
        }

        Go(name);
    }

    private void Show(LevelLibrary levels, string name)
    {
        var plan = levels.PlanOf(name);
        if (plan.Level.Kind != LevelKind.Building && !ResourceLoader.Exists(LevelPlace.SurroundingsScene(plan.Level.Surroundings)))
        {
            throw new InvalidOperationException($"{plan.Level.File}: l'ambiente {plan.Level.Surroundings} non c'è.");
        }

        var (x, y, z) = LevelEntry.Of(plan) ?? throw new InvalidOperationException($"{plan.Level.File}: non c'è un punto in cui stare in piedi.");
        var level = LevelPlace.Build(plan);
        var shown = new Node3D { Name = "TrialPlace", Position = new Vector3(CornerX, 0f, 0f) };
        shown.AddChild(level);
        Invite(Place, plan, level, shown);
        if (Shown is { } before)
        {
            Place.RemoveChild(before);
            before.QueueFree();
        }

        (Shown, Level) = (shown, level);
        Place.AddChild(shown);
        Place.Dummies?.Enter(level, "TrialPlace", name);
        Place.Camera.EnterPlace(plan.Level);
        if (plan.Level.Kind != LevelKind.Building)
        {
            UseSurroundings(Place, level);
        }
        else
        {
            Place.GetNode<DayLight>("DayLight").Light(level);
        }

        var arrival = shown.Position + new Vector3(x, y, z);
        Place.Player.GlobalPosition = arrival;
        Arrival = arrival;
        GD.Print($"[luogo] {plan.Level.File}: il personaggio è in {x} {y} {z} dall'angolo{(plan.Start is null ? ", senza il marcatore inizio" : string.Empty)}");
    }

    // Le interazioni del luogo (SNZ-30), coi loro posti nel luogo e l'invito del personaggio di questo PC, che se ne va col luogo;
    // anche nei luoghi campione di F7 (SNZ-34: la raccolta del campo campione).
    internal static void Invite(TestPlay place, LevelPlan plan, LevelPlace level, Node3D shown)
    {
        if (place.Interactions is not { } interactions)
        {
            return;
        }

        var invite = GameScenes.Instantiate<InteractionInvite>(InteractionInvite.Scene);
        invite.Spots = interactions.Place(plan, level);
        (invite.Player, invite.Camera, invite.Reach) = (place.Player, place.Camera, interactions.Reach);
        invite.CanAct = () => place.GetNodeOrNull<PointerControl>(PointerControlPath) is not { IsScreenOpen: true } && !place.PlayerCombat.IsDead && !place.PlayerCombat.IsDown && place.OffersRescue?.Invoke() != true;
        shown.AddChild(invite);
    }

    // Un luogo ha un ambiente e un sole soli: i suoi prendono il posto di quelli della scena di prova.
    internal static void UseSurroundings(TestPlay place, LevelPlace level)
    {
        var surroundings = GameScenes.Instantiate<Node3D>(LevelPlace.SurroundingsScene(level.Plan.Level.Surroundings));
        place.GetNode<WorldEnvironment>("WorldEnvironment").Environment = surroundings.GetNode<WorldEnvironment>("WorldEnvironment").Environment;
        var sun = place.GetNode<DirectionalLight3D>("Sun");
        var own = surroundings.GetNodeOrNull<DirectionalLight3D>("Sun");
        sun.Visible = own is not null;
        if (own is not null)
        {
            (sun.Basis, sun.LightColor, sun.LightEnergy) = (own.Basis, own.LightColor, own.LightEnergy);
        }

        surroundings.Free();
        var daylight = place.GetNode<DayLight>("DayLight");
        daylight.TakePlace();
        daylight.Light(level);
        place.GetNode<LocationGraphics>("Graphics").Apply();
    }
}
