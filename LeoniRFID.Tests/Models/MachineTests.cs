using LeoniRFID.Models;

namespace LeoniRFID.Tests.Models;

public class MachineTests
{
    [Fact]
    public void Age_ShouldCalculateFromYearOfConstruction()
    {
        var machine = new Machine { YearOfConstruction = 2020 };
        var expectedAge = DateTime.Now.Year - 2020;
        Assert.Equal(expectedAge, machine.Age);
    }

    [Fact]
    public void Age_ShouldBeZeroForCurrentYear()
    {
        var machine = new Machine { YearOfConstruction = DateTime.Now.Year };
        Assert.Equal(0, machine.Age);
    }

    [Theory]
    [InlineData("Active", "\u2705 Active")]
    [InlineData("Passive", "\u23f8\ufe0f Passive")]
    [InlineData("Defect", "\ud83d\udd34 Defect")]
    [InlineData("Scrapped", "\u274c Scrapped")]
    [InlineData("TransferDone", "\ud83d\udd04 Transfer Done")]
    [InlineData("TransferOngoing", "\ud83d\udd03 Transfer Ongoing")]
    [InlineData("TransferAvailable", "\ud83d\udce6 Transfer Available")]
    [InlineData("Unknown", "Unknown")]
    public void StatusDisplay_ShouldReturnCorrectIcon(string status, string expected)
    {
        var machine = new Machine { EquipmentStatus = status };
        Assert.Equal(expected, machine.StatusDisplay);
    }

    [Fact]
    public void YearDisplay_ShouldShowYearAndAge()
    {
        var machine = new Machine { YearOfConstruction = 2020 };
        var age = DateTime.Now.Year - 2020;
        Assert.Equal($"2020 ({age} ans)", machine.YearDisplay);
    }

    [Fact]
    public void YearDisplay_ShouldReturnDashForZeroYear()
    {
        var machine = new Machine { YearOfConstruction = 0 };
        Assert.Equal("\u2014", machine.YearDisplay);
    }

    [Fact]
    public void Name_ShouldReturnStandardEquipmentName()
    {
        var machine = new Machine { StandardEquipmentName = "Test Machine" };
        Assert.Equal("Test Machine", machine.Name);
    }

    [Fact]
    public void Status_ShouldGetAndSetEquipmentStatus()
    {
        var machine = new Machine { EquipmentStatus = "Active" };
        Assert.Equal("Active", machine.Status);

        machine.Status = "Defect";
        Assert.Equal("Defect", machine.EquipmentStatus);
    }

    [Fact]
    public void Department_ShouldReturnPlant()
    {
        var machine = new Machine { Plant = "LTN1" };
        Assert.Equal("LTN1", machine.Department);
    }

    [Fact]
    public void TagId_ShouldReturnTagReference()
    {
        var machine = new Machine { TagReference = "E200001234560000" };
        Assert.Equal("E200001234560000", machine.TagId);
    }

    [Fact]
    public void LastUpdatedDisplay_ShouldFormatDate()
    {
        var machine = new Machine { LastUpdated = new DateTime(2024, 6, 15, 10, 30, 0, DateTimeKind.Utc) };
        var result = machine.LastUpdatedDisplay;
        Assert.NotEqual("\u2014", result);
        Assert.Contains("/", result);
    }

    [Fact]
    public void LastUpdatedDisplay_ShouldReturnDashForDefault()
    {
        var machine = new Machine { LastUpdated = default };
        Assert.Equal("\u2014", machine.LastUpdatedDisplay);
    }

    [Fact]
    public void DefaultValues_ShouldBeCorrect()
    {
        var machine = new Machine();
        Assert.Equal(string.Empty, machine.TagReference);
        Assert.Equal(string.Empty, machine.StandardEquipmentName);
        Assert.Equal(string.Empty, machine.Plant);
        Assert.Equal(string.Empty, machine.Area);
        Assert.Equal(string.Empty, machine.SerialNumber);
        Assert.Equal(string.Empty, machine.ImmobilisationNumber);
        Assert.Null(machine.CaoNumber);
        Assert.Equal("Active", machine.EquipmentStatus);
        Assert.Null(machine.Notes);
    }
}
