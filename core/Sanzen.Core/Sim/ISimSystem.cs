namespace Sanzen.Core.Sim;

/// <summary>
/// Un sistema della simulazione (ARCHITETTURA §11.3): riceve <see cref="Tick"/> a ogni passo,
/// nell'ordine dell'elenco di <see cref="SimulationBuilder"/>.
/// </summary>
public interface ISimSystem
{
    void Tick(SimTick tick);
}
