// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global

namespace DMCompiler.Json;

public sealed class DreamMapJson {
    public int MaxX { get; set; }
    public int MaxY { get; set; }
    public int MaxZ { get; set; }
    public Dictionary<string, CellDefinitionJson> CellDefinitions { get; set; } = new();
    public List<MapBlockJson> Blocks { get; set; } = new();
}

public sealed class CellDefinitionJson(string name) {
    public string Name { get; set; } = name;
    public MapObjectJson? Turf { get; set; }
    public MapObjectJson? Area { get; set; }
    public List<MapObjectJson> Objects { get; set; } = new();
}

public sealed class MapObjectJson(int type) {
    public int Type { get; set; } = type;
    public Dictionary<string, object?>? VarOverrides { get; set; }

    /// <summary>
    /// Which of <see cref="VarOverrides"/> are variables that the type's init proc sets, such as lists.
    /// They must be applied after it runs, or it would replace them with the type's own values.
    /// </summary>
    public HashSet<string>? InitProcVarOverrides { get; set; }

    public bool AddVarOverride(string varName, object? varValue) {
        VarOverrides ??= new();
        bool contained = VarOverrides.ContainsKey(varName);
        VarOverrides[varName] = varValue;
        return !contained;
    }

    public override bool Equals(object? obj) {
        return obj is MapObjectJson json &&
               Type == json.Type &&
               EqualityComparer<Dictionary<string, object?>>.Default.Equals(VarOverrides, json.VarOverrides);
    }

    public override int GetHashCode() {
        return HashCode.Combine(Type, VarOverrides);
    }
}

public sealed class MapBlockJson(int x, int y, int z) {
    public int X { get; set; } = x;
    public int Y { get; set; } = y;
    public int Z { get; set; } = z;
    public int Width { get; set; }
    public int Height { get; set; }
    public List<string> Cells { get; set; } = new();
}
