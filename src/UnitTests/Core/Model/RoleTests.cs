using ClearMeasure.Bootcamp.Core.Model;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model;

[TestFixture]
public class RoleTests
{
    [Test]
    public void Role_defaults_properly()
    {
        var role = new Role();

        role.Name.ShouldBeNull();
        role.Id.ShouldBe(Guid.Empty);
        role.CanCreateWorkOrder.ShouldBeFalse();
        role.CanFulfillWorkOrder.ShouldBeFalse();

        var role2 = new Role("roleName", true, true);

        role2.Name.ShouldBe("roleName");
        role2.CanCreateWorkOrder.ShouldBeTrue();
        role2.CanFulfillWorkOrder.ShouldBeTrue();
    }
}
