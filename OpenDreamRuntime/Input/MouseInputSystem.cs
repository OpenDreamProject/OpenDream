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

        SubscribeNetworkEvent<MouseDownEvent>(OnMouseDown);
        SubscribeNetworkEvent<AtomClickedEvent>(OnAtomClicked);
        SubscribeNetworkEvent<MouseDragEvent>(OnMouseDrag);
        SubscribeNetworkEvent<AtomDroppedEvent>(OnAtomDropped);
        SubscribeNetworkEvent<StatClickedEvent>(OnStatClicked);
        SubscribeNetworkEvent<MouseEnteredEvent>(OnMouseEntered);
        SubscribeNetworkEvent<MouseExitedEvent>(OnMouseExited);
        SubscribeNetworkEvent<MouseMoveEvent>(OnMouseMove);

    }

    private void OnMouseDown(MouseDownEvent e, EntitySessionEventArgs sessionEvent) {
        var connection = _dreamManager.GetConnectionBySession(sessionEvent.SenderSession);
        if (connection.Client == null)
            return;

        if (_dreamManager.GetFromClientReference(connection, e.ClickedAtom) is not DreamObjectAtom clicked)
            return;

        var usr = connection.Mob;
        var clickParams = ConstructClickParams(e.Params);
        var location = DetermineLocation(clicked);

        if (HasMouseEventsEnabled(clicked, connection.Client, MouseEvents.Down)) {
            connection.Client.SpawnProc("MouseDown", usr: usr,
            new DreamValue(clicked),
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();
        }

        if (HasMouseEventsEnabled(clicked, connection.Client, MouseEvents.DblClick)) {
            if (_timing.RealTime - connection.LastClickTime <= _doubleClickDelay) {
                connection.Client.SpawnProc("DblClick", usr: usr,
                    new DreamValue(clicked),
                    new DreamValue(location),
                    ConstructControlValue(e.Params),
                    new DreamValue(clickParams)).Dispose();
            }
        }

        connection.LastClickTime = _timing.RealTime;
    }

    private void OnAtomClicked(AtomClickedEvent e, EntitySessionEventArgs sessionEvent) {
        var connection = _dreamManager.GetConnectionBySession(sessionEvent.SenderSession);
        if (connection.Client == null)
            return;

        if (_dreamManager.GetFromClientReference(connection, e.ClickedAtom) is not DreamObjectAtom clicked)
            return;

        if (HasMouseEventsEnabled(clicked, connection.Client, MouseEvents.Up))
            HandleMouseUp(e, clicked, connection.Client, connection.Mob);
        if (HasMouseEventsEnabled(clicked, connection.Client, MouseEvents.Click))
            HandleAtomClick(e, clicked, connection.Client, connection.Mob);
    }

    private void OnMouseDrag(MouseDragEvent e, EntitySessionEventArgs sessionEvent) {
        var connection = _dreamManager.GetConnectionBySession(sessionEvent.SenderSession);
        if (connection.Client == null)
            return;

        if (_dreamManager.GetFromClientReference(connection, e.SrcAtom) is not DreamObjectAtom src)
            return;

        if (!HasMouseEventsEnabled(src, connection.Client, MouseEvents.Drag))
            return;

        var usr = connection.Mob;
        var clickParams = ConstructClickParams(e.Params);
        var srcLoc = DetermineLocation(src);
        var over = (e.OverAtom != null)
            ? _dreamManager.GetFromClientReference(connection, e.OverAtom.Value) as DreamObjectAtom
            : null;
        var overLoc = (over != null)
            ? DetermineLocation(over)
            : null;

        connection.Client.SpawnProc("MouseDrag", usr: usr,
            new DreamValue(src),
            new DreamValue(over),
            new DreamValue(srcLoc), // TODO: Location can be a skin element?
            new DreamValue(overLoc),
            ConstructControlValue(e.SrcControl),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();
    }

    private void OnAtomDropped(AtomDroppedEvent e, EntitySessionEventArgs sessionEvent) {
        var connection = _dreamManager.GetConnectionBySession(sessionEvent.SenderSession);
        if (connection.Client == null)
            return;

        if (_dreamManager.GetFromClientReference(connection, e.SrcAtom) is not DreamObjectAtom src)
            return;

        var over = (e.OverAtom != null)
            ? _dreamManager.GetFromClientReference(connection, e.OverAtom.Value) as DreamObjectAtom
            : null;

        if (HasMouseEventsEnabled(src, connection.Client, MouseEvents.Up))
            HandleMouseUp(e, over, connection.Client, connection.Mob);

        if (!HasMouseEventsEnabled(src, connection.Client, MouseEvents.Drop))
            return;

        var usr = connection.Mob;
        var clickParams = ConstructClickParams(e.Params);
        var srcLoc = DetermineLocation(src);
        var overLoc = (over != null)
            ? DetermineLocation(over)
            : null;

        connection.Client.SpawnProc("MouseDrop", usr: usr,
            new DreamValue(src),
            new DreamValue(over),
            new DreamValue(srcLoc), // TODO: Location can be a skin element?
            new DreamValue(overLoc),
            ConstructControlValue(e.SrcControl),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();
    }

    private void OnStatClicked(StatClickedEvent e, EntitySessionEventArgs sessionEvent) {
        var connection = _dreamManager.GetConnectionBySession(sessionEvent.SenderSession);
        if (connection.Client == null)
            return;

        using var atom = _refManager.LocateRef(e.AtomRef);
        if (!atom.TryGetValueAsDreamObject<DreamObjectAtom>(out var dreamObject))
            return;

        if (HasMouseEventsEnabled(dreamObject, connection.Client, MouseEvents.Click))
            HandleAtomClick(e, dreamObject, connection.Client, connection.Mob);
    }

    private void OnMouseEntered(MouseEnteredEvent e, EntitySessionEventArgs sessionEvent) {
        var connection = _dreamManager.GetConnectionBySession(sessionEvent.SenderSession);
        if (connection.Client == null)
            return;

        if (_dreamManager.GetFromClientReference(connection, e.Atom) is not DreamObjectAtom atom)
            return;

        if (!HasMouseEventsEnabled(atom, connection.Client, MouseEvents.Entered))
            return;

        var usr = connection.Mob;
        var clickParams = ConstructClickParams(e.Params, false);
        var location = DetermineLocation(atom);

        connection.Client.SpawnProc("MouseEntered", usr: usr,
            new DreamValue(atom),
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();
    }

    private void OnMouseExited(MouseExitedEvent e, EntitySessionEventArgs sessionEvent) {
        var connection = _dreamManager.GetConnectionBySession(sessionEvent.SenderSession);
        if (connection.Client == null)
            return;

        if (_dreamManager.GetFromClientReference(connection, e.Atom) is not DreamObjectAtom atom)
            return;

        if (!HasMouseEventsEnabled(atom, connection.Client, MouseEvents.Exited))
            return;

        var usr = connection.Mob;
        var clickParams = ConstructClickParams(e.Params, false);
        var location = DetermineLocation(atom);

        connection.Client.SpawnProc("MouseExited", usr: usr,
            new DreamValue(atom),
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();
    }

    private void OnMouseMove(MouseMoveEvent e, EntitySessionEventArgs sessionEvent) {
        var connection = _dreamManager.GetConnectionBySession(sessionEvent.SenderSession);
        if (connection.Client == null)
            return;

        if (_dreamManager.GetFromClientReference(connection, e.Atom) is not DreamObjectAtom atom)
            return;

        if (!HasMouseEventsEnabled(atom, connection.Client, MouseEvents.Move))
            return;

        var usr = connection.Mob;
        var clickParams = ConstructClickParams(e.Params, false);
        var location = DetermineLocation(atom);

        connection.Client.SpawnProc("MouseMove", usr: usr,
            new DreamValue(atom),
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();
    }

    private void HandleAtomClick(IAtomMouseEvent e, DreamObjectAtom atom, DreamObjectClient client, DreamObjectMob? usr) {
        var clickParams = ConstructClickParams(e.Params);
        var location = DetermineLocation(atom);

        client.SpawnProc("Click", usr: usr,
            new DreamValue(atom),
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();
    }

    private void HandleMouseUp(IAtomMouseEvent e, DreamObjectAtom? atom, DreamObjectClient client, DreamObjectMob? usr) {
        var clickParams = ConstructClickParams(e.Params);
        var location = atom == null // Specifically for edgecase of dragging & releasing where there isn't an atom
            ? null
            : DetermineLocation(atom);

        client.SpawnProc("MouseUp", usr: usr,
            new DreamValue(atom),
            new DreamValue(location),
            ConstructControlValue(e.Params),
            new DreamValue(clickParams)).Dispose();
    }

    /// <summary>
    /// Attempts to get the turf the <paramref name="atom"/> is located at.
    /// </summary>
    /// <param name="atom">The atom to get the turf of</param>
    /// <returns>The turf of <paramref name="atom"/></returns>
    private DreamObjectTurf? DetermineLocation(DreamObjectAtom atom) {
        var (x, y, z) = _atomManager.GetAtomPosition(atom); // TODO: Handle recursive locs?
        _mapManager.TryGetTurfAt((x, y), z, out var location);
        // TODO: Handle whatever it means for "or other control-specific info" (string)
        // TODO: Is it ever a skin? And is that variable by proc?
        return location;
    }

    /// <summary>
    /// Simply puts the MapControl string from <paramref name="clickParams"/> into a DreamValue if its not null.
    /// </summary>
    /// <param name="clickParams">The params to get a MapControl string from.</param>
    /// <returns>A DreamValue that contains either the string for a MapControl or null.</returns>
    private static DreamValue ConstructControlValue(ClickParams clickParams) {
        return ConstructControlValue(clickParams.ScreenLoc.MapControl);
    }

    /// <summary>
    /// Simply puts the MapControl string from <paramref name="clickParams"/> into a DreamValue if its not null.
    /// </summary>
    /// <param name="clickParams">The MapControl string.</param>
    /// <returns>A DreamValue that contains either the string for a MapControl or null.</returns>
    private static DreamValue ConstructControlValue(string? control) {
        // DreamValue constructor for string doesn't accept null, but we're allowing null
        if (control != null) {
            return new DreamValue(control);
        }
        return DreamValue.Null;
    }

    private static string ConstructClickParams(ClickParams clickParams, bool leftClickFallback=true) {
        StringBuilder paramsBuilder = new StringBuilder(96); // Click param strings are typically ~86 chars with all modifiers held. 96 is 64*1.5

        // All of these parameters have been ordered with BYOND parity

        paramsBuilder.Append($"icon-x={clickParams.IconX.ToString()};");
        paramsBuilder.Append($"icon-y={clickParams.IconY.ToString()};");

        string? button = null;

        // Handles setting left=1, right=1, or middle=1 mouse param
        if (clickParams.Right) {
            paramsBuilder.Append("right=1;");
            button = "right";
        } else if (clickParams.Middle) {
            paramsBuilder.Append("middle=1;");
            button = "middle";
        } else if (leftClickFallback) {
            paramsBuilder.Append("left=1;");
            button = "left";
        }

        // Modifier keys
        if (clickParams.Ctrl) paramsBuilder.Append("ctrl=1;");
        if (clickParams.Shift) paramsBuilder.Append("shift=1;");
        if (clickParams.Alt) paramsBuilder.Append("alt=1;");
        if (button != null) paramsBuilder.Append($"button={button};");

        // Screen loc
        paramsBuilder.Append($"screen-loc={clickParams.ScreenLoc.ToCoordinates()}");

        return paramsBuilder.ToString();
    }

    /// <summary>
    /// Determines whether any of the <paramref name="mouseEvents"/> flags are enabled on either a client or the <paramref name="atomRef"/>.
    /// </summary>
    /// <param name="atomRef">The atom to check against.</param>
    /// <param name="clientRef">The client to check against.</param>
    /// <param name="mouseEvents">The MouseEvent(s) like MouseDrop to check for.</param>
    /// <returns>Whether any of the <paramref name="mouseEvents"/> flags are enabled.</returns>
    private bool HasMouseEventsEnabled(DreamObjectAtom atomRef, DreamObjectClient clientRef, MouseEvents mouseEvents) {
        if (_atomManager.GetEnabledMouseEvents(clientRef).HasFlag(mouseEvents))
            return true;

        return _atomManager.GetEnabledMouseEvents(atomRef).HasFlag(mouseEvents);
    }
}
