using LeoniRFID.Models;
using LeoniRFID.Models.Local;

namespace LeoniRFID.Tests.Models.Local;

public class LocalModelConversionTests
{
    // ── LocalMachine ──────────────────────────────────────────────────

    [Fact]
    public void LocalMachine_ToModel_ShouldMapAllProperties()
    {
        var local = new LocalMachine
        {
            Id = 1,
            TagReference = "E200001234560000",
            StandardEquipmentName = "Press A1",
            Plant = "LTN1",
            Area = "Zone A",
            SerialNumber = "SN-001",
            ImmobilisationNumber = "IMM-001",
            CaoNumber = "CAO-001",
            YearOfConstruction = 2020,
            EquipmentStatus = "Active",
            Notes = "Test note",
            LastUpdated = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        var model = local.ToModel();

        Assert.Equal(1, model.Id);
        Assert.Equal("E200001234560000", model.TagReference);
        Assert.Equal("Press A1", model.StandardEquipmentName);
        Assert.Equal("LTN1", model.Plant);
        Assert.Equal("Zone A", model.Area);
        Assert.Equal("SN-001", model.SerialNumber);
        Assert.Equal("IMM-001", model.ImmobilisationNumber);
        Assert.Equal("CAO-001", model.CaoNumber);
        Assert.Equal(2020, model.YearOfConstruction);
        Assert.Equal("Active", model.EquipmentStatus);
        Assert.Equal("Test note", model.Notes);
        Assert.Equal(new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc), model.LastUpdated);
    }

