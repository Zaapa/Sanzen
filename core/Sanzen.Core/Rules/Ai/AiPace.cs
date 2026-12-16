namespace Sanzen.Core.Rules.Ai;

/// <summary>Con che passo si muove un nemico verso la sua meta (SNZ-21).</summary>
public enum AiPace
{
    /// <summary>Resta dov'è.</summary>
    Stand,

    /// <summary>Cammina: la parte <c>enemies.walkShare</c> della sua velocità.</summary>
    Walk,

    /// <summary>Corre, alla velocità dello stadio.</summary>
    Run,
}
