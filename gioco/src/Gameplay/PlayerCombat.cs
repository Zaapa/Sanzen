using System;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay.Targeting;

namespace Sanzen.Gameplay;

/// <summary>
/// Il combattimento del personaggio di questo PC (T-018). Nodo sottile, figlio del corpo: legge le azioni
/// della InputMap <c>attack</c> (clic sinistro, grilletto destro del controller) e le quattro del rombo delle scorciatoie,
/// <c>quick_up</c>, <c>quick_right</c>, <c>quick_down</c> e <c>quick_left</c> (tasti 1-4 e croce del controller, SNZ-220, <see cref="QuickBarKeeper"/>), e chiede a chi decide (<see cref="ICombatAuthority"/>: questo PC, o l'ospite) l'attacco base della
/// classe verso il mirino e la pozione del posto premuto (<see cref="Potions"/>). Le azioni arrivano dopo l'interfaccia (<c>_UnhandledInput</c>): un clic su un
/// pulsante non è un colpo; e finché un controllo dell'interfaccia ha il focus (l'inventario aperto) non si
/// colpisce e non si beve, così un pulsante del controller premuto su un menu non diventa un colpo. Col
/// <c>draw_weapon</c> estrae e ripone le armi, che da sole escono combattendo (<see cref="WeaponDraw"/>). Col
/// puntatore lasciato o da morti non si colpisce; nella vista frontale sì, davanti al personaggio (SNZ-88).
/// <para>Se l'attacco base ha un proiettile (la forma <c>projectile</c>, SNZ-20) si tira: tenendo l'attacco si mira e la carica sale
/// (<see cref="ShotCharge"/>, coi tempi di <c>combat</c> in <c>parametri.json</c>), rilasciandolo parte il tiro, che chiede a chi decide come
/// gli altri attacchi; come si vede lo fa <see cref="BowAim"/>.</para>
/// <para>Chi ha lo scudo nei dati della sua classe (SNZ-190, <see cref="ShieldGuard"/>) lo alza tenendo <c>shield</c> (tasto destro, grilletto
/// sinistro): le armi escono, si va più piano e i colpi da davanti si parano. Le regole sono del combattente; qui solo il comando tenuto. Su un client
/// decide l'ospite, che lo sa dallo stato del corpo; le altre classi col tasto destro non fanno niente.</para>
/// <para>Tenendo premuto l'attacco di mischia i colpi proseguono da soli, al ritmo di <c>combat.heldAttackSeconds</c> (SNZ-221, <see cref="HeldAttack"/>):
/// ognuno è chiesto a chi decide come un clic, quindi su un client è la stessa richiesta all'ospite di sempre. Rilasciando, alzando lo scudo, scattando,
/// o quando il comando passa all'interfaccia, la sequenza finisce; il colpo in corso resta.</para>
/// <para>Le abilità dei posti della run (SNZ-297; dalla SNZ-351 quattro, <c>combat.abilitySlots</c>, scelte alla gilda) le usano <c>ability_1</c>…<c>ability_4</c>:
/// R, F, T e G, e sul controller X, Y, A e B solo tenendo il dorsale del cambio di spalla (<see cref="AbilityChord"/>), che toccato da solo cambia spalla al rilascio. Si chiedono a
/// chi decide come l'attacco base, verso la mira; quella rifiutata per la stamina ha il suo segno (<see cref="AbilityRefused"/>). Che cosa fanno lo dicono
/// i dati e i gestori degli effetti: qui nessuna abilità per nome. Un'abilità col suo gesto (SNZ-299, <c>gesture</c>) lo mostra; finché dura un'abilità a
/// colpi (il turbine) si va al suo passo, senza correre e con lo scudo giù.</para>
/// <para>Una freccia da incoccare (SNZ-301, <c>nocks</c>: le frecce di fuoco e di ghiaccio dell'arciere) il comando del suo posto non la chiede: la mette
/// sull'arco (<see cref="ArrowNock"/>), e il tiro seguente chiede lei al posto dell'attacco base, per un tiro solo (D3). Ripremendo torna la freccia
/// normale; riponendo l'arco, da KO, da morti o con la stamina finita torna nella faretra. La carica resta com'è.</para>
/// </summary>
public partial class PlayerCombat : Node
{
    // Il percorso si legge a ogni passo di fisica: da una stringa ne nascerebbe uno nuovo ogni volta (SNZ-296).
    private static readonly NodePath CasterPath = "../AbilityCaster";
    private static readonly StringName AttackAction = "attack";

