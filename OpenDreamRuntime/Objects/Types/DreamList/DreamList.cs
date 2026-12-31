using System.Linq;
using JetBrains.Annotations;
using OpenDreamRuntime.Procs;

namespace OpenDreamRuntime.Objects.Types;

/// <summary>
/// The master class for list-like objects within the engine. Everything from the /list type to atom/var/vis_contents inherits from this type.
/// </summary>
/// <param name="listDef"></param>
public abstract class DreamList(DreamObjectDefinition listDef) : DreamObject(listDef) {
	public override bool ShouldCallNew => false;

	public virtual bool IsAssociative => false;

	/// <summary>
	/// Returns the flat contents of a list as an entire collection instead of enumeration. Some DreamList types can return direct references instead of a new collection.
	/// </summary>
	/// <returns>Either a direct reference to the internal backing List, or a new List from enumeration depending on the implementation.</returns>
	protected virtual List<DreamValue> GetKeysCollection() {
		return CopyKeys();
	}

    /// <summary>
    /// This takes a one-index Index and returns the key at that location, if any.
    /// </summary>
    [MustDisposeResource]
    public abstract DreamValue GetElement(DreamValue key);

    /// <summary>
    /// Returns an associated Value using the given Key, if present. IncRefs the returned element.
    /// </summary>
	public virtual bool TryGetElementByKey(DreamValue key, [MustDisposeResource] out DreamValue element) {
        element = default;
        return false;
	}

	/// <summary>
	/// Returns whether or not the given element exists within the first dimension of the list.
	/// </summary>
	public virtual bool ContainsKey(DreamValue element) {
        return Enumerate().Contains(element);
    }

	/// <summary>
	/// Returns the position of the given Element from within the Keys list.
	/// </summary>
	public virtual int FindIndex(DreamValue element, int start = 1, int end = 0) {
        throw new NotImplementedException($".Find() is not yet implemented on {GetType()}");
    }

	/// <summary>
	/// Returns if an element within the Keys list has an associated Value.
	/// </summary>
	public virtual bool ElementHasAssociation(DreamValue key) {
		return false;
	}

	/// <summary>
	/// Returns the number of elements in the 1-dimensional portion of the list.
	/// </summary>
	public abstract int GetLength();

	/// <summary>
	/// Returns an Array of the 1-dimensional list elements.
	/// </summary>
	public virtual DreamValue[] ToArray() {
		return Enumerate().ToArray();
	}

	/// <summary>
	/// Returns a new List containing the 1-dimensional elements of the list. Prefer EnumerateKeys() or ToArray() if possible.
	/// </summary>
	[Obsolete("Deprecated. Use Enumerate() or ToArray() instead.")]
	public abstract List<DreamValue> CopyKeys();

	/// <summary>
	/// Returns an IEnumerable of the 1-dimensional elements of the list.
	/// </summary>
	public abstract IEnumerable<DreamValue> Enumerate();

	/// <summary>
	/// Returns a dictionary of key-value associations. Does not copy or include any elements without associations.
	/// </summary>
	public virtual Dictionary<DreamValue, DreamValue> GetTightPairs() {
		if(!IsAssociative) {
			return new Dictionary<DreamValue, DreamValue>();
		}

		return EnumerateTightPairs().ToDictionary();
	}

	/// <summary>
	/// Returns a Dictionary of key-value pairs. Any elements without an association are associated with DreamValue.Null.
	/// </summary>
	public virtual Dictionary<DreamValue, DreamValue> GetLoosePairs() {
		return new(EnumerateLoosePairs());
	}

	/// <summary>
	/// Returns an enumerable of key-value associations. Elements without associations are included, associated with DreamValue.Null.
	/// </summary>
	public virtual IEnumerable<KeyValuePair<DreamValue, DreamValue>> EnumerateLoosePairs() {
        foreach (var key in Enumerate()) {
            if (TryGetElementByKey(key, out var associativeValue)) {
                associativeValue.Dispose();
                yield return new(key, associativeValue);
            } else {
                yield return new(key, DreamValue.Null);
            }
        }
	}

	/// <summary>
	/// Returns an enumerable of key-value associations. Elements without associations are excluded.
	/// </summary>
	public virtual IEnumerable<KeyValuePair<DreamValue, DreamValue>> EnumerateTightPairs() {
        return Enumerable.Empty<KeyValuePair<DreamValue, DreamValue>>();
	}

	/// <summary>
	/// Set a key-value pair within a list.
	/// </summary>
	public abstract void Set(DreamValue key, DreamValue value, bool allowGrowth = false);

	/// <summary>
	/// Set an element by numeric index. Unimplemented on most types of lists.
	/// </summary>
	public virtual void SetElementByIndex(DreamValue index, DreamValue element, bool allowGrowth = false) {
		throw new Exception($"Unable to index list of type {ObjectDefinition.Type}");
	}

	/// <summary>
	/// Adds an Element to the Keys list if present.
	/// </summary>
	public abstract void Add(DreamValue newElement);

	/// <summary>
	/// Removes an Element from the Keys list if present.
	/// </summary>
	public abstract void Remove(DreamValue element);

	/// <summary>
	/// Removes all elements from index Start (Inclusive) to End (Exclusive). End 0 will cut everything up to and including the final element.
	/// </summary>
	public virtual void Cut(int start = 1, int end = 0) {
        throw new DMException($"Cut() not implemented for type ({GetType().Name})");
    }

