using ClosedXML.Excel;
using LeoniRFID.Models;
using LeoniRFID.Services;

namespace LeoniRFID.Tests.Services;

public class ExcelServiceTests
{
    private readonly ExcelService _service = new();

    // ── Import Tests ──────────────────────────────────────────────────

    [Fact]
    public void ImportMachines_ShouldParseValidExcel()
    {
        using var stream = CreateTestExcelStream(new[]
        {
            ("TAG001", "Machine A", "LTN1", "Installed", "2023-01-15"),
            ("TAG002", "Machine B", "LTN2", "Removed", "2022-06-20"),
        });

        var machines = _service.ImportMachines(stream);

        Assert.Equal(2, machines.Count);
        Assert.Equal("TAG001", machines[0].TagReference);
        Assert.Equal("Machine A", machines[0].StandardEquipmentName);
        Assert.Equal("LTN1", machines[0].Plant);
        Assert.Equal("Installed", machines[0].EquipmentStatus);
        Assert.Equal(2023, machines[0].YearOfConstruction);
    }

    [Fact]
    public void ImportMachines_ShouldNormalizeStatus_French()
    {
        using var stream = CreateTestExcelStream(new[]
        {
            ("TAG001", "Machine A", "LTN1", "installé", "2023-01-01"),
            ("TAG002", "Machine B", "LTN2", "retiré", "2023-01-01"),
            ("TAG003", "Machine C", "LTN3", "maintenance", "2023-01-01"),
        });

        var machines = _service.ImportMachines(stream);

        Assert.Equal("Installed", machines[0].EquipmentStatus);
        Assert.Equal("Removed", machines[1].EquipmentStatus);
        Assert.Equal("Maintenance", machines[2].EquipmentStatus);
    }

    [Fact]
    public void ImportMachines_ShouldNormalizeDepartment()
    {
        using var stream = CreateTestExcelStream(new[]
        {
            ("TAG001", "Machine A", "LTN1", "Installed", "2023-01-01"),
            ("TAG002", "Machine B", "LTN2", "Installed", "2023-01-01"),
            ("TAG003", "Machine C", "UNKNOWN", "Installed", "2023-01-01"),
        });

        var machines = _service.ImportMachines(stream);

        Assert.Equal("LTN1", machines[0].Plant);
        Assert.Equal("LTN2", machines[1].Plant);
        Assert.Equal("LTN1", machines[2].Plant); // Unknown defaults to LTN1
    }

    [Fact]
    public void ImportMachines_ShouldSkipRowsWithEmptyTagId()
    {
        using var stream = CreateTestExcelStream(new[]
        {
            ("", "Machine A", "LTN1", "Installed", "2023-01-01"),
            ("TAG002", "Machine B", "LTN2", "Installed", "2023-01-01"),
        });

        var machines = _service.ImportMachines(stream);

        Assert.Single(machines);
        Assert.Equal("TAG002", machines[0].TagReference);
    }

    [Fact]
    public void ImportMachines_ShouldSkipRowsWithEmptyName()
    {
        using var stream = CreateTestExcelStream(new[]
        {
            ("TAG001", "", "LTN1", "Installed", "2023-01-01"),
            ("TAG002", "Machine B", "LTN2", "Installed", "2023-01-01"),
        });

        var machines = _service.ImportMachines(stream);

        Assert.Single(machines);
        Assert.Equal("TAG002", machines[0].TagReference);
    }

    [Fact]
    public void ImportMachines_ShouldHandleInvalidDate()
    {
        using var stream = CreateTestExcelStream(new[]
        {
            ("TAG001", "Machine A", "LTN1", "Installed", "invalid-date"),
        });

        var machines = _service.ImportMachines(stream);

        Assert.Single(machines);
        Assert.Equal(DateTime.Now.Year, machines[0].YearOfConstruction);
    }

    [Fact]
    public void ImportMachines_ShouldReturnEmptyListForEmptySheet()
    {
        using var workbook = new XLWorkbook();
        workbook.Worksheets.Add("Sheet1");
        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var machines = _service.ImportMachines(stream);

        Assert.Empty(machines);
    }

    [Fact]
    public void ImportMachines_ShouldDefaultUnknownStatusToInstalled()
    {
        using var stream = CreateTestExcelStream(new[]
        {
            ("TAG001", "Machine A", "LTN1", "SomeRandomStatus", "2023-01-01"),
        });

        var machines = _service.ImportMachines(stream);

        Assert.Equal("Installed", machines[0].EquipmentStatus);
    }

    // ── Export Tests ──────────────────────────────────────────────────

    [Fact]
    public void ExportReport_ShouldCreateTwoSheets()
    {
        var machines = new List<Machine>
        {
            new() { TagReference = "TAG001", StandardEquipmentName = "Machine A", Plant = "LTN1", EquipmentStatus = "Active", YearOfConstruction = 2020, SerialNumber = "SN-001" }
        };
        var events = new List<ScanEvent>
        {
            new() { TagId = "TAG001", EventType = "Scan", Timestamp = DateTime.UtcNow }
        };

        using var result = _service.ExportReport(machines, events);
        using var workbook = new XLWorkbook(result);

        Assert.Equal(2, workbook.Worksheets.Count);
        Assert.Equal("Machines", workbook.Worksheets.Worksheet(1).Name);
        Assert.Equal("\u00c9v\u00e9nements RFID", workbook.Worksheets.Worksheet(2).Name);
    }

