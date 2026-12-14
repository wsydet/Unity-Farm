using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Game.FarmWorkbench
{
    /// <summary>UI preferences only; never writes farm saves or selects a document.</summary>
    public sealed class FarmWorkspaceWindow : MonoBehaviour
    {
        public RectTransform Window;
        public Func<bool> CardDragging;
        public bool Resizing { get; private set; }
        private string Preference => "Farm.UI3.Window." + Game.FarmGameplay.FarmSaveManager.UiPreferenceScope + ".";
        private bool _initialized, _standard;
        private string _loadedScope;
        private Vector2 _screen, _origin, _size, _pointer, _edges;
        private int _pointerId;
        private float Scale => Mathf.Max(.01f, GetComponentInParent<Canvas>().rootCanvas.scaleFactor);
        public static Vector2 ClampSize(Vector2 requested, Vector2 available, bool standard)
        {
            var minimum = new Vector2(700, standard ? 860 : 240);
            return new Vector2(Mathf.Clamp(float.IsNaN(requested.x) || float.IsInfinity(requested.x) ? 700 : requested.x, Mathf.Min(minimum.x, available.x), available.x),
                Mathf.Clamp(float.IsNaN(requested.y) || float.IsInfinity(requested.y) ? 1000 : requested.y, Mathf.Min(minimum.y, available.y), available.y));
        }
        private Vector2 Available => new Vector2(Mathf.Max(100, ((RectTransform)Window.parent).rect.width * .48f), Mathf.Max(100, ((RectTransform)Window.parent).rect.height - 180));
        public void Present(bool standard)
        {
            if (_loadedScope != Game.FarmGameplay.FarmSaveManager.UiPreferenceScope)
            { _initialized = false; _loadedScope = Game.FarmGameplay.FarmSaveManager.UiPreferenceScope; }
            if (!_initialized)
            {
                _standard = true; _initialized = true;
                var size = DefaultSize();
                if (PlayerPrefs.HasKey(Preference + "width")) size = new Vector2(PlayerPrefs.GetFloat(Preference + "width"), PlayerPrefs.GetFloat(Preference + "height"));
                Apply(size); _screen = new Vector2(Screen.width, Screen.height);
            }
            
        }
        private Vector2 DefaultSize() => ClampSize(new Vector2(Mathf.Max(700, 520 / Scale), Available.y * .92f), Available, _standard);
        public void RestoreDefault() { Apply(DefaultSize()); Save(); }
        private void Apply(Vector2 size)
        {
            size = ClampSize(size, Available, _standard);
            size.x = Mathf.Min(Available.x, Mathf.Max(size.x, 420 / Scale));
            Window.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
            Window.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
            var pos = Window.anchoredPosition;
            var parent = ((RectTransform)Window.parent).rect;
            Window.anchoredPosition = new Vector2(Mathf.Clamp(pos.x, 20, Mathf.Max(20, parent.width * .5f - size.x)), Mathf.Clamp(pos.y, -Mathf.Max(150, parent.height - size.y - 20), -150));
        }
        public bool Begin(PointerEventData data, Vector2 edges)
        {
            if (Resizing || CardDragging?.Invoke() == true || data.button != PointerEventData.InputButton.Left) return false;
            Resizing = true; _pointerId = data.pointerId; _pointer = data.position; _origin = Window.anchoredPosition; _size = Window.rect.size; _edges = edges;
            data.eligibleForClick = false; return true;
        }
        public void Drag(PointerEventData data)
        {
            if (!Resizing || data.pointerId != _pointerId) return;
            var delta = (data.position - _pointer) / Scale;
            var next = ClampSize(_size + new Vector2(delta.x * _edges.x, -delta.y * _edges.y), Available, _standard);
            Window.anchoredPosition = _origin + new Vector2(_edges.x < 0 ? _size.x - next.x : 0, _edges.y < 0 ? next.y - _size.y : 0);
            Apply(next);
        }
        public void End() { if (Resizing) Save(); Resizing = false; }
        private void Save() { PlayerPrefs.SetFloat(Preference + "width", Window.rect.width); PlayerPrefs.SetFloat(Preference + "height", Window.rect.height); PlayerPrefs.Save(); }
        private void Update()
        {
            if (!_initialized) return;
            var screen = new Vector2(Screen.width, Screen.height);
            if (screen != _screen) { _screen = screen; Apply(Window.rect.size); }
            if (Resizing && (!Application.isFocused || Mouse.current == null || !Mouse.current.leftButton.isPressed || Keyboard.current?.escapeKey.wasPressedThisFrame == true)) End();
        }
        private void LateUpdate()
        {
            // CanvasScaler may settle after Update on a resolution change.
            if (_initialized && Window.gameObject.activeInHierarchy) Apply(Window.rect.size);
        }
        private void OnDisable() { End(); }
    }
}
