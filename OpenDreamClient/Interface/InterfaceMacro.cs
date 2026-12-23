using OpenDreamShared.Interface.Descriptors;
using Robust.Client.Input;
using Robust.Client.UserInterface;
using Robust.Shared.Input;
using Robust.Shared.Input.Binding;
using Robust.Shared.Player;
using Key = Robust.Client.Input.Keyboard.Key;

namespace OpenDreamClient.Interface;

public sealed class InterfaceMacroSet : InterfaceElement {
    public readonly Dictionary<string, InterfaceMacro> Macros = new();

    private const string InputContextPrefix = "macroSet_";

    private readonly IInputManager _inputManager;
    private readonly IEntitySystemManager _entitySystemManager;
    private readonly IInputCmdContext _inputContext;
    private readonly IUserInterfaceManager _uiManager;

    private readonly string _inputContextName;

    private readonly ISawmill _sawmill = Logger.GetSawmill("opendream.macroset");

    public InterfaceMacroSet(MacroSetDescriptor descriptor, IEntitySystemManager entitySystemManager, IInputManager inputManager, IUserInterfaceManager uiManager) : base(descriptor) {
        _inputManager = inputManager;
        _entitySystemManager = entitySystemManager;
        _uiManager = uiManager;

        _inputContextName = $"{InputContextPrefix}{ElementDescriptor.Id}";
        if (inputManager.Contexts.TryGetContext(_inputContextName, out var existingContext)) {
            _inputContext = existingContext;
        } else {
            _inputContext = inputManager.Contexts.New(_inputContextName, "common");
        }

        foreach (MacroDescriptor macro in descriptor.Macros) {
            AddChild(macro);
        }
    }

    public override void AddChild(ElementDescriptor descriptor) {
        if (descriptor is not MacroDescriptor macroDescriptor)
            throw new ArgumentException($"Attempted to add a {descriptor} to a macro set", nameof(descriptor));

        Macros.Add(macroDescriptor.Id.AsRaw(), new InterfaceMacro(_inputContextName, macroDescriptor, _entitySystemManager, _inputManager, _inputContext, _uiManager));
    }

    public static void SetActive(IInputManager inputManager, InterfaceMacroSet? macroSet) {
        if (macroSet is not null) {
            macroSet._sawmill.Verbose($"Activating macroset {macroSet.Id}");
            inputManager.Contexts.SetActiveContext($"{InputContextPrefix}{macroSet.Id}");
        } else {
            // RT's default input context, ensure things like buttons still work
            inputManager.Contexts.SetActiveContext("common");
        }
    }
}

internal struct ParsedKeybind {
    public bool Up;
    public bool Rep;
    public bool Shift;
    public bool Ctrl;
    public bool Alt;
    public bool IsAny;
    public Key? Key;

