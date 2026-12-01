using ASUL.Core.Environment;
using ASUL.Core.Technology;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class EnvironmentAndTechnologyTests
{
    [Fact]
    public void ResourceExtraction_ShouldRequireCommunityConsent()
    {
        var resource = new ResourceLedger("Agua", 1000m);
        Assert.False(resource.TryExtract(100m, communityConsent: false));
        Assert.Equal(1000m, resource.RemainingQuantity);
    }

    [Fact]
    public void ResourceLedger_ShouldTrackExtractionAndRestoration()
    {
        var resource = new ResourceLedger("Madera", 1000m);
        Assert.True(resource.TryExtract(200m, communityConsent: true));
        resource.Restore(50m);
        Assert.Equal(850m, resource.RemainingQuantity);
        Assert.Equal(200m, resource.TotalExtracted);
        Assert.Equal(50m, resource.TotalRestored);
    }

    [Fact]
    public void AIRegistry_ShouldRejectSystemWithoutHumanOversight()
    {
        var registry = new AIRegistry();
        var system = new AISystemRecord("Sistema de becas", true, false, true, false);
        Assert.False(registry.TryRegister(system, out _));
    }

    [Fact]
    public void AIRegistry_ShouldRegisterCompliantSystem()
    {
        var registry = new AIRegistry();
        var system = new AISystemRecord("Asistente estadístico", false, true, true, false);
        Assert.True(registry.TryRegister(system, out _));
        Assert.Single(registry.Systems);
    }
}
