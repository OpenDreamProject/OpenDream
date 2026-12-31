using System.Runtime.InteropServices;

namespace OpenDreamRuntime.Objects;

/// <summary>The variables an object has set on itself, in a short array while there are few and a dictionary once there are many</summary>
public struct DreamObjectVariables {
    private const int InitialCapacity = 4;
    /// <summary>How many variables an object keeps in its array before moving them to a dictionary, settable so a server can tune it</summary>
    public static int MaxArrayEntries { get; set; } = 16;

    private struct Entry {
        public string? Name;
        public DreamValue Value;
    }

    // Either an Entry[] or a Dictionary<string, DreamValue>, so objects keep a single reference field
    private object? _storage;

    public readonly bool TryGetValue(string name, out DreamValue value) {
        switch (_storage) {
            case Entry[] entries:
                foreach (ref readonly var entry in entries.AsSpan()) {
                    if (entry.Name == null)
                        break;

                    if (entry.Name == name) {
                        value = entry.Value;
                        return true;
                    }
                }

                break;
            case Dictionary<string, DreamValue> dictionary:
                return dictionary.TryGetValue(name, out value);
        }

        value = default;
        return false;
    }

    /// <summary>Stores a value, returning true and the value it replaced if the variable was already set</summary>
    public bool Set(string name, DreamValue value, out DreamValue replaced) {
        if (_storage is Dictionary<string, DreamValue> dictionary) {
            ref var stored = ref CollectionsMarshal.GetValueRefOrAddDefault(dictionary, name, out var wasSet);
            replaced = stored;
            stored = value;
            return wasSet;
        }

        var entries = (Entry[]?)_storage ?? new Entry[InitialCapacity];
        _storage = entries;

        var index = 0;
        for (; index < entries.Length; index++) {
            ref var entry = ref entries[index];
            if (entry.Name == null)
                break;

            if (entry.Name == name) {
                replaced = entry.Value;
                entry.Value = value;
                return true;
            }
        }

        replaced = default;
        if (index < entries.Length) {
            entries[index] = new Entry { Name = name, Value = value };
        } else if (entries.Length < MaxArrayEntries) {
            Array.Resize(ref entries, Math.Min(entries.Length * 2, MaxArrayEntries));
            entries[index] = new Entry { Name = name, Value = value };
            _storage = entries;
        } else {
            var promoted = new Dictionary<string, DreamValue>(entries.Length * 2);
            foreach (var entry in entries)
                promoted[entry.Name!] = entry.Value;

            promoted[name] = value;
            _storage = promoted;
        }

        return false;
    }

    public void Clear() {
        switch (_storage) {
            case Entry[] entries:
                foreach (ref readonly var entry in entries.AsSpan()) {
                    if (entry.Name == null)
                        break;

                    entry.Value.DecRef();
                }

                break;
            case Dictionary<string, DreamValue> dictionary:
                foreach (var storedValue in dictionary.Values)
                    storedValue.DecRef();

                break;
        }

        _storage = null;
    }
}
