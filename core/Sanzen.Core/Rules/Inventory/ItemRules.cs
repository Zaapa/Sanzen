using System.Numerics;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// Le regole dei posti e delle pile (T-015), uguali per ogni <see cref="IItemContainer"/>: oggetti uguali e
/// impilabili stanno in un posto solo fino al <c>maxStack</c> dell'oggetto (SNZ-198), gli altri uno per posto; uguali vuol dire anche dello
/// stesso grado (SNZ-272), che una pila tiene dovunque vada. Spostare
/// (lasciare a terra, raccogliere, dare) mette quanto entra nel contenitore di arrivo, prima nelle pile
/// uguali e poi nel primo posto dove l'oggetto entra (nella griglia dell'inventario, il primo in ordine di lettura con tutte le sue
/// celle libere: <see cref="IItemContainer.Fits"/>), e lascia il resto dov'era; se non entra niente l'esito è
/// <see cref="InventoryErrorCodes.InventoryFull"/>. Indossare confronta i <c>classTags</c> dell'oggetto coi
/// <c>tags</c> della classe: nessun ramo sulla classe né sull'oggetto.
/// </summary>
/// <param name="items">Il registro degli oggetti, per sapere se un oggetto si impila e che cosa porta.</param>
/// <param name="parameters">I parametri dell'inventario: la griglia, le distanze per dare e raccogliere e i bonus dei gradi.</param>
/// <param name="newInstanceId">Le identità delle pile nuove nate da una divisione (Core non le inventa da sé).</param>
public sealed class ItemRules(Registry<ItemId, ItemDef> items, InventoryParameters parameters, Func<Guid> newInstanceId)
{
    // I posti dell'equipaggiamento in ordine, da scorrere senza allocare (SNZ-209).
    private static readonly EquipmentSlot[] Slots = Enum.GetValues<EquipmentSlot>();

    private readonly Registry<ItemId, ItemDef> _items = items;
    private readonly InventoryParameters _parameters = parameters;
    private readonly Func<Guid> _newInstanceId = newInstanceId;

    /// <summary>Quanto dà il grado di un oggetto (SNZ-272; le pozioni, SNZ-282).</summary>
    public ItemGradeParameters Grades => _parameters.Grades;

    /// <summary>Quanti oggetti <paramref name="itemId"/> stanno in un posto: il <c>maxStack</c> dell'oggetto.</summary>
    public int MaxStackOf(ItemId itemId) => _items.Get(itemId).MaxStack;

    /// <summary>Un inventario di personaggio vuoto, con la griglia dei parametri.</summary>
    public CharacterInventory NewInventory() => CharacterInventory.Empty(_items, _parameters);

    /// <summary>
    /// Aggiunge <paramref name="quantity"/> oggetti nuovi (una raccolta, un acquisto); l'esito dice quanti sono
    /// entrati: il resto non entra, e se non entra niente l'esito è <see cref="InventoryErrorCodes.InventoryFull"/>. Sono del grado
    /// <paramref name="grade"/> (SNZ-272), Comuni se non se ne dice un altro.
    /// </summary>
    public Result<int> Add(IItemContainer to, ItemId itemId, int quantity, ItemGrade grade = ItemGrade.Common)
    {
        ArgumentNullException.ThrowIfNull(to);
        if (quantity < 1)
        {
            return Failure<int>(InventoryErrorCodes.InvalidQuantity, $"quantità {quantity}");
        }

        var placed = Place(to, itemId, grade, quantity, keepIdentity: null);
        return placed == 0 ? Full<int>(itemId) : Result<int>.Success(placed);
    }

    /// <summary>Toglie <paramref name="quantity"/> oggetti dal posto <paramref name="slot"/> e li restituisce come pila.</summary>
    public Result<ItemPile> Remove(IItemContainer from, int slot, int quantity)
    {
        ArgumentNullException.ThrowIfNull(from);
        var source = Source(from, slot, quantity, out var refused);
        if (source is null)
        {
            return Result<ItemPile>.Failure([refused!]);
        }

        if (quantity == source.Quantity)
        {
            from.Set(slot, null);
            return Result<ItemPile>.Success(source);
        }

        from.Set(slot, source with { Quantity = source.Quantity - quantity });
        return Result<ItemPile>.Success(new ItemPile(_newInstanceId(), source.ItemId, quantity, source.Grade));
    }

