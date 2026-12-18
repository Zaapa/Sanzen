namespace Sanzen.Core.Rules.Combat;

/// <summary>Com'è andata una freccia di ghiaccio sul bersaglio (SNZ-298, <see cref="CombatStatuses.Freeze"/>).</summary>
public enum FreezeOutcome
{
    /// <summary>Congelato: fermo del tutto (il boss alla terza carica del gelo).</summary>
    Frozen,

    /// <summary>Era temprato: solo rallentato.</summary>
    Slowed,

    /// <summary>Un boss: una carica del gelo in più, e rallenta.</summary>
    Chilled,

    /// <summary>Era già congelato: resta com'era, non si rinnova.</summary>
    Unchanged,

    /// <summary>Immune al ghiaccio (<c>statusResist.freeze</c> 1): niente.</summary>
    Resisted,
}
