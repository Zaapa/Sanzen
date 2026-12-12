using System;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;

namespace Sanzen.Gameplay;

/// <summary>
/// Il combattimento del personaggio di questo PC (T-018). Nodo sottile, figlio del corpo: legge le azioni
/// della InputMap <c>attack</c> (clic sinistro, grilletto destro del controller) e <c>use_potion</c> (il
/// tasto rapido), e chiede a Sanzen.Core l'attacco base della classe (con <see cref="AbilityCaster"/>, verso
/// il mirino) e la pozione (<see cref="Potions"/>). Bevuta una pozione la partita si salva, perché
/// l'inventario è cambiato. Le azioni arrivano dopo l'interfaccia (<c>_UnhandledInput</c>): un clic su un
/// pulsante non è un colpo; e finché un controllo dell'interfaccia ha il focus (l'inventario aperto) non si
/// colpisce e non si beve, così un pulsante del controller premuto su un menu non diventa un colpo. Col
/// puntatore lasciato o da morti non si colpisce; nella vista frontale sì, davanti al personaggio (SNZ-88).
/// </summary>
public partial class PlayerCombat : Node
{
    private static readonly StringName AttackAction = "attack";
    private static readonly StringName PotionAction = "use_potion";

    private ClassDef? _class;
    private Potions? _potions;
    private IItemContainer? _inventory;
    private Func<Result<Campaign>>? _save;
    private Func<bool>? _inventoryHeld;
    private bool _triggerDown;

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
    public void Bind(Combatant combatant, ClassDef characterClass, Potions potions, IItemContainer inventory, Func<Result<Campaign>> save, Func<bool>? inventoryHeld = null)
    {
        Combatant = combatant;
        _class = characterClass;
        _potions = potions;
        _inventory = inventory;
        _save = save;
        _inventoryHeld = inventoryHeld;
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
    }

    /// <summary>L'attacco base della classe verso la mira; <c>null</c> se la classe non ne ha o se adesso non si può mirare.</summary>
    public Result<AbilityUse>? Attack()
    {
        var player = GetParent<PlayerController>();
        var use = _class?.BasicAttack is { } basicAttack && player.FaceAim() is { } aim ? Caster.Cast(basicAttack, aim) : null;
        if (use is { IsSuccess: true })
        {
            player.Animator.PlayAttack();
        }

        return use;
    }

    /// <summary>Beve la prima pozione dell'inventario; senza pozioni non succede niente.</summary>
    public Result<ItemId>? DrinkPotion()
    {
        if (Combatant is null || _potions is null || _inventory is null || InventoryHeld)
        {
            return null;
        }

        var drunk = _potions.Drink(Combatant, _inventory);
        if (drunk.IsSuccess && _save?.Invoke() is { IsSuccess: false } saved)
        {
            GD.PrintErr($"[Sanzen] pozione bevuta ma partita non salvata: {saved.Errors[0]}");
        }

        return drunk;
    }
}
