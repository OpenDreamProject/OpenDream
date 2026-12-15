using System.Threading.Tasks;
using OpenDreamRuntime.Objects;
using OpenDreamRuntime.Objects.Types;
using DreamValueTypeFlag = OpenDreamRuntime.DreamValue.DreamValueTypeFlag;

namespace OpenDreamRuntime.Procs.Native;

internal static class DreamProcNativeClient {
    [DreamProc("SoundQuery")]
    public static async Task<DreamValue> NativeProc_SoundQuery(AsyncNativeProc.AsyncNativeProcState state) {
        var client = (DreamObjectClient)state.Instance!;
        return await client.Connection.SoundQuery();
    }

    [DreamProc("MouseDown")]
    [DreamProcParameter("object", Type = DreamValueTypeFlag.DreamObject)]
    [DreamProcParameter("location", Type = DreamValueTypeFlag.DreamObject)] // TODO: It somehow can be text too?
    [DreamProcParameter("control", Type = DreamValueTypeFlag.String)]
    [DreamProcParameter("params", Type = DreamValueTypeFlag.String)]
    public static DreamValue NativeProc_MouseDown(NativeProc.Bundle bundle, DreamObject? src, DreamObject? usr) {
        bundle.GetArgument(0, "object").TryGetValueAsDreamObject(out var srcObject);
        var location = bundle.GetArgument(1, "location");
        var control = bundle.GetArgument(2, "control");
        var clickParams = bundle.GetArgument(3, "params");

        srcObject?.SpawnProc("MouseDown", usr: usr,
            location,
            control,
            clickParams).Dispose();
        return DreamValue.Null;
    }

    [DreamProc("MouseUp")]
    [DreamProcParameter("object", Type = DreamValueTypeFlag.DreamObject)]
    [DreamProcParameter("location", Type = DreamValueTypeFlag.DreamObject)] // TODO: It somehow can be text too?
    [DreamProcParameter("control", Type = DreamValueTypeFlag.String)]
    [DreamProcParameter("params", Type = DreamValueTypeFlag.String)]
    public static DreamValue NativeProc_MouseUp(NativeProc.Bundle bundle, DreamObject? src, DreamObject? usr) {
        bundle.GetArgument(0, "object").TryGetValueAsDreamObject(out var srcObject);
        var location = bundle.GetArgument(1, "location");
        var control = bundle.GetArgument(2, "control");
        var clickParams = bundle.GetArgument(3, "params");

        srcObject?.SpawnProc("MouseUp", usr: usr,
            location,
            control,
            clickParams).Dispose();
        return DreamValue.Null;
    }

    [DreamProc("Click")]
    [DreamProcParameter("object", Type = DreamValueTypeFlag.DreamObject)]
    [DreamProcParameter("location", Type = DreamValueTypeFlag.DreamObject)] // TODO: It somehow can be text too?
    [DreamProcParameter("control", Type = DreamValueTypeFlag.String)]
    [DreamProcParameter("params", Type = DreamValueTypeFlag.String)]
    public static DreamValue NativeProc_Click(NativeProc.Bundle bundle, DreamObject? src, DreamObject? usr) {
        bundle.GetArgument(0, "object").TryGetValueAsDreamObject(out var srcObject);
        var location = bundle.GetArgument(1, "location");
        var control = bundle.GetArgument(2, "control");
        var clickParams = bundle.GetArgument(3, "params");

        srcObject?.SpawnProc("Click", usr: usr,
            location,
            control,
            clickParams).Dispose();
        return DreamValue.Null;
    }

