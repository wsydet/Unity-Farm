/*=============================================================
 * author       : Bingo
 * prefab name  : EUIFarmMarkerItem
 * ui role      : Item
 * create date  : 2026/9/10 20:24:21
==============================================================*/
using System;

namespace Game.UI
{
    public partial class EUIFarmMarkerItem
    {
        /// <summary>只写业务文本，保留 Prefab 的字体、图片、颜色、尺寸与排版。</summary>
        internal void SetStatus(string text)
        {
            if (!Txt_Status)
                throw new InvalidOperationException("EUIFarmMarkerItem 缺少 Txt_Status，请执行正式 Binding 生成。");
            Txt_Status.text = text ?? string.Empty;
        }

        internal void ClearStatus()
        {
            if (Txt_Status) Txt_Status.text = string.Empty;
        }
        // ── UI 配置 ──



        // ── 生命周期钩子（在此文件中填充业务逻辑） ──

        public override void OnInit()
        {
            // OnBind 已由 EUIItemFactory 调用；首次借用时确认真实生成的文本绑定。
            base.OnInit();
            SetStatus(string.Empty);
        }

        public override void OnOpen(object param)
        {
            // UI 开始一次使用，处理传入参数
            base.OnOpen(param);
        }

        public override void OnShow()
        {
            // UI 变为可见
            base.OnShow();
        }

        public override void OnHide()
        {
            // UI 被隐藏
            base.OnHide();
        }

        public override void OnClose()
        {
            ClearStatus(); // 池复用时不能带入上一次对象的文字。
            base.OnClose();
        }

        public override void OnDispose()
        {
            ClearStatus();
            base.OnDispose();
        }
    }
}
