using System.Diagnostics.CodeAnalysis;
using OpenDreamClient.Input;
using OpenDreamClient.Interface.Controls.UI;
using OpenDreamShared.Interface.Descriptors;
using OpenDreamShared.Interface.DMF;
using OpenDreamClient.Rendering;
using OpenDreamShared.Dream;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Input;
using Robust.Shared.Map;

namespace OpenDreamClient.Interface.Controls;

public sealed partial class ControlMap(ControlDescriptor controlDescriptor, ControlWindow window) : InterfaceControl(controlDescriptor, window) {
    public ScalingViewport Viewport { get; private set; }

    [Dependency] private IEntitySystemManager _entitySystemManager = default!;
    private MouseInputSystem? _mouseInput;
    private ClientAppearanceSystem? _appearanceSystem;

    private ControlDescriptorMap MapDescriptor => (ControlDescriptorMap)ElementDescriptor;

    private ClientObjectReference? _lastAtomUnderMouse;
    private ClientObjectReference? _lastAtomEnteredUnderMouse;
    private Vector2i? _lastUnderMouseIconPos;
    private ScreenCoordinates _lastUnderMouseGlobalPos;
    private bool _leftPressed = false;
    private bool _middlePressed = false;
    private bool _rightPressed = false;

    protected override void UpdateElementDescriptor() {
        base.UpdateElementDescriptor();

        // Don't attempt to render any non-main viewports
        Viewport.Visible = MapDescriptor.IsDefault.Value;

        Viewport.StretchMode = MapDescriptor.ZoomMode.Value switch {
            "blur" => ScalingViewportStretchMode.Bilinear,
            "distort" => ScalingViewportStretchMode.Nearest,

            // TODO: "tries to keep the look of individual pixels,
            //          but will adjust to non-integer zooms (like 1.1x) by blending neighboring pixels"
            "normal" or _ => ScalingViewportStretchMode.Nearest
        };

        UpdateViewRange(InterfaceManager.View);
    }

    public void UpdateViewRange(ViewRange view) {
        var viewWidth = Math.Max(view.Width, 1);
        var viewHeight = Math.Max(view.Height, 1);

        Viewport.ViewportSize = new Vector2i(viewWidth, viewHeight) * InterfaceManager.IconSize;
        if (MapDescriptor.IconSize.Value != 0) {
            // BYOND supports a negative number here (flips the view), but we're gonna enforce a positive number instead
            var iconSize = Math.Max(MapDescriptor.IconSize.Value, 1);

            Viewport.SetWidth = iconSize * viewWidth;
            Viewport.SetHeight = iconSize * viewHeight;
        } else {
            // icon-size of 0 means stretch to fit the available space
            Viewport.SetWidth = float.NaN;
            Viewport.SetHeight = float.NaN;
        }
    }

    protected override Control CreateUIElement() {
        Viewport = new ScalingViewport { MouseFilter = Control.MouseFilterMode.Stop };
        Viewport.OnKeyBindDown += OnViewportKeyBindEvent;
        Viewport.OnKeyBindUp += OnViewportKeyBindEvent;
        Viewport.OnMouseMove += OnViewportMouseMoveEvent;
        Viewport.OnMouseEntered += OnViewportMouseEnteredEvent;
        Viewport.OnMouseExited += OnViewportMouseExitedEvent;
        Viewport.OnVisibilityChanged += (args) => {
            if (args.Visible) {
                OnShowEvent();
            } else {
                OnHideEvent();
            }
        };

        if(ControlDescriptor.IsVisible.Value)
            OnShowEvent();
        else
            OnHideEvent();

        UpdateViewRange(InterfaceManager.View);

        return new PanelContainer { StyleClasses = {"MapBackground"}, Children = { Viewport } };
    }

    private void OnViewportKeyBindEvent(GUIBoundKeyEventArgs e) {
        if (e.Function == EngineKeyFunctions.Use || e.Function == EngineKeyFunctions.TextCursorSelect ||
            e.Function == EngineKeyFunctions.UIRightClick || e.Function == OpenDreamKeyFunctions.MouseMiddle) {

            _leftPressed = e.Function == EngineKeyFunctions.Use && e.State == BoundKeyState.Down;
            _rightPressed = e.Function == EngineKeyFunctions.UIRightClick && e.State == BoundKeyState.Down;
            _middlePressed = e.Function == OpenDreamKeyFunctions.MouseMiddle && e.State == BoundKeyState.Down;

            if (_mouseInput?.HandleViewportEvent(Viewport, e, ControlDescriptor, Window) ?? false)
                e.Handle();

            if (!_leftPressed && !_rightPressed && !_middlePressed) {
                // We want entered to maybe happen now
                var underMouse = _mouseInput?.GetAtomUnderMouse(Viewport, e.RelativePixelPosition, _lastUnderMouseGlobalPos);
                UpdateAtomUnderMouse(underMouse?.Atom, e.RelativePixelPosition, _lastUnderMouseGlobalPos, underMouse?.IconPosition ?? Vector2i.Zero);
            }
        }
    }

