using TMPro;
using UnityEngine;

namespace Game.FarmWorkbench
{
    /// <summary>正式指令卡的目标生命周期选择器，选项由工作台按解锁状态提供。</summary>
    [DisallowMultipleComponent]
    public sealed class FarmLifecycleMoveView : MonoBehaviour
    {
        public TMP_Dropdown Destination;
    }
}
