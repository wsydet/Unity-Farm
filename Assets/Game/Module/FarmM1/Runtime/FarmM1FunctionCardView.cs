using UnityEngine;
using UnityEngine.UI;
namespace Game.FarmM1
{
    /// <summary>正式调用卡模板上的编辑入口；由 EUI Item 管理事件和所有权。</summary>
    [DisallowMultipleComponent]
    public sealed class FarmM1FunctionCardView : MonoBehaviour
    {
        [SerializeField] private Button _edit;
        public Button Edit => _edit;
    }
}
