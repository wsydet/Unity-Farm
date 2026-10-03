using Ember.UI;

namespace Game.UI
{
    /// <summary>农场专用页面路由。世界标注位于全屏主界面（1000）和弹窗下方。</summary>
    public static class FarmUiPages
    {
        public const int WorldAnnotationOrder = 500;
        public static readonly EUIPageDef WorldAnnotations = new EUIPageDef(
            "Assets/GameResource/Resources/UI/Common/Prefabs/EUISceneUIPanel.prefab",
            UILayer.Background, PageType.FreePage, freePageSortingOrder: WorldAnnotationOrder);
    }
}
