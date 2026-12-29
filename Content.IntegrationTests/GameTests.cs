using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using OpenDreamClient;
using OpenDreamRuntime;
using OpenDreamRuntime.Objects;

namespace Content.IntegrationTests;

/// <summary>
/// These share one server, as a process can't start a second.
/// </summary>
[TestFixture, Parallelizable(ParallelScope.Self)]
public sealed class GameTests : ContentIntegrationTest {
    private ClientIntegrationInstance _client;
    private ServerIntegrationInstance _server;

    [OneTimeSetUp]
    public async Task Connect() {
        (_client, _server) = await StartConnectedServerClientPair();
    }

    /// <summary>
    /// Tests to make sure the IntegrationTest project does not runtime.
    /// </summary>
    [Test]
    public async Task NoRuntimesTest() {
        await RunTicksSync(_client, _server, 1000);
        Assert.That(_server.IsAlive);
        var manager = _server.ResolveDependency<DreamManager>();
        if(manager.LastDMException is not null) {
            Assert.Fail($"Runtime occurred on server boot: {manager.LastDMException}");
        }
    }

    /// <summary>
    /// A held verb that its player can't run anymore doesn't stop the verb that another player holds.
    /// </summary>
    [Test]
    public async Task BlockedRepeatingVerbTest() {
        var secondClient = StartClient();
        await secondClient.Connect(_server);
        await RunTicksSync(secondClient, _server, 10);

        foreach (var client in new[] { _client, secondClient }) {
            await client.WaitPost(() => {
                var verbSystem = client.System<ClientVerbSystem>();
                var verb = verbSystem.FindVerbWithCommandName("count_runs").Value;
                verbSystem.StartRepeatingVerb(verb.Src, verb.Id);
            });
            await RunTicksSync(client, _server, 10);
        }

        var players = _server.ResolveDependency<DreamManager>().Connections.Select(connection => connection.Client).ToArray();
        var countRuns = new DreamValue(players[0].GetProc("count_runs"));

        // The server goes through the players in no particular order, so block each of them in turn
        foreach (var (blocked, other) in new[] { (players[0], players[1]), (players[1], players[0]) }) {
            await _server.WaitPost(() => {
                blocked.ClientVerbs.Remove(countRuns);
                blocked.SetVariable("runs", new DreamValue(0));
                other.SetVariable("runs", new DreamValue(0));
            });
            await _server.WaitRunTicks(5);
            await _server.WaitAssertion(() => {
                Assert.That(blocked.GetVariable("runs").MustGetValueAsInteger(), Is.Zero, "The blocked player's verb still ran");
                Assert.That(other.GetVariable("runs").MustGetValueAsInteger(), Is.Positive, "The other player's verb stopped");
                blocked.ClientVerbs.Add(countRuns);
            });
        }
    }
}
