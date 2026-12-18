namespace Sanzen.Core.Rules.Crafting;

/// <summary>A che punto è la fase in corso di <see cref="HandworkPlay"/> (SNZ-276).</summary>
public enum HandworkPlayState
{
    /// <summary>Non ancora cominciata: la camera va alla postazione, o si aspetta la risposta di chi decide.</summary>
    Ready,

    /// <summary>Si gioca.</summary>
    Playing,

    /// <summary>Finita: il suo resoconto è in <see cref="HandworkPlay.Report"/>.</summary>
    Over,

    /// <summary>Tutte le fasi sono finite.</summary>
    Done,
}
