using System.Diagnostics.CodeAnalysis;
using OpenDreamRuntime.Procs;
using System.Runtime.CompilerServices;
using DMCompiler.Bytecode;
using JetBrains.Annotations;
using OpenDreamRuntime.Map;
using OpenDreamRuntime.Objects.Types;
using OpenDreamRuntime.Rendering;
using OpenDreamRuntime.Resources;
using OpenDreamShared.Dream;
using Robust.Server.GameObjects;
using Robust.Server.GameStates;
using Robust.Shared.Serialization.Manager;
using Robust.Shared.Utility;

namespace OpenDreamRuntime.Objects;

[Virtual]
public class DreamObject {
    public DreamObjectDefinition ObjectDefinition;

    [Access(typeof(DreamObject))]
    public bool Deleting, Deleted;

    public readonly uint RefId;

    [Access(typeof(DreamObject))]
    public int RefCount = 1; // Starts at 1 because the code creating us is considered to hold a ref to us now

    public virtual bool ShouldCallNew => true;

    /// <summary>
    ///     Whether this object gets deleted once nothing references it anymore.
    ///     Objects that opt out are still reference counted, they just never die of their own accord;
    ///     an explicit del() still deletes them.
    /// </summary>
    public virtual bool ShouldGarbageCollect => true;

    // Shortcuts to IoC dependencies & entity systems
    protected DreamManager DreamManager => ObjectDefinition.DreamManager;
    protected DreamRefManager DreamRefManager => ObjectDefinition.DreamRefManager;
    protected DreamObjectTree ObjectTree => ObjectDefinition.ObjectTree;
    protected AtomManager AtomManager => ObjectDefinition.AtomManager;
    protected IDreamMapManager DreamMapManager => ObjectDefinition.DreamMapManager;
    protected SharedMapSystem MapManager => ObjectDefinition.MapManager;
    protected DreamResourceManager DreamResourceManager => ObjectDefinition.DreamResourceManager;
    protected WalkManager WalkManager => ObjectDefinition.WalkManager;
    protected IEntityManager EntityManager => ObjectDefinition.EntityManager;
    protected ISerializationManager SerializationManager => ObjectDefinition.SerializationManager;
    protected ServerAppearanceSystem? AppearanceSystem => ObjectDefinition.AppearanceSystem;
    protected TransformSystem? TransformSystem => ObjectDefinition.TransformSystem;
    protected PvsOverrideSystem? PvsOverrideSystem => ObjectDefinition.PvsOverrideSystem;
    protected MetaDataSystem? MetaDataSystem => ObjectDefinition.MetaDataSystem;
    protected ServerVerbSystem? VerbSystem => ObjectDefinition.VerbSystem;
    protected ServerDreamParticlesSystem? ParticlesSystem => ObjectDefinition.ParticlesSystem;

    protected Dictionary<string, DreamValue>? Variables;

#if TOOLS
    protected ProfilerMemory? TracyMemoryId;
#endif

    //handle to the list of vars on this object so that it's only created once and refs to object.vars are consistent
    private DreamListVars? _varsList;

    private string? Tag {
        get;
        set {
            // Even if we're setting it to the same string we still need to remove it
            if (!string.IsNullOrEmpty(field)) {
                var list = DreamRefManager.Tags[field];

                if (list.Count > 1) {
                    list.Remove(this);
                } else {
                    DreamRefManager.Tags.Remove(field);
                }
            }

            field = value;

            // Now we add it (if it's a string)
            if (!string.IsNullOrEmpty(field)) {
                if (DreamRefManager.Tags.TryGetValue(field, out var list)) {
                    list.Add(this);
                } else {
                    var newList = new List<DreamObject> {
                        this
                    };

                    DreamRefManager.Tags.Add(field, newList);
                }
            }
        }
    }

    public DreamObject(DreamObjectDefinition objectDefinition) {
        ObjectDefinition = objectDefinition;
        RefId = DreamRefManager.GetRef(this);

#if TOOLS
        //if it's not null, subclasses have done their own allocation
        TracyMemoryId ??= Profiler.BeginMemoryZone((ulong)(Unsafe.SizeOf<DreamObject>() + ObjectDefinition.Variables.Count * Unsafe.SizeOf<DreamValue>()), "/datum");
#endif
    }