    /// <summary>Le azioni del rombo, nell'ordine dei posti di <see cref="QuickSlot"/>.</summary>
    public static readonly StringName[] QuickActions = ["quick_up", "quick_right", "quick_down", "quick_left"];

    private static readonly StringName DrawAction = "draw_weapon";
    private static readonly StringName ShieldAction = "shield";
    /// <summary>Il dorsale del cambio di spalla: tenuto col controller, X e Y sono le abilità (SNZ-297); il suo simbolo è nell'HUD (SNZ-302).</summary>
    public static readonly StringName ShoulderAction = "camera_swap_shoulder";

    /// <summary>Le azioni dei posti abilità della classe (SNZ-297, SNZ-351), nell'ordine dei posti: una per comando, <see cref="ClassDef.AbilitySlotCount"/>.</summary>
    public static readonly StringName[] AbilityActions = ["ability_1", "ability_2", "ability_3", "ability_4"];

    private BowAim? _bow;
    private ShotCharge? _charge;
    private readonly ArrowNock _nock = new();
    private bool _wasAiming;

    /// <summary>Se l'attacco base della classe è un tiro: lo dice la sua forma, nei dati.</summary>
    private bool Shoots => _class?.BasicAttack is { } basicAttack && Caster.TargetingOf(basicAttack)?.Projectile is not null;

    private ClassDef? _class;
    private Potions? _potions;
    private IItemContainer? _inventory;
    private ICombatAuthority? _authority;
    private Func<bool>? _inventoryHeld;
    private bool _triggerDown;
    private WeaponDraw? _weapon;
    private HeldAttack? _held;
    private GameEvents? _events;

    /// <summary>Il dorsale del cambio di spalla e i pulsanti delle abilità sul controller (SNZ-297).</summary>
    public AbilityChord Chord { get; } = new();

    /// <summary>
    /// Chi mostra il segno di un'abilità dei posti che non è partita, col codice del perché (SNZ-297: senza stamina sufficiente,
    /// <see cref="CombatErrorCodes.NotEnoughStamina"/>). Lo mette chi lega il personaggio.
    /// </summary>
    public Action<string>? AbilityRefused { get; set; }

    /// <summary>Quante abilità dei posti sono partite da qui (<see cref="UseAbility"/> riuscito).</summary>
    public int AbilityUses { get; private set; }

    /// <summary>Il combattente del personaggio; <c>null</c> finché non entra in partita.</summary>
    public Combatant? Combatant { get; private set; }

    /// <summary>Vero a vita zero: il corpo resta dov'è e il giocatore può solo girare la camera (SNZ-88).</summary>
    public bool IsDead => Combatant is { Health.IsDead: true };

    /// <summary>Vero da KO (SNZ-203): a terra, striscia piano, e non attacca, non mira, non para, non estrae l'arma e non beve.</summary>
    public bool IsDown => Combatant is { Health.IsDown: true };

    // Da morto o da KO non si combatte.
    private bool IsHelpless => IsDead || IsDown;

    public AbilityCaster Caster => GetNode<AbilityCaster>(CasterPath);

    /// <summary>Se adesso si può bere una pozione: ce n'è una, la vita non è piena, nessuna schermata ha il focus e l'ospite non sta decidendo sull'inventario.</summary>
    public bool CanDrinkPotion => !UiHasFocus && !InventoryHeld && Combatant is not null && _potions is not null && _inventory is not null && _potions.CanDrink(Combatant, _inventory);

