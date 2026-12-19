using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Levels;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Save;
using Sanzen.Gameplay.Interactions;
using Sanzen.Net;
using Sanzen.UI;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.World;

/// <summary>
/// I luoghi del gioco nella scena in cui si gioca (SNZ-24, ARCHITETTURA §7.5): il campo base e la città, ognuno al suo posto di
/// <see cref="PlaceMap"/>. Mostra quello in cui si trova il personaggio di questo PC, chiunque ce l'abbia messo (il salvataggio, un
/// viaggio, l'ospite che lo riporta indietro), con l'ambiente e la luce del luogo, le interazioni, «Lotto libero» e le uscite. Un
/// luogo si costruisce la prima volta che serve e poi resta; l'ospite li costruisce tutti, perché un altro può essere dove lui non è.
/// <para>Sui lotti del campo base ci sono gli edifici delle strutture costruite (SNZ-26), che dice <see cref="BuiltOn"/>: quando cambiano il
/// luogo si ricostruisce (<see cref="Rebuild"/>), e chi stava sul lotto va sul bordo, fuori.</para>
/// <para>Si viaggia da un'uscita con <c>interact</c>, ognuno per conto suo (D-40). In gruppo il client ci va e lo dice con la sua
/// posizione: l'ospite la accetta solo se partiva dall'uscita ed è dove si arriva (<see cref="PlaceMap.IsTravel"/>), se no lo
/// riporta dov'era. Nessun messaggio in più.</para>
/// </summary>
public partial class GamePlaces : Node3D, IMatchPlaces
{
    public const string NodeName = "GamePlaces";

    // Un attimo prima dei personaggi: chi è in un luogo che non c'è ancora cadrebbe.
    private const int BeforeTheBodies = -10;

    private static readonly float ArrivalPitch = Mathf.DegToRad(-8f);

    private readonly Dictionary<string, LevelPlace> _built = [];
    private readonly Dictionary<string, string> _builtWith = [];

    // I portali delle città costruite (SNZ-400): l'ospite ci misura chi chiede di entrare nel dungeon.
    private readonly List<InteractionSpot> _portals = [];

    // Quanto fuori dal bordo del lotto va chi ci stava sopra quando è nato l'edificio: più di mezzo corpo.
    private const float OffTheLot = 0.6f;
    private bool _opening;

    /// <summary>Dove sta ogni luogo.</summary>
    public required PlaceMap Map { get; init; }

    /// <summary>Fa qualcosa sotto «Caricamento…», col nome di un luogo: lo dà la scena principale.</summary>
    public required Action<string, Action> Open { get; init; }

    /// <summary>
    /// Gli edifici sui lotti di un luogo (SNZ-26): il nome del lotto e quello dell'edificio. Senza, nessuno.
    /// </summary>
    public Func<string, IReadOnlyDictionary<string, string>>? BuiltOn { get; set; }

    /// <summary>Se c'è ancora qualcosa da costruire sui lotti: senza, i lotti liberi non invitano e non dicono «Lotto libero». Di base sì; lo aggiorna chi sa le strutture quando cambiano.</summary>
    public bool CanBuild { get; set; } = true;

    /// <summary>Il luogo in cui si trova il personaggio di questo PC; <c>null</c> nella scena di prova.</summary>
    public GamePlace? Current { get; private set; }

    /// <summary>Com'è costruito il luogo in cui ci si trova.</summary>
    public LevelPlace? Level => Current is { } place ? _built[place.Name] : null;

    /// <summary>I luoghi costruiti su questo PC.</summary>
    public IReadOnlyCollection<string> Built => _built.Keys;

    /// <summary>Le interazioni del luogo in cui ci si trova, uscite comprese.</summary>
    public InteractionInvite? Invite => Level?.GetNodeOrNull<InteractionInvite>(nameof(InteractionInvite));

    private static readonly NodePath PointerPath = "PointerControl";

    private TestPlay? _place;
    private PointerControl? _pointer;

    private TestPlay Place => _place ??= GetParent<TestPlay>();

