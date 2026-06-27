using LeoniRFID.Helpers;

namespace LeoniRFID.Tests.Helpers;

public class ConstantsTests
{
    [Fact]
    public void AllowedScannerId_ShouldBeSpecificZebraId()
    {
        Assert.Equal("MC3300R243465230219", Constants.AllowedScannerId);
    }

    [Fact]
    public void Roles_ShouldBeDefined()
    {
        Assert.Equal("Admin", Constants.RoleAdmin);
        Assert.Equal("Technician", Constants.RoleTechnician);
        Assert.Equal("Maintenance", Constants.RoleMaintenance);
    }

    [Fact]
    public void Statuses_ShouldBeDefined()
    {
        Assert.Equal("Active", Constants.StatusActive);
        Assert.Equal("Passive", Constants.StatusPassive);
        Assert.Equal("Defect", Constants.StatusDefect);
        Assert.Equal("Scrapped", Constants.StatusScrapped);
        Assert.Equal("TransferDone", Constants.StatusTransferDone);
        Assert.Equal("TransferOngoing", Constants.StatusTransferOngoing);
        Assert.Equal("TransferAvailable", Constants.StatusTransferAvailable);
    }

    [Fact]
    public void StatusAliases_ShouldMapCorrectly()
    {
        Assert.Equal(Constants.StatusActive, Constants.StatusRunning);
        Assert.Equal(Constants.StatusDefect, Constants.StatusBroken);
        Assert.Equal("InMaintenance", Constants.StatusInMaintenance);
        Assert.Equal(Constants.StatusPassive, Constants.StatusPaused);
        Assert.Equal(Constants.StatusScrapped, Constants.StatusRemoved);
    }

    [Fact]
    public void Plants_ShouldContainAllSites()
    {
        Assert.Equal(7, Constants.Plants.Length);
        Assert.Contains("MH", Constants.Plants);
        Assert.Contains("SB", Constants.Plants);
        Assert.Contains("MS", Constants.Plants);
        Assert.Contains("MN", Constants.Plants);
        Assert.Contains("LTN1", Constants.Plants);
        Assert.Contains("LTN2", Constants.Plants);
        Assert.Contains("LTN3", Constants.Plants);
    }

    [Fact]
    public void Departments_ShouldBeSameAsPlants()
    {
        Assert.Same(Constants.Plants, Constants.Departments);
    }

    [Fact]
    public void DataWedgeAction_ShouldBeDefined()
    {
        Assert.Equal("com.symbol.datawedge.api.ACTION", Constants.DataWedgeAction);
    }

    [Fact]
    public void DataWedgeEpcData_ShouldBeDefined()
    {
        Assert.Equal("com.symbol.datawedge.data_string", Constants.DataWedgeEpcData);
    }

    [Fact]
    public void UseOfflineMode_ShouldBeTrue()
    {
        Assert.True(Constants.UseOfflineMode);
    }
}