    [Fact]
    public void ExportReport_ShouldContainMachineData()
    {
        var machines = new List<Machine>
        {
            new() { TagReference = "TAG001", StandardEquipmentName = "Press A", Plant = "LTN1", EquipmentStatus = "Active", YearOfConstruction = 2020, SerialNumber = "SN-001" },
            new() { TagReference = "TAG002", StandardEquipmentName = "Cutter B", Plant = "MH", EquipmentStatus = "Defect", YearOfConstruction = 2019, SerialNumber = "SN-002" }
        };

        using var result = _service.ExportReport(machines, new List<ScanEvent>());
        using var workbook = new XLWorkbook(result);
        var ws = workbook.Worksheets.Worksheet(1);

        // Check headers
        Assert.Equal("Tag Reference", ws.Cell(1, 1).GetString());
        Assert.Equal("Equipment Name", ws.Cell(1, 2).GetString());

        // Check data
        Assert.Equal("TAG001", ws.Cell(2, 1).GetString());
        Assert.Equal("Press A", ws.Cell(2, 2).GetString());
        Assert.Equal("TAG002", ws.Cell(3, 1).GetString());
        Assert.Equal("Cutter B", ws.Cell(3, 2).GetString());
    }

    [Fact]
    public void ExportReport_ShouldContainEventData()
    {
        var events = new List<ScanEvent>
        {
            new() { TagId = "TAG001", EventType = "Scan", Timestamp = new DateTime(2024, 6, 15, 10, 0, 0, DateTimeKind.Utc), UserId = "user-001" },
            new() { TagId = "TAG002", EventType = "Install", Timestamp = new DateTime(2024, 6, 16, 11, 0, 0, DateTimeKind.Utc), Notes = "Test note" }
        };

        using var result = _service.ExportReport(new List<Machine>(), events);
        using var workbook = new XLWorkbook(result);
        var ws = workbook.Worksheets.Worksheet(2);

        // Check headers
        Assert.Equal("Horodatage", ws.Cell(1, 1).GetString());
        Assert.Equal("Tag ID", ws.Cell(1, 2).GetString());

        // Check data row count (2 events + 1 header)
        Assert.Equal("TAG001", ws.Cell(2, 2).GetString());
        Assert.Equal("TAG002", ws.Cell(3, 2).GetString());
    }

    [Fact]
    public void ExportReport_ShouldHandleEmptyData()
    {
        using var result = _service.ExportReport(new List<Machine>(), new List<ScanEvent>());
        using var workbook = new XLWorkbook(result);

        Assert.Equal(2, workbook.Worksheets.Count);
    }

    // ── GenerateTestExcel Tests ───────────────────────────────────────

    [Fact]
    public void GenerateTestExcel_ShouldCreate26Rows()
    {
        using var result = _service.GenerateTestExcel();
        using var workbook = new XLWorkbook(result);
        var ws = workbook.Worksheets.Worksheet(1);

        // 26 data rows + 1 header
        var usedRows = ws.RangeUsed()?.RowsUsed().Count() ?? 0;
        Assert.Equal(27, usedRows);
    }

    [Fact]
    public void GenerateTestExcel_ShouldHaveCorrectHeaders()
    {
        using var result = _service.GenerateTestExcel();
        using var workbook = new XLWorkbook(result);
        var ws = workbook.Worksheets.Worksheet(1);

        Assert.Equal("TagReference", ws.Cell(1, 1).GetString());
        Assert.Equal("EquipmentName", ws.Cell(1, 2).GetString());
        Assert.Equal("Plant", ws.Cell(1, 3).GetString());
        Assert.Equal("Status", ws.Cell(1, 4).GetString());
        Assert.Equal("Year", ws.Cell(1, 5).GetString());
    }

    [Fact]
    public void GenerateTestExcel_ShouldHaveValidPlantValues()
    {
        using var result = _service.GenerateTestExcel();
        using var workbook = new XLWorkbook(result);
        var ws = workbook.Worksheets.Worksheet(1);

        var validPlants = new HashSet<string> { "LTN1", "LTN2", "LTN3" };
        var rows = ws.RangeUsed()!.RowsUsed().Skip(1);
        foreach (var row in rows)
        {
            var plant = row.Cell(3).GetString();
            Assert.Contains(plant, validPlants);
        }
    }

    // ── Helper ────────────────────────────────────────────────────────

    private static MemoryStream CreateTestExcelStream(
        (string TagId, string Name, string Dept, string Status, string Date)[] data)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Machines");

        // Headers
        ws.Cell(1, 1).Value = "TagReference";
        ws.Cell(1, 2).Value = "EquipmentName";
        ws.Cell(1, 3).Value = "Plant";
        ws.Cell(1, 4).Value = "Status";
        ws.Cell(1, 5).Value = "Date";

        for (int i = 0; i < data.Length; i++)
        {
            ws.Cell(i + 2, 1).Value = data[i].TagId;
            ws.Cell(i + 2, 2).Value = data[i].Name;
            ws.Cell(i + 2, 3).Value = data[i].Dept;
            ws.Cell(i + 2, 4).Value = data[i].Status;
            ws.Cell(i + 2, 5).Value = data[i].Date;
        }

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }
}