    [DreamProc("DblClick")]
    [DreamProcParameter("object", Type = DreamValueTypeFlag.DreamObject)]
    [DreamProcParameter("location", Type = DreamValueTypeFlag.DreamObject)] // TODO: It somehow can be text too?
    [DreamProcParameter("control", Type = DreamValueTypeFlag.String)]
    [DreamProcParameter("params", Type = DreamValueTypeFlag.String)]
    public static DreamValue NativeProc_DblClick(NativeProc.Bundle bundle, DreamObject? src, DreamObject? usr) {
        bundle.GetArgument(0, "object").TryGetValueAsDreamObject(out var srcObject);
        var location = bundle.GetArgument(1, "location");
        var control = bundle.GetArgument(2, "control");
        var clickParams = bundle.GetArgument(3, "params");

        srcObject?.SpawnProc("DblClick", usr: usr,
            location,
            control,
            clickParams).Dispose();
        return DreamValue.Null;
    }

    [DreamProc("MouseDrag")]
    [DreamProcParameter("src_object", Type = DreamValueTypeFlag.DreamObject)]
    [DreamProcParameter("over_object", Type = DreamValueTypeFlag.DreamObject)]
    [DreamProcParameter("src_location", Type = DreamValueTypeFlag.DreamObject)] // TODO: It somehow can be text too?
    [DreamProcParameter("over_location", Type = DreamValueTypeFlag.DreamObject)] // TODO: It somehow can be text too?
    [DreamProcParameter("src_control", Type = DreamValueTypeFlag.String)]
    [DreamProcParameter("over_control", Type = DreamValueTypeFlag.String)]
    [DreamProcParameter("params", Type = DreamValueTypeFlag.String)]
    public static DreamValue NativeProc_MouseDrag(NativeProc.Bundle bundle, DreamObject? src, DreamObject? usr) {
        bundle.GetArgument(0, "src_object").TryGetValueAsDreamObject(out var srcObject);
        var overObject = bundle.GetArgument(1, "over_object");
        var srcLocation = bundle.GetArgument(2, "src_location");
        var overLocation = bundle.GetArgument(3, "over_location");
        var srcControl = bundle.GetArgument(4, "src_control");
        var overControl = bundle.GetArgument(5, "over_control");
        var clickParams = bundle.GetArgument(6, "params");

        srcObject?.SpawnProc("MouseDrag", usr: usr,
            overObject,
            srcLocation,
            overLocation,
            srcControl,
            overControl,
            clickParams).Dispose();
        return DreamValue.Null;
    }

    [DreamProc("MouseDrop")]
    [DreamProcParameter("src_object", Type = DreamValueTypeFlag.DreamObject)]
    [DreamProcParameter("over_object", Type = DreamValueTypeFlag.DreamObject)]
    [DreamProcParameter("src_location", Type = DreamValueTypeFlag.DreamObject)] // TODO: It somehow can be text too?
    [DreamProcParameter("over_location", Type = DreamValueTypeFlag.DreamObject)] // TODO: It somehow can be text too?
    [DreamProcParameter("src_control", Type = DreamValueTypeFlag.String)]
    [DreamProcParameter("over_control", Type = DreamValueTypeFlag.String)]
    [DreamProcParameter("params", Type = DreamValueTypeFlag.String)]
    public static DreamValue NativeProc_MouseMouseDrop(NativeProc.Bundle bundle, DreamObject? src, DreamObject? usr) {
        bundle.GetArgument(0, "src_object").TryGetValueAsDreamObject(out var srcObject);
        var overObject = bundle.GetArgument(1, "over_object");
        var srcLocation = bundle.GetArgument(2, "src_location");
        var overLocation = bundle.GetArgument(3, "over_location");
        var srcControl = bundle.GetArgument(4, "src_control");
        var overControl = bundle.GetArgument(5, "over_control");
        var clickParams = bundle.GetArgument(6, "params");

        srcObject?.SpawnProc("MouseDrop", usr: usr,
            overObject,
            srcLocation,
            overLocation,
            srcControl,
            overControl,
            clickParams).Dispose();
        return DreamValue.Null;
    }

