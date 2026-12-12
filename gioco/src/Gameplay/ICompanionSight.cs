using System.Collections.Generic;

namespace Sanzen.Gameplay;

/// <summary>
/// Chi dice a ogni fotogramma quali compagni ci sono nel luogo del personaggio di questo PC, per i segni a schermo
/// (SNZ-94). Chi è in un altro luogo non c'è. In partita è <c>MatchCompanions</c> della rete.
/// </summary>
public interface ICompanionSight
{
    /// <summary>Aggiunge i compagni a <paramref name="companions"/>, che è di chi chiede: qui non nasce niente di nuovo.</summary>
    void AddTo(List<CompanionInSight> companions);
}
