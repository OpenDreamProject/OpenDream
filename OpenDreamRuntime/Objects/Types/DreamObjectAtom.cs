namespace OpenDreamRuntime.Objects.Types;

[Virtual]
public class DreamObjectAtom(DreamObjectDefinition objectDefinition) : DreamObject(objectDefinition) {
    private DatumListView Overlays => DatumListView.GetOrCreate(ref _overlaysView,
        _overlays ??= new(ObjectTree.List.ObjectDefinition, this, AppearanceSystem, false), this);
    private DatumListView Underlays => DatumListView.GetOrCreate(ref _underlaysView,
        _underlays ??= new(ObjectTree.List.ObjectDefinition, this, AppearanceSystem, true), this);
    private DatumListView VisContents => DatumListView.GetOrCreate(ref _visContentsView,
        _visContents ??= new(ObjectTree.List.ObjectDefinition, PvsOverrideSystem, this), this);
    private DatumListView Filters => DatumListView.GetOrCreate(ref _filtersView,
        _filters ??= new(ObjectTree.List.ObjectDefinition, this), this);
    private DatumListView VisLocs => DatumListView.GetOrCreate(ref _visLocsView,
        _visLocs ??= ObjectTree.CreateList(), this);

    private OverlaysList? _overlays;
    private OverlaysList? _underlays;
    private VisContentsList? _visContents;
    private FiltersList? _filters;
    private DantomList? _visLocs; // TODO: Implement

    // Script-facing views of the lists above. They can't be del()'d, and are only deleted along with this atom.
    private DatumListView? _overlaysView;
    private DatumListView? _underlaysView;
    private DatumListView? _visContentsView;
    private DatumListView? _filtersView;
    private DatumListView? _visLocsView;

    protected string GetRTEntityDesc() {
        if (AtomManager.TryGetAppearance(this, out var appearance) && appearance.Desc != null)
            return appearance.Desc;

        return ObjectDefinition.Type;
    }

    protected override void HandleDeletion() {
        // Views first, so nothing can reach the internal lists after they're released
        _overlaysView?.Delete();
        _underlaysView?.Delete();
        _visContentsView?.Delete();
        _filtersView?.Delete();
        _visLocsView?.Delete();

        _overlays?.DecRef();
        _underlays?.DecRef();
        _visContents?.DecRef();
        _filters?.DecRef();
        _visLocs?.DecRef();

        base.HandleDeletion();
    }

    protected override bool TryGetVar(string varName, out DreamValue value) {
        switch (varName) {
            // x/y/z/loc should be overriden by subtypes
            case "x":
            case "y":
            case "z":
                value = new(0);
                return true;
            case "loc":
                value = DreamValue.Null;
                return true;
            case "appearance":
                var appearanceCopy = AtomManager.MustGetAppearance(this).ToMutable();

                value = new(appearanceCopy);
                return true;
            case "overlays":
                Overlays.IncRef();
                value = new(Overlays);
                return true;
            case "underlays":
                Underlays.IncRef();
                value = new(Underlays);
                return true;
            case "verbs":
                value = new(new VerbsList(ObjectTree, AtomManager, this));
                return true;
            case "filters":
                Filters.IncRef();
                value = new(Filters);
                return true;
            case "vis_locs":
                VisLocs.IncRef();
                value = new(VisLocs);
                return true;
            case "vis_contents":
                VisContents.IncRef();
                value = new(VisContents);
                return true;

            default:
                if (AtomManager.IsValidAppearanceVar(varName) && AtomManager.TryGetAppearance(this, out var appearance)) {
                    value = AtomManager.GetAppearanceVar(appearance, varName);
                    return true;
                }

                return base.TryGetVar(varName, out value);
        }
    }

    protected override void SetVar(string varName, DreamValue value) {
        switch (varName) {
            // x/y/z/loc should be overriden by subtypes
            case "x":
            case "y":
            case "z":
            case "loc":
                break;
            case "appearance":
                if (!AtomManager.TryCreateAppearanceFrom(value, out var newAppearance))
                    return; // Ignore attempts to set an invalid appearance

                // The dir does not get changed
                newAppearance.Direction = AtomManager.MustGetAppearance(this).Direction;

                AtomManager.SetAtomAppearance(this, newAppearance);
                newAppearance.Dispose();
                break;
            case "overlays": {
                Overlays.Cut();

                if (value.TryGetValueAsDreamList(out var valueList)) {
                    // TODO: This should postpone UpdateAppearance until after everything is added
                    foreach (DreamValue overlayValue in valueList.Enumerate()) {
                        Overlays.Add(overlayValue);
                    }
                } else if (!value.IsNull) {
                    Overlays.Add(value);
                }

                break;
            }
            case "underlays": {
                Underlays.Cut();

                if (value.TryGetValueAsDreamList(out var valueList)) {
                    // TODO: This should postpone UpdateAppearance until after everything is added
                    foreach (DreamValue underlayValue in valueList.Enumerate()) {
                        Underlays.Add(underlayValue);
                    }
                } else if (!value.IsNull) {
                    Underlays.Add(value);
                }

                break;
            }
            case "vis_contents": {
                VisContents.Cut();

                if (value.TryGetValueAsDreamList(out var valueList)) {
                    // TODO: This should postpone UpdateAppearance until after everything is added
                    foreach (DreamValue visContentsValue in valueList.Enumerate()) {
                        VisContents.Add(visContentsValue);
                    }
                } else if (!value.IsNull) {
                    VisContents.Add(value);
                }

                break;
            }
            case "filters": {
                Filters.Cut();

                // filters = list("type"=...) or list(filter(...), filter(...))
                if (value.TryGetValueAsDantomList(out var valueList)) {
                    using var typeArg = valueList.GetElement(new("type"));

                    if (typeArg != DreamValue.Null) { // It's a single filter
                        var filterObject = DreamObjectFilter.TryCreateFilter(ObjectTree, valueList);
                        if (filterObject == null) // list() with invalid "type" is ignored
                            break;

                        Filters.Add(new(filterObject));
                        filterObject.DecRef();
                    } else { // It's a list of filters
                        foreach (var filter in valueList.Enumerate()) {
                            if (filter.TryGetValueAsDantomList(out var filterValues)) {
                                var fromList = DreamObjectFilter.TryCreateFilter(ObjectTree, filterValues);
                                if (fromList == null)
                                    continue;

                                Filters.Add(new(fromList));
                                fromList.DecRef();
                            } else if (filter.TryGetValueAsDreamObject<DreamObjectFilter>(out var filterObject)) {
                                Filters.Add(new(filterObject)); // TODO: BYOND copies the filter (ref() returns different values)
                            }
                        }
                    }
                } else if (!value.IsNull) {
                    Filters.Add(value);
                }

                break;
            }
            default:
                if (AtomManager.IsValidAppearanceVar(varName)) {
                    // Basically AtomManager.UpdateAppearance() but without the performance impact of using actions
                    using var appearance = AtomManager.MustGetAppearance(this).ToMutable();
                    AtomManager.SetAppearanceVar(appearance, varName, value);
                    AtomManager.SetAtomAppearance(this, appearance);
                    break;
                }

                base.SetVar(varName, value);
                break;
        }
    }
}