    private bool InventoryHeld => _inventoryHeld?.Invoke() ?? false;

    // Una schermata col focus tiene i comandi; e con la pergamena della mappa in mano (SNZ-243) le mani sono piene: niente colpi, scudo, mira,
    // armi né pozioni (MapHold.AllowsActions).
    private bool UiHasFocus => (GetViewport().GuiGetFocusOwner() is { } focused && focused.IsVisibleInTree()) || GetParent<PlayerController>().ReadsMap;

    /// <summary>Quante pozioni da bere ha addosso il personaggio.</summary>
    public int PotionCount => _potions is not null && _inventory is not null ? _potions.Count(_inventory) : 0;

    /// <summary>La pozione che si beve per prima, o <c>null</c> se non ce n'è.</summary>
    public ItemId? NextPotion => _potions is not null && _inventory is not null && _potions.FirstSlot(_inventory) is var slot and >= 0
        ? _inventory.Slots[slot]?.ItemId
        : null;

    /// <summary>Il rombo delle scorciatoie del personaggio (SNZ-220); <c>null</c> finché non entra in partita.</summary>
    public QuickBarKeeper? Quick { get; private set; }

    /// <summary>
    /// Se il personaggio ha in mano le abilità della classe e i posti rapidi delle pozioni (SNZ-384, <see cref="PlaceUse.UsesClassKit"/>): fuori dal dungeon
    /// no, e i loro tasti non fanno niente. Lo dice <see cref="ClassKitHere"/>; senza, sì.
    /// </summary>
    public bool HasClassKit => ClassKitHere?.Invoke() ?? true;

    /// <summary>Se dove sta adesso il personaggio la classe vale (SNZ-384): lo mette chi apre la scena, dal tipo del luogo.</summary>
    public Func<bool>? ClassKitHere { get; set; }

    /// <summary>Se adesso si può usare il posto <paramref name="slot"/> del rombo: come <see cref="CanDrinkPotion"/>, per il suo oggetto, e solo nel dungeon (SNZ-384).</summary>
    public bool CanUseQuick(QuickSlot slot) => HasClassKit && !UiHasFocus && !InventoryHeld && Combatant is not null && Quick is not null && Quick.CanUse(slot, Combatant);

    /// <summary>
    /// Da ora il nodo fa combattere <paramref name="combatant"/>, della classe <paramref name="characterClass"/>, col rombo
    /// <paramref name="quick"/>; mentre <paramref name="inventoryHeld"/> è vero (<see cref="CarriedItems.Settling"/>) non si beve.
    /// </summary>
    public void Bind(Combatant combatant, ClassDef characterClass, Potions potions, IItemContainer inventory, ICombatAuthority authority, QuickBarKeeper quick, Func<bool>? inventoryHeld = null)
    {
        Combatant = combatant;
        Quick = quick;
        _class = characterClass;
        _potions = potions;
        _inventory = inventory;
        _authority = authority;
        _inventoryHeld = inventoryHeld;
    }

    /// <summary>
    /// Da ora le armi della sua classe si estraggono e si ripongono (<see cref="WeaponDraw"/>), coi tempi di <paramref name="parameters"/> e
    /// i colpi presi da <paramref name="events"/>. Si chiama dopo <see cref="Bind"/>; all'inizio sono riposte.
    /// </summary>
    public void CarryWeapon(CombatParameters parameters, GameEvents events)
    {
        ArgumentNullException.ThrowIfNull(events);
        _ExitTree();
        _weapon = new WeaponDraw(parameters, _class?.ShowsWeapon ?? false);
        _charge = new ShotCharge(parameters);
        _held = new HeldAttack(parameters);
        GetParent<PlayerController>().AimingPace = (float)parameters.AimingPace;
        _events = events;
        _events.CombatantDamaged += OnDamaged;
        _events.CombatantDodged += OnDodged;
    }

