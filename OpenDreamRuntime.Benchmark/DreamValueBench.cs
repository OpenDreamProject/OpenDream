using Robust.Shared.Analyzers;

namespace OpenDreamRuntime.Benchmark;

[Virtual]
[MemoryDiagnoser]
public class DreamValueBench {
    private const int Count = 1024;

    private DreamValue[] _integers = [];
    private DreamValue[] _fractions = [];
    private DreamValue[] _strings = [];
    private DreamValue[] _stringCopies = [];

    [GlobalSetup]
    public void Setup() {
        var random = new Random(1234);
        _integers = new DreamValue[Count];
        _fractions = new DreamValue[Count];
        _strings = new DreamValue[Count];
        _stringCopies = new DreamValue[Count];

        for (var index = 0; index < Count; index++) {
            _integers[index] = new DreamValue(random.Next(-100000, 100000));
            _fractions[index] = new DreamValue(random.NextSingle() * 1000f);

            var text = $"value{random.Next(100)}";
            _strings[index] = new DreamValue(text);
            _stringCopies[index] = new DreamValue(new string(text.AsSpan()));
        }
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public int StringifyIntegers() => Stringify(_integers);

    [Benchmark(OperationsPerInvoke = Count)]
    public int StringifyFractions() => Stringify(_fractions);

    [Benchmark(OperationsPerInvoke = Count)]
    public int EqualsNumbers() => CountEqual(_integers, _fractions);

    [Benchmark(OperationsPerInvoke = Count)]
    public int EqualsStrings() => CountEqual(_strings, _stringCopies);

    private static int Stringify(DreamValue[] values) {
        var length = 0;
        foreach (var value in values)
            length += value.Stringify().Length;

        return length;
    }

    private static int CountEqual(DreamValue[] left, DreamValue[] right) {
        var equal = 0;
        for (var index = 0; index < left.Length; index++) {
            if (left[index].Equals(right[index]))
                equal++;
        }

        return equal;
    }
}
