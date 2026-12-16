namespace Sanzen.Core.Rules.Dungeon;

/// <summary>
/// Ciò da cui si compone un piano (RF-112, SNZ-39): il seme della settimana, che dà il reset (SNZ-41), e il numero del piano, da 1.
/// Con lo stesso seme e lo stesso piano la composizione è la stessa, su ogni PC.
/// </summary>
public readonly record struct FloorSeed(long Week, int Floor);