    [Fact]
    public void LocalMachine_FromModel_ShouldMapAllProperties()
    {
        var model = new Machine
        {
            Id = 5,
            TagReference = "E200009999990000",
            StandardEquipmentName = "Cutter B2",
            Plant = "MH",
            Area = "Zone B",
            SerialNumber = "SN-005",
            ImmobilisationNumber = "IMM-005",
            CaoNumber = null,
            YearOfConstruction = 2019,
            EquipmentStatus = "Defect",
            Notes = null,
            LastUpdated = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        var local = LocalMachine.FromModel(model);

        Assert.Equal(5, local.Id);
        Assert.Equal("E200009999990000", local.TagReference);
        Assert.Equal("Cutter B2", local.StandardEquipmentName);
        Assert.Equal("MH", local.Plant);
        Assert.Equal("Zone B", local.Area);
        Assert.Equal("SN-005", local.SerialNumber);
        Assert.Equal("IMM-005", local.ImmobilisationNumber);
        Assert.Null(local.CaoNumber);
        Assert.Equal(2019, local.YearOfConstruction);
        Assert.Equal("Defect", local.EquipmentStatus);
        Assert.Null(local.Notes);
    }

    [Fact]
    public void LocalMachine_RoundTrip_ShouldPreserveData()
    {
        var original = new Machine
        {
            Id = 10,
            TagReference = "ABC123",
            StandardEquipmentName = "Machine X",
            Plant = "LTN2",
            Area = "Zone C",
            SerialNumber = "SN-X",
            ImmobilisationNumber = "IMM-X",
            CaoNumber = "CAO-X",
            YearOfConstruction = 2022,
            EquipmentStatus = "Passive",
            Notes = "Some notes"
        };

        var roundTripped = LocalMachine.FromModel(original).ToModel();

        Assert.Equal(original.Id, roundTripped.Id);
        Assert.Equal(original.TagReference, roundTripped.TagReference);
        Assert.Equal(original.StandardEquipmentName, roundTripped.StandardEquipmentName);
        Assert.Equal(original.Plant, roundTripped.Plant);
        Assert.Equal(original.Area, roundTripped.Area);
        Assert.Equal(original.SerialNumber, roundTripped.SerialNumber);
        Assert.Equal(original.ImmobilisationNumber, roundTripped.ImmobilisationNumber);
        Assert.Equal(original.CaoNumber, roundTripped.CaoNumber);
        Assert.Equal(original.YearOfConstruction, roundTripped.YearOfConstruction);
        Assert.Equal(original.EquipmentStatus, roundTripped.EquipmentStatus);
        Assert.Equal(original.Notes, roundTripped.Notes);
    }

    // ── LocalProfile ──────────────────────────────────────────────────

    [Fact]
    public void LocalProfile_ToModel_ShouldMapAllProperties()
    {
        var local = new LocalProfile
        {
            Id = "user-001",
            Email = "admin@leoni.com",
            FullName = "Admin User",
            Role = "Admin",
            IsActive = true,
            MustChangePassword = false,
            Password = "secret",
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        var model = local.ToModel();

        Assert.Equal("user-001", model.Id);
        Assert.Equal("Admin User", model.FullName);
        Assert.Equal("Admin", model.Role);
        Assert.True(model.IsActive);
        Assert.False(model.MustChangePassword);
        Assert.Equal(new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc), model.CreatedAt);
    }

    [Fact]
    public void LocalProfile_ToModel_ShouldNotExposePassword()
    {
        var local = new LocalProfile
        {
            Id = "user-002",
            Password = "secret123",
            FullName = "Test User",
            Role = "Technician"
        };

        var model = local.ToModel();
        // Profile model doesn't have a Password property (it's only in LocalProfile)
        var properties = model.GetType().GetProperties();
        Assert.DoesNotContain(properties, p => p.Name == "Password");
    }

    // ── LocalScanEvent ────────────────────────────────────────────────

    [Fact]
    public void LocalScanEvent_ToModel_ShouldMapAllProperties()
    {
        var timestamp = new DateTime(2024, 6, 15, 10, 0, 0, DateTimeKind.Utc);
        var local = new LocalScanEvent
        {
            Id = 1,
            TagId = "TAG001",
            MachineId = 5,
            UserId = "user-001",
            EventType = "Install",
            Timestamp = timestamp,
            Notes = "Installed on line A",
            ScannerId = "MC3300R243465230219"
        };

        var model = local.ToModel();

        Assert.Equal(1, model.Id);
        Assert.Equal("TAG001", model.TagId);
        Assert.Equal(5, model.MachineId);
        Assert.Equal("user-001", model.UserId);
        Assert.Equal("Install", model.EventType);
        Assert.Equal(timestamp, model.Timestamp);
        Assert.Equal("Installed on line A", model.Notes);
        Assert.Equal("MC3300R243465230219", model.ScannerId);
    }

    [Fact]
    public void LocalScanEvent_FromModel_ShouldMapAllProperties()
    {
        var model = new ScanEvent
        {
            Id = 3,
            TagId = "TAG003",
            MachineId = 7,
            UserId = "user-003",
            EventType = "Remove",
            Timestamp = DateTime.UtcNow,
            Notes = null,
            ScannerId = null
        };

        var local = LocalScanEvent.FromModel(model);

        Assert.Equal(3, local.Id);
        Assert.Equal("TAG003", local.TagId);
        Assert.Equal(7, local.MachineId);
        Assert.Equal("user-003", local.UserId);
        Assert.Equal("Remove", local.EventType);
        Assert.Equal(model.Timestamp, local.Timestamp);
        Assert.Null(local.Notes);
        Assert.Null(local.ScannerId);
    }

    [Fact]
    public void LocalScanEvent_RoundTrip_ShouldPreserveData()
    {
        var original = new ScanEvent
        {
            Id = 42,
            TagId = "E200ABCDEF",
            MachineId = 99,
            UserId = "tech-001",
            EventType = "Maintenance",
            Timestamp = new DateTime(2024, 3, 1, 8, 0, 0, DateTimeKind.Utc),
            Notes = "Scheduled maintenance",
            ScannerId = "SCANNER-001"
        };

        var roundTripped = LocalScanEvent.FromModel(original).ToModel();

        Assert.Equal(original.Id, roundTripped.Id);
        Assert.Equal(original.TagId, roundTripped.TagId);
        Assert.Equal(original.MachineId, roundTripped.MachineId);
        Assert.Equal(original.UserId, roundTripped.UserId);
        Assert.Equal(original.EventType, roundTripped.EventType);
        Assert.Equal(original.Timestamp, roundTripped.Timestamp);
        Assert.Equal(original.Notes, roundTripped.Notes);
        Assert.Equal(original.ScannerId, roundTripped.ScannerId);
    }

    // ── LocalMaintenanceSession ───────────────────────────────────────

    [Fact]
    public void LocalMaintenanceSession_ToModel_ShouldMapAllProperties()
    {
        var startTime = new DateTime(2024, 6, 15, 8, 0, 0, DateTimeKind.Utc);
        var endTime = new DateTime(2024, 6, 15, 10, 30, 0, DateTimeKind.Utc);
        var local = new LocalMaintenanceSession
        {
            Id = 1,
            MachineId = 5,
            TechnicianId = "maint-001",
            StartedAt = startTime,
            EndedAt = endTime,
            DurationMinutes = 150.0,
            Notes = "Replaced motor"
        };

        var model = local.ToModel();

        Assert.Equal(1, model.Id);
        Assert.Equal(5, model.MachineId);
        Assert.Equal("maint-001", model.TechnicianId);
        Assert.Equal(startTime, model.StartedAt);
        Assert.Equal(endTime, model.EndedAt);
        Assert.Equal(150.0, model.DurationMinutes);
        Assert.Equal("Replaced motor", model.Notes);
    }

    [Fact]
    public void LocalMaintenanceSession_FromModel_ShouldMapAllProperties()
    {
        var model = new MaintenanceSession
        {
            Id = 2,
            MachineId = 8,
            TechnicianId = null,
            StartedAt = DateTime.UtcNow,
            EndedAt = null,
            DurationMinutes = null,
            Notes = null
        };

        var local = LocalMaintenanceSession.FromModel(model);

        Assert.Equal(2, local.Id);
        Assert.Equal(8, local.MachineId);
        Assert.Null(local.TechnicianId);
        Assert.Equal(model.StartedAt, local.StartedAt);
        Assert.Null(local.EndedAt);
        Assert.Null(local.DurationMinutes);
        Assert.Null(local.Notes);
    }

    [Fact]
    public void LocalMaintenanceSession_RoundTrip_ShouldPreserveData()
    {
        var original = new MaintenanceSession
        {
            Id = 7,
            MachineId = 12,
            TechnicianId = "tech-007",
            StartedAt = new DateTime(2024, 5, 1, 6, 0, 0, DateTimeKind.Utc),
            EndedAt = new DateTime(2024, 5, 1, 8, 45, 0, DateTimeKind.Utc),
            DurationMinutes = 165.0,
            Notes = "Full overhaul"
        };

        var roundTripped = LocalMaintenanceSession.FromModel(original).ToModel();

        Assert.Equal(original.Id, roundTripped.Id);
        Assert.Equal(original.MachineId, roundTripped.MachineId);
        Assert.Equal(original.TechnicianId, roundTripped.TechnicianId);
        Assert.Equal(original.StartedAt, roundTripped.StartedAt);
        Assert.Equal(original.EndedAt, roundTripped.EndedAt);
        Assert.Equal(original.DurationMinutes, roundTripped.DurationMinutes);
        Assert.Equal(original.Notes, roundTripped.Notes);
    }

    // ── LocalDepartment ───────────────────────────────────────────────

    [Fact]
    public void LocalDepartment_ToModel_ShouldMapAllProperties()
    {
        var local = new LocalDepartment
        {
            Id = 1,
            Code = "LTN1",
            Name = "LEONI TN 1",
            Description = "Main production floor"
        };

        var model = local.ToModel();

        Assert.Equal(1, model.Id);
        Assert.Equal("LTN1", model.Code);
        Assert.Equal("LEONI TN 1", model.Name);
        Assert.Equal("Main production floor", model.Description);
    }

    [Fact]
    public void LocalDepartment_FromModel_ShouldMapAllProperties()
    {
        var model = new Department
        {
            Id = 3,
            Code = "MH",
            Name = "Mateur Haut",
            Description = null
        };

        var local = LocalDepartment.FromModel(model);

        Assert.Equal(3, local.Id);
        Assert.Equal("MH", local.Code);
        Assert.Equal("Mateur Haut", local.Name);
        Assert.Null(local.Description);
    }

    [Fact]
    public void LocalDepartment_RoundTrip_ShouldPreserveData()
    {
        var original = new Department
        {
            Id = 5,
            Code = "SB",
            Name = "Sousse Bab",
            Description = "Secondary site"
        };

        var roundTripped = LocalDepartment.FromModel(original).ToModel();

        Assert.Equal(original.Id, roundTripped.Id);
        Assert.Equal(original.Code, roundTripped.Code);
        Assert.Equal(original.Name, roundTripped.Name);
        Assert.Equal(original.Description, roundTripped.Description);
    }
}
