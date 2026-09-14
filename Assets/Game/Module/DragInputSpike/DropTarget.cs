using UnityEngine;
using UnityEngine.EventSystems;
using Game.Module;
using UnityEngine.UI;

namespace Game.Spike.DragInput
{
    /// <summary>拖拽技术刺探的 uGUI 放置目标，负责高亮并把接收决定交给模块。</summary>
    [DisallowMultipleComponent]
    public sealed class DropTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IDropHandler
    {
        #region 编辑器面板参数

        [SerializeField] private DragInputSpikeSceneBinding _binding;
        [SerializeField] private DropTargetKind _targetKind;
        [SerializeField] private Image _highlightImage;
        [SerializeField] private Text _label;
        [SerializeField] private Color _idleColor = new Color(0.16f, 0.19f, 0.25f, 0.94f);
        [SerializeField] private Color _validColor = new Color(0.16f, 0.62f, 0.34f, 1f);
        [SerializeField] private Color _invalidColor = new Color(0.78f, 0.19f, 0.19f, 1f);

        #endregion

        // --------------------------------------------------------

        #region 内部参数

        private string _baseLabel;
        private bool _showingValidHighlight;
        private bool _showingInvalidHighlight;

        #endregion

        // --------------------------------------------------------

        #region 生命周期

        private void Awake()
        {
            _baseLabel = _label != null ? _label.text : name;
            SetIdleVisual();
        }

        #endregion

        // --------------------------------------------------------

        #region 外部方法

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_binding != null)
                _binding.EnterTarget(this);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_binding != null)
                _binding.ExitTarget(this);
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (_binding != null && _binding.TryDrop(this))
                eventData.Use();
        }

        public bool Accepts(DragPayloadKind payloadKind)
        {
            switch (_targetKind)
            {
                case DropTargetKind.DroneField:
                    return payloadKind == DragPayloadKind.Drone;
                case DropTargetKind.StartSlot:
                case DropTargetKind.UpdateSlot:
                    return payloadKind == DragPayloadKind.MethodCard;
                default:
                    return false;
            }
        }

        public void SetHoverVisual(bool valid)
        {
            _showingValidHighlight = valid;
            _showingInvalidHighlight = !valid;
            if (_highlightImage != null)
                _highlightImage.color = valid ? _validColor : _invalidColor;
        }

        public void SetIdleVisual()
        {
            _showingValidHighlight = false;
            _showingInvalidHighlight = false;
            if (_highlightImage != null)
                _highlightImage.color = _idleColor;
        }

        public void ShowAcceptedPayload(string displayName, int acceptedCount)
        {
            if (_label != null)
                _label.text = _baseLabel + "\n✓ " + displayName + "  ×" + acceptedCount;
        }

        public DropTargetKind TargetKind => _targetKind;
        public RectTransform RectTransform => transform as RectTransform;
        public bool IsShowingValidHighlight => _showingValidHighlight;
        public bool IsShowingInvalidHighlight => _showingInvalidHighlight;

        #endregion
    }
}