    /// <summary>Vero finché chi combatte da lontano tiene premuto l'attacco (SNZ-20): la camera si avvicina al busto, e non si corre.</summary>
    public bool IsAiming { get; private set; }

    /// <summary>
    /// Vero mentre lo scudo è alzato (SNZ-190), come lo dicono le regole, o si sta alzando a stamina finita (SNZ-246): non si corre e non si attacca, e
    /// l'ospite lo sa e fa l'alzata da sé, coi suoi tempi.
    /// </summary>
    public bool IsGuarding => Combatant?.Guard is { IsRaised: true } or { IsRaising: true };

    /// <summary>A che parte dell'andatura si striscia da KO (SNZ-203, <c>knockout.crawlShare</c>): lo dice chi lega il personaggio.</summary>
    public float CrawlShare { get; set; } = 1f;

    /// <summary>A che parte dell'andatura si va bevendo una pozione (SNZ-383, <c>combat.drinkPace</c>): lo dice chi lega il personaggio.</summary>
    public float DrinkPace { get; set; } = 1f;

    /// <summary>Vero mentre si beve una pozione (SNZ-383): si va più piano, non si attacca, e si vede la fialetta alla bocca.</summary>
    public bool IsDrinking => Combatant?.Statuses.IsDrinking ?? false;

    /// <summary>
    /// A che parte dell'andatura si cammina adesso: da KO si striscia (SNZ-203), con lo scudo alzato quella della classe (SNZ-190), bevendo quella del
    /// bere (SNZ-383), se no tutta.
    /// </summary>
    public float PaceShare => IsDown ? CrawlShare : (Combatant?.Guard?.PaceShare ?? 1f) * (Combatant?.Pulses.PaceShare ?? 1f) * (IsDrinking ? DrinkPace : 1f);

    /// <summary>Vero mentre dura un'abilità a colpi (SNZ-299, il turbine): si va al suo passo, e non si corre.</summary>
    public bool IsPulsing => Combatant?.Pulses.IsOn ?? false;

    /// <summary>Quanti colpi sono partiti da qui (<see cref="Attack"/> riuscito), dal clic o tenendo premuto (SNZ-221).</summary>
    public int Strikes { get; private set; }

    /// <summary>
    /// Verso quale nemico ci si volta colpendo da vicino (SNZ-356): lo dà la scena del luogo, coi suoi nemici; senza, si colpisce sempre dove si guarda.
    /// Con un nemico davanti, fermata da uno scudo o da uno scatto, la sequenza dei colpi tenuti riprende da sola (SNZ-267).
    /// </summary>
    public StrikeTurner? Turner { get; set; }

    // Lo scudo o lo scatto hanno fermato la sequenza col tasto ancora tenuto (SNZ-267): riprende da sola appena c'è un nemico davanti.
    private bool _resumes;

    /// <summary>Vero finché tenendo premuto l'attacco i colpi proseguono da soli (SNZ-221).</summary>
    public bool IsHoldingAttack => _held?.IsOn ?? false;

    /// <summary>La freccia speciale incoccata (SNZ-301); <c>null</c> se sull'arco c'è quella normale.</summary>
    public AbilityId? Nocked => _nock.Nocked;

    /// <summary>La carica del tiro che si sta tendendo, da 0 a 1 (<see cref="ShotCharge"/>).</summary>
    public double Charge => _charge?.Value ?? 0;

    /// <summary>Vero se ha le armi in mano: lo vedono anche gli altri.</summary>
    public bool IsWeaponDrawn => _weapon?.IsDrawn ?? false;

    /// <summary>Un nemico l'ha preso di mira: oggi lo dicono i colpi schivati e il comando di prova della minaccia, domani chi muove i nemici (T-021).</summary>
    public void Targeted() => _weapon?.Targeted();

