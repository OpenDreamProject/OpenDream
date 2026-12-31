namespace OpenDreamRuntime.Objects;

public sealed class ModifiedType(int id, TreeEntry baseType) {
    public readonly int Id = id;
    public readonly TreeEntry BaseType = baseType;
    public DreamObjectDefinition ObjectDefinition = default!;

    public override string ToString() {
        return $"{BaseType.Path}{{...}}";
    }
}
