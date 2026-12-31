using OpenDreamRuntime.Objects;
using OpenDreamRuntime.Objects.Types;
using Robust.Shared.Analyzers;

namespace OpenDreamRuntime.Benchmark.Objects.Types;

[Virtual]
[MemoryDiagnoser]
public class DreamListBench : RuntimeBench {
    private const int Count = 1024;

    private readonly DreamList[] _lists = new DreamList[Count];

    private DreamObjectTree _objectTree = default!;

    [GlobalSetup]
    public void Setup() => _objectTree = ObjectTree;

    [IterationCleanup]
    public void DeleteLists() {
        Server.WaitPost(() => {
            foreach (var list in _lists)
                list?.Delete();
        }).Wait();
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public void CreateEmpty() {
        for (var index = 0; index < Count; index++)
            _lists[index] = _objectTree.CreateList();
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public void CreateAndAddThree() {
        for (var index = 0; index < Count; index++) {
            var list = _objectTree.CreateList();
            list.Add(new DreamValue(1));
            list.Add(new DreamValue(2));
            list.Add(new DreamValue(3));
            _lists[index] = list;
        }
    }
}
