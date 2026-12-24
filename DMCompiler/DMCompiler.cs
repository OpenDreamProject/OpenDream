using DMCompiler.Bytecode;
using DMCompiler.Compiler.DM;
using DMCompiler.Compiler.DMM;
using DMCompiler.Compiler.DMPreprocessor;
using DMCompiler.DM;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DMCompiler.Compiler;
using DMCompiler.Compiler.DM.AST;
using DMCompiler.DM.Builders;
using DMCompiler.Json;
using DMCompiler.Optimizer;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace DMCompiler;

public class DMCompiler {
    private static readonly EnumerationOptions DirectorySearchOptions = new() {
        MatchCasing = MatchCasing.CaseInsensitive
    };

    public readonly HashSet<WarningCode> UniqueEmissions = new();
    public readonly List<string> CompilerMessages = new();
    public DMCompilerSettings Settings;
    public IReadOnlyCollection<string> ResourceDirectories => _resourceDirectories;

    internal readonly DMCodeTree DMCodeTree;
    internal readonly DMObjectTree DMObjectTree;
    internal readonly DMProc GlobalInitProc;
    internal readonly BytecodeOptimizer BytecodeOptimizer;
    internal DateTime CompileStartTime;

    private readonly Dictionary<WarningCode, ErrorLevel> _errorConfig;
    private readonly HashSet<string> _resourceDirectories = new();
    private string? _codeDirectory;
    private int _errorCount;
    private int _warningCount;

    internal bool HasErrors => _errorCount > 0;

    /// <summary>
    /// The subdirectories of every directory searched so far, by case-insensitive name.
    /// Makes the assumption that directories aren't changing mid-compile.
    /// </summary>
    private readonly Dictionary<string, ILookup<string, string>> _subdirectories = new();

    /// <summary>
    /// The files in every directory searched so far, by case-insensitive name.
    /// Makes the assumption that files aren't changing mid-compile.
    /// </summary>
    private readonly Dictionary<string, ILookup<string, string>> _directoryFiles = new();

    public DMCompiler() {
        DMCodeTree = new(this);
        DMObjectTree = new(this);
        GlobalInitProc = new(this, -1, DMObjectTree.Root, null);
        BytecodeOptimizer = new BytecodeOptimizer(this);
        _errorConfig = new Dictionary<WarningCode, ErrorLevel>(CompilerEmission.DefaultErrorConfig);
    }

    public bool Compile(DMCompilerSettings settings) => Compile(settings, out _);

    public bool Compile(DMCompilerSettings settings, [NotNullWhen(true)] out DreamCompiledJson? compiledDream) {
        if (CompileStartTime != default)
            throw new Exception("Create a new DMCompiler to compile again");

        Settings = settings;
        CompileStartTime = DateTime.Now;

        //TODO: Only use InvariantCulture where necessary instead of it being the default
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

#if DEBUG
        ForcedWarning("This compiler was compiled in the Debug .NET configuration. This will impact compile speed.");
#endif

        if (settings.SuppressUnimplementedWarnings)
            Emit(WarningCode.UnimplementedAccess, Location.Internal,
                "Unimplemented proc & var warnings are currently suppressed");

        if (settings.NoOpts)
            ForcedWarning("Compiler optimizations (const folding, peephole opts, etc.) are disabled via the \"--no-opts\" arg. This results in slower code execution and is not representative of OpenDream performance.");

        var preprocessor = Preprocess(this, settings.Files, settings.MacroDefines);
        var successfulCompile = false;
        compiledDream = null;
        if (preprocessor is not null && Compile(preprocessor)) {
            //Output file is the first file with the extension changed to .json
            string outputFile = Path.ChangeExtension(settings.Files[0], "json");
            List<DreamMapJson> maps = ConvertMaps(this, preprocessor.IncludedMaps);

            if (_errorCount == 0) {
                compiledDream = CompileToJson(maps, preprocessor.IncludedInterface, outputFile);
                var output = SaveJson(compiledDream, outputFile);

                if (_errorCount == 0) {
                    successfulCompile = true;
                    Console.WriteLine($"Compilation succeeded with {_warningCount} warnings");
                    Console.WriteLine(output);
                }
            }
        }

        if (!successfulCompile) {
            Console.WriteLine($"Compilation failed with {_errorCount} errors and {_warningCount} warnings");
        }

        TimeSpan duration = DateTime.Now - CompileStartTime;
        Console.WriteLine($"Total time: {duration:mm\\:ss}");

        return successfulCompile;
    }

