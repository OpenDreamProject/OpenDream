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

public sealed partial class GameTests {
    /// <summary>
    /// When a client goes net.force_ack_threshold ticks without acking a state, the server sends it one reliably and counts
    /// that as acked. Turfs that changed before then should be left out of later states.
    /// </summary>
    [Test]
    public async Task ForcedAckStopsResendingTurfs() {
        await RunTicksSync(_client, _server, 10);

        var stateManager = _client.ResolveDependency<IClientGameStateManager>();
        var serverTiming = _server.ResolveDependency<IGameTiming>();
        var mapManager = _server.ResolveDependency<IDreamMapManager>();
        var threshold = _server.ResolveDependency<IConfigurationManager>().GetCVar(CVars.NetForceAckThreshold);

        // The entity that holds every turf of the z-level
        var turfs = _server.ResolveDependency<IEntityManager>().GetNetEntity(mapManager.GetZLevelEntity(1));
        Assert.That(mapManager.TryGetTurfAt((3, 3), 1, out var turf));
        var oldIconState = turf.GetVariable("icon_state");

        var lastState = GameTick.Zero;
        var lastStateWithTurfs = GameTick.Zero;
        void OnStateApplied(GameStateAppliedArgs args) {
            lastState = args.AppliedState.ToSequence;
            if (args.AppliedState.EntityStates.Value.Any(state => state.NetEntity == turfs))
                lastStateWithTurfs = lastState;
        }

        await _client.WaitPost(() => stateManager.GameStateApplied += OnStateApplied);
        try {
            var changeTick = serverTiming.CurTick;
            await _server.WaitPost(() => turf.SetVariable("icon_state", new DreamValue("changed")));

            // The client acks nothing while only the server runs. One tick past the threshold sends the reliable state, and
            // one more sends the state after it.
            await _server.WaitRunTicks(threshold + 2);
            var finalTick = serverTiming.CurTick - 1;
            await WaitUntil(_client, () => lastState >= finalTick);

            Assert.That(lastStateWithTurfs, Is.GreaterThanOrEqualTo(changeTick), "The changed turf was never sent");
            Assert.That(lastStateWithTurfs, Is.LessThan(finalTick), "The turfs were sent again after the reliable state");
        } finally {
            await _client.WaitPost(() => stateManager.GameStateApplied -= OnStateApplied);
            await _server.WaitPost(() => turf.SetVariable("icon_state", oldIconState));
            await RunTicksSync(_client, _server, 10);
        }
    }
}
