using System.Linq;

namespace OpenDreamRuntime.Objects.Types;

// proc args list
internal sealed class ProcArgsList(DreamObjectDefinition listDef, ProcState state) : DreamList(listDef) {
    public override DreamValue GetElement(DreamValue key) {
        if (!key.TryGetValueAsInteger(out var index))
            throw new DMException($"Invalid index into args list: {key}");
        if (index < 1 || index > state.ArgumentCount)
            throw new DMException($"Out of bounds index on args list: {index}");

        var value = state.GetArguments()[index - 1];
        value.IncRef();
        return value;
    }

    [Obsolete("Deprecated. Use Enumerate() or ToArray() instead.")]
    public override List<DreamValue> CopyKeys() {
        return Enumerate().ToList();
    }

    public override IEnumerable<DreamValue> Enumerate() {
        for (int i = 0; i < state.ArgumentCount; i++)
            yield return state.GetArguments()[i];
    }

    public override void Set(DreamValue key, DreamValue value, bool allowGrowth = false) {
        if (!key.TryGetValueAsInteger(out var index))
            throw new DMException($"Invalid index into args list: {key}");
        if (index < 1 || index > state.ArgumentCount)
            throw new DMException($"Out of bounds index on args list: {index}");

        state.SetArgument(index - 1, value);
    }

    public override void Add(DreamValue value) {
        throw new DMException("Cannot add new values to args list");
    }

    public override void Remove(DreamValue value) {
        throw new DMException("Cannot remove values to args list");
    }

    public override void Cut(int start = 1, int end = 0) {
        throw new DMException("Cannot cut args list");
    }

    public override int GetLength() {
        return state.ArgumentCount;
    }
}