    /// <summary>Il puntatore della partita, cercato una volta (a ogni fotogramma sarebbe memoria): se è stato liberato si cerca di nuovo.</summary>
    private PointerControl? Pointer => GodotObject.IsInstanceValid(_pointer) ? _pointer : _pointer = Place.GetNodeOrNull<PointerControl>(PointerPath);

    private float Reach => Place.Interactions?.Reach ?? 0f;

    /// <summary>La chiave del testo col nome di un luogo.</summary>
    public static string NameKey(string place) => $"place.{place}.name";

    /// <summary>La chiave dell'invito a viaggiare verso un luogo.</summary>
    public static string TravelKey(string place) => $"interaction.travel.{place}";

    public override void _Ready() => ProcessPhysicsPriority = BeforeTheBodies;

    public override void _PhysicsProcess(double delta)
    {
        if (_opening || ReferenceEquals(Map.At(Place.Player.GlobalPosition.X), Current))
        {
            return;
        }

        if (Map.At(Place.Player.GlobalPosition.X) is { } place && !_built.ContainsKey(place.Name))
        {
            OpenLater(place);
        }
        else
        {
            Follow();
        }
    }

    // A parte: una lambda che cattura costa memoria fin dall'inizio del metodo che la contiene, anche quando non ci si arriva.
    private void OpenLater(GamePlace place)
    {
        _opening = true;
        Callable.From(() => Open(place.Name, Follow)).CallDeferred();
    }

    /// <summary>Mostra il luogo in cui è adesso il personaggio di questo PC.</summary>
    public void Follow()
    {
        _opening = false;
        var place = Map.At(Place.Player.GlobalPosition.X);
        if (ReferenceEquals(place, Current))
        {
            return;
        }

        var level = place is null ? null : BuiltOf(place);
        if (Level is { } before)
        {
            before.Visible = false;
        }

        Current = place;
        // Un luogo di prova (--luogo) non è sulla mappa dei luoghi, ma la camera deve saperne il tipo: non lo si toglie per tornare a «nessun luogo».
        var trial = Place.GetNodeOrNull<LevelTrial>("LevelTrial");
        Place.Camera.EnterPlace(level?.Plan.Level ?? (place is null && LevelTrial.Covers(Place.Player.GlobalPosition.X) ? trial?.Level?.Plan.Level : null));
        if (level is null)
        {
            return;
        }

        level.Visible = true;
        LevelTrial.UseSurroundings(Place, level);
        GD.Print($"[luoghi] il personaggio di questo PC è in {place!.Name}");
        if (Place.GetNodeOrNull<MatchSync>("Match") is { IsHost: true })
        {
            // Adesso, sotto «Caricamento…»: la prima volta che un altro ci va sarebbe uno scatto mentre qui si gioca.
            foreach (var other in Map.All)
            {
                BuiltOf(other);
            }
        }
    }

    /// <summary>Il personaggio di questo PC usa <paramref name="exit"/>: arriva nell'altro luogo, girato verso l'interno.</summary>
    public void Travel(PlaceExit exit)
    {
        ArgumentNullException.ThrowIfNull(exit);
        Open(exit.To, () =>
        {
            var (point, yaw) = Map.ArrivalOf(exit);
            Place.Player.PutBack(ToGodot(point));
            Place.Camera.SetLook(yaw, ArrivalPitch);
            Follow();
        });
    }

    public Vector3 PointOf(CharacterLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return ToGodot(Map.PointOf(location.LocationId, new CoreVector3(location.X, location.Y, location.Z)));
    }

    /// <summary>
    /// Il nome del luogo in cui sta un punto del mondo: un luogo della mappa o, dalla SNZ-347, il piano del dungeon che <see cref="LevelTrial"/> ha
    /// aperto lì (<see cref="LevelTrial.FloorAt"/>), così chi gioca, i nemici e le uccisioni nel piano hanno il nome del piano; se no, la scena
    /// di prova.
    /// </summary>
    public string NameAt(Vector3 point) =>
        Map.At(point.X)?.Name ?? (LevelTrial.Covers(point.X) ? GetParentOrNull<Node>()?.GetNodeOrNull<LevelTrial>(TrialPath)?.FloorAt(point.X) : null) ?? Map.NameAt(point.X);