    /// <summary>
    /// Sposta fino a <paramref name="quantity"/> oggetti dal posto <paramref name="slot"/> di
    /// <paramref name="from"/> a <paramref name="to"/>; l'esito dice quanti. Ciò che non entra resta dov'era;
    /// se non entra niente l'esito è <see cref="InventoryErrorCodes.InventoryFull"/> e niente cambia. Una pila
    /// spostata per intero in un posto solo tiene la sua identità.
    /// </summary>
    public Result<int> Move(IItemContainer from, int slot, int quantity, IItemContainer to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        if (ReferenceEquals(from, to))
        {
            throw new ArgumentException("Uno spostamento va da un contenitore a un altro.", nameof(to));
        }

        var source = Source(from, slot, quantity, out var refused);
        if (source is null)
        {
            return Result<int>.Failure([refused!]);
        }

        var placed = Place(to, source.ItemId, source.Grade, quantity, keepIdentity: quantity == source.Quantity ? source.ItemInstanceId : null);
        if (placed == 0)
        {
            return Full<int>(source.ItemId);
        }

        from.Set(slot, placed == source.Quantity ? null : source with { Quantity = source.Quantity - placed });
        return Result<int>.Success(placed);
    }

    /// <summary>
    /// Sposta <paramref name="quantity"/> oggetti dal posto <paramref name="slot"/> al posto <paramref name="to"/> dello stesso
    /// contenitore (SNZ-198): sopra una pila dello stesso oggetto e dello stesso grado se ne aggiungono fino al suo massimo e il resto resta dov'era; altrove
    /// l'oggetto va solo se tutte le sue celle sono libere (senza contare quelle che lascia, se si sposta tutta la pila), con la sua
    /// identità se si sposta tutta. L'esito dice quanti; se non si sposta niente è <see cref="InventoryErrorCodes.DoesNotFit"/> e
    /// niente cambia.
    /// </summary>
    public Result<int> Arrange(IItemContainer inventory, int slot, int quantity, int to)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        var source = Source(inventory, slot, quantity, out var refused);
        if (source is null)
        {
            return Result<int>.Failure([refused!]);
        }

        if (to == slot || to < 0 || to >= inventory.Slots.Count)
        {
            return Failure<int>(InventoryErrorCodes.DoesNotFit, $"dal posto {slot} al posto {to}");
        }

        int moved;
        if (inventory.Slots[to] is { } there && there.Matches(source.ItemId, source.Grade))
        {
            moved = Math.Min(quantity, MaxStackOf(source.ItemId) - there.Quantity);
            if (moved <= 0)
            {
                return Failure<int>(InventoryErrorCodes.DoesNotFit, $"la pila del posto {to} è piena");
            }

            inventory.Set(to, there with { Quantity = there.Quantity + moved });
        }
        else
        {
            var whole = quantity == source.Quantity;
            if (!inventory.Fits(to, source.ItemId, whole ? slot : null))
            {
                return Failure<int>(InventoryErrorCodes.DoesNotFit, $"{source.ItemId.Value} non entra nel posto {to}");
            }

            moved = quantity;
            if (whole)
            {
                inventory.Set(slot, null);
                inventory.Set(to, source);
                return Result<int>.Success(moved);
            }

            inventory.Set(to, new ItemPile(_newInstanceId(), source.ItemId, quantity, source.Grade));
        }