    public void AddResourceDirectory(string dir, Location loc) {
        dir = dir.Replace('\\', Path.DirectorySeparatorChar);
        if (string.IsNullOrWhiteSpace(dir))
                dir = Path.GetFullPath(".");
        if (!Directory.Exists(dir)) {
            Emit(WarningCode.InvalidFileDirDefine, loc,
                $"Folder \"{Path.GetRelativePath(_codeDirectory ?? ".", dir)}\" does not exist");
            return;
        }

        _resourceDirectories.Add(dir);
    }

    /// <summary>
    /// Perform a case-insensitive search for a directory within a directory.
    /// Needed for case-sensitive filesystems which are common on Linux.
    /// </summary>
    /// <remarks>Each directory is only read from disk once.</remarks>
    /// <param name="directory">The directory to search within</param>
    /// <param name="searching">The name of the directory to find</param>
    internal string[] SearchDirectories(string directory, string searching) {
        if (!_subdirectories.TryGetValue(directory, out var subdirectories)) {
            subdirectories = LookupByName(Directory.GetDirectories(directory, "*", DirectorySearchOptions));
            _subdirectories.Add(directory, subdirectories);
        }

        return subdirectories[searching].ToArray();
    }

    /// <summary>
    /// Perform a case-insensitive search for a file within a directory.
    /// Needed for case-sensitive filesystems which are common on Linux.
    /// </summary>
    /// <remarks>Each directory is only read from disk once.</remarks>
    /// <param name="directory">The directory to search within</param>
    /// <param name="searching">The name of the file to find</param>
    internal string[] SearchFiles(string directory, string searching) {
        if (!_directoryFiles.TryGetValue(directory, out var files)) {
            files = LookupByName(Directory.GetFiles(directory, "*", DirectorySearchOptions));
            _directoryFiles.Add(directory, files);
        }

        return files[searching].ToArray();
    }

    private static ILookup<string, string> LookupByName(string[] paths) {
        return paths.ToLookup(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase);
    }

    private DMPreprocessor? Preprocess(DMCompiler compiler, List<string> files, Dictionary<string, string>? macroDefines) {
        DMPreprocessor? Build() {
            DMPreprocessor preproc = new DMPreprocessor(compiler, true);
            if (macroDefines != null) {
                foreach (var (key, value) in macroDefines) {
                    preproc.DefineMacro(key, value);
                }
            }

            // NB: IncludeFile pushes newly seen files to a stack, so push
            // them in reverse order to process them in forward order.
            for (var i = files.Count - 1; i >= 0; i--) {
                if (!File.Exists(files[i])) {
                    Console.WriteLine($"'{files[i]}' does not exist");
                    return null;
                }

                string? includeDir = Path.GetDirectoryName(files[i]);
                string fileName = Path.GetFileName(files[i]);

                preproc.IncludeFile(includeDir, fileName, false);
                if (includeDir is not null)
                    compiler.AddResourceDirectory(includeDir, Location.Internal);
            }

            // Adds the root of the DM project to FILE_DIR
            _codeDirectory = Path.GetDirectoryName(files[0]) ?? "";
            if (string.IsNullOrWhiteSpace(_codeDirectory))
                _codeDirectory = Path.GetFullPath(".");
            compiler.AddResourceDirectory(_codeDirectory, Location.Internal);

            string compilerDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty;
            string dmStandardDirectory = Path.Join(compilerDirectory, "DMStandard");

            // Push DMStandard to the top of the stack, prioritizing it.
            if (!Settings.NoStandard) {
                preproc.IncludeFile(dmStandardDirectory, "_Standard.dm", true);
            }

            return preproc;
        }

        if (Settings.DumpPreprocessor) {
            //Preprocessing is done twice because the output is used up when dumping it
            var preproc = Build();
            if (preproc != null) {
                var result = new StringBuilder();
                foreach (Token t in preproc) {
                    result.Append(t.Text);
                }

                string? outputDir = Path.GetDirectoryName(Settings.Files[0]);
                string outputPath = Path.Combine(outputDir ?? string.Empty, "preprocessor_dump.dm");

                File.WriteAllText(outputPath, result.ToString());
                Console.WriteLine($"Preprocessor output dumped to {outputPath}");
            }
        }

        return Build();
    }

    private bool Compile(IEnumerable<Token> preprocessedTokens) {
        DMLexer dmLexer = new DMLexer("<unknown>", preprocessedTokens);
        DMParser dmParser = new DMParser(this, dmLexer);

        VerbosePrint($"Parsing");
        DMASTFile astFile = dmParser.File();

        VerbosePrint($"Building code tree");
        DMCodeTreeBuilder dmCodeTreeBuilder = new(this);
        dmCodeTreeBuilder.BuildCodeTree(astFile);

        return _errorCount == 0;
    }

