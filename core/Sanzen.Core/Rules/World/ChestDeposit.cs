namespace Sanzen.Core.Rules.World;

/// <summary>
/// Che cosa ha fatto la grande cassa con lo zaino di chi è arrivato (SNZ-254, <see cref="ChestDeposits.Put"/>): le pile uscite, posto per
/// posto nell'ordine in cui sono uscite (chi decide per un membro ripete le stesse mosse nel suo registro), e per oggetto, nell'ordine in
/// cui li ha incontrati, quanti sono entrati nella cassa e quanti non ci sono entrati e restano nello zaino.
/// </summary>
/// <param name="Taken">Le pile uscite dallo zaino, coi loro posti.</param>
/// <param name="Deposited">Quanti oggetti sono entrati nella cassa, per oggetto.</param>
/// <param name="Left">Quanti oggetti da depositare non sono entrati, per oggetto.</param>
public sealed record ChestDeposit(IReadOnlyList<DepositedPile> Taken, IReadOnlyList<ItemCount> Deposited, IReadOnlyList<ItemCount> Left)
{
    /// <summary>Se non c'era niente da depositare: niente da dire.</summary>
    public bool IsEmpty => Deposited.Count == 0 && Left.Count == 0;
}