    public virtual void Initialize(DreamProcArguments args) {
        // For subtypes to implement
    }

    protected virtual void HandleDeletion() {
        // Remove the locate()-able reference to this object
        // Freeing up the slot for later reuse, as well as the .NET hard ref
        DreamRefManager.DeleteRef(RefId);

        if (Variables != null) {
            foreach (var varValue in Variables.Values) {
                varValue.DecRef();
            }
        }

        //we release all relevant information, making this a very tiny object
        Tag = null;
        Deleted = true;
        Variables = null;
        _varsList?.DecRef();
        _varsList?.Delete();
        _varsList = null;

        ObjectDefinition = null!;

#if TOOLS
        TracyMemoryId?.ReleaseMemory();
#endif
    }

    public void IncRef() {
        if (Deleted || Deleting)
            return;

        RefCount++;
    }

    public void DecRef() {
        if (Deleted || Deleting)
            return;

        RefCount--;
        if (RefCount == 0 && ShouldGarbageCollect)
            Delete();
    }

    /// <summary>
    ///     Del() the object, cleaning up its variables and refs to allow the .NET GC to collect it.
    /// </summary>
    public void Delete() {
        if (Deleting || Deleted)
            return;

        Deleting = true;
        if (TryGetProc("Del", out var delProc)) {
            // Don't bother running Del() if there's no code in it
            var datumBaseProc = delProc is DMProc { Bytecode.Length: 0 };
            if (!datumBaseProc) {
                DreamThread.Run(delProc, this, null).Dispose();
            }
        }

        HandleDeletion();
    }

    public bool IsSubtypeOf(TreeEntry ancestor) {
        if (Deleted) //null deref protection, deleted objects don't have ObjectDefinition anymore
            return false;
        return ObjectDefinition.IsSubtypeOf(ancestor);
    }

    #region Variables

    public virtual bool IsSaved(string name) {
        return ObjectDefinition.Variables.ContainsKey(name)
               && !ObjectDefinition.GlobalVariables.ContainsKey(name)
               && !(ObjectDefinition.ConstVariables is not null && ObjectDefinition.ConstVariables.Contains(name))
               && !(ObjectDefinition.TmpVariables is not null && ObjectDefinition.TmpVariables.Contains(name));
    }

    public bool HasVariable(string name) {
        DebugTools.Assert(!Deleted, "Cannot call HasVariable() on a deleted object");

        return ObjectDefinition.HasVariable(name);
    }

    [MustDisposeResource]
    public DreamValue GetVariable(string name) {
        DebugTools.Assert(!Deleted, "Cannot call GetVariable() on a deleted object");

        if (TryGetVariable(name, out var variableValue)) {
            return variableValue;
        } else {
            throw new KeyNotFoundException($"Variable {name} doesn't exist");
        }
    }

    public IEnumerable<string> GetVariableNames() {
        DebugTools.Assert(!Deleted, "Cannot call GetVariableNames() on a deleted object");

        return ObjectDefinition.Variables.Keys;
    }

    /// <param name="varName">Name of the variable to attempt to read</param>
    /// <param name="value">The value of the var if it exists. The caller owns a new reference to it, and must <see cref="DreamValue.DecRef"/> when finished with it.</param>
    /// <returns>True if the var existed</returns>
    protected virtual bool TryGetVar(string varName, [MustDisposeResource] out DreamValue value) {
        switch (varName) {
            case "type":
                value = new(ObjectDefinition.TreeEntry);
                return true;
            case "parent_type":
                if (ObjectDefinition.Parent != null)
                    value = new(ObjectDefinition.Parent.TreeEntry);
                else
                    value = DreamValue.Null;

                return true;
            case "vars":
                _varsList ??= new DreamListVars(ObjectTree.List.ObjectDefinition, this);
                _varsList.IncRef();
                value = new(_varsList);
                return true;
            case "tag":
                value = (Tag != null) ? new(Tag) : DreamValue.Null;
                return true;
            default:
                var success = (Variables?.TryGetValue(varName, out value) is true) ||
                               (ObjectDefinition.Variables.TryGetValue(varName, out value)) ||
                               (ObjectDefinition.GlobalVariables.TryGetValue(varName, out var globalIndex)) && ObjectDefinition.DreamManager.Globals.TryGetValue(globalIndex, out value);

                value.IncRef();
                return success;
        }
    }

