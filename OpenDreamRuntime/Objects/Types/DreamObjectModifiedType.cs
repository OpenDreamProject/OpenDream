using System.Text.Json;
using DMCompiler.Bytecode;
using OpenDreamRuntime.Procs;

namespace OpenDreamRuntime.Objects.Types;

public sealed class DreamObjectModifiedType(DreamObjectDefinition objectDefinition) : DreamObject(objectDefinition) {
    public override bool ShouldCallNew => false;

    public TreeEntry? BaseType { get; private set; }
    public Dictionary<string, object?>? Overrides { get; private set; }

    public override void Initialize(DreamProcArguments args) {
        base.Initialize(args);

        if (args.GetArgument(0).TryGetValueAsType(out var baseType))
            BaseType = baseType;
        if (args.GetArgument(1).TryGetValueAsString(out var overridesJson))
            Overrides = JsonSerializer.Deserialize<Dictionary<string, object?>>(overridesJson);
    }

    public override string GetDisplayName(StringFormatEncoder.FormatSuffix? article = null, ProcState? state = null) {
        return string.Empty;
    }
}