        inventory.Set(slot, moved == source.Quantity ? null : source with { Quantity = source.Quantity - moved });
        return Result<int>.Success(moved);
    }

    /// <summary>Lascia a terra (in <paramref name="ground"/>) oggetti del posto <paramref name="slot"/>.</summary>
    public Result<int> Drop(IItemContainer from, int slot, int quantity, IItemContainer ground) => Move(from, slot, quantity, ground);

    /// <summary>Raccoglie oggetti da terra: con l'inventario pieno non si raccoglie niente.</summary>
    public Result<int> PickUp(IItemContainer ground, int slot, int quantity, IItemContainer to) => Move(ground, slot, quantity, to);

    /// <summary>Vero se chi sta in <paramref name="picker"/> è abbastanza vicino a <paramref name="item"/> per raccoglierlo da terra.</summary>
    public bool CanPickUp(Vector3 picker, Vector3 item) => SameFloor.Includes(picker.Y, item.Y) && Vector3.Distance(picker, item) <= _parameters.PickUpDistance;

    /// <summary>
    /// Raccoglie da terra chi sta in <paramref name="picker"/> un oggetto che sta in <paramref name="item"/>:
    /// oltre la distanza del parametro <c>inventory.pickUpDistance</c> l'esito è
    /// <see cref="InventoryErrorCodes.PickUpTooFar"/> e niente cambia.
    /// </summary>
    public Result<int> PickUp(IItemContainer ground, int slot, int quantity, IItemContainer to, Vector3 picker, Vector3 item) =>
        CanPickUp(picker, item)
            ? PickUp(ground, slot, quantity, to)
            : Failure<int>(InventoryErrorCodes.PickUpTooFar, $"distanza {Vector3.Distance(picker, item)} oltre {_parameters.PickUpDistance}");

    /// <summary>
    /// Applica un cambio deciso dall'ospite (<see cref="InventoryChange"/>): l'esito dice quanti oggetti di una
    /// pila aggiunta non sono entrati (0 se sono entrati tutti o se la pila si toglie). Togliere riesce solo se
    /// nel posto ci sono quegli oggetti, almeno tanti; se no niente cambia.
    /// </summary>
    public Result<int> Apply(InventoryChange change, IItemContainer inventory)
    {
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(inventory);
        if (change.TakenFrom is not { } slot)
        {
            return Result<int>.Success(change.Pile.Quantity - Place(inventory, change.Pile.ItemId, change.Pile.Grade, change.Pile.Quantity, change.Pile.ItemInstanceId));
        }

        if (!Holds(inventory, slot, change.Pile.ItemId))
        {
            return Failure<int>(InventoryErrorCodes.SlotEmpty, $"posto {slot} senza {change.Pile.ItemId.Value}");
        }

        if (change.PutAt is { } to)
        {
            // Uno spostamento deciso dall'ospite si rifà uguale, o non si rifà.
            var moved = Arrange(inventory, slot, change.Pile.Quantity, to);
            return !moved.IsSuccess ? Result<int>.Failure(moved.Errors)
                : moved.Value == change.Pile.Quantity ? Result<int>.Success(0)
                : Failure<int>(InventoryErrorCodes.DoesNotFit, $"spostati {moved.Value} di {change.Pile.Quantity}");
        }

        var removed = Remove(inventory, slot, change.Pile.Quantity);
        return removed.IsSuccess ? Result<int>.Success(0) : Result<int>.Failure(removed.Errors);
    }

    /// <summary>Vero se nel posto <paramref name="slot"/> c'è una pila di <paramref name="itemId"/>.</summary>
    public static bool Holds(IItemContainer container, int slot, ItemId itemId)
    {
        ArgumentNullException.ThrowIfNull(container);
        return slot >= 0 && slot < container.Slots.Count && container.Slots[slot]?.ItemId == itemId;
    }

    /// <summary>Vero se un compagno in <paramref name="receiver"/> è abbastanza vicino a <paramref name="giver"/> per ricevere un oggetto.</summary>
    public bool CanGive(Vector3 giver, Vector3 receiver) => SameFloor.Includes(giver.Y, receiver.Y) && Vector3.Distance(giver, receiver) <= _parameters.GiveDistance;

    /// <summary>
    /// Dà oggetti a un compagno vicino, con le regole di <see cref="Move"/>: oltre la distanza del parametro
    /// <c>inventory.giveDistance</c> l'esito è <see cref="InventoryErrorCodes.TooFar"/> e niente cambia.
    /// </summary>
    public Result<int> Give(IItemContainer from, int slot, int quantity, IItemContainer to, Vector3 giver, Vector3 receiver)
    {
        if (!CanGive(giver, receiver))
        {
            return Failure<int>(InventoryErrorCodes.TooFar, $"distanza {Vector3.Distance(giver, receiver)} oltre {_parameters.GiveDistance}");
        }

        return Move(from, slot, quantity, to);
    }

    /// <summary>
    /// Indossa l'oggetto del posto <paramref name="slot"/>: un'arma o un'armatura, nel posto dell'equipaggiamento che dicono i suoi dati
    /// (SNZ-209), se la classe ha almeno uno dei suoi <c>classTags</c> (o se non ne chiede). Chiesto in un altro posto
    /// (<paramref name="into"/>, lo slot su cui lo si è lasciato) l'esito è <see cref="InventoryErrorCodes.WrongSlot"/> e niente cambia.
    /// Ciò che era indossato torna nell'inventario, nel posto lasciato libero.
    /// </summary>
    public Result<EquipmentSlot> Equip(IItemContainer from, int slot, CharacterEquipment equipment, ClassDef characterClass, EquipmentSlot? into = null)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(equipment);
        ArgumentNullException.ThrowIfNull(characterClass);
        var source = Source(from, slot, 1, out var refused);
        if (source is null)
        {
            return Result<EquipmentSlot>.Failure([refused!]);
        }

        var definition = _items.Get(source.ItemId);
        if (SlotOf(definition) is not { } target)
        {
            return Failure<EquipmentSlot>(InventoryErrorCodes.NotEquippable, $"{source.ItemId.Value} è {definition.Kind}");
        }

        if (into is { } asked && asked != target)
        {
            return Failure<EquipmentSlot>(InventoryErrorCodes.WrongSlot, $"{source.ItemId.Value} va in {EquipmentSlots.Name(target)}, non in {EquipmentSlots.Name(asked)}");
        }

        if (definition.ClassTags.Count > 0 && !definition.ClassTags.Any(characterClass.Tags.Contains))
        {
            return Failure<EquipmentSlot>(
                InventoryErrorCodes.WrongClass,
                $"{source.ItemId.Value} chiede [{string.Join(", ", definition.ClassTags)}], {characterClass.Id.Value} ha [{string.Join(", ", characterClass.Tags)}]");
        }

        // Armi e armature non si impilano (lo vogliono la validazione dei dati e la lettura del salvataggio):
        // la pila è da uno. Una pila da più di uno è un difetto, e CharacterEquipment la rifiuta prima che qualcosa
        // cambi. Ciò che si toglie va nelle celle lasciate libere, se ci entra, se no nel primo posto dove entra
        // (SNZ-198); se non entra da nessuna parte non si cambia niente.
        var previous = equipment[target];
        equipment.Set(target, source);
        from.Set(slot, null);
        if (previous is null)
        {
            return Result<EquipmentSlot>.Success(target);
        }

        var back = from.Fits(slot, previous.ItemId) ? slot : FirstFit(from, previous.ItemId);
        if (back is not { } free)
        {
            from.Set(slot, source);
            equipment.Set(target, previous);
            return Full<EquipmentSlot>(previous.ItemId);
        }

        from.Set(free, previous);
        return Result<EquipmentSlot>.Success(target);
    }

    /// <summary>
    /// Toglie ciò che sta in <paramref name="slot"/> dell'equipaggiamento e lo mette in <paramref name="to"/>,
    /// con la sua identità; senza un posto libero l'esito è <see cref="InventoryErrorCodes.InventoryFull"/> e
    /// l'oggetto resta indossato.
    /// </summary>
    public Result<ItemPile> Unequip(CharacterEquipment equipment, EquipmentSlot slot, IItemContainer to)
    {
        ArgumentNullException.ThrowIfNull(equipment);
        ArgumentNullException.ThrowIfNull(to);
        if (equipment[slot] is not { } worn)
        {
            return Failure<ItemPile>(InventoryErrorCodes.NothingEquipped, $"{slot} vuoto");
        }

        // La pila indossata è da uno (CharacterEquipment): o entra tutta o non entra niente.
        if (Place(to, worn.ItemId, worn.Grade, worn.Quantity, keepIdentity: worn.ItemInstanceId) < worn.Quantity)
        {
            return Full<ItemPile>(worn.ItemId);
        }

        equipment.Set(slot, null);
        return Result<ItemPile>.Success(worn);
    }

    /// <summary>
    /// Ciò che l'equipaggiamento indossato aggiunge al danno e toglie a quello subito: la somma di tutti i pezzi, dalle definizioni (SNZ-209),
    /// ognuno col bonus del suo grado (SNZ-272, <c>inventory.grades</c>); e i modificatori dei pezzi (SNZ-392, <c>modifiers</c>).
    /// </summary>
    public EquipmentBonus BonusOf(CharacterEquipment equipment)
    {
        ArgumentNullException.ThrowIfNull(equipment);

        // Si chiede a ogni passo, per le statistiche: senza allocare.
        var (damage, reduction, modifiers) = (0, 0, default(WornModifiers));
        foreach (var slot in Slots)
        {
            if (equipment[slot] is { } worn)
            {
                var piece = _items.Get(worn.ItemId);
                (damage, reduction) = (damage + _parameters.Grades.Damage(piece, worn.Grade), reduction + _parameters.Grades.DamageReduction(piece, worn.Grade));

                // SNZ-392: il tratto del pezzo, uguale a ogni grado.
                for (var index = 0; index < piece.Modifiers.Count; index++)
                {
                    modifiers = modifiers.Plus(piece.Modifiers[index].Stat, piece.Modifiers[index].Kind, piece.Modifiers[index].Value);
                }
            }
        }

        return new EquipmentBonus(damage, reduction, modifiers);
    }

    /// <summary>
    /// L'equipaggiamento di base della classe della run (SNZ-350, D-97, la persona il 18/12/2026: «arma e armatura di base»). Prima ciò che
    /// <paramref name="characterClass"/> non porta (un pezzo i cui <c>classTags</c> non sono della classe) torna in <paramref name="inventory"/>, con la
    /// sua identità; poi, se non c'è un'arma, si indossano l'arma di base della classe e, se il suo posto è vuoto, la sua armatura di base: quelle
    /// dello zaino se ci sono (SNZ-412), se no nuove e Comuni. Chi ha già un'arma adatta tiene tutto. L'esito dice quanti pezzi si sono dati; se ciò che torna nell'inventario non c'entra
    /// l'esito è <see cref="InventoryErrorCodes.InventoryFull"/> e niente cambia.
    /// </summary>
    public Result<int> GiveClassKit(IItemContainer inventory, CharacterEquipment equipment, ClassDef characterClass)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(equipment);
        ArgumentNullException.ThrowIfNull(characterClass);
        var moved = new List<(EquipmentSlot Slot, ItemPile Pile)>();
        foreach (var slot in Slots)
        {
            if (equipment[slot] is not { } worn || Carries(characterClass, _items.Get(worn.ItemId)))
            {
                continue;
            }

            if (!Unequip(equipment, slot, inventory).IsSuccess)
            {
                // Non c'entra: si rimette tutto com'era, con le stesse pile negli stessi posti.
                foreach (var (back, pile) in moved)
                {
                    TakeBack(inventory, pile.ItemInstanceId);
                    equipment.Set(back, pile);
                }

                return Full<int>(worn.ItemId);
            }

            moved.Add((slot, worn));
        }

        if (equipment.Weapon is not null || characterClass.BaseWeapon is not { } weapon)
        {
            return Result<int>.Success(0);
        }

        WearBasePiece(inventory, equipment, characterClass, EquipmentSlot.Weapon, weapon);
        var given = 1;
        if (characterClass.BaseArmor is { } armor && SlotOf(_items.Get(armor)) is { } armorSlot && equipment[armorSlot] is null)
        {
            WearBasePiece(inventory, equipment, characterClass, armorSlot, armor);
            given++;
        }

        return Result<int>.Success(given);
    }

    // SNZ-412: il pezzo di base nel suo posto vuoto. Se è già nello zaino si indossa quello, con la sua identità; uno nuovo, Comune, nasce
    // solo se il personaggio non lo possiede: così uscire e rientrare o cambiare classe non moltiplica il kit.
    private void WearBasePiece(IItemContainer inventory, CharacterEquipment equipment, ClassDef characterClass, EquipmentSlot slot, ItemId piece)
    {
        for (var index = 0; index < inventory.Slots.Count; index++)
        {
            if (inventory.Slots[index]?.ItemId == piece && Equip(inventory, index, equipment, characterClass, slot).IsSuccess)
            {
                return;
            }
        }

        equipment.Set(slot, new ItemPile(_newInstanceId(), piece, 1));
    }

    // Se la classe porta il pezzo: senza classTags lo porta ognuno.
    private static bool Carries(ClassDef characterClass, ItemDef item)
    {
        for (var index = 0; index < item.ClassTags.Count; index++)
        {
            if (characterClass.Tags.Contains(item.ClassTags[index]))
            {
                return true;
            }
        }

        return item.ClassTags.Count == 0;
    }

    // Toglie dal contenitore la pila con quell'identità, dove sta.
    private static void TakeBack(IItemContainer container, Guid instance)
    {
        for (var index = 0; index < container.Slots.Count; index++)
        {
            if (container.Slots[index] is { } pile && pile.ItemInstanceId == instance)
            {
                container.Set(index, null);
                return;
            }
        }
    }

    /// <summary>Il posto dell'equipaggiamento di un oggetto, dai suoi dati (SNZ-209); <c>null</c> se non si indossa.</summary>
    public static EquipmentSlot? SlotOf(ItemDef item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.IsEquipment ? item.Slot : null;
    }

    /// <summary>
    /// Mette fino a <paramref name="quantity"/> oggetti di grado <paramref name="grade"/> in <paramref name="to"/>: prima nelle pile uguali, dello stesso grado, che
    /// hanno spazio, poi nei posti vuoti, in ordine. Se tutto finisce in un posto vuoto solo, la pila prende
    /// <paramref name="keepIdentity"/> (la stessa pila che si sposta); le altre pile nuove un'identità nuova.
    /// </summary>
    private int Place(IItemContainer to, ItemId itemId, ItemGrade grade, int quantity, Guid? keepIdentity)
    {
        var maxStack = MaxStackOf(itemId);
        var placed = 0;
        for (var index = 0; index < to.Slots.Count && placed < quantity && maxStack > 1; index++)
        {
            if (to.Slots[index] is { } pile && pile.Matches(itemId, grade) && pile.Quantity < maxStack)
            {
                var added = Math.Min(quantity - placed, maxStack - pile.Quantity);
                to.Set(index, pile with { Quantity = pile.Quantity + added });
                placed += added;
            }
        }

        while (placed < quantity && FirstFit(to, itemId) is { } empty)
        {
            var added = Math.Min(quantity - placed, maxStack);
            var identity = placed == 0 && added == quantity && keepIdentity is { } kept ? kept : _newInstanceId();
            to.Set(empty, new ItemPile(identity, itemId, added, grade));
            placed += added;
        }

        return placed;
    }

    /// <summary>Il primo posto, in ordine, dove una pila di <paramref name="itemId"/> entra; <c>null</c> se non entra da nessuna parte.</summary>
    private static int? FirstFit(IItemContainer container, ItemId itemId)
    {
        var count = container.Slots.Count;
        for (var index = 0; index < count; index++)
        {
            if (container.Fits(index, itemId))
            {
                return index;
            }
        }

        return null;
    }

    private static ItemPile? Source(IItemContainer from, int slot, int quantity, out Error? refused)
    {
        refused = null;
        if (slot < 0 || slot >= from.Slots.Count || from.Slots[slot] is not { } pile)
        {
            refused = new Error(InventoryErrorCodes.SlotEmpty, $"posto {slot}");
            return null;
        }

        if (quantity < 1 || quantity > pile.Quantity)
        {
            refused = new Error(InventoryErrorCodes.InvalidQuantity, $"quantità {quantity} di {pile.Quantity}");
            return null;
        }

        return pile;
    }

    private static Result<T> Full<T>(ItemId itemId) => Failure<T>(InventoryErrorCodes.InventoryFull, $"{itemId.Value} non entra");

    private static Result<T> Failure<T>(string code, string detail) => Result<T>.Failure([new Error(code, detail)]);
}
