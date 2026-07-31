using EquipmentControlSimulator.Models;

namespace EquipmentControlSimulator.Services;

public interface IEquipmentSimulationService
{
    Task RunAsync(
        IProgress<SimulationFrame> progress,
        double speedMultiplier,
        CancellationToken cancellationToken);
}
