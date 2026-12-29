using System.Threading.Tasks;
using NUnit.Framework;
using OpenDreamRuntime;

namespace Content.IntegrationTests;
[TestFixture]
[Parallelizable(ParallelScope.Self)] // The tests share one server, as a process can't start a second
public sealed partial class GameTests : ContentIntegrationTest {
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
}