    // Il percorso una volta sola: il nome del luogo si chiede a ogni passo.
    private static readonly NodePath TrialPath = "LevelTrial";

    public void Prepare(Vector3 point)
    {
        if (Map.At(point.X) is { } place)
        {
            BuiltOf(place);
        }
    }

    /// <summary>
    /// Ricostruisce il luogo <paramref name="name"/>, se è già costruito e i suoi edifici sui lotti (<see cref="BuiltOn"/>) sono cambiati;
    /// se il personaggio di questo PC ci stava sopra, va sul bordo del lotto, fuori. Gli altri luoghi restano come sono.
    /// </summary>
    public void Rebuild(string name)
    {
        if (!_built.TryGetValue(name, out var old) || Signature(name) == _builtWith.GetValueOrDefault(name) || Map.Find(name) is not { } place)
        {
            return;
        }

        var here = ReferenceEquals(Current, place);
        var gone = Plots.Of(old.Plan.Markers);
        if (here)
        {
            Current = null;
        }

        _built.Remove(name);
        RemoveChild(old);
        old.QueueFree();
        var level = BuiltOf(place);
        var at = level.ToLocal(Place.Player.GlobalPosition);
        foreach (var plot in gone.Where(plot => !level.Plan.Markers.Contains(plot) && Plots.Covers(plot, at.X, at.Z)))
        {
            var (x, z) = Plots.Outside(plot, at.X, at.Z, OffTheLot);
            Place.Player.PutBack(level.ToGlobal(new Vector3(x, at.Y, z)));
        }

        GD.Print($"[luoghi] {name} ricostruito: {string.Join(", ", (BuiltOn?.Invoke(name) ?? new Dictionary<string, string>()).Select(pair => $"{pair.Value} sul lotto {pair.Key}"))}");
        if (here)
        {
            Follow();
        }
    }

    public bool IsTravel(Vector3 from, Vector3 to) => Map.IsTravel(ToCore(from), ToCore(to), Reach);

