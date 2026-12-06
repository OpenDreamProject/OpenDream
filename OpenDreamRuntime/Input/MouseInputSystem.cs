using System.Text;
using OpenDreamRuntime.Map;
using OpenDreamRuntime.Objects;
using OpenDreamRuntime.Objects.Types;
using OpenDreamShared.Dream;
using OpenDreamShared.Input;
using Robust.Shared.Timing;

namespace OpenDreamRuntime.Input;

internal sealed partial class MouseInputSystem : SharedMouseInputSystem {
    [Dependency] private AtomManager _atomManager = default!;
    [Dependency] private DreamManager _dreamManager = default!;
    [Dependency] private DreamRefManager _refManager = default!;
    [Dependency] private IDreamMapManager _mapManager = default!;
    [Dependency] private IGameTiming _timing = default!;

    private readonly TimeSpan _doubleClickDelay = TimeSpan.FromMilliseconds(250);

    public override void Initialize() {
        base.Initialize();

        SubscribeNetworkEvent<AtomClickedEvent>(OnAtomClicked);
        SubscribeNetworkEvent<AtomDraggedEvent>(OnAtomDragged);
        SubscribeNetworkEvent<StatClickedEvent>(OnStatClicked);
        SubscribeNetworkEvent<MouseEnteredEvent>(OnMouseEntered);
        SubscribeNetworkEvent<MouseExitedEvent>(OnMouseExited);
        SubscribeNetworkEvent<MouseMoveEvent>(OnMouseMove);
        SubscribeNetworkEvent<MouseDownEvent>(OnMouseDown);
        SubscribeNetworkEvent<MouseDragEvent>(OnMouseDrag);
    }

