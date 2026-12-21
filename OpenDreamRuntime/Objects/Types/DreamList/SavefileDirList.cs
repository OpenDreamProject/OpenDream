using System.Linq;

namespace OpenDreamRuntime.Objects.Types;

// Savefile Dir List - always synced with Savefiles currentDir. Only stores keys.
public sealed class SavefileDirList(DreamObjectDefinition listDef, DreamObjectSavefile backedSaveFile) : DantomList(listDef, 0) {
    public override DreamValue GetElement(DreamValue key) {
        if (!key.TryGetValueAsInteger(out var index))
            throw new DMException($"Invalid index on savefile dir list: {key}");
        if (index < 1 || index > backedSaveFile.CurrentDir.Count)
            throw new DMException($"Out of bounds index on savefile dir list: {index}");
        return new DreamValue(backedSaveFile.CurrentDir.Keys.ElementAt(index - 1));
    }

    public override bool ContainsKey(DreamValue value) {
        return value.TryGetValueAsString(out var str) && backedSaveFile.CurrentDir.ContainsKey(str);
    }

    [Obsolete("Deprecated. Use Enumerate() or ToArray() instead.")]
    public override List<DreamValue> CopyKeys() {
        return Enumerate().ToList();
    }

    public override IEnumerable<DreamValue> Enumerate() {
        foreach (string value in backedSaveFile.CurrentDir.Keys.OrderBy(x => x, StringComparer.CurrentCulture))
            yield return new DreamValue(value);
    }

    public override void Set(DreamValue key, DreamValue value, bool allowGrowth = false) {
        if (!key.TryGetValueAsInteger(out var index))
            throw new DMException($"Invalid index on savefile dir list: {key}");
        if (!value.TryGetValueAsString(out var valueStr))
            throw new DMException($"Invalid value on savefile dir name: {value}");
        if (index < 1 || index > backedSaveFile.CurrentDir.Count)
            throw new DMException($"Out of bounds index on savefile dir list: {index}");

        backedSaveFile.RenameSavefileValue(backedSaveFile.CurrentDir.Keys.ElementAt(index - 1), valueStr);
    }

    public override void Add(DreamValue value) {
        if (!value.TryGetValueAsString(out var valueStr))
            throw new DMException($"Invalid value on savefile dir name: {value}");
        backedSaveFile.AddSavefileDir(valueStr);
    }

    public override void Remove(DreamValue value) {
        if (!value.TryGetValueAsString(out var valueStr))
            throw new DMException($"Invalid value on savefile dir name: {value}");
        backedSaveFile.RemoveSavefileValue(valueStr);
    }

    public override void Cut(int start = 1, int end = 0) {
        throw new DMException("Cannot cut savefile dir list"); //BYOND actually throws undefined proc for this
    }

    public override int GetLength() {
        return backedSaveFile.CurrentDir.Count;
    }
}
