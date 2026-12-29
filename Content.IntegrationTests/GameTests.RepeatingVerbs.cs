using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using OpenDreamClient;
using OpenDreamRuntime;
using OpenDreamRuntime.Objects;
using OpenDreamShared.Dream;
using Robust.Client;

namespace Content.IntegrationTests;

public sealed partial class GameTests {
    /// <summary>
    /// A held verb that its player can't run anymore doesn't stop the verb that another player holds.
    /// </summary>
    [Test]
    public async Task BlockedRepeatingVerbTest() {
        var secondClient = StartClient();
        await secondClient.Connect(_server);
        await RunTicksSync(secondClient, _server, 10);

        var players = _server.ResolveDependency<DreamManager>().Connections
            .Where(connection => connection.Session != null).Select(connection => connection.Client).ToArray();
        var countRuns = players[0].GetProc("count_runs");

        try {
            foreach (var client in new[] { _client, secondClient }) {
                await client.WaitPost(() =>
                    client.System<ClientVerbSystem>().StartRepeatingVerb(ClientObjectReference.Client, countRuns.VerbId.Value));
                await RunTicksSync(client, _server, 10);
            }

            // The server goes through the players in no particular order, so block each of them in turn
            foreach (var (blocked, other) in new[] { (players[0], players[1]), (players[1], players[0]) }) {
                await _server.WaitPost(() => {
                    blocked.ClientVerbs.Remove(new DreamValue(countRuns));
                    blocked.SetVariable("runs", new DreamValue(0));
                    other.SetVariable("runs", new DreamValue(0));
                });
                await _server.WaitRunTicks(5);
                await _server.WaitPost(() => blocked.ClientVerbs.Add(new DreamValue(countRuns)));

                Assert.That(blocked.GetVariable("runs").MustGetValueAsInteger(), Is.Zero, "The blocked player's verb still ran");
                Assert.That(other.GetVariable("runs").MustGetValueAsInteger(), Is.Positive, "The other player's verb stopped");
            }
        } finally {
            await _client.WaitPost(() =>
                _client.System<ClientVerbSystem>().StopRepeatingVerb(ClientObjectReference.Client, countRuns.VerbId.Value));
            await secondClient.WaitPost(() => secondClient.ResolveDependency<IBaseClient>().DisconnectFromServer("Test ended"));
            await RunTicksSync(secondClient, _server, 10);
            await RunTicksSync(_client, _server, 10);
        }
    }
}