    [DreamProc("MouseEntered")]
    [DreamProcParameter("object", Type = DreamValueTypeFlag.DreamObject)]
    [DreamProcParameter("location", Type = DreamValueTypeFlag.DreamObject)] // TODO: It somehow can be text too?
    [DreamProcParameter("control", Type = DreamValueTypeFlag.String)]
    [DreamProcParameter("params", Type = DreamValueTypeFlag.String)]
    public static DreamValue NativeProc_MouseEntered(NativeProc.Bundle bundle, DreamObject? src, DreamObject? usr) {
        bundle.GetArgument(0, "object").TryGetValueAsDreamObject(out var srcObject);
        var location = bundle.GetArgument(1, "location");
        var control = bundle.GetArgument(2, "control");
        var clickParams = bundle.GetArgument(3, "params");

        srcObject?.SpawnProc("MouseEntered", usr: usr,
            location,
            control,
            clickParams).Dispose();
        return DreamValue.Null;
    }

    [DreamProc("MouseExited")]
    [DreamProcParameter("object", Type = DreamValueTypeFlag.DreamObject)]
    [DreamProcParameter("location", Type = DreamValueTypeFlag.DreamObject)] // TODO: It somehow can be text too?
    [DreamProcParameter("control", Type = DreamValueTypeFlag.String)]
    [DreamProcParameter("params", Type = DreamValueTypeFlag.String)]
    public static DreamValue NativeProc_MouseExited(NativeProc.Bundle bundle, DreamObject? src, DreamObject? usr) {
        bundle.GetArgument(0, "object").TryGetValueAsDreamObject(out var srcObject);
        var location = bundle.GetArgument(1, "location");
        var control = bundle.GetArgument(2, "control");
        var clickParams = bundle.GetArgument(3, "params");

        srcObject?.SpawnProc("MouseExited", usr: usr,
            location,
            control,
            clickParams).Dispose();
        return DreamValue.Null;
    }

    [DreamProc("MouseMove")]
    [DreamProcParameter("object", Type = DreamValueTypeFlag.DreamObject)]
    [DreamProcParameter("location", Type = DreamValueTypeFlag.DreamObject)] // TODO: It somehow can be text too?
    [DreamProcParameter("control", Type = DreamValueTypeFlag.String)]
    [DreamProcParameter("params", Type = DreamValueTypeFlag.String)]
    public static DreamValue NativeProc_MouseMove(NativeProc.Bundle bundle, DreamObject? src, DreamObject? usr) {
        bundle.GetArgument(0, "object").TryGetValueAsDreamObject(out var srcObject);
        var location = bundle.GetArgument(1, "location");
        var control = bundle.GetArgument(2, "control");
        var clickParams = bundle.GetArgument(3, "params");

        srcObject?.SpawnProc("MouseMove", usr: usr,
            location,
            control,
            clickParams).Dispose();
        return DreamValue.Null;
    }

    [DreamProc("MouseWheel")]
    [DreamProcParameter("object", Type = DreamValueTypeFlag.DreamObject)]
    [DreamProcParameter("delta_x", Type = DreamValueTypeFlag.Float)]
    [DreamProcParameter("delta_y", Type = DreamValueTypeFlag.Float)]
    [DreamProcParameter("location", Type = DreamValueTypeFlag.DreamObject)] // TODO: It somehow can be text too?
    [DreamProcParameter("control", Type = DreamValueTypeFlag.String)]
    [DreamProcParameter("params", Type = DreamValueTypeFlag.String)]
    public static DreamValue NativeProc_MouseWheel(NativeProc.Bundle bundle, DreamObject? src, DreamObject? usr) {
        bundle.GetArgument(0, "object").TryGetValueAsDreamObject(out var srcObject);
        var deltaX = bundle.GetArgument(1, "delta_x");
        var deltaY = bundle.GetArgument(2, "delta_y");
        var location = bundle.GetArgument(3, "location");
        var control = bundle.GetArgument(4, "control");
        var clickParams = bundle.GetArgument(5, "params");

        srcObject?.SpawnProc("MouseWheel", usr: usr,
            deltaX,
            deltaY,
            location,
            control,
            clickParams).Dispose();
        return DreamValue.Null;
    }
}
