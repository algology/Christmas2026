using NorthPole.Core.Rooms;
using NorthPole.Core.Tests.Support;

namespace NorthPole.Core.Tests.Rooms;

public class PaxmodRoomTests
{
    [Fact]
    public void Paxmod_OffByDefault_AndToggleRequiresAvailability()
    {
        var h = new Harness().WithPlayers("Ann");
        Assert.False(h.Room.Paxmod);
        Assert.False(h.Room.PaxmodAvailable);

        Assert.Null(h.Room.Configure(h.Players[0].Id, null, null, paxmod: true));
        Assert.False(h.Room.Paxmod); // ignored when unavailable

        h.Room.PaxmodAvailable = true;
        Assert.Null(h.Room.Configure(h.Players[0].Id, null, null, paxmod: true));
        Assert.True(h.Room.Paxmod);

        var view = System.Text.Json.JsonSerializer.SerializeToElement(
            h.Room.PlayerView(h.Players[0].Id),
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.True(view.GetProperty("paxmod").GetProperty("available").GetBoolean());
        Assert.True(view.GetProperty("paxmod").GetProperty("on").GetBoolean());
    }

    [Fact]
    public void Paxmod_PersistsAcrossExportRestore()
    {
        var h = new Harness().WithPlayers("Ann");
        h.Room.PaxmodAvailable = true;
        Assert.Null(h.Room.Configure(h.Players[0].Id, null, null, paxmod: true));
        var state = h.Room.ExportState();
        Assert.True(state.Paxmod);

        var room = Room.Restore(state, NorthPole.Core.Games.GameCatalog.CreateDefault(), h.Clock, new EmptyContent());
        Assert.True(room.Paxmod);
    }

    [Fact]
    public void WouldReconnect_MatchesJoinToken()
    {
        var h = new Harness().WithPlayers("Ann");
        var token = h.Players[0].Token;
        Assert.True(h.Room.WouldReconnect(token));
        Assert.False(h.Room.WouldReconnect("not-a-real-token"));
        Assert.False(h.Room.WouldReconnect(null));
    }
}