    private void OnViewportMouseMoveEvent(GUIMouseMoveEventArgs e) {
        if (_mouseInput == null)
            return;

        var underMouse = _mouseInput.GetAtomUnderMouse(Viewport, e.RelativePixelPosition, e.GlobalPixelPosition);
        UpdateAtomUnderMouse(underMouse?.Atom, e.RelativePixelPosition, e.GlobalPixelPosition, underMouse?.IconPosition ?? Vector2i.Zero);
    }

    private void OnViewportMouseEnteredEvent(GUIMouseHoverEventArgs e) {
        _entitySystemManager.Resolve(ref _mouseInput);
    }

    private void OnViewportMouseExitedEvent(GUIMouseHoverEventArgs e) {
        UpdateAtomUnderMouse(null, Vector2.Zero, ScreenCoordinates.Invalid, Vector2i.Zero);
    }

    public void OnShowEvent() {
        ControlDescriptorMap controlDescriptor = (ControlDescriptorMap)ControlDescriptor;
        if (!string.IsNullOrWhiteSpace(controlDescriptor.OnShowCommand.Value)) {
            InterfaceManager.RunCommand(controlDescriptor.OnShowCommand.AsRaw());
        }
    }

    public void OnHideEvent() {
        ControlDescriptorMap controlDescriptor = (ControlDescriptorMap)ControlDescriptor;
        if (!string.IsNullOrWhiteSpace(controlDescriptor.OnHideCommand.Value)) {
            InterfaceManager.RunCommand(controlDescriptor.OnHideCommand.AsRaw());
        }
    }

    public override bool TryGetProperty(string property, [NotNullWhen(true)] out IDMFProperty? value) {
        switch (property) {
            case "view-size": // Size of the final viewport (resized and all) rather than the whole container
                value = new DMFPropertyVec2(Viewport.GetDrawBox().Size);
                return true;
            case "mouse-pos":
            case "inner-mouse-pos":
                var mousePos = IoCManager.Resolve<IUserInterfaceManager>().MousePositionScaled.Position;
                mousePos -= Viewport.GlobalPosition;

                value = new DMFPropertyVec2(mousePos);
                return true;
            default:
                return base.TryGetProperty(property, out value);
        }
    }

    private void UpdateAtomUnderMouse(ClientObjectReference? atom, Vector2 relativePos, ScreenCoordinates globalPos, Vector2i iconPos) {
        bool anyPressed = _leftPressed || _middlePressed || _rightPressed;

        if (!_lastAtomEnteredUnderMouse.Equals(atom)) {
            _entitySystemManager.Resolve(ref _appearanceSystem);
            var name = (atom != null) ? _appearanceSystem.GetNameUnformatted(atom.Value) : string.Empty;
            Window?.SetStatus(name);
            if (_lastAtomEnteredUnderMouse != null) {
                _mouseInput?.HandleAtomMouseExited(Viewport, _lastAtomEnteredUnderMouse.Value, anyPressed, ControlDescriptor, Window);
                _lastAtomEnteredUnderMouse = null;
            }
            if (atom != null) {
                _mouseInput?.HandleAtomMouseEntered(Viewport, relativePos, atom.Value, iconPos, anyPressed, ControlDescriptor, Window);
                if (!anyPressed)
                    _lastAtomEnteredUnderMouse = atom;
            }
        }
        if (iconPos != _lastUnderMouseIconPos && atom.HasValue) { // Byond only sends each pixel movement
            if (_lastAtomUnderMouse.HasValue)
                _mouseInput?.HandleAtomMouseMove(Viewport, relativePos, atom.Value, iconPos, globalPos, _lastAtomUnderMouse.Value, anyPressed, ControlDescriptor, Window);
            else
                _mouseInput?.HandleAtomMouseMove(Viewport, relativePos, atom.Value, iconPos, globalPos, null, anyPressed, ControlDescriptor, Window);
        }

        _lastAtomUnderMouse = atom;
        _lastUnderMouseIconPos = iconPos;
        _lastUnderMouseGlobalPos = globalPos;
    }
}
