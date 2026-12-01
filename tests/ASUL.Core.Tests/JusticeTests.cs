using ASUL.Core.Justice;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class JusticeTests
{
    [Fact]
    public void RestorativeProcess_ShouldRequireConsent()
    {
        var manager = new JusticeManager();
        var justiceCase = manager.OpenCase("Conflicto vecinal", CaseSeverity.Minor);
        Assert.False(manager.TryStartRestorativeProcess(justiceCase.Id));
    }

    [Fact]
    public void RestorativeProcess_ShouldNotReplaceFormalJusticeForSeriousCases()
    {
        var manager = new JusticeManager();
        var justiceCase = manager.OpenCase("Caso grave", CaseSeverity.Serious);
        justiceCase.SetConsent(true);
        Assert.False(manager.TryStartRestorativeProcess(justiceCase.Id));
    }

    [Fact]
    public void RestorativeProcess_ShouldStartForMinorCaseWithConsent()
    {
        var manager = new JusticeManager();
        var justiceCase = manager.OpenCase("Daño menor", CaseSeverity.Minor);
        justiceCase.SetConsent(true);
        Assert.True(manager.TryStartRestorativeProcess(justiceCase.Id));
        Assert.Equal(JusticeCaseStatus.RestorativeProcess, justiceCase.Status);
    }
}