	public virtual void Insert(int index, DreamValue value) {
        throw new DMException($"Insert() not implemented for type ({GetType().Name})");
    }

	public virtual void Swap(int index1, int index2) {
        throw new DMException($"Swap() not implemented for type ({GetType().Name})");
    }

	/// <summary>
	/// Returns a shallow copy of the list (and associations) from index Start (Inclusive) to End (Exclusive) as a DreamList. End 0 will copy everything up to and including the final element.
	/// </summary>
	public virtual DantomList ToDantomList(int start = 1, int end = 0) {
		if (start == 0)
            ++start; //start being 0 and start being 1 are equivalent

		var keys = GetKeysCollection();
		if (end > keys.Count + 1 || start > keys.Count + 1)
			throw new DMException("list index out of bounds");

		if (end == 0)
			end = keys.Count + 1;

		if (end <= start)
			return new DantomList(ObjectDefinition, 0);

		List<DreamValue> copyValues = keys.GetRange(start - 1, end - start);
		Dictionary<DreamValue, DreamValue> associativeValues = GetTightPairs();

		Dictionary<DreamValue, DreamValue>? newAssociativeValues = null;
		if (IsAssociative) {
			newAssociativeValues = new(end - start);
			foreach (var key in copyValues) {
				if (associativeValues.TryGetValue(key, out var value))
					newAssociativeValues[key] = value;
			}
		}

		return new DantomList(ObjectDefinition, copyValues, newAssociativeValues);
	}

    protected override bool TryGetVar(string varName, out DreamValue value) {
        if (varName == "len") {
            value = new(GetLength());
            return true;
        }

        // Note that invalid vars on /list will give null and not error in BYOND
        // We don't replicate that
        return base.TryGetVar(varName, out value);
    }

    #region Operators

    public override DreamValue OperatorAdd(DreamValue b, DMProcState state) {
        DantomList listCopy = ToDantomList();

        if (b.TryGetValueAsDreamList(out var bList)) {
            foreach (DreamValue key in bList.Enumerate()) {
                if (bList.IsAssociative && bList.TryGetElementByKey(key, out var assocValue)) {
                    using (assocValue) {
                        listCopy.Set(key, assocValue);
                    }
                } else {
                    listCopy.Add(key);
                }
            }
        } else {
            listCopy.Add(b);
        }

        return new DreamValue(listCopy);
    }

    public override DreamValue OperatorAnd(DreamValue b, DMProcState state) {
        DreamList newList = state.Proc.ObjectTree.CreateList();
        Dictionary<DreamValue, DreamValue> associativeValues = GetTightPairs();
        b.TryGetValueAsDreamList(out DreamList? bList);
        Dictionary<DreamValue, int>? remainingValues = null;
        bool scalarAvailable = true;

        if (bList != null) {
            remainingValues = new Dictionary<DreamValue, int>(bList.GetLength());
            foreach (DreamValue value in bList.Enumerate()) {
                remainingValues.TryGetValue(value, out int count);
                remainingValues[value] = count + 1;
            }
        }

        // BYOND intersection retains min(left count, right count) occurrences in left-list order
        // associative values come from the retained left pair

        foreach (DreamValue value in Enumerate()) {
            bool retained;
            if (remainingValues != null) {
                retained = remainingValues.TryGetValue(value, out int count) && count > 0;
                if (retained)
                    remainingValues[value] = count - 1;
            } else {
                retained = scalarAvailable && value == b;
                if (retained)
                    scalarAvailable = false;
            }

            if (!retained)
                continue;

            newList.Add(value);
            if (associativeValues.TryGetValue(value, out DreamValue associatedValue))
                newList.Set(value, associatedValue);
        }

        return new DreamValue(newList);
    }

    public override DreamValue OperatorOr(DreamValue b, DMProcState state) {
        DantomList listCopy = ToDantomList();

        listCopy.OperatorCombine(b, state).DecRef(); // Same as "copy |= b"
        return new DreamValue(listCopy);
    }

    public override DreamValue OperatorCombine(DreamValue b, DMProcState state) {
        if (b.TryGetValueAsDreamList(out var bList)) {
            foreach (DreamValue key in bList.ToArray()) {
                if (!ContainsKey(key))
                    Add(key);
            }
        } else if (!ContainsKey(b)) {
            Add(b);
        }

        IncRef();
        return new DreamValue(this);
    }

    public override DreamValue OperatorAppend(DreamValue b) {
        if (b.TryGetValueAsDreamList(out var bList)) {
            var keys = bList.CopyKeys();
            var valueCount = keys.Count;
            for (int i = 0; i < valueCount; i++) {
                var key = keys[i];

                Add(key); // Always add the value
            }
        } else {
            Add(b);
        }

        IncRef();
        return new DreamValue(this);
    }

    public override DreamValue OperatorRemove(DreamValue b) {
        if (b.TryGetValueAsDreamList(out var bList)) {
            if (bList == this) {
                Cut();
            } else {
                foreach (DreamValue key in bList.Enumerate()) {
                    Remove(key);
                }
            }
        } else {
            Remove(b);
        }

        IncRef();
        return new DreamValue(this);
    }

    #endregion
}
