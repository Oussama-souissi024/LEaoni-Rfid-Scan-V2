using LeoniRFID.Models;

namespace LeoniRFID.Tests.Models;

public class ProfileTests
{
    [Fact]
    public void IsAdmin_ShouldReturnTrueForAdminRole()
    {
        var profile = new Profile { Role = "Admin" };
        Assert.True(profile.IsAdmin);
    }

    [Fact]
    public void IsAdmin_ShouldReturnFalseForNonAdminRole()
    {
        var profile = new Profile { Role = "Technician" };
        Assert.False(profile.IsAdmin);
    }

    [Fact]
    public void IsMaintenance_ShouldReturnTrueForMaintenanceRole()
    {
        var profile = new Profile { Role = "Maintenance" };
        Assert.True(profile.IsMaintenance);
    }

    [Fact]
    public void IsMaintenance_ShouldReturnFalseForNonMaintenanceRole()
    {
        var profile = new Profile { Role = "Admin" };
        Assert.False(profile.IsMaintenance);
    }

    [Theory]
    [InlineData("Admin", "\ud83d\udc51 Administrator")]
    [InlineData("Maintenance", "\ud83d\udd27 Maintenance Agent")]
    [InlineData("Technician", "\ud83d\udc77 Technician")]
    [InlineData("Unknown", "\ud83d\udc77 Technician")]
    public void RoleDisplay_ShouldReturnCorrectLabel(string role, string expected)
    {
        var profile = new Profile { Role = role };
        Assert.Equal(expected, profile.RoleDisplay);
    }

    [Fact]
    public void StatusDisplay_ShouldShowActiveForActiveUser()
    {
        var profile = new Profile { IsActive = true };
        Assert.Equal("\u2705 Active", profile.StatusDisplay);
    }

    [Fact]
    public void StatusDisplay_ShouldShowDisabledForInactiveUser()
    {
        var profile = new Profile { IsActive = false };
        Assert.Equal("\u274c Disabled", profile.StatusDisplay);
    }

    [Theory]
    [InlineData("Ahmed Ali", "AA")]
    [InlineData("John", "J ")]
    [InlineData("Marie Claire Dupont", "MC")]
    public void Initials_ShouldGenerateCorrectly(string fullName, string expected)
    {
        var profile = new Profile { FullName = fullName };
        Assert.Equal(expected, profile.Initials);
    }

    [Fact]
    public void DefaultValues_ShouldBeCorrect()
    {
        var profile = new Profile();
        Assert.Equal(string.Empty, profile.Id);
        Assert.Equal(string.Empty, profile.FullName);
        Assert.Equal("Technician", profile.Role);
        Assert.True(profile.IsActive);
        Assert.True(profile.MustChangePassword);
    }
}
