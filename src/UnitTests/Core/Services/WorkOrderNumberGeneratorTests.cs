using ClearMeasure.Bootcamp.Core.Services.Impl;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Services;

[TestFixture]
public class WorkOrderNumberGeneratorTests
{
    [Test]
    public void ShouldBeSevenInLength()
    {
        var generator = new WorkOrderNumberGenerator();
        var number = generator.GenerateNumber();

        number.Length.ShouldBe(7);
    }
}