    /// <summary> Emits the given warning, according to its ErrorLevel as set in our config. </summary>
    /// <returns> True if the warning was an error, false if not.</returns>
    public bool Emit(WarningCode code, Location loc, string message) {
        if (!_errorConfig.TryGetValue(code, out var level)) {
            ForcedError(loc, $"Unknown warning code \"{code}\". Does it have a default error level? Emission: \"{message}\"");
            return true;
        }

        var emission = new CompilerEmission(level, code, loc, message);
        switch (emission.Level) {
            case ErrorLevel.Disabled:
                return false;
            case ErrorLevel.Notice:
                if (!Settings.NoticesEnabled)
                    return false;
                break;
            case ErrorLevel.Warning:
                ++_warningCount;
                break;
            case ErrorLevel.Error:
                ++_errorCount;
                break;
        }

        if (Settings.StoreMessages) {
            if (CompilerMessages.Count < 1000)
                CompilerMessages.Add(emission.ToString());
            else {
                Settings.StoreMessages = false;
                CompilerMessages.Add(new CompilerEmission(ErrorLevel.Warning, null,
                    "No longer storing error messages due to excessive error counts.").ToString());
            }
        }

        UniqueEmissions.Add(emission.Code);
        emission.WriteConsole();
        return level == ErrorLevel.Error;
    }

    /// <summary>
    /// To be used when the compiler MUST ALWAYS give an error. <br/>
    /// Completely ignores the warning configuration. Use wisely!
    /// </summary>
    public void ForcedError(Location loc, string message) {
        new CompilerEmission(ErrorLevel.Error, loc, message).WriteConsole();
        _errorCount++;
    }

    /// <summary>
    /// To be used when the compiler MUST ALWAYS give a warning. <br/>
    /// Completely ignores the warning configuration. Use wisely!
    /// </summary>
    public void ForcedWarning(string message) {
        new CompilerEmission(ErrorLevel.Warning, Location.Internal, message).WriteConsole();
        _warningCount++;
    }

    /// <inheritdoc cref="ForcedWarning(string)"/>
    public void ForcedWarning(Location loc, string message) {
        new CompilerEmission(ErrorLevel.Warning, loc, message).WriteConsole();
        _warningCount++;
    }

    public void UnimplementedWarning(Location loc, string message) {
        if (Settings.SuppressUnimplementedWarnings)
            return;

        Emit(WarningCode.UnimplementedAccess, loc, message);
    }

    public void UnsupportedWarning(Location loc, string message) {
        if (Settings.SuppressUnsupportedAccessWarnings)
            return;

        Emit(WarningCode.UnsupportedAccess, loc, message);
    }

    /// Print a message only if <see cref="DMCompilerSettings.Verbose"/> is true
    public void VerbosePrint([InterpolatedStringHandlerArgument("")] ref VerbosePrintStringHandler message) {
        if (!Settings.Verbose) return;

        Console.WriteLine(message.GetFormattedText());
    }

    private List<DreamMapJson> ConvertMaps(DMCompiler compiler, List<string> mapPaths) {
        List<DreamMapJson> maps = new();
        int zOffset = 0;

        foreach (string mapPath in mapPaths) {
            VerbosePrint($"Converting map {mapPath}");

            DMPreprocessor preprocessor = new DMPreprocessor(compiler, false);
            preprocessor.PreprocessFile(Path.GetDirectoryName(mapPath), Path.GetFileName(mapPath), false);

            DMLexer lexer = new DMLexer(mapPath, preprocessor);
            DMMParser parser = new DMMParser(this, lexer, zOffset);
            DreamMapJson map = parser.ParseMap();

            zOffset = Math.Max(zOffset + 1, map.MaxZ);
            maps.Add(map);
        }

        return maps;
    }

