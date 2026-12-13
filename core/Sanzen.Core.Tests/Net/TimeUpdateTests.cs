using System.Text;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

// SNZ-23: l'ora dell'ospite ai client.
public sealed class TimeUpdateTests
{
    [Fact]
    public void TheHostsTime_GoesAndComesBack()
    {
        var update = new TimeUpdate(3, 840, 0.25, 3720, true);

        Assert.Equal(update, TimeUpdate.FromBytes(update.ToBytes()));
        Assert.Equal(TimeUpdate.TypeId, update.ToBytes()[0]);
    }

    [Theory]
    [InlineData("""{"day":1,"minuteOfDay":0,"partOfMinute":0,"totalGameMinutes":0,"isPassing":true}""", true)]
    [InlineData("""{"day":0,"minuteOfDay":0,"partOfMinute":0,"totalGameMinutes":0,"isPassing":true}""", false)]
    [InlineData("""{"day":1000001,"minuteOfDay":0,"partOfMinute":0,"totalGameMinutes":0,"isPassing":true}""", false)]
    [InlineData("""{"day":1,"minuteOfDay":-1,"partOfMinute":0,"totalGameMinutes":0,"isPassing":true}""", false)]
    [InlineData("""{"day":1,"minuteOfDay":1440,"partOfMinute":0,"totalGameMinutes":0,"isPassing":true}""", false)]
    [InlineData("""{"day":1,"minuteOfDay":0,"partOfMinute":-0.1,"totalGameMinutes":0,"isPassing":true}""", false)]
    [InlineData("""{"day":1,"minuteOfDay":0,"partOfMinute":1,"totalGameMinutes":0,"isPassing":true}""", false)]
    [InlineData("""{"day":1,"minuteOfDay":0,"partOfMinute":1e999,"totalGameMinutes":0,"isPassing":true}""", false)]
    [InlineData("""{"day":1,"minuteOfDay":0,"partOfMinute":0,"totalGameMinutes":-1,"isPassing":true}""", false)]
    [InlineData("""{"day":1,"minuteOfDay":0,"partOfMinute":0,"totalGameMinutes":9223372036854775807,"isPassing":true}""", false)]
    [InlineData("""{"day":1,"minuteOfDay":0,"partOfMinute":0,"totalGameMinutes":0}""", false)]
    [InlineData("non è JSON", false)]
    public void ATimeThatDoesNotExist_IsDiscarded(string json, bool isRead) =>
        Assert.Equal(isRead, TimeUpdate.FromBytes([TimeUpdate.TypeId, .. Encoding.UTF8.GetBytes(json)]) is not null);

    [Fact]
    public void AnotherMessageOrNothing_IsDiscarded()
    {
        Assert.Null(TimeUpdate.FromBytes(null));
        Assert.Null(TimeUpdate.FromBytes([]));
        Assert.Null(TimeUpdate.FromBytes([TimeUpdate.TypeId]));
        Assert.Null(TimeUpdate.FromBytes(new ProgressUpdate(Guid.NewGuid(), 1, 0).ToBytes()));
    }
}