    protected virtual void SetVar(string varName, DreamValue value) {
        switch (varName) {
            case "type":
            case "parent_type":
            case "vars":
                throw new DMException($"Cannot set var \"{varName}\"");
            case "tag":
                value.TryGetValueAsString(out var newTag);

                Tag = newTag;
                break;
            default:
                if (ObjectDefinition.ConstVariables is not null && ObjectDefinition.ConstVariables.Contains(varName))
                    throw new DMException($"Cannot set const var \"{varName}\" on {ObjectDefinition.Type}");
                if (!ObjectDefinition.Variables.ContainsKey(varName))
                    throw new DMException($"Cannot set var \"{varName}\" on {ObjectDefinition.Type}");

                SetVariableValue(varName, value);
                break;
        }
    }

    public bool TryGetVariable(string name, [MustDisposeResource] out DreamValue variableValue) {
        DebugTools.Assert(!Deleted, "Cannot call TryGetVariable() on a deleted object");

        return TryGetVar(name, out variableValue);
    }

    /// <summary>
    /// Handles setting a variable, and special behavior by calling OnVariableSet()
    /// </summary>
    public void SetVariable(string name, DreamValue value) {
        DebugTools.Assert(!Deleted, "Cannot call SetVariable() on a deleted object");

        SetVar(name, value);
    }

    /// <summary>
    /// Directly sets a variable's value, bypassing any special behavior
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetVariableValue(string name, DreamValue value) {
        DebugTools.Assert(!Deleted, "Cannot call SetVariableValue() on a deleted object");

        Variables ??= new(4);
        value.IncRef();
        if (Variables.TryGetValue(name, out var oldValue))
            oldValue.DecRef();
        Variables[name] = value;
    }

    #endregion Variables

    #region Proc Helpers

    public DreamProc GetProc(string procName) {
        DebugTools.Assert(!Deleted, "Cannot call GetProc() on a deleted object");

        return ObjectDefinition.GetProc(procName);
    }

    public bool TryGetProc(string procName, [NotNullWhen(true)] out DreamProc? proc) {
        DebugTools.Assert(!Deleted, "Cannot call TryGetProc() on a deleted object");

        return ObjectDefinition.TryGetProc(procName, out proc);
    }

    public void InitSpawn([HandlesResourceDisposal] DreamProcArguments creationArguments) {
        if (ObjectDefinition.NoConstructors) {
            // Skip thread spinup.
            Initialize(creationArguments);
            creationArguments.Dispose();
            return;
        }

        var thread = new DreamThread("new " + ObjectDefinition.Type);
        var procState = InitProc(thread, null, creationArguments);

        thread.PushProcState(procState);
        thread.Resume().Dispose();
    }

    public ProcState InitProc(DreamThread thread, DreamObject? usr, [HandlesResourceDisposal] DreamProcArguments arguments) {
        DebugTools.Assert(!Deleted, "Cannot call InitProc() on a deleted object");

        if (!InitDreamObjectState.Pool.TryPop(out var state)) {
            state = new InitDreamObjectState(ObjectDefinition.DreamManager, ObjectDefinition.ObjectTree);
        }

        state.Initialize(thread, this, usr, arguments);
        return state;
    }

    [MustDisposeResource]
    public DreamValue SpawnProc(string procName, DreamObject? usr = null, params DreamValue[] arguments) {
        DebugTools.Assert(!Deleted, "Cannot call SpawnProc() on a deleted object");

        var proc = GetProc(procName);
        return DreamThread.Run(proc, this, usr, arguments);
    }

    #endregion Proc Helpers

    #region Name Helpers

