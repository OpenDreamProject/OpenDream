using BenchmarkDotNet.Configs;
using OpenDreamRuntime.Objects;
using Robust.Shared.Analyzers;

namespace OpenDreamRuntime.Benchmark.Objects;

[Virtual]
[MemoryDiagnoser]
[CategoriesColumn]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class DreamObjectVariablesBench {
    [Params(4, 8, 16, 64)]
    public int VariableCount { get; set; }

    private string[] _names = [];
    private string[] _lookupNames = [];
    private DreamObjectVariables _variables;
    private Dictionary<string, DreamValue> _dictionary = new();

    [GlobalSetup]
    public void Setup() {
        _names = Enumerable.Range(0, VariableCount).Select(index => $"var{index}").ToArray();
        // Lookups use other string instances than the stored names, so every match compares contents
        _lookupNames = _names.Select(name => new string(name.AsSpan())).ToArray();

        _variables = default;
        _dictionary = new Dictionary<string, DreamValue>(4);
        for (var index = 0; index < VariableCount; index++) {
            _variables.Set(_names[index], new DreamValue(index), out _);
            _dictionary[_names[index]] = new DreamValue(index);
        }
    }

    [Benchmark(Baseline = true), BenchmarkCategory("Read")]
    public float DictionaryRead() {
        var sum = 0f;
        foreach (var name in _lookupNames) {
            _dictionary.TryGetValue(name, out var value);
            sum += value.UnsafeGetValueAsFloat();
        }

        return sum;
    }

    [Benchmark, BenchmarkCategory("Read")]
    public float VariablesRead() {
        var sum = 0f;
        foreach (var name in _lookupNames) {
            _variables.TryGetValue(name, out var value);
            sum += value.UnsafeGetValueAsFloat();
        }

        return sum;
    }

    [Benchmark(Baseline = true), BenchmarkCategory("Overwrite")]
    public void DictionaryOverwrite() {
        foreach (var name in _lookupNames)
            _dictionary[name] = DreamValue.True;
    }

    [Benchmark, BenchmarkCategory("Overwrite")]
    public void VariablesOverwrite() {
        foreach (var name in _lookupNames)
            _variables.Set(name, DreamValue.True, out _);
    }

    [Benchmark(Baseline = true), BenchmarkCategory("Fill")]
    public Dictionary<string, DreamValue> DictionaryFill() {
        var dictionary = new Dictionary<string, DreamValue>(4);
        foreach (var name in _names)
            dictionary[name] = DreamValue.True;

        return dictionary;
    }

    [Benchmark, BenchmarkCategory("Fill")]
    public DreamObjectVariables VariablesFill() {
        DreamObjectVariables variables = default;
        foreach (var name in _names)
            variables.Set(name, DreamValue.True, out _);

        return variables;
    }
}
