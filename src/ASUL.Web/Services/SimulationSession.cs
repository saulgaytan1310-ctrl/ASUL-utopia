using ASUL.Core.Simulation;

namespace ASUL.Web.Services;

/// <summary>Owns the replaceable simulation instance used by the browser UI.</summary>
public sealed class SimulationSession
{
    public SimulationEngine Current { get; private set; } = new(seed: 12345);

    public void Replace(SimulationEngine simulation)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        Current.Pause();
        Current = simulation;
    }
}