    // This could probably be placed elsewhere. Not sure where tho
    /// <returns>true if \proper noun formatting should be used, false if \improper</returns>
    public static bool StringIsProper(string str) {
        if (str.Length == 0)
            return true;
        if (StringFormatEncoder.Decode(str[0], out var properMaybe)) {
            switch (properMaybe) {
                case StringFormatEncoder.FormatSuffix.Proper:
                    return true;
                case StringFormatEncoder.FormatSuffix.Improper:
                    return false;
            }
        }

        if (char.IsWhiteSpace(str[0])) // NOTE: This might result in slightly different behaviour (since C# may be more unicode-friendly about what "whitespace" means)
            return true;
        return char.IsUpper(str[0]);
    }

    public static bool StringStartsWithVowel(string str) {
        if (str.Length == 0)
            return false;
        return str[0] switch {
            'a' or 'A' or 'e' or 'E' or 'i' or 'I' or 'o' or 'O' or 'u' or 'U' => true,
            _ => false,
        };
    }

    /// <summary>
    /// Get the article.
    /// </summary>
    /// <param name="article">The article to apply.</param>
    /// <param name="name">The raw name (optionally with propriety code) to apply the article to.</param>
    /// <param name="gender">The gender of the atom, or null if not an atom.</param>
    /// <returns></returns>
    public static string GetArticle(StringFormatEncoder.FormatSuffix article, string name, string? gender) {
        bool isProper = StringIsProper(name);
        name = StringFormatDecoder.RemoveFormatting(name);
        return (isProper, article, gender) switch {
            // If proper: always nothing.
            (true, _, _) => "",
            // Default: genderless datums are nothing, atoms are \the.
            // Lowercase chosen because `json_encode` acts this way.
            (false, StringFormatEncoder.FormatSuffix.StringifyWithArticle, null) => "",
            (false, StringFormatEncoder.FormatSuffix.StringifyWithArticle, _) => "the ",
            // \The
            (false, StringFormatEncoder.FormatSuffix.UpperDefiniteArticle, _) => "The ",
            // \the
            (false, StringFormatEncoder.FormatSuffix.LowerDefiniteArticle, _) => "the ",
            // \A, \An
            (false, StringFormatEncoder.FormatSuffix.UpperIndefiniteArticle, "plural") => "Some ",
            (false, StringFormatEncoder.FormatSuffix.UpperIndefiniteArticle, _) => StringStartsWithVowel(name) ? "An " : "A ",
            // \a, \an
            (false, StringFormatEncoder.FormatSuffix.LowerIndefiniteArticle, "plural") => "some ",
            (false, StringFormatEncoder.FormatSuffix.LowerIndefiniteArticle, _) => StringStartsWithVowel(name) ? "an " : "a ",
            _ => "",
        };
    }

    public string GetArticle(StringFormatEncoder.FormatSuffix article, ProcState? state = null) {
        return GetArticle(article, GetRawName(state), GetGender());
    }

    /// <summary>
    /// Get the display name of this object, WITH ALL FORMATTING EVALUATED OR REMOVED!
    /// </summary>
    public virtual string GetDisplayName(StringFormatEncoder.FormatSuffix? article = null, ProcState? state = null) {
        var name = GetRawName(state);
        var articleStr = article is { } article2 ? GetArticle(article2, name, GetGender()) : "";
        return $"{articleStr}{StringFormatDecoder.RemoveFormatting(name)}";
    }

    /// <summary>
    /// Returns the name of this object with no formatting evaluated.
    /// </summary>
    private string GetRawName(ProcState? state = null) {
        // Try operator"".
        if (state is { } parent && TryExecuteOperatorOverload(parent, "operator\"\"", new(), out var result)) {
            using var _ = result;
            if (result.TryGetValueAsString(out var name2)) {
                return name2;
            }
        }

        // Try `name` var, which internally dispatches to AtomManager if appropriate.
        if (TryGetVariable("name", out DreamValue nameVar)) {
            using var _ = nameVar;
            if (nameVar.TryGetValueAsString(out var nameVarStr)) {
                return nameVarStr;
            }
        }

        // Return typepath.
        return ObjectDefinition.Type;
    }

