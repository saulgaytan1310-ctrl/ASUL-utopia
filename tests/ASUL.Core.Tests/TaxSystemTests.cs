using ASUL.Core.Economy;
using ASUL.Core.Population;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class TaxSystemTests
{
    private readonly TaxSystem _taxSystem = new();

    [Theory]
    [InlineData(3000, 0)]
    [InlineData(5000, 0)]
    [InlineData(10000, 250)]
    [InlineData(15000, 750)]
    [InlineData(20000, 1250)]
    [InlineData(30000, 2750)]
    public void CalculateTax_ShouldApplyProgressiveRates(decimal income, decimal expectedTax)
    {
        Assert.Equal(expectedTax, _taxSystem.CalculateTax(income));
    }

    [Fact]
    public void CollectTax_ShouldDeductTaxFromCitizen()
    {
        var citizen = new Citizen("Alex", 25, "Agricultura", 10000m, 15000m);
        decimal collected = _taxSystem.CollectTax(citizen);
        Assert.Equal(750m, collected);
        Assert.Equal(9250m, citizen.Money);
    }

    [Fact]
    public void CalculateTax_ShouldRejectNegativeIncome() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => _taxSystem.CalculateTax(-100m));
}
