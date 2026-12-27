using ClearMeasure.Bootcamp.Core.Model;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model;

[TestFixture]
public class EmployeeTests
{
    [Test]
    public void PropertiesShouldInitializeProperly()
    {
        var employee = new Employee();
        employee.Id.ShouldBe(Guid.Empty);
        employee.UserName.ShouldBeNull();
        employee.FirstName.ShouldBeNull();
        employee.LastName.ShouldBeNull();
        employee.EmailAddress.ShouldBeNull();
        employee.PreferredLanguage.ShouldBe("en-US");
    }

    [Test]
    public void ToStringShouldReturnFullName()
    {
        var employee = new Employee("", "Joe", "Camel", "");
        employee.ToString().ShouldBe("Joe Camel");
    }

    [Test]
    public void GetFullName_WithMiddleName_ShouldIncludeMiddleName()
    {
        var employee = new Employee("jcamel", "Joe", "Camel", "") { MiddleName = "Big" };

        employee.GetFullName().ShouldBe("Joe Big Camel");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void GetFullName_WithBlankMiddleName_ShouldOmitMiddleName(string? middleName)
    {
        var employee = new Employee("jcamel", "Joe", "Camel", "") { MiddleName = middleName };

        employee.GetFullName().ShouldBe("Joe Camel");
    }

    [Test]
    public void ToString_WithMiddleName_ShouldReturnFullNameWithMiddleName()
    {
        var employee = new Employee("jcamel", "Joe", "Camel", "") { MiddleName = "Big" };

        employee.ToString().ShouldBe("Joe Big Camel");
    }

    [Test]
    public void PropertiesShouldGetAndSetProperly()
    {
        var employee = new Employee();
        var guid = Guid.NewGuid();

        employee.EmailAddress = "Test";
        employee.FirstName = "Bob";
        employee.Id = guid;
        employee.LastName = "Joe";
        employee.UserName = "bobjoe";
        employee.PreferredLanguage = "fr-FR";

        employee.EmailAddress.ShouldBe("Test");
        employee.FirstName.ShouldBe("Bob");
        employee.Id.ShouldBe(guid);
        employee.LastName.ShouldBe("Joe");
        employee.UserName.ShouldBe("bobjoe");
        employee.PreferredLanguage.ShouldBe("fr-FR");
    }

    [Test]
    public void ConstructorSetsFieldsProperly()
    {
        var employee = new Employee("bobjoe", "Bob", "Joe", "Test");

        employee.EmailAddress.ShouldBe("Test");
        employee.FirstName.ShouldBe("Bob");
        employee.LastName.ShouldBe("Joe");
        employee.UserName.ShouldBe("bobjoe");
    }

    [Test]
    public void FullNameShouldCombineFirstAndLastName()
    {
        var employee = new Employee()
        {
            FirstName = "Bob",
            LastName = "Joe"
        };

        employee.GetFullName().ShouldBe("Bob Joe");
    }

    [Test]
    public void ShouldCompareEmployeesByLastName()
    {
        var employee1 = new Employee("", "1", "1", "");
        var employee2 = new Employee("", "1", "2", "");

        employee1.CompareTo(employee2).ShouldBe(-1);
        employee1.CompareTo(employee1).ShouldBe(0);
        employee2.CompareTo(employee1).ShouldBe(1);
    }


    [Test]
    public void ShouldCompareEmployeesByLastNameThenFirstName()
    {
        var employee1 = new Employee("", "1", "1", "");
        var employee2 = new Employee("", "2", "1", "");

        employee1.CompareTo(employee2).ShouldBe(-1);
        employee1.CompareTo(employee1).ShouldBe(0);
        employee2.CompareTo(employee1).ShouldBe(1);
    }

    [Test]
    public void ShouldImplementEquality()
    {
        var employee1 = new Employee();
        var employee2 = new Employee();

        employee1.ShouldNotBe(employee2);
        employee2.ShouldNotBe(employee1);
        employee1.Id = Guid.NewGuid();
        employee2.Id = employee1.Id;
        employee1.ShouldBe(employee2);
        employee2.ShouldBe(employee1);
        (employee1 == employee2).ShouldBeTrue();
    }

    [Test]
    public void ShouldBeAbleToCreateWorkOrder()
    {
        var employee1 = new Employee("", "1", "1", "");
        employee1.AddRole(new Role("", true, false));
        employee1.CanCreateWorkOrder().ShouldBeTrue();
    }

    [Test]
    public void CanCreateWorkOrder_ShouldReturnFalse_WhenNoRoles()
    {
        var employee = new Employee("", "1", "1", "");
        employee.CanCreateWorkOrder().ShouldBeFalse();
    }

    [Test]
    public void CanCreateWorkOrder_ShouldReturnFalse_WhenRolesLackPermission()
    {
        var employee = new Employee("", "1", "1", "");
        employee.AddRole(new Role("viewer", false, false));
        employee.CanCreateWorkOrder().ShouldBeFalse();
    }

    [Test]
    public void CanCreateWorkOrder_ShouldReturnTrue_WhenLaterRoleGrantsPermission()
    {
        var employee = new Employee("", "1", "1", "");
        employee.AddRole(new Role("viewer", false, false));
        employee.AddRole(new Role("creator", true, false));
        employee.CanCreateWorkOrder().ShouldBeTrue();
    }

    [Test]
    public void ShouldBeAbleToFulfillWorkOrder()
    {
        var employee1 = new Employee("", "1", "1", "");
        employee1.AddRole(new Role("", false, true));
        employee1.CanFulfillWorkOrder().ShouldBeTrue();
    }

    [Test]
    public void CanFulfillWorkOrder_ShouldReturnFalse_WhenNoRoles()
    {
        var employee = new Employee("", "1", "1", "");
        employee.CanFulfillWorkOrder().ShouldBeFalse();
    }

    [Test]
    public void CanFulfillWorkOrder_ShouldReturnFalse_WhenRolesLackPermission()
    {
        var employee = new Employee("", "1", "1", "");
        employee.AddRole(new Role("creator", true, false));
        employee.CanFulfillWorkOrder().ShouldBeFalse();
    }

    [Test]
    public void CanFulfillWorkOrder_ShouldReturnTrue_WhenLaterRoleGrantsPermission()
    {
        var employee = new Employee("", "1", "1", "");
        employee.AddRole(new Role("creator", true, false));
        employee.AddRole(new Role("fulfiller", false, true));
        employee.CanFulfillWorkOrder().ShouldBeTrue();
    }

    [Test]
    public void ShouldAddRoleToEmployee()
    {
        var employee = new Employee();
        employee.AddRole(new Role("test role", true, false));

        var roles = employee.Roles;
        roles.Count.ShouldBe(1);
    }

    [Test]
    public void PreferredLanguageShouldDefaultToEnUs()
    {
        var employee = new Employee();
        employee.PreferredLanguage.ShouldBe("en-US");
    }

    [Test]
    public void PreferredLanguageShouldDefaultToEnUsWithConstructor()
    {
        var employee = new Employee("user", "First", "Last", "email@test.com");
        employee.PreferredLanguage.ShouldBe("en-US");
    }

    [Test]
    public void ShouldSetPreferredLanguage()
    {
        var employee = new Employee() { PreferredLanguage = "de-DE" };
        employee.PreferredLanguage.ShouldBe("de-DE");
    }
}
