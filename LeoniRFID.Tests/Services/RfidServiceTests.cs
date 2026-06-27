using LeoniRFID.Services;

namespace LeoniRFID.Tests.Services;

public class RfidServiceTests
{
    [Fact]
    public void StartListening_ShouldSetIsListeningToTrue()
    {
        var service = new RfidService();
        service.StartListening();
        Assert.True(service.IsListening);
    }

    [Fact]
    public void StopListening_ShouldSetIsListeningToFalse()
    {
        var service = new RfidService();
        service.StartListening();
        service.StopListening();
        Assert.False(service.IsListening);
    }

    [Fact]
    public void SimulateScan_ShouldRaiseTagScannedEvent()
    {
        var service = new RfidService();
        string? receivedTag = null;
        service.TagScanned += (sender, tag) => receivedTag = tag;

        service.SimulateScan("E200001234560000");

        Assert.Equal("E200001234560000", receivedTag);
    }

    [Fact]
    public void SimulateScan_ShouldTrimAndUppercaseEpc()
    {
        var service = new RfidService();
        string? receivedTag = null;
        service.TagScanned += (sender, tag) => receivedTag = tag;

        service.SimulateScan("  e200001234560000  ");

        Assert.Equal("E200001234560000", receivedTag);
    }

    [Fact]
    public void SimulateScan_ShouldNotFireEventForEmptyString()
    {
        var service = new RfidService();
        bool eventFired = false;
        service.TagScanned += (sender, tag) => eventFired = true;

        service.SimulateScan("");

        Assert.False(eventFired);
    }

    [Fact]
    public void SimulateScan_ShouldNotFireEventForWhitespace()
    {
        var service = new RfidService();
        bool eventFired = false;
        service.TagScanned += (sender, tag) => eventFired = true;

        service.SimulateScan("   ");

        Assert.False(eventFired);
    }

    [Fact]
    public void SimulateScan_ShouldFireMultipleEvents()
    {
        var service = new RfidService();
        var tags = new List<string>();
        service.TagScanned += (sender, tag) => tags.Add(tag);

        service.SimulateScan("TAG001");
        service.SimulateScan("TAG002");
        service.SimulateScan("TAG003");

        Assert.Equal(3, tags.Count);
        Assert.Equal("TAG001", tags[0]);
        Assert.Equal("TAG002", tags[1]);
        Assert.Equal("TAG003", tags[2]);
    }

    [Fact]
    public void IsListening_ShouldBeFalseByDefault()
    {
        var service = new RfidService();
        Assert.False(service.IsListening);
    }

    [Fact]
    public void TagScanned_ShouldSendServiceAsSender()
    {
        var service = new RfidService();
        object? receivedSender = null;
        service.TagScanned += (sender, tag) => receivedSender = sender;

        service.SimulateScan("TEST123");

        Assert.Same(service, receivedSender);
    }

    [Fact]
    public void SimulateScan_WithNoSubscribers_ShouldNotThrow()
    {
        var service = new RfidService();
        var exception = Record.Exception(() => service.SimulateScan("TEST"));
        Assert.Null(exception);
    }
}