    private static readonly Dictionary<string, Key> _keyNameToKey = new() {
        {"A", Keyboard.Key.A},
        {"B", Keyboard.Key.B},
        {"C", Keyboard.Key.C},
        {"D", Keyboard.Key.D},
        {"E", Keyboard.Key.E},
        {"F", Keyboard.Key.F},
        {"G", Keyboard.Key.G},
        {"H", Keyboard.Key.H},
        {"I", Keyboard.Key.I},
        {"J", Keyboard.Key.J},
        {"K", Keyboard.Key.K},
        {"L", Keyboard.Key.L},
        {"M", Keyboard.Key.M},
        {"N", Keyboard.Key.N},
        {"O", Keyboard.Key.O},
        {"P", Keyboard.Key.P},
        {"Q", Keyboard.Key.Q},
        {"R", Keyboard.Key.R},
        {"S", Keyboard.Key.S},
        {"T", Keyboard.Key.T},
        {"U", Keyboard.Key.U},
        {"V", Keyboard.Key.V},
        {"W", Keyboard.Key.W},
        {"X", Keyboard.Key.X},
        {"Y", Keyboard.Key.Y},
        {"Z", Keyboard.Key.Z},
        {"0", Keyboard.Key.Num0},
        {"1", Keyboard.Key.Num1},
        {"2", Keyboard.Key.Num2},
        {"3", Keyboard.Key.Num3},
        {"4", Keyboard.Key.Num4},
        {"5", Keyboard.Key.Num5},
        {"6", Keyboard.Key.Num6},
        {"7", Keyboard.Key.Num7},
        {"8", Keyboard.Key.Num8},
        {"9", Keyboard.Key.Num9},
        {"F1", Keyboard.Key.F1},
        {"F2", Keyboard.Key.F2},
        {"F3", Keyboard.Key.F3},
        {"F4", Keyboard.Key.F4},
        {"F5", Keyboard.Key.F5},
        {"F6", Keyboard.Key.F6},
        {"F7", Keyboard.Key.F7},
        {"F8", Keyboard.Key.F8},
        {"F9", Keyboard.Key.F9},
        {"F10", Keyboard.Key.F10},
        {"F11", Keyboard.Key.F11},
        {"F12", Keyboard.Key.F12},
        {"F13", Keyboard.Key.F13},
        {"F14", Keyboard.Key.F14},
        {"F15", Keyboard.Key.F15},
        {"Numpad0", Keyboard.Key.NumpadNum0},
        {"Numpad1", Keyboard.Key.NumpadNum1},
        {"Numpad2", Keyboard.Key.NumpadNum2},
        {"Numpad3", Keyboard.Key.NumpadNum3},
        {"Numpad4", Keyboard.Key.NumpadNum4},
        {"Numpad5", Keyboard.Key.NumpadNum5},
        {"Numpad6", Keyboard.Key.NumpadNum6},
        {"Numpad7", Keyboard.Key.NumpadNum7},
        {"Numpad8", Keyboard.Key.NumpadNum8},
        {"Numpad9", Keyboard.Key.NumpadNum9},
        {"North", Keyboard.Key.Up},
        {"South", Keyboard.Key.Down},
        {"East", Keyboard.Key.Right},
        {"West", Keyboard.Key.Left},
        {"Northwest", Keyboard.Key.Home},
        {"Southwest", Keyboard.Key.End},
        {"Northeast", Keyboard.Key.PageUp},
        {"Southeast", Keyboard.Key.PageDown},
        //{"Center", Keyboard.Key.Clear},
        {"Return", Keyboard.Key.Return},
        {"Escape", Keyboard.Key.Escape},
        {"Tab", Keyboard.Key.Tab},
        {"Space", Keyboard.Key.Space},
        {"Back", Keyboard.Key.BackSpace},
        {"Insert", Keyboard.Key.Insert},
        {"Delete", Keyboard.Key.Delete},
        {"Pause", Keyboard.Key.Pause},
        //{"Snapshot", Keyboard.Key.PrintScreen},
        {"LWin", Keyboard.Key.LSystem},
        {"RWin", Keyboard.Key.RSystem},
        //{"Apps", Keyboard.Key.Apps},
        {"Multiply", Keyboard.Key.NumpadMultiply},
        {"Add", Keyboard.Key.NumpadAdd},
        {"Subtract", Keyboard.Key.NumpadSubtract},
        {"Divide", Keyboard.Key.NumpadDivide},
        {"Decimal", Keyboard.Key.NumpadDecimal},
        {";", Keyboard.Key.SemiColon}, // undocumented but works in BYOND
        {"'", Keyboard.Key.Apostrophe},
        {",", Keyboard.Key.Comma},
        {".", Keyboard.Key.Period},
        {"`", Keyboard.Key.Tilde},
        {"[", Keyboard.Key.LBracket},
        {"]", Keyboard.Key.RBracket},
        {"\\", Keyboard.Key.BackSlash},
        {"/", Keyboard.Key.Slash},
        {"-", Keyboard.Key.Minus},
        {"=", Keyboard.Key.Equal},
        {"Shift", Keyboard.Key.Shift},
        {"Ctrl", Keyboard.Key.Control},
        {"Alt", Keyboard.Key.Alt},
        {"Scroll", Keyboard.Key.ScrollLock},
        {"Capslock", Keyboard.Key.CapsLock},
    };