    private void OnMouseDown(MouseDownEvent e, EntitySessionEventArgs sessionEvent) {
        var connection = _dreamManager.GetConnectionBySession(sessionEvent.SenderSession);
        var clicked = _dreamManager.GetFromClientReference(connection, e.ClickedAtom);
        if (clicked is not DreamObjectAtom atom)
            return;

        var clickParams = ConstructClickParams(e.Params);
        var location = DetermineLocation(atom);

        connection.Client?.SpawnProc("MouseDown", usr: connection.Mob, // TODO: Does this occur before or after atom?
            new DreamValue(atom),
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();

        if (!_atomManager.GetEnabledMouseEvents(atom).HasFlag(AtomMouseEvents.Down))
            return;

        atom.SpawnProc("MouseDown", usr: connection.Mob,
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();
    }

    private void OnAtomClicked(AtomClickedEvent e, EntitySessionEventArgs sessionEvent) {
        var connection = _dreamManager.GetConnectionBySession(sessionEvent.SenderSession);
        var clicked = _dreamManager.GetFromClientReference(connection, e.ClickedAtom);
        if (clicked is not DreamObjectAtom atom)
            return;

        HandleMouseUp(e, atom, sessionEvent); // TODO: What is this in relation to HandleAtomClick?
        HandleAtomClick(e, atom, sessionEvent);
    }

    private void OnAtomDragged(AtomDraggedEvent e, EntitySessionEventArgs sessionEvent) {
        var connection = _dreamManager.GetConnectionBySession(sessionEvent.SenderSession);
        var src = _dreamManager.GetFromClientReference(connection, e.SrcAtom);
        if (src is not DreamObjectAtom srcAtom)
            return;

        var usr = connection.Mob;
        var srcPos = _atomManager.GetAtomPosition(srcAtom);
        var over = (e.OverAtom != null)
            ? _dreamManager.GetFromClientReference(connection, e.OverAtom.Value) as DreamObjectAtom
            : null;

        _mapManager.TryGetTurfAt((srcPos.X, srcPos.Y), srcPos.Z, out var srcLoc);

        DreamValue overLocValue = DreamValue.Null;
        if (over != null) {
            var overPos = _atomManager.GetAtomPosition(over);

            _mapManager.TryGetTurfAt((overPos.X, overPos.Y), overPos.Z, out var overLoc);
            overLocValue = new(overLoc);
        }

        HandleMouseUp(e, srcAtom, sessionEvent); // TODO: What is this in relation to MouseDrop?

        connection.Client?.SpawnProc("MouseDrop", usr: usr,
            new DreamValue(src),
            new DreamValue(over),
            new DreamValue(srcLoc), // TODO: Location can be a skin element
            overLocValue,
            DreamValue.Null, // TODO: src_control and over_control
            DreamValue.Null,
            new DreamValue(ConstructClickParams(e.Params))).Dispose();
    }

    private void OnMouseDrag(MouseDragEvent e, EntitySessionEventArgs sessionEvent) {
        var connection = _dreamManager.GetConnectionBySession(sessionEvent.SenderSession);
        var src = _dreamManager.GetFromClientReference(connection, e.SrcAtom);
        if (src is not DreamObjectAtom srcAtom)
            return;

        var clickParams = ConstructClickParams(e.Params);
        var usr = connection.Mob;
        var srcPos = _atomManager.GetAtomPosition(srcAtom);
        var over = (e.OverAtom != null)
            ? _dreamManager.GetFromClientReference(connection, e.OverAtom.Value) as DreamObjectAtom
            : null;

        _mapManager.TryGetTurfAt((srcPos.X, srcPos.Y), srcPos.Z, out var srcLoc);
        DreamObjectTurf? overLoc = null;
        if (over != null) {
            var overPos = _atomManager.GetAtomPosition(over);
            _mapManager.TryGetTurfAt((overPos.X, overPos.Y), overPos.Z, out overLoc);
        }

        connection.Client?.SpawnProc("MouseDrag", usr: usr, // TODO: Does this occur before or after atom?
            new DreamValue(src),
            new DreamValue(over),
            new DreamValue(srcLoc), // TODO: Location can be a skin element?
            new DreamValue(overLoc),
            DreamValue.Null, // TODO: src_control and over_control
            DreamValue.Null,
            new DreamValue(clickParams)).Dispose();

        if (!_atomManager.GetEnabledMouseEvents(srcAtom).HasFlag(AtomMouseEvents.Drag))
            return;

        srcAtom.SpawnProc("MouseDrag", usr: usr,
            new DreamValue(over),
            new DreamValue(srcLoc), // TODO: Location can be a skin element?
            new DreamValue(overLoc),
            DreamValue.Null, // TODO: src_control and over_control
            DreamValue.Null,
            new DreamValue(clickParams)).Dispose();
    }

    private void OnStatClicked(StatClickedEvent e, EntitySessionEventArgs sessionEvent) {
        using var atom = _refManager.LocateRef(e.AtomRef);
        if (!atom.TryGetValueAsDreamObject<DreamObjectAtom>(out var dreamObject))
            return;

        HandleAtomClick(e, dreamObject, sessionEvent);
    }

    private void OnMouseEntered(MouseEnteredEvent e, EntitySessionEventArgs sessionEvent) {
        var connection = _dreamManager.GetConnectionBySession(sessionEvent.SenderSession);
        var atom = _dreamManager.GetFromClientReference(connection, e.Atom);
        if (atom is not DreamObjectAtom)
            return;

        var clickParams = ConstructClickParams(e.Params);
        var location = DetermineLocation(atom);

        connection.Client?.SpawnProc("MouseEntered", usr: connection.Mob, // TODO: Does this occur before or after atom?
            new DreamValue(atom),
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();

        if (!_atomManager.GetEnabledMouseEvents(atom).HasFlag(AtomMouseEvents.Enter))
            return;

        atom.SpawnProc("MouseEntered", usr: connection.Mob,
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();
    }

    private void OnMouseExited(MouseExitedEvent e, EntitySessionEventArgs sessionEvent) {
        var connection = _dreamManager.GetConnectionBySession(sessionEvent.SenderSession);
        var atom = _dreamManager.GetFromClientReference(connection, e.Atom);
        if (atom is not DreamObjectAtom)
            return;

        var clickParams = ConstructClickParams(e.Params);
        var location = DetermineLocation(atom);

        connection.Client?.SpawnProc("MouseExited", usr: connection.Mob, // TODO: Does this occur before or after atom?
            new DreamValue(atom),
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();

        if (!_atomManager.GetEnabledMouseEvents(atom).HasFlag(AtomMouseEvents.Exit))
            return;

        atom.SpawnProc("MouseExited", usr: connection.Mob,
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();
    }

    private void OnMouseMove(MouseMoveEvent e, EntitySessionEventArgs sessionEvent) {
        var connection = _dreamManager.GetConnectionBySession(sessionEvent.SenderSession);
        var atom = _dreamManager.GetFromClientReference(connection, e.Atom);
        if (atom is not DreamObjectAtom)
            return;

        var clickParams = ConstructClickParams(e.Params);
        var location = DetermineLocation(atom);

        connection.Client?.SpawnProc("MouseMove", usr: connection.Mob, // TODO: Does this occur before or after atom?
            new DreamValue(atom),
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();

        if (!_atomManager.GetEnabledMouseEvents(atom).HasFlag(AtomMouseEvents.Move))
            return;

        atom.SpawnProc("MouseMove", usr: connection.Mob,
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();
    }

    private void HandleAtomClick(IAtomMouseEvent e, DreamObjectAtom atom, EntitySessionEventArgs sessionEvent) {
        var session = sessionEvent.SenderSession;
        var connection = _dreamManager.GetConnectionBySession(session);
        var usr = connection.Mob;

        var clickParams = ConstructClickParams(e.Params);
        var location = DetermineLocation(atom);

        // Double click fires before the second Click() fires
        if (_timing.RealTime - connection.LastClickTime <= _doubleClickDelay) {
            connection.Client?.SpawnProc("DblClick", usr: usr,
                new DreamValue(atom),
                new DreamValue(location),
                ConstructControlValue(e.Params),
                new DreamValue(clickParams)).Dispose();
        }

        connection.Client?.SpawnProc("Click", usr: usr,
            new DreamValue(atom),
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();

        connection.LastClickTime = _timing.RealTime;
    }

    private void HandleMouseUp(IAtomMouseEvent e, DreamObjectAtom atom, EntitySessionEventArgs sessionEvent) {
        var session = sessionEvent.SenderSession;
        var connection = _dreamManager.GetConnectionBySession(session);
        var usr = connection.Mob;

        var clickParams = ConstructClickParams(e.Params);
        var location = DetermineLocation(atom);

        connection.Client?.SpawnProc("MouseUp", usr: usr, // TODO: Does this occur before or after atom?
            new DreamValue(atom),
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();

        if (!_atomManager.GetEnabledMouseEvents(atom).HasFlag(AtomMouseEvents.Up))
            return;

        atom.SpawnProc("MouseUp", usr: usr, // TODO: Does this occur before or after atom?
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();
    }

    private Objects.DreamObject? DetermineLocation(Objects.DreamObject atom) {
        Objects.DreamObject? location = null;
        if (atom is DreamObjectTurf) { // TODO: Stat turfs aren't turfs somehow?
            location = atom;
        } else if (atom is DreamObjectMovable) {
            location = (atom as DreamObjectMovable)?.Loc;
        } // TODO: Handle whatever it means for "or other control-specific info"
        // TODO: Is it ever a skin? And is that variable by proc?

        return location;
    }

    private DreamValue ConstructControlValue(ClickParams clickParams) {
        // DreamValue constructor for string doesn't accept null, but we're allowing null
        string? control = clickParams.ScreenLoc.MapControl;
        if (control != null) {
            return new DreamValue(control);
        }
        return DreamValue.Null;
    }

    private string ConstructClickParams(ClickParams clickParams) {
        StringBuilder paramsBuilder = new StringBuilder(96); // Click param strings are typically ~86 chars with all modifiers held. 96 is 64*1.5

        // All of these parameters have been ordered with BYOND parity

        paramsBuilder.Append($"icon-x={clickParams.IconX.ToString()};");
        paramsBuilder.Append($"icon-y={clickParams.IconY.ToString()};");

        string button;

        // Handles setting left=1, right=1, or middle=1 mouse param
        if (clickParams.Right) {
            paramsBuilder.Append("right=1;");
            button = "right";
        } else if (clickParams.Middle) {
             paramsBuilder.Append("middle=1;");
             button = "middle";
        } else {
            paramsBuilder.Append("left=1;");
            button = "left";
        }

        // Modifier keys
        if (clickParams.Ctrl) paramsBuilder.Append("ctrl=1;");
        if (clickParams.Shift) paramsBuilder.Append("shift=1;");
        if (clickParams.Alt) paramsBuilder.Append("alt=1;");

        paramsBuilder.Append($"button={button};");

        // Screen loc
        paramsBuilder.Append($"screen-loc={clickParams.ScreenLoc.ToCoordinates()}");

        return paramsBuilder.ToString();
    }
}