    private DreamCompiledJson? CompileToJson(List<DreamMapJson> maps, string? interfaceFile, string outputFile) {
        if (!string.IsNullOrWhiteSpace(interfaceFile) &&
                Path.GetDirectoryName(Path.GetFullPath(outputFile)) is { } interfaceDirectory) {
            interfaceFile = Path.GetRelativePath(interfaceDirectory, interfaceFile);
            DMObjectTree.Resources.Add(interfaceFile); // Ensure the DMF is included in the list of resources
        } else {
            interfaceFile = string.Empty;
        }

        var optionalErrors = new Dictionary<WarningCode, ErrorLevel>();
        foreach (var (code, level) in _errorConfig) {
            if (((int)code) is >= 4000 and <= 4999) {
                optionalErrors.Add(code, level);
            }
        }

        var jsonRep = DMObjectTree.CreateJsonRepresentation();
        var compiledDream = new DreamCompiledJson {
            Metadata = new DreamCompiledJsonMetadata { Version = OpcodeVerifier.GetOpcodesHash() },
            Strings = DMObjectTree.StringTable,
            Resources = DMObjectTree.Resources.ToArray(),
            Maps = maps,
            Interface = interfaceFile,
            Types = jsonRep.Item1,
            Procs = jsonRep.Item2,
            OptionalErrors = optionalErrors,
        };

        if (GlobalInitProc.AnnotatedBytecode.GetLength() > 0)
            compiledDream.GlobalInitProc = GlobalInitProc.GetJsonRepresentation();

        if (DMObjectTree.Globals.Count > 0) {
            GlobalListJson globalListJson = new GlobalListJson {
                GlobalCount = DMObjectTree.Globals.Count,
                Names = new(),
                Globals = new()
            };

            globalListJson.Names.EnsureCapacity(globalListJson.GlobalCount);

            // Approximate capacity (4/285 in tgstation, ~3%)
            globalListJson.Globals.EnsureCapacity((int)(DMObjectTree.Globals.Count * 0.03));

            for (int i = 0; i < DMObjectTree.Globals.Count; i++) {
                DMVariable global = DMObjectTree.Globals[i];
                globalListJson.Names.Add(global.Name);

                if (!global.TryAsJsonRepresentation(this, out var globalJson))
                    ForcedError(global.Value?.Location ?? Location.Unknown, $"Failed to serialize global {global.Name}");

                if (globalJson != null) {
                    globalListJson.Globals.Add(i, globalJson);
                }
            }

            compiledDream.Globals = globalListJson;
        }

        if (DMObjectTree.GlobalProcs.Count > 0) {
            compiledDream.GlobalProcs = DMObjectTree.GlobalProcs.Values.ToArray();
        }

        if (_errorCount == 0) {
            return compiledDream;
        }

        return null;
    }

    private string SaveJson(DreamCompiledJson? compiledDream, string outputFile) {
        // Successful serialization
        if (_errorCount == 0 && compiledDream != null) {
            using var outputFileHandle = File.Create(outputFile);

            try {
                JsonSerializer.Serialize(outputFileHandle, compiledDream,
                    new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault });

                return $"Saved to {outputFile}";
            } catch (Exception e) {
                Console.WriteLine($"Failed to save to {outputFile}: {e.Message}");
            }
        }

        return string.Empty;
    }

    public void SetPragma(WarningCode code, ErrorLevel level) {
        _errorConfig[code] = level;
    }
}

/// A custom interpolated string handler that helps prevent allocations in <see cref="DMCompiler.VerbosePrint"/> calls.
/// Formatted strings won't be constructed at all when <see cref="DMCompilerSettings.Verbose"/> is false.
[InterpolatedStringHandler]
public ref struct VerbosePrintStringHandler {
    private DefaultInterpolatedStringHandler _handler;
    private readonly bool _enabled;

    public VerbosePrintStringHandler(int literalLength, int formattedCount, DMCompiler compiler) {
        _enabled = compiler.Settings.Verbose;
        if (!_enabled)
            return;

        _handler = new DefaultInterpolatedStringHandler(literalLength, formattedCount);

        var duration = DateTime.Now - compiler.CompileStartTime;
        AppendLiteral(duration.ToString(@"mm\:ss\.fffffff"));
        AppendLiteral(": ");
    }

    public void AppendLiteral(string value) {
        if (_enabled)
            _handler.AppendLiteral(value);
    }

    public void AppendFormatted<T>(T value) {
        if (_enabled)
            _handler.AppendFormatted(value);
    }

    public string GetFormattedText() {
        return _enabled ? _handler.ToStringAndClear() : string.Empty;
    }
}

public struct DMCompilerSettings {
    public required List<string> Files;
    public bool SuppressUnimplementedWarnings = false;
    public bool SuppressUnsupportedAccessWarnings = false;
    public bool NoticesEnabled = false;
    public bool DumpPreprocessor = false;
    public bool NoStandard = false;
    public bool Verbose = false;
    public bool PrintCodeTree = false;
    public bool StoreMessages = false;

    public Dictionary<string, string>? MacroDefines = null;

    /// <summary> The value of the DM_VERSION macro </summary>
    public int DMVersion = 516;

    /// <summary> The value of the DM_BUILD macro </summary>
    public int DMBuild = 1655;

    /// <summary> Typechecking won't fail if the RHS type is "as anything" to ease migration, thus only emitting for explicit mismatches (e.g. "num" and "text") </summary>
    public bool SkipAnythingTypecheck = false;

    /// <summary> Disables compiler optimizations such as const-folding and peephole opts </summary>
    public bool NoOpts = false;

    public DMCompilerSettings() {
    }
}
