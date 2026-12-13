using System;
using Godot;

namespace Sanzen.Gameplay;

/// <summary>Un compagno nello stesso luogo, come lo si vede adesso, per i segni a schermo (SNZ-94).</summary>
/// <param name="CharacterId">Il suo personaggio.</param>
/// <param name="Name">Il nome che il giocatore gli ha dato (non si traduce).</param>
/// <param name="Position">Dove sta la sua pedina, ai piedi.</param>
/// <param name="Health">La vita detta dall'ospite; con <paramref name="MaxHealth"/> a 0 non se ne sa ancora niente.</param>
/// <param name="MaxHealth">La vita massima.</param>
/// <param name="Lowered">Di quanti metri è abbassato (SNZ-112): il nome scende con la testa.</param>
public readonly record struct CompanionInSight(Guid CharacterId, string Name, Vector3 Position, int Health, int MaxHealth, float Lowered = 0f);