    public string? GetGender() {
        if (TryGetVariable("gender", out DreamValue genderVar)) {
            genderVar.TryGetValueAsString(out var gender);
            genderVar.Dispose();
            return gender;
        }

        return null;
    }

    #endregion Name Helpers

    #region Operators

    // +
    [MustDisposeResource]
    public virtual DreamValue OperatorAdd(DreamValue b, DMProcState state) {
        if (TryExecuteOperatorOverload(state, "operator+", new DreamProcArguments(b), out var result))
            return result;

        throw new InvalidOperationException($"Addition cannot be done between {this} and {b}");
    }

    // +=
    [MustDisposeResource]
    public virtual DreamValue OperatorAppend(DreamValue b) {
        throw new InvalidOperationException($"Cannot append {b} to {this}");
    }

    [MustDisposeResource]
    public virtual DreamValue OperatorAppendRef(DreamValue b, DMProcState state) {
        var args = new DreamProcArguments(b);
        if (TryExecuteOperatorOverload(state, "operator+=", args, out var result, dotIsSrc: true))
            return result;
        if (TryExecuteOperatorOverload(state, "operator+", args, out result))
            return result;

        return OperatorAppend(b);
    }

    // -
    [MustDisposeResource]
    public virtual DreamValue OperatorSubtract(DreamValue b, DMProcState state) {
        if (TryExecuteOperatorOverload(state, "operator-", new DreamProcArguments(b), out var result))
            return result;

        throw new InvalidOperationException($"Subtraction cannot be done between {this} and {b}");
    }

    // Unary -
    [MustDisposeResource]
    public virtual DreamValue OperatorNegate(DMProcState state) {
        if (TryExecuteOperatorOverload(state, "operator-", new DreamProcArguments(), out var result))
            return result;

        return new DreamValue(0);
    }

    // -=
    [MustDisposeResource]
    public virtual DreamValue OperatorRemove(DreamValue b) {
        throw new InvalidOperationException($"Cannot remove {b} from {this}");
    }

    [MustDisposeResource]
    public virtual DreamValue OperatorRemoveRef(DreamValue b, DMProcState state) {
        var args = new DreamProcArguments(b);
        if (TryExecuteOperatorOverload(state, "operator-=", args, out var result, dotIsSrc: true))
            return result;
        if (TryExecuteOperatorOverload(state, "operator-", args, out result))
            return result;

        return OperatorRemove(b);
    }

    // *
    [MustDisposeResource]
    public virtual DreamValue OperatorMultiply(DreamValue b, DMProcState state) {
        if (TryExecuteOperatorOverload(state, "operator*", new DreamProcArguments(b), out var result))
            return result;

        throw new InvalidOperationException($"Multiplication cannot be done between {this} and {b}");
    }

    // *=
    [MustDisposeResource]
    public virtual DreamValue OperatorMultiplyRef(DreamValue b, DMProcState state) {
        var args = new DreamProcArguments(b);
        if (TryExecuteOperatorOverload(state, "operator*=", args, out var result, dotIsSrc: true))
            return result;

        return OperatorMultiply(b, state);
    }

    // /
    [MustDisposeResource]
    public virtual DreamValue OperatorDivide(DreamValue b, DMProcState state) {
        if (TryExecuteOperatorOverload(state, "operator/", new DreamProcArguments(b), out var result))
            return result;

        throw new InvalidOperationException($"Division cannot be done between {this} and {b}");
    }

    // /=
    [MustDisposeResource]
    public virtual DreamValue OperatorDivideRef(DreamValue b, DMProcState state) {
        var args = new DreamProcArguments(b);
        if (TryExecuteOperatorOverload(state, "operator/=", args, out var result, dotIsSrc: true))
            return result;

        return OperatorDivide(b, state);
    }

    // |
    [MustDisposeResource]
    public virtual DreamValue OperatorOr(DreamValue b, DMProcState state) {
        if (TryExecuteOperatorOverload(state, "operator|", new(b), out var result))
            return result;

        throw new InvalidOperationException($"Cannot or {this} and {b}");
    }

