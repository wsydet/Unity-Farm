using System;

namespace Game.Spike.DragInput
{
    /// <summary>拖拽技术刺探中用于区分两类拖拽的最小载荷标识。</summary>
    [Serializable]
    public enum DragPayloadKind
    {
        Drone = 0,
        MethodCard = 1,
    }

    /// <summary>拖拽技术刺探的验证目标类型，不承载正式 FarmM1 数据。</summary>
    [Serializable]
    public enum DropTargetKind
    {
        DroneField = 0,
        StartSlot = 1,
        UpdateSlot = 2,
        Illegal = 3,
    }
}
