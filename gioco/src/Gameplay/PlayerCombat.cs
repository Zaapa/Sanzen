using System;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;

namespace Sanzen.Gameplay;

/// <summary>
/// Il combattimento del personaggio di questo PC (T-018). Nodo sottile, figlio del corpo: legge le azioni
/// della InputMap <c>attack</c> (clic sinistro, grilletto destro del controller) e <c>use_potion</c> (il
/// tasto rapido), e chiede a chi decide (<see cref="ICombatAuthority"/>: questo PC, o l'ospite) l'attacco base della
/// classe verso il mirino e la pozione (<see cref="Potions"/>). Le azioni arrivano dopo l'interfaccia (<c>_UnhandledInput</c>): un clic su un
/// pulsante non è un colpo; e finché un controllo dell'interfaccia ha il focus (l'inventario aperto) non si
/// colpisce e non si beve, così un pulsante del controller premuto su un menu non diventa un colpo. Col
/// <c>draw_weapon</c> estrae e ripone le armi, che da sole escono combattendo (<see cref="WeaponDraw"/>). Col
/// puntatore lasciato o da morti non si colpisce; nella vista frontale sì, davanti al personaggio (SNZ-88).
/// </summary>
public partial class PlayerCombat : Node
{
    private static readonly StringName AttackAction = "attack";
    private static readonly StringName PotionAction = "use_potion";
    private static readonly StringName DrawAction = "draw_weapon";
    private bool _isRanged;

    /// <summary>
    /// Il tiro con l'arco (SNZ-20, SNZ-163): acceso, chi ha la classe a distanza mira tenendo l'attacco e tira rilasciandolo. Spento finché la freccia
    /// non fa danno né passa in rete; intanto l'arciere usa il suo attacco base. Si accende col comando di prova di <see cref="World.TestPlay"/>.
    /// </summary>
    public static bool BowShot { get; set; }

    private bool Shoots => _isRanged && BowShot;
    private BowAim? _bow;

    private ClassDef? _class;
    private Potions? _potions;
    private IItemContainer? _inventory;
    private ICombatAuthority? _authority;
    private Func<bool>? _inventoryHeld;
    private bool _triggerDown;
    private WeaponDraw? _weapon;
    private GameEvents? _events;

    /// <summary>Il combattente del personaggio; <c>null</c> finché non entra in partita.</summary>
    public Combatant? Combatant { get; private set; }

    /// <summary>Vero a vita zero: il corpo resta dov'è e il giocatore può solo girare la camera (SNZ-88).</summary>
    public bool IsDead => Combatant is { Health.IsDead: true };

    public AbilityCaster Caster => GetNode<AbilityCaster>("../AbilityCaster");

    /// <summary>Se adesso si può bere una pozione: ce n'è una, la vita non è piena, nessuna schermata ha il focus e l'ospite non sta decidendo sull'inventario (anche per il tasto dell'HUD).</summary>
    public bool CanDrinkPotion => !UiHasFocus && !InventoryHeld && Combatant is not null && _potions is not null && _inventory is not null && _potions.CanDrink(Combatant, _inventory);

    private bool InventoryHeld => _inventoryHeld?.Invoke() ?? false;

    private bool UiHasFocus => GetViewport().GuiGetFocusOwner() is { } focused && focused.IsVisibleInTree();

    /// <summary>Quante pozioni da bere ha addosso il personaggio.</summary>
    public int PotionCount => _potions is not null && _inventory is not null ? _potions.Count(_inventory) : 0;

    /// <summary>
    /// Da ora il nodo fa combattere <paramref name="combatant"/>, della classe <paramref name="characterClass"/>;
    /// mentre <paramref name="inventoryHeld"/> è vero (<see cref="CarriedItems.Settling"/>) non si beve.
    /// </summary>
    public void Bind(Combatant combatant, ClassDef characterClass, Potions potions, IItemContainer inventory, ICombatAuthority authority, Func<bool>? inventoryHeld = null)
    {
        Combatant = combatant;
        _class = characterClass;
        _isRanged = characterClass?.Tags.Any(tag => tag == "ranged") ?? false;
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
        _events = events;
        _events.CombatantDamaged += OnDamaged;
        _events.CombatantDodged += OnDodged;
    }

    /// <summary>Vero finché chi combatte da lontano tiene premuto l'attacco (SNZ-20): la camera si avvicina al busto, e non si corre.</summary>
    public bool IsAiming { get; private set; }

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
        // Questo nodo gira anche col gioco fermo, per i comandi: il tempo no.
        if (_weapon is null || GetTree().Paused)
        {
            return;
        }

        IsAiming = !IsDead && !UiHasFocus && Shoots && Input.IsActionPressed(AttackAction) && GetViewport().GetCamera3D() is World.ThirdPersonCamera { CanAim: true };
        if (_isRanged && _bow is null)
        {
            _bow = new BowAim();
            GetParent().AddChild(_bow);
        }

        _bow?.IsHeld = IsAiming;
        if (IsAiming && !_weapon.IsDrawn)
        {
            _weapon.Toggle();
        }

        if (GetViewport().GetCamera3D() is World.ThirdPersonCamera camera)
        {
            camera.IsAimingWeapon = _bow is { IsClose: true };
        }

        var animator = GetParent<PlayerController>().Animator;
        _weapon.Step(delta, IsDead, animator.Motion?.IsWeaponInHand ?? false);
        animator.IsWeaponDrawn = _weapon.IsDrawn;
    }

    private void OnDamaged(CombatantDamaged damaged)
    {
        if (damaged.TargetId == Combatant?.Id)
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
                Attack();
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
            Attack();
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed(PotionAction))
        {
            DrinkPotion();
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed(DrawAction) && !IsDead && !GetTree().Paused)
        {
            _weapon?.Toggle();
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>L'attacco base della classe verso la mira; <c>null</c> se la classe non ne ha o se adesso non si può mirare.</summary>
    public Result<AbilityUse>? Attack()
    {
        if (Shoots)
        {
            return null; // Chi tira carica e rilascia: vedi BowAim
        }

        var player = GetParent<PlayerController>();
        var use = _class?.BasicAttack is { } basicAttack && player.FaceAim() is { } aim ? _authority?.Use(Caster, basicAttack, aim) : null;
        if (use is { IsSuccess: true })
        {
            player.Strike();
            _weapon?.Strike();
            player.Animator.PlayAttack();
        }

        return use;
    }

    /// <summary>Beve la prima pozione dell'inventario; senza pozioni non succede niente.</summary>
    public Result<ItemId>? DrinkPotion() => Combatant is null || InventoryHeld ? null : _authority?.Drink(Combatant);
}