    // |=
    [MustDisposeResource]
    public virtual DreamValue OperatorCombine(DreamValue b, DMProcState state) {
        if (TryExecuteOperatorOverload(state, "operator|=", new(b), out var result, dotIsSrc: true))
            return result;

        return OperatorOr(b, state);
    }

    // &
    [MustDisposeResource]
    public virtual DreamValue OperatorAnd(DreamValue b, DMProcState state) {
        if (TryExecuteOperatorOverload(state, "operator&", new(b), out var result))
            return result;

        throw new InvalidOperationException($"Cannot and {this} and {b}");
    }

    // &=
    [MustDisposeResource]
    public virtual DreamValue OperatorMask(DreamValue b, DMProcState state) {
        if (TryExecuteOperatorOverload(state, "operator&=", new(b), out var result, dotIsSrc: true))
            return result;

        return OperatorAnd(b, state);
    }

    // ~
    [MustDisposeResource]
    public virtual DreamValue OperatorNot(DMProcState state) {
        if (TryExecuteOperatorOverload(state, "operator~", new(), out var result))
            return result;

        return new(16777215);
    }

    // ~=
    [MustDisposeResource]
    public virtual DreamValue OperatorEquivalent(DreamValue b) {
        if (!b.TryGetValueAsDreamObject(out var bObject))
            return DreamValue.False;

        return Equals(bObject) ? DreamValue.True : DreamValue.False;
    }

    // << statement
    public virtual void OperatorOutput(DreamValue b) {
        throw new InvalidOperationException($"Cannot output {b} to {this}");
    }

    // []
    [MustDisposeResource]
    public virtual DreamValue OperatorIndex(DreamValue index, DMProcState state) {
        if (TryExecuteOperatorOverload(state, "operator[]", new DreamProcArguments(index), out var result))
            return result;

        throw new InvalidOperationException($"Cannot index {this} with {index}");
    }

    // []=
    public virtual void OperatorIndexAssign(DreamValue index, DMProcState state, DreamValue value) {
        if (TryExecuteOperatorOverload(state, "operator[]=", new DreamProcArguments(index, value), out var result)) {
            result.Dispose();
            return;
        }

        throw new InvalidOperationException($"Cannot assign {value} to index {index} of {this}");
    }

    #endregion Operators

    private bool TryExecuteOperatorOverload(
        ProcState parentState,
        string operatorName,
        [HandlesResourceDisposal] DreamProcArguments arguments,
        [MustDisposeResource] out DreamValue procResult,
        bool dotIsSrc = false) {
        if (!TryGetProc(operatorName, out var proc)) {
            arguments.Dispose();
            procResult = default;
            return false;
        }

        var thread = parentState.Thread;
        var operatorProcState = proc.CreateState(thread, this, parentState.Usr, arguments);
        operatorProcState.WaitFor = false;

        if (dotIsSrc && operatorProcState is DMProcState dmProcState)
            dmProcState.SetReturn(new DreamValue(this));

        thread.PushProcState(operatorProcState);
        procResult = thread.ReentrantResume(parentState, out var resultStatus);

        switch (resultStatus) {
            case ProcStatus.Cancelled:
                // Throw DMError so parent .Resume() call also cancels cleanly.
                procResult.Dispose();
                procResult = default;
                throw new DMError("Re-entrant proc cancelled");
            case ProcStatus.Returned:
                // Normal behavior, proc finished executing.
                return true;
            default:
                // This means Deferred, most likely. Which shouldn't be possible,
                // as the proc state is WaitFor = false.
                throw new Exception($"Unexpected proc result from re-entrant operator: {resultStatus}");
        }
    }

    public override string ToString() {
        if (Deleted) {
            return "<deleted>";
        }

        string name = StringFormatDecoder.RemoveFormatting(GetRawName());
        if (!string.IsNullOrEmpty(name)) {
            return $"{ObjectDefinition.Type}{{name=\"{name}\"}}";
        }

        return ObjectDefinition.Type;
    }

    public override int GetHashCode() {
        return (int)RefId;
    }
}
