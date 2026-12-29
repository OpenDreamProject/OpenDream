using OpenDreamClient.Interface;
using Robust.Client.Input;
using Robust.Shared.Player;

namespace OpenDreamClient;

internal sealed partial class DreamClientSystem : EntitySystem {
    [Dependency] private IDreamInterfaceManager _interfaceManager = default!;
    [Dependency] private IInputManager _inputManager = default!;

    public override void Initialize() {
        SubscribeLocalEvent<LocalPlayerAttachedEvent>(OnPlayerAttached);
    }

    private void OnPlayerAttached(LocalPlayerAttachedEvent e) {
        // The active input context gets reset to "common" when a new player is attached
        // So we have to set it again
        InterfaceMacroSet.SetActive(_inputManager, _interfaceManager.DefaultWindow?.Macro);
    }
}
