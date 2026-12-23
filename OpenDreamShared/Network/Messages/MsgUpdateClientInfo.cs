using Lidgren.Network;
using OpenDreamShared.Dream;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace OpenDreamShared.Network.Messages;

/// <summary>
/// A NetMessage intended for information the client needs, is small, and infrequently changes
/// </summary>
public sealed class MsgUpdateClientInfo : NetMessage {
    public override MsgGroups MsgGroup => MsgGroups.EntityEvent;

    public int IconSize;
    public ViewRange View;
    public int CursorResource;
    public bool ShowPopupMenus;
    public MouseEvents ClientMouseEvents;

    public override void ReadFromBuffer(NetIncomingMessage buffer, IRobustSerializer serializer) {
        IconSize = buffer.ReadInt32();
        View = new(buffer.ReadInt32(), buffer.ReadInt32());
        ShowPopupMenus = buffer.ReadBoolean();
        CursorResource = buffer.ReadInt32();
        ClientMouseEvents = (MouseEvents)buffer.ReadUInt16();
    }

    public override void WriteToBuffer(NetOutgoingMessage buffer, IRobustSerializer serializer) {
        buffer.Write(IconSize);
        buffer.Write(View.Width);
        buffer.Write(View.Height);
        buffer.Write(ShowPopupMenus);
        buffer.Write(CursorResource);
        buffer.Write((ushort)ClientMouseEvents);
    }
}
