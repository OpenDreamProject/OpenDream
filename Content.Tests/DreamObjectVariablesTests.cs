using System;
using NUnit.Framework;
using OpenDreamRuntime;
using OpenDreamRuntime.Objects;

namespace Content.Tests;

[TestFixture]
public sealed class DreamObjectVariablesTests {
    private const int VariableCount = 40;

    [TestCase(2)]
    [TestCase(5)]
    [TestCase(16)]
    [TestCase(64)]
    public void KeepsEveryValueAtAnyArrayLimit(int arrayLimit) {
        var defaultLimit = DreamObjectVariables.MaxArrayEntries;
        DreamObjectVariables.MaxArrayEntries = arrayLimit;
        try {
            DreamObjectVariables variables = default;
            for (var index = 0; index < VariableCount; index++) {
                Assert.That(variables.Set($"var{index}", new DreamValue(index), out _), Is.False, $"var{index} reported as already set");

                for (var earlier = 0; earlier <= index; earlier++) {
                    // A different string instance, as a proc's lookup would use
                    var lookupName = new string($"var{earlier}".AsSpan());
                    Assert.That(variables.TryGetValue(lookupName, out var stored), Is.True, $"var{earlier} lost after setting var{index}");
                    Assert.That(stored.UnsafeGetValueAsFloat(), Is.EqualTo(earlier));
                }
            }

            for (var index = 0; index < VariableCount; index++) {
                Assert.That(variables.Set($"var{index}", new DreamValue(index + 1000), out var replaced), Is.True);
                Assert.That(replaced.UnsafeGetValueAsFloat(), Is.EqualTo(index));
            }

            Assert.That(variables.TryGetValue("var7", out var overwritten), Is.True);
            Assert.That(overwritten.UnsafeGetValueAsFloat(), Is.EqualTo(1007));
            Assert.That(variables.TryGetValue("missing", out _), Is.False);
        } finally {
            DreamObjectVariables.MaxArrayEntries = defaultLimit;
        }
    }
}
