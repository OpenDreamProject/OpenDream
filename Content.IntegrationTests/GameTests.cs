using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using OpenDreamRuntime;
using OpenDreamRuntime.Map;
using OpenDreamRuntime.Objects;
using Robust.Client.GameStates;
using Robust.Shared;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Timing;

namespace Content.IntegrationTests;

[TestFixture]
[Parallelizable(ParallelScope.Self)] // The tests share one server, as a process can't start a second
public sealed class GameTests : ContentIntegrationTest {
    private ClientIntegrationInstance _client = default!;
    private ServerIntegrationInstance _server = default!;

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
    /// When a client goes net.force_ack_threshold ticks without acking a state, the server sends it one reliably and counts
    /// that as acked. Turfs that changed before then should be left out of later states.
    /// </summary>
    [Test]
    public async Task ForcedAckStopsResendingTurfs() {
        await RunTicksSync(_client, _server, 10);

        var stateManager = _client.ResolveDependency<IClientGameStateManager>();
        var serverTiming = _server.ResolveDependency<IGameTiming>();
        var threshold = _server.ResolveDependency<IConfigurationManager>().GetCVar(CVars.NetForceAckThreshold);

        var changeTick = GameTick.Zero;
        var turfs = NetEntity.Invalid; // The entity that holds every turf of the z-level
        await _server.WaitAssertion(() => {
            var mapManager = _server.ResolveDependency<IDreamMapManager>();

            Assert.That(mapManager.TryGetTurfAt((3, 3), 1, out var turf));
            turf!.SetVariable("icon_state", new DreamValue("changed"));

            changeTick = serverTiming.CurTick;
            turfs = _server.ResolveDependency<IEntityManager>().GetNetEntity(mapManager.GetZLevelEntity(1));
        });

        var lastState = GameTick.Zero;
        var lastStateWithTurfs = GameTick.Zero;
        void OnStateApplied(GameStateAppliedArgs args) {
            lastState = args.AppliedState.ToSequence;
            if (args.AppliedState.EntityStates.Value.Any(state => state.NetEntity == turfs))
                lastStateWithTurfs = lastState;
        }

        await _client.WaitPost(() => stateManager.GameStateApplied += OnStateApplied);

        // The client acks nothing while only the server runs. One tick past the threshold sends the reliable state, and one
        // more sends the state after it.
        await _server.WaitRunTicks(threshold + 2);
        var finalTick = serverTiming.CurTick - 1;

        await WaitUntil(_client, () => lastState >= finalTick);
        await _client.WaitPost(() => stateManager.GameStateApplied -= OnStateApplied);

        Assert.That(lastStateWithTurfs, Is.GreaterThanOrEqualTo(changeTick), "The changed turf was never sent");
        Assert.That(lastStateWithTurfs, Is.LessThan(finalTick), "The turfs were sent again after the reliable state");
    }
}
