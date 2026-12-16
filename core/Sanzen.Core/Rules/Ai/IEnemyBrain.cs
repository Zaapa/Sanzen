namespace Sanzen.Core.Rules.Ai;

/// <summary>
/// Un cervello di nemico (ARCHITETTURA §11.3, SNZ-21): da ciò che sente e da ciò che è, che cosa fa. Si registra in
/// <c>SimulationBuilder</c> col suo nome, e lo stadio di <c>specie.json</c> lo sceglie col campo <c>brain</c>. Un comportamento nuovo è
/// un cervello nuovo, non un ramo su una specie.
/// </summary>
public interface IEnemyBrain
{
    AiIntent Decide(AiPerception perception, EnemySelf self);
}