    private static readonly Dictionary<string, string> _upperKeyToByond = new() {
        {"NUMPAD0", "Numpad0"},
        {"NUMPAD1", "Numpad1"},
        {"NUMPAD2", "Numpad2"},
        {"NUMPAD3", "Numpad3"},
        {"NUMPAD4", "Numpad4"},
        {"NUMPAD5", "Numpad5"},
        {"NUMPAD6", "Numpad6"},
        {"NUMPAD7", "Numpad7"},
        {"NUMPAD8", "Numpad8"},
        {"NUMPAD9", "Numpad9"},
        {"NORTH", "North"},
        {"SOUTH", "South"},
        {"EAST", "East"},
        {"WEST", "West"},
        {"NORTHWEST", "Northwest"},
        {"SOUTHWEST", "Southwest"},
        {"NORTHEAST", "Northeast"},
        {"SOUTHEAST", "Southeast"},
        //{"Center", "Center"},
        {"RETURN", "Return"},
        {"ESCAPE", "Escape"},
        {"TAB", "Tab"},
        {"SPACE", "Space"},
        {"BACK", "Back"},
        {"INSERT", "Insert"},
        {"DELETE", "Delete"},
        {"PAUSE", "Pause"},
        //{"SNAPSHOT", "Snapshot"},
        {"LWIN", "LWin"},
        {"RWIN", "RWin"},
        //{"APPS", "Apps"},
        {"MULTIPLY", "Multiply"},
        {"ADD", "Add"},
        {"SUBTRACT", "Subtract"},
        {"DIVIDE", "Divide"},
        {"DECIMAL", "Decimal"},
        {"SHIFT", "Shift"},
        {"CTRL", "Ctrl"},
        {"ALT", "Alt"},
        {"SCROLL", "Scroll"},
        {"CAPSLOCK", "Capslock"},
        //{"NUMLOCK", "Numlock"},
        //{"SEPARATOR", "Separator"},
        //{"VOLUMEMUTE", "VolumeMute"},
        //{"VOLUMEUP", "VolumeUp"},
        //{"VOLUMEDOWN", "VolumeDown"},
        //{"MEDIAPLAYPAUSE", "MediaPlayPause"},
        //{"MEDIANEXT", "MediaNext"},
        //{"MEDIAPREV", "MediaPrev"},
        //{"GAMEPADFACE1", "GamepadFace1"},
        //{"GAMEPADFACE2", "GamepadFace2"},
        //{"GAMEPADFACE3", "GamepadFace3"},
        //{"GAMEPADFACE4", "GamepadFace4"},
        //{"GAMEPADL1", "GamepadL1"},
        //{"GAMEPADR1", "GamepadR1"},
        //{"GAMEPADL2", "GamepadL2"},
        //{"GAMEPADR2", "GamepadR2"},
        //{"GAMEPADSELECT", "GamepadSelect"},
        //{"GAMEPADSTART", "GamepadStart"},
        //{"GAMEPADL3", "GamepadL3"},
        //{"GAMEPADR3", "GamepadR3"},
        //{"GAMEPADUP", "GamepadUp"},
        //{"GAMEPADDOWN", "GamepadDown"},
        //{"GAMEPADLEFT", "GamepadLeft"},
        //{"GAMEPADRIGHT", "GamepadRight"},
        //{"GAMEPADUPLEFT", "GamepadUpLeft"},
        //{"GAMEPADUPRIGHT", "GamepadUpRight"},
        //{"GAMEPADDOWNLEFT", "GamepadDownLeft"},
        //{"GAMEPADDOWNRIGHT", "GamepadDownRight"},
    };

    public static string UpperKeyToByond(string key) {
        return _upperKeyToByond.GetValueOrDefault(key, key);
    }

    private static Dictionary<Key, string>? keyToKeyName;

    public static Key KeyNameToKey(string key) {
        return _keyNameToKey.GetValueOrDefault(key, Keyboard.Key.Unknown);
    }

    public static string? KeyToKeyName(Key key) {
        if (keyToKeyName == null) {
            keyToKeyName = new Dictionary<Key, string>();
            foreach (KeyValuePair<string, Key> entry in _keyNameToKey) {
                keyToKeyName[entry.Value] = entry.Key;
            }

            keyToKeyName[Keyboard.Key.NumpadEnter] = "Return"; // Byond maps both to just "Return"...
        }

        return keyToKeyName.GetValueOrDefault(key);
    }

    public static ParsedKeybind Parse(string keybind) {
        ParsedKeybind parsed = new ParsedKeybind();

        bool foundKey = false;
        string[] parts = keybind.ToUpperInvariant().Split('+');
        foreach (string part in parts) {
            string key = UpperKeyToByond(part);
            switch (key) {
                case "UP":
                    parsed.Up = true;
                    break;
                case "REP":
                    parsed.Rep = true;
                    break;
                case "Shift": // Technically as a modifier it should be in caps
                    parsed.Shift = true;
                    break;
                case "Ctrl": // Technically as a modifier it should be in caps
                    parsed.Ctrl = true;
                    break;
                case "Alt": // Technically as a modifier it should be in caps
                    parsed.Alt = true;
                    break;
                default:
                    if (key == "ANY") {
                        parsed.IsAny = true;
                    } else {
                        parsed.Key = KeyNameToKey(key);
                        if (parsed.Key == Keyboard.Key.Unknown) {
                            throw new Exception($"Invalid keybind part: {key}");
                        }
                    }

                    if (foundKey) {
                        throw new Exception($"Duplicate key in keybind: {key}");
                    }

                    foundKey = true;
                    break;
            }
        }

        // If we haven't found a key and the first part is a modifier, treat it as the keybind instead of a modifier
        if (!foundKey) {
            string key = UpperKeyToByond(parts[0]);
            switch (key) {
                case "Shift":
                    parsed.Key = KeyNameToKey(key);
                    parsed.Shift = false;
                    break;
                case "Ctrl":
                    parsed.Key = KeyNameToKey(key);
                    parsed.Ctrl = false;
                    break;
                case "Alt":
                    parsed.Key = KeyNameToKey(key);
                    parsed.Alt = false;
                    break;
            }
        }

        return parsed;
    }
}

