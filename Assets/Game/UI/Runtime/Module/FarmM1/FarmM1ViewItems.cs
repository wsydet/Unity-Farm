using System;
using Ember.UI;
using Ember.UIExtension;
using Game.Farm;
using UnityEngine;

namespace Game.UI
{
    /// <summary>只实例化已制作的 Item 模板；不创建控件或写生成绑定。</summary>
    internal static class FarmM1ViewItems
    {
        #region 外部方法
        internal static EUIItem Bind<T>(RectTransform root) where T : EUILogic
        {
            if (!root) throw new InvalidOperationException("农场工作台缺少正式 Item 根引用。");
            if (!EUIItemFactory.TryCreate(root.gameObject, out var item, out var error))
                throw new InvalidOperationException(error);
            try
            {
                if (!(item.Logic is T)) throw new InvalidOperationException(root.name + " 的 EUI 逻辑类型不匹配。");
                foreach (var pair in item.Logic.ControlMap)
                    if (!pair.Value) throw new InvalidOperationException(root.name + " 缺少实际绑定：" + pair.Key);
                item.BeginUse();
                return item;
            }
            catch { item.Dispose(); throw; }
        }

        internal static EUIItem Clone<T>(RectTransform template, RectTransform parent) where T : EUILogic
        {
            if (!template || !parent) throw new InvalidOperationException("农场列表缺少正式模板或 Content 引用。");
            var instance = UnityEngine.Object.Instantiate(template.gameObject, parent, false);
            try { return Bind<T>((RectTransform)instance.transform); }
            catch { UnityEngine.Object.Destroy(instance); throw; }
        }

        internal static void DestroyClone(EUIItem item)
        {
            if (item == null) return;
            var instance = item.GameObject;
            item.Dispose();
            if (instance) { instance.SetActive(false); UnityEngine.Object.Destroy(instance); }
        }

        internal static string MethodName(FarmMethod method)
        {
            switch (method)
            {
                case FarmMethod.ReportStatus: return "报告状态";
                case FarmMethod.MoveTo: return "移动到田地";
                case FarmMethod.Harvest: return "收获作物";
                case FarmMethod.Plant: return "播种作物";
                case FarmMethod.Water: return "浇水";
                default: return "未知方法";
            }
        }

        internal static string Error(FarmOperationResult result)
        {
            if (!string.IsNullOrEmpty(result.Detail)) return result.Detail;
            switch (result.Code)
            {
                case FarmResultCode.Success: return string.Empty;
                case FarmResultCode.ReceiverMissing: return "先把场景无人机拖入 drones[0]。";
                case FarmResultCode.InvalidReceiverSlot: return "M1 仅开放 drones[0]。";
                case FarmResultCode.TargetNotFound: return "目标田地已不可用，请重新选择。";
                case FarmResultCode.CropLocked: return "该作物尚未解锁。";
                case FarmResultCode.ObjectInUse: return "请先删除引用此无人机的指令。";
                case FarmResultCode.AlreadyRunning: return "停止后编辑。";
                case FarmResultCode.Busy: return "当前不能编辑，请先结束参数选择。";
                default: return "操作未完成，请检查引用和参数（" + result.Code + "）。";
            }
        }
        #endregion
    }
}
