using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Game.FarmWorkbench
{
    /// <summary>正式工作台的后续课程入口；所有控件由 Editor 制作并序列化。</summary>
    public sealed class FarmCourseView : MonoBehaviour
    {
        public Button ShowUpdate, Details;
        public TMP_Dropdown Category;
        public TMP_Text Receipt;
        public Button[] Speeds;
        public TMP_Text Clock;
    }
}