public sealed class InterfaceMacro : InterfaceElement {
    public string Command => MacroDescriptor.Command;

    private MacroDescriptor MacroDescriptor => (MacroDescriptor)ElementDescriptor;
    private readonly IEntitySystemManager _entitySystemManager;
    private readonly IUserInterfaceManager _uiManager;
    private readonly IInputCmdContext _inputContext;
    private readonly IInputManager _inputManager;

    private readonly bool _isRepeating;
    private readonly bool _isRelease;
    private readonly bool _isAny;

    public InterfaceMacro(string contextName, MacroDescriptor descriptor, IEntitySystemManager entitySystemManager, IInputManager inputManager, IInputCmdContext inputContext, IUserInterfaceManager uiManager) : base(descriptor) {
        _entitySystemManager = entitySystemManager;
        _uiManager = uiManager;
        _inputContext = inputContext;
        _inputManager = inputManager;

        BoundKeyFunction function = new BoundKeyFunction($"{contextName}_{Id}");
        ParsedKeybind parsedKeybind;

        try {
            parsedKeybind = ParsedKeybind.Parse(descriptor.Name.AsRaw());
        } catch (Exception e) {
            Logger.GetSawmill("opendream.macro").Warning($"Invalid keybind for macro {Id}: {e.Message}");
            return;
        }

        _isRepeating = parsedKeybind.Rep;
        _isRelease = parsedKeybind.Up;
        _isAny = parsedKeybind.IsAny;

        if (_isAny && (parsedKeybind.Shift || parsedKeybind.Ctrl || parsedKeybind.Alt || parsedKeybind.Rep))
            throw new Exception("ANY can only be combined with the +UP modifier");

        if (_isRepeating && _isRelease)
            throw new Exception("A macro cannot be both +REP and +UP");

        if (_isAny) {
            inputManager.FirstChanceOnKeyEvent += FirstChanceKeyHandler;
            return;
        }

        KeyBindingRegistration? binding = CreateMacroBinding(function, parsedKeybind);

        if (binding == null)
            return;

        inputContext.AddFunction(function);
        inputManager.RegisterBinding(in binding);
        inputManager.SetInputCommand(function, InputCmdHandler.FromDelegate(OnMacroPress, OnMacroRelease, outsidePrediction: false));
    }

    private void FirstChanceKeyHandler(KeyEventArgs args, KeyEventType type) {
        if (_inputManager.Contexts.ActiveContext != _inputContext) // don't trigger macro if we're not in the right context / macro set
            return;
        if (!_isAny) // this is where we handle only the ANY macros
            return;
        if ((type != KeyEventType.Up && _isRelease) || (type != KeyEventType.Down && !_isRelease))
            return;
        if (string.IsNullOrEmpty(Command))
            return;
        if (_uiManager.KeyboardFocused != null) {
            // don't trigger  macros if we're typing somewhere
            // Ideally this would be way more robust and would instead go through the RT keybind pipeline, most importantly passing through control.KeyBindDown.
            // However, currently it all seems to be internal, protected or protected internal so no luck.
            return;
        }

        string? keyName = ParsedKeybind.KeyToKeyName(args.Key);
        if (keyName == null)
            return;
        string command = Command.Replace("[[*]]", keyName);
        InterfaceManager.RunCommand(command);
        // args.Handle() omitted on purpose, in BYOND both the "specific" keybind and the ANY keybind are triggered
    }

    private void OnMacroPress(ICommonSession? session) {
        if (string.IsNullOrEmpty(Command))
            return;
        if (_isRelease)
            return;
        InterfaceManager.RunCommand(Command, _isRepeating);
    }

    private void OnMacroRelease(ICommonSession? session) {
        if (string.IsNullOrEmpty(Command))
            return;

        if (_isRepeating) {
            InterfaceManager.StopRepeatingCommand(Command);
        } else if (_isRelease) {
            InterfaceManager.RunCommand(Command);
        }
    }

    private static KeyBindingRegistration? CreateMacroBinding(BoundKeyFunction function, ParsedKeybind keybind) {
        if (keybind.Key == null) {
            Logger.GetSawmill("opendream.macro").Warning($"Invalid keybind: {keybind}");
            return null;
        }

        return new KeyBindingRegistration() {
            BaseKey = keybind.Key.Value,
            Function = function,
            Mod1 = keybind.Shift ? Key.Shift : Key.Unknown,
            Mod2 = keybind.Ctrl ? Key.Control : Key.Unknown,
            Mod3 = keybind.Alt ? Key.Alt : Key.Unknown,
        };
    }
}
