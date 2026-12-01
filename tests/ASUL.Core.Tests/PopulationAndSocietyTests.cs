using ASUL.Core.Population;
using ASUL.Core.Society;
using ASUL.Core.Simulation;
using ASUL.Core.Statistics;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class PopulationAndSocietyTests
{
    [Fact]
    public void Population_ShouldRejectDuplicateCitizenId()
    {
        var population = new PopulationManager();
        Guid id = Guid.NewGuid();
        population.AddCitizen(new Citizen("A", 20, "Estudiante", 0m, id: id));
        Assert.Throws<InvalidOperationException>(() => population.AddCitizen(new Citizen("B", 20, "Estudiante", 0m, id: id)));
    }

    [Fact]
    public void NeighborhoodManager_ShouldPreventAssignmentToTwoNeighborhoods()
    {
        var manager = new NeighborhoodManager();
        var north = new Neighborhood("Norte");
        var south = new Neighborhood("Sur");
        manager.AddNeighborhood(north);
        manager.AddNeighborhood(south);
        var citizen = new Citizen("A", 24, "Comercio", 50m);
        manager.AssignCitizen(north.Id, citizen);
        Assert.Throws<InvalidOperationException>(() => manager.AssignCitizen(south.Id, citizen));
    }

    [Fact]
    public void NeighborhoodManager_ShouldFindCitizenNeighborhood()
    {
        var manager = new NeighborhoodManager();
        var district = new Neighborhood("Centro");
        manager.AddNeighborhood(district);
        var citizen = new Citizen("A", 24, "Comercio", 50m);
        manager.AssignCitizen(district.Id, citizen);
        Assert.Equal(district.Id, manager.FindNeighborhoodForCitizen(citizen.Id)!.Id);
    }

    [Fact]
    public void Statistics_ShouldCaptureCurrentSimulationState()
    {
        var simulation = new SimulationEngine(seed: 19, initialPopulation: 10);
        SimulationStatistics stats = SimulationStatistics.Capture(simulation);
        Assert.Equal(10, stats.Population);
        Assert.Equal(3, stats.Neighborhoods);
        Assert.Equal(0, stats.Day);
    }

    [Fact]
    public void CitizenCondition_ShouldRemainWithinZeroAndOneHundred()
    {
        var citizen = new Citizen("A", 24, "Comercio", 50m);
        citizen.ChangeCondition(-150, 200);
        Assert.Equal(0d, citizen.Health);
        Assert.Equal(100d, citizen.Happiness);
    }
}
