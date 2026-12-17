namespace Sanzen.Core.Rules.Combat;

/// <summary>La vita di qualcuno come l'ha detta per ultima l'ospite (SNZ-225): quanta, la massima, e se è KO.</summary>
public readonly record struct ToldHealth(int Health, int Max, bool Down);