    public override void _ExitTree()
    {
        if (_events is not null)
        {
            _events.CombatantDamaged -= OnDamaged;
            _events.CombatantDodged -= OnDodged;
            _events = null;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        KeepChord();
        // Questo nodo gira anche col gioco fermo, per i comandi: il tempo no.
        if (_weapon is null || GetTree().Paused)
        {
            _held?.Stop();
            return;
        }

        var shoots = Shoots;
        var holds = Input.IsActionPressed(AttackAction);
        IsAiming = !IsHelpless && !UiHasFocus && shoots && holds && GetViewport().GetCamera3D() is World.ThirdPersonCamera { CanAim: true };
        if (shoots && _bow is null)
        {
            _bow = new BowAim { Nocked = NockedLook() };
            GetParent().AddChild(_bow);
        }

        if (Combatant is not null && _nock.Keep(Combatant))
        {
            ShowNocked(); // la stamina è finita, o è a terra: la freccia speciale torna nella faretra (SNZ-301)
        }

        if (_wasAiming && !IsAiming && !holds && !IsHelpless && !UiHasFocus)
        {
            Loose();
        }
        else if (!IsAiming)
        {
            _charge?.Cancel();
        }

        _wasAiming = IsAiming;
        _bow?.IsHeld = IsAiming;
        _charge?.Step(_bow is { IsDrawing: true }, delta, Slowdown);
        _bow?.Charge = (float)(_charge?.Value ?? 0);
        if (IsAiming && !_weapon.IsDrawn)
        {
            _weapon.Toggle();
        }

        if (GetViewport().GetCamera3D() is World.ThirdPersonCamera camera)
        {
            camera.IsAimingWeapon = _bow is { IsClose: true };
        }

        // Lo scudo (SNZ-190): tenuto il comando si alza, e le armi escono e restano fuori finché è alzato.
        var animator = GetParent<PlayerController>().Animator;
        if (Combatant?.Guard is { } guard)
        {
            Combatant.HoldGuard(!IsHelpless && !UiHasFocus && Input.IsActionPressed(ShieldAction)); // durante il turbine resta giù (SNZ-299)
            if (guard.IsRaised)
            {
                _weapon.Guard();
            }

            animator.IsGuarding = guard.IsRaised;
        }

        // Tenendo premuto l'attacco (SNZ-221): il prossimo colpo, quando è dovuto.
        if (_held is not null)
        {
            var wasOn = _held.IsOn;
            var free = !shoots && !IsHelpless && !UiHasFocus && !IsGuarding && !GetParent<PlayerController>().IsDashing;
            if (_held.Step(delta, holds, free))
            {
                StrikeHeld();
            }
            else if (!holds)
            {
                _resumes = false;
            }
            else if (wasOn && !_held.IsOn && !free)
            {
                _resumes = true; // fermata da uno scudo o da uno scatto: riprende quando c'è un nemico davanti
            }
            else if (_resumes && free && HasFoeAhead())
            {
                // Finita la parata o lo scatto, col tasto ancora tenuto e un nemico davanti, la sequenza riprende da sola (SNZ-267).
                // Se il colpo non è pronto (la ricarica, la stamina finita) si riprova a ogni passo, finché parte o si rilascia.
                var before = Strikes;
                PressAttack();
                _resumes = Strikes == before;
            }
        }

        // Da KO le armi si ripongono (SNZ-203): a terra, in mano entrerebbero nel pavimento. Da morti restano dove sono.
        _weapon.Step(delta, IsHelpless, !IsDown && (animator.Motion?.IsWeaponInHand ?? false));
        animator.IsWeaponDrawn = _weapon.IsDrawn;
    }

    private void OnDamaged(CombatantDamaged damaged)
    {
        // Il colpo preso al suo posto da chi lo protegge (SNZ-298) non l'ha toccato.
        if (damaged.TargetId == Combatant?.Id && damaged.Guard != GuardOutcome.Covered)
        {
            _weapon?.Hurt();
        }
    }

    private void OnDodged(CombatantDodged dodged)
    {
        if (dodged.TargetId == Combatant?.Id)
        {
            Targeted();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Chorded(@event))
        {
            GetViewport().SetInputAsHandled();
            return;
        }

        if (Combatant is null)
        {
            return;
        }

        var uiFocused = UiHasFocus;
        if (@event is InputEventJoypadMotion && @event.IsAction(AttackAction))
        {
            // Il grilletto è un asse: manda eventi finché è premuto, e colpisce solo quando passa la soglia. Il suo
            // stato si segue anche col focus sull'interfaccia (dove non colpisce mai): rilasciato a schermata
            // aperta, la pressione dopo colpisce; tenuto mentre la schermata si chiude, non colpisce finché non
            // si rilascia e si ripreme.
            var down = @event.IsActionPressed(AttackAction);
            if (down && !_triggerDown && !uiFocused)
            {
                PressAttack();
            }

            _triggerDown = down;
            if (!uiFocused)
            {
                GetViewport().SetInputAsHandled();
            }
        }
        else if (uiFocused)
        {
            return;
        }
        else if (@event.IsActionPressed(AttackAction))
        {
            PressAttack();
            GetViewport().SetInputAsHandled();
        }
        else if (QuickSlotOf(@event) is { } quick && HasClassKit)
        {
            UseQuick(quick);
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed(DrawAction) && !IsHelpless && !GetTree().Paused)
        {
            _weapon?.Toggle();
            if (_weapon is { IsDrawn: false } && _nock.Nocked is not null)
            {
                _nock.Drop(); // riponendo l'arco la freccia speciale torna nella faretra (SNZ-301)
                ShowNocked();
            }

            GetViewport().SetInputAsHandled();
        }
    }

    // I comandi delle abilità (SNZ-297): vero se l'evento era loro. Il dorsale del cambio di spalla, sul controller, lo tiene AbilityChord: la
    // camera cambia spalla al suo rilascio, se nel frattempo non è partita un'abilità. Un tasto della tastiera usa la sua abilità e basta; X e Y
    // solo col dorsale tenuto, se no restano a interagire e alle armi.
    private bool Chorded(InputEvent @event)
    {
        if (@event is InputEventJoypadButton && @event.IsAction(ShoulderAction))
        {
            if (@event.IsPressed() && !UiHasFocus)
            {
                Chord.Press();
            }
            else if (!@event.IsPressed() && Chord.Release() && GetViewport().GetCamera3D() is World.ThirdPersonCamera camera)
            {
                camera.SwapShoulder();
            }

            return true;
        }

        for (var slot = 0; slot < AbilityActions.Length; slot++)
        {
            if (!@event.IsAction(AbilityActions[slot]))
            {
                continue;
            }

            if (!@event.IsPressed() || @event.IsEcho())
            {
                Chord.ReleaseFace(slot);
                return false;
            }

            if (@event is InputEventJoypadButton && !Chord.PressFace(slot))
            {
                return false;
            }

            UseAbility(slot);
            return true;
        }

        return false;
    }

    // Un rilascio che non arriva (l'ha preso l'interfaccia) non lascia il dorsale tenuto né un pulsante alle abilità.
    private void KeepChord()
    {
        if (Chord.IsHeld && !Input.IsActionPressed(ShoulderAction))
        {
            Chord.Cancel();
        }

        for (var slot = 0; slot < AbilityActions.Length; slot++)
        {
            if (!Input.IsActionPressed(AbilityActions[slot]))
            {
                Chord.ReleaseFace(slot);
            }
        }
    }

    /// <summary>
    /// L'abilità del posto <paramref name="slot"/> della classe verso la mira, chiesta a chi decide (SNZ-297); <c>null</c> se il posto è vuoto o adesso
    /// non si può: fuori dal dungeon (SNZ-384), da KO, da morti, col gioco fermo, con una schermata aperta o con la mappa in mano, scattando. Partita, ferma l'attacco tenuto; non
    /// partita per la stamina, lo dice <see cref="AbilityRefused"/>.
    /// </summary>
    public Result<AbilityUse>? UseAbility(int slot)
    {
        if (Combatant?.Abilities.InSlot(slot) is not { } ability || !HasClassKit || IsHelpless || UiHasFocus || GetTree().Paused
            || GetParent<PlayerController>().FaceAim() is not { } aim)
        {
            return null;
        }

        if (Caster.NocksOf(ability))
        {
            Nock(ability);
            return null;
        }

        var leap = Caster.LeapOf(ability) is not null ? Caster.PlanLeap(ability, aim) : null; // dove porta il balzo, visto da qui prima di partire (SNZ-300)
        var use = _authority?.Use(Caster, ability, aim);
        if (use is { IsSuccess: true })
        {
            _held?.Stop();
            AbilityUses++;
            ShowGesture(ability, leap is { } landing ? new Vector3(landing.Landing.X, landing.Landing.Y, landing.Landing.Z) : null);
            if (leap is { } plan && Caster.LeapOf(ability) is { } flight)
            {
                GetParent<PlayerController>().Leap(new Vector3(plan.Landing.X, plan.Landing.Y, plan.Landing.Z), flight.LiftSeconds, flight.FlightSeconds, flight.Targeting.ArcHeight);
            }
        }
        else if (use is { IsSuccess: false } refused)
        {
            AbilityRefused?.Invoke(refused.Errors[0].Code);
        }

        return use;
    }

    // Il comando di una freccia da incoccare (SNZ-301): sull'arco, o di nuovo nella faretra; se adesso non si potrebbe tirare resta quella di prima, e
    // senza la stamina che costa lo dice il segno di sempre.
    private void Nock(AbilityId ability)
    {
        var why = Caster.WhyNot(ability);
        var pressed = _nock.Press(ability, why);
        if (pressed == NockPress.Refused)
        {
            AbilityRefused?.Invoke(why!);
            return;
        }

        ShowNocked();
        if (pressed == NockPress.Nocked)
        {
            _bow?.Nock();
        }
    }

    // La freccia in cocca prende l'aspetto di quella che partirà.
    private void ShowNocked() => _bow?.Nocked = NockedLook();

    // Il gesto dell'abilità, se i dati gliene danno uno (SNZ-299): le armi escono e parte la sua animazione, o il colpo di sempre per chi non la ha. Con
    // lui i suoi effetti (SNZ-374), e quello dell'arrivo del balzo in landing.
    private void ShowGesture(AbilityId ability, Vector3? landing)
    {
        if (Caster.GestureOf(ability) is { } gesture)
        {
            _weapon?.Strike();
            GetParent<PlayerController>().Animator.PlayAttack(gesture);
        }

        Sanzen.World.AbilityLooks.Of(this)?.Show(GetParent<PlayerController>(), ability, landing);
    }

    // Se c'è un nemico verso cui voltarsi colpendo, davanti allo sguardo (SNZ-356).
    private bool HasFoeAhead() =>
        Turner is { } turner && GetViewport().GetCamera3D() is World.ThirdPersonCamera camera && turner.Toward(GetParent<PlayerController>().GlobalPosition, camera.LookYaw) is not null;

    // Il tasto premuto: un colpo, e se lo si tiene la sequenza prosegue (SNZ-221).
    private void PressAttack()
    {
        _held?.Press();
        StrikeHeld();
    }

    private void StrikeHeld()
    {
        var slowdown = Slowdown; // quello di prima del colpo, come la sua ricarica
        if (Attack() is { IsSuccess: true })
        {
            _held?.Struck(slowdown);
        }
    }

    // Con la stamina finita si attacca più piano (SNZ-246): il ritmo dei colpi tenuti e la carica del tiro, come la ricarica.
    private double Slowdown => Combatant?.Stamina?.Slowdown ?? 1;

    /// <summary>L'attacco base della classe verso la mira; <c>null</c> se la classe non ne ha, se è un tiro (parte rilasciando) o se adesso non si può mirare.</summary>
    public Result<AbilityUse>? Attack()
    {
        if (Shoots)
        {
            return null; // Si tira rilasciando: Loose
        }

        var player = GetParent<PlayerController>();
        var use = _class?.BasicAttack is { } basicAttack && player.FaceStrike(Caster.TargetingOf(basicAttack)?.Shape == TargetShape.MeleeArc ? Turner : null) is { } aim ? _authority?.Use(Caster, basicAttack, aim) : null;
        if (use is { IsSuccess: true })
        {
            player.Strike();
            _weapon?.Strike();
            player.Animator.PlayAttack();
            Strikes++;
        }

        return use;
    }

    /// <summary>L'ultimo tiro rilasciato, com'è andato: <c>null</c> se non si poteva mirare.</summary>
    public Result<AbilityUse>? LastShot { get; private set; }

    // Rilasciando: il tiro parte sempre (SNZ-224), con la carica che c'è e non meno del minimo dei parametri, verso il punto sotto il mirino, dall'altezza da cui
    // parte il proiettile. Chi decide lo fa partire davvero (AbilityCaster.Cast); se decide l'ospite, qui si vede partire lo stesso.
    private void Loose()
    {
        var charge = _charge?.Release();
        var player = GetParent<PlayerController>();
        if (charge is not { } draw || _bow is not { IsHeld: true, HasBow: true } || _class?.BasicAttack is not { } basicAttack)
        {
            LastShot = null;
            return;
        }

        // La freccia incoccata parte se si può ancora tirare (SNZ-301); se no torna nella faretra, col segno, e parte quella normale.
        var nocked = _nock.Nocked;
        var why = nocked is { } special ? Caster.WhyNot(special) : null;
        var shot = _nock.Choose(basicAttack, why);
        if (why is not null)
        {
            AbilityRefused?.Invoke(why);
            ShowNocked();
        }

        if (Caster.TargetingOf(shot) is not { } targeting || player.FaceAim((float)targeting.LaunchHeight) is not { } aim)
        {
            LastShot = null;
            return;
        }

        var launched = Caster.Launched;
        Caster.Draw = (float)draw;
        LastShot = _authority?.Use(Caster, shot, aim);
        Caster.Draw = 1f;
        if (LastShot is { IsSuccess: true })
        {
            if (Caster.Launched == launched)
            {
                Caster.Show(shot, aim, (float)draw);
            }

            _nock.Shot(shot); // un tiro solo (D3): poi l'arco torna normale
            ShowNocked();
            _weapon?.Shot(); // l'arco resta in mano (SNZ-358)
            _bow.Loose((float)draw);
        }
    }

    // La freccia in cocca ha l'aspetto del proiettile che partirà: quello della freccia incoccata (SNZ-301), o dell'attacco base.
    private PackedScene? NockedLook() =>
        (_nock.Nocked ?? _class?.BasicAttack) is { } ability && Caster.TargetingOf(ability)?.Projectile is { } projectile && Caster.ProjectileOf(projectile) is { } definition
        && ProjectileShot.LookPath(definition) is { } path ? GD.Load<PackedScene>(path) : null;

    /// <summary>Beve la prima pozione dell'inventario; senza pozioni non succede niente.</summary>
    public Result<ItemId>? DrinkPotion() => Combatant is null || InventoryHeld || NextPotion is not { } potion ? null : _authority?.Drink(Combatant, potion);

    /// <summary>Usa il posto <paramref name="slot"/> del rombo (SNZ-220): beve il suo oggetto; un posto vuoto, o fuori dal dungeon (SNZ-384), non fa niente.</summary>
    public Result<ItemId>? UseQuick(QuickSlot slot) =>
        Combatant is null || !HasClassKit || InventoryHeld || Quick?.ItemAt(slot) is not { } item ? null : _authority?.Drink(Combatant, item);

    // Il posto del rombo di un'azione premuta, o null.
    private static QuickSlot? QuickSlotOf(InputEvent @event)
    {
        for (var i = 0; i < QuickActions.Length; i++)
        {
            if (@event.IsActionPressed(QuickActions[i]))
            {
                return (QuickSlot)i;
            }
        }

        return null;
    }
}