    private static Vector3 ToGodot(CoreVector3 vector) => new(vector.X, vector.Y, vector.Z);

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);

    private LevelPlace BuiltOf(GamePlace place)
    {
        if (_built.TryGetValue(place.Name, out var built))
        {
            return built;
        }

        var level = LevelPlace.Build(Place.Levels!.PlanOf(place.Name, BuiltOn?.Invoke(place.Name)));
        _builtWith[place.Name] = Signature(place.Name);
        level.Position = new Vector3(place.CornerX, 0f, 0f);
        level.Visible = false;
        AddInvites(place, level);
        AddChild(level);
        Place.Dummies?.Enter(level, place.Name, place.Name);
        _built[place.Name] = level;
        return level;
    }

    // Che cosa c'è sui lotti, scritto in un testo solo: due volte lo stesso, niente da ricostruire.
    private string Signature(string name) =>
        string.Join(";", (BuiltOn?.Invoke(name) ?? new Dictionary<string, string>()).OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key}={pair.Value}"));

    private void AddInvites(GamePlace place, LevelPlace level)
    {
        var invite = GameScenes.Instantiate<InteractionInvite>(InteractionInvite.Scene);
        invite.Spots = [.. Place.Interactions?.Place(level.Plan, level) ?? [], .. place.Exits.Select(exit => SpotOf(exit, level)), .. PortalsOf(place, level)];
        (invite.Player, invite.Camera, invite.Reach) = (Place.Player, Place.Camera, Reach);
        foreach (var spot in invite.Spots.Where(spot => spot.Marker?.Kind == LevelMarkerKind.Plot))
        {
            spot.Offered = () => CanBuild;
        }

        foreach (var follower in invite.Spots.Select(spot => spot.GetNodeOrNull<PlotSpotFollower>(nameof(PlotSpotFollower))).OfType<PlotSpotFollower>())
        {
            follower.Player = Place.Player;
        }

        invite.CanAct = () => level.Visible && Pointer is not { IsScreenOpen: true } && !Place.PlayerCombat.IsDead && !Place.PlayerCombat.IsDown && Place.OffersRescue?.Invoke() != true;
        level.AddChild(invite);
        var plots = GameScenes.Instantiate<PlotHint>(PlotHint.Scene);
        (plots.Level, plots.Player, plots.Invite, plots.Reach, plots.Offered) = (level, Place.Player, invite, Reach, () => CanBuild);
        level.AddChild(plots);
    }

    // Il portale dell'altare della città (ND-01, D-86): porta nel piano 1 del dungeon. Lo usa chi decide (da soli questo PC, in gruppo l'ospite), che
    // ci porta tutti, come la discesa; un client lo chiede all'ospite (SNZ-400). Solo in città: negli altri luoghi il marcatore portale non porta nel
    // dungeon.
    private IEnumerable<InteractionSpot> PortalsOf(GamePlace place, LevelPlace level)
    {
        if (place.Level.Kind != LevelKind.Town)
        {
            return [];
        }

        _portals.RemoveAll(spot => !IsInstanceValid(spot) || spot.IsQueuedForDeletion());
        return [.. level.Plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Portal).Select(marker =>
        {
            var spot = InteractionSpot.At(marker, () => TranslationServer.Translate(LevelTrial.EnterDungeonKey).ToString(), () => Callable.From(UsePortal).CallDeferred());
            spot.Offered = CanEnterDungeon;
            level.AddChild(spot);
            _portals.Add(spot);
            return spot;
        })];
    }

    /// <summary>I punti da cui si conta la portata dei portali delle città costruite (SNZ-400): l'ospite ci misura chi chiede di entrare.</summary>
    public List<System.Numerics.Vector3> PortalCenters => LevelTrial.CentersOf(_portals);

    private LevelTrial? Trial => Place.GetNodeOrNull<LevelTrial>(TrialPath);

    // L'invito lo chiede a ogni fotogramma: il percorso una volta sola.
    private static readonly NodePath MatchPath = "Match";

    private bool CanEnterDungeon() => Trial?.Floors?.Floors is not null;

    /// <summary>
    /// Prima di entrare dal portale si sceglie la classe della run (SNZ-350, ND-08): apre la scelta, che, confermata e accettata, chiama l'azione data,
    /// che entra; vero se la scelta si è aperta. Senza (nessun personaggio su questo PC), si entra subito.
    /// </summary>
    public Func<Action, bool>? ChooseRunClass { get; set; }

    private void UsePortal()
    {
        if (!CanEnterDungeon() || ChooseRunClass?.Invoke(EnterDungeon) == true)
        {
            return;
        }

        EnterDungeon();
    }

    // Il portale porta tutti nel piano 1: lo usa chi decide, e un client lo chiede all'ospite.
    private void EnterDungeon()
    {
        if (!CanEnterDungeon())
        {
            return;
        }

        var match = Place.GetNodeOrNull<MatchSync>(MatchPath);
        if (match is { IsClient: true })
        {
            match.RequestPassage(Passage.Portal);
        }
        else if (match?.Classes is { } classes)
        {
            // SNZ-409: sull'ospite, in gruppo, si entra quando ognuno ha scelto la sua classe (la chiamata all'altare); da soli subito.
            classes.CallToAltar(match.OwnPeer, EnterHere);
        }
        else
        {
            EnterHere();
        }
    }

    private void EnterHere()
    {
        if (Trial?.EnterDungeon() is { } refused)
        {
            GD.PrintErr(refused);
        }
    }

    private InteractionSpot SpotOf(PlaceExit exit, LevelPlace level)
    {
        var spot = InteractionSpot.At(exit.Marker, () => TranslationServer.Translate(TravelKey(exit.To)).ToString(), () => Travel(exit));
        spot.Position = ToGodot(exit.Middle);
        level.AddChild(spot);
        return spot;
    }
}
