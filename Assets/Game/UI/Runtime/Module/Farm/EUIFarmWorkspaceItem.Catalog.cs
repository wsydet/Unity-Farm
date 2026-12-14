using System;
using System.Collections.Generic;
using Ember.UI;
using Game.Farm;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public partial class EUIFarmWorkspaceItem
    {
        private readonly List<EUIItem> _mainMethods = new List<EUIItem>();
        private Button[] _mainFilters, _objectFilters;
        private int _mainCategory, _objectCategory;
        private const int Overview = 0, Actions = 1, Conditions = 2, Data = 3, Flow = 4;

        private void BindCatalogs()
        {
            MainSearch.SetTextWithoutNotify("");
            ObjectSearch.SetTextWithoutNotify("");
            _mainCategory = _objectCategory = Overview;
            _mainFilters = new[] { MainOverview, MainAction, MainCondition, MainData, MainControl };
            _objectFilters = new[] { ObjectOverview, ObjectAction, ObjectCondition, ObjectData, ObjectControl };
            for (int i = 0; i < _mainFilters.Length; i++)
            {
                int index = i;
                Listen(_mainFilters[i], () => { _mainCategory = index; SearchMain(MainSearch.text); });
                Listen(_objectFilters[i], () => { _objectCategory = index; SearchObject(ObjectSearch.text); });
            }
            MainSearch.onValueChanged.AddListener(SearchMain);
            ObjectSearch.onValueChanged.AddListener(SearchObject);
        }

        private void SearchMain(string _)
        {
            RefreshMainCatalog();
            MethodContent.parent.GetComponent<ScrollRect>().verticalNormalizedPosition = 1;
        }

        private void SearchObject(string _)
        {
            RefreshInspector();
            _desktop.InspectorMethods.parent.GetComponent<ScrollRect>().verticalNormalizedPosition = 1;
        }

        private static void Position(Component item, float x, float y)
        {
            ((RectTransform)item.transform).anchoredPosition = new Vector2(x, -y);
        }

        private static float Filters(TMP_InputField search, Button[] tabs, ref int selected, float y,
            bool actions, bool conditions, bool data, bool flow)
        {
            bool enabled = actions || conditions || data || flow;
            search.gameObject.SetActive(enabled);
            Position(search, 16, y);
            var shown = new[] { enabled, actions, conditions, data, flow };
            if (!shown[selected]) selected = Overview;
            int column = 0;
            for (int i = 0; i < tabs.Length; i++)
            {
                var button = tabs[i];
                button.gameObject.SetActive(shown[i]);
                if (!shown[i]) continue;
                Position(button, 16 + 110 * column++, y+50);
                button.image.color = selected == i ? FarmUiPalette.Accent : FarmUiPalette.Inset;
                button.GetComponentInChildren<TMP_Text>(true).color = selected == i ? Color.white : FarmUiPalette.Ink;
            }
            search.GetComponent<Image>().color = FarmUiPalette.Surface;
            search.textComponent.color = FarmUiPalette.Ink;
            search.placeholder.color = FarmUiPalette.Muted;
            return enabled ? y + 102 : y;
        }

        private static bool Matches(string value, string query) =>
            value != null && value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

        private static void Results(RectTransform content, TMP_Text empty, float top, bool cards, bool noMatch)
        {
            var viewport = (RectTransform)content.parent;
            viewport.offsetMax = new Vector2(-16, -top);
            viewport.offsetMin = new Vector2(16, 8);
            viewport.gameObject.SetActive(cards);
            empty.gameObject.SetActive(noMatch);
            empty.color = FarmUiPalette.Muted;
            Position(empty, 16, top);
        }

        private void RefreshMainCatalog()
        {
            int level = _workspace.Level;
            bool legacy = _workspace.HasLegacyActions;
            _desktop.ReferenceInfo.gameObject.SetActive(level == 1);
            Position(_desktop.ReferenceInfo, 16, 156);
            _desktop.ReferenceInfo.text = DroneConnected ? "点击引用查看无人机的方法。" : "把右侧无人机拖入上方引用槽。";
            float y = 48;
            if (level >= 6) y += 80;
            ReferenceContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Min(740, _desktop.ControlRoot.rect.width-32));
            if (_desktop.DroneList.gameObject.activeSelf) y += 100;
            if (_desktop.FieldList.gameObject.activeSelf) y += 100;
            if (legacy)
            {
                Position(_desktop.Migrate, 16, y);
                Position(_desktop.ConfirmMigration, 292, y);
                Position(_desktop.CancelMigration, 464, y);
                Position(_desktop.MigrationPreview, 16, y + 44);
                y += 134;
            }
            bool actions = _workspace.IsMethodUnlocked(FarmMethod.SellCrops);
            y = Filters(MainSearch, _mainFilters, ref _mainCategory, y, actions, false, level >= 2, level >= 6);
            string query = MainSearch.text.Trim();
            bool cards = false;
            foreach (var item in _mainMethods)
            {
                var method = (EUIFarmMethodItem)item.Logic;
                int category = method.Method == FarmMethod.ForEachField ? Flow : Actions;
                bool show = method.IsUnlocked && (_mainCategory == Overview || _mainCategory == category) && method.Matches(query);
                item.GameObject.SetActive(show);
                if (show) { method.Refresh(); cards = true; }
            }
            var expansion = Item.GameObject.GetComponent<FarmExpansionView>();
            if (!expansion)
            {
                Results(MethodContent, MainEmpty, y, cards, level >= 2 && !cards);
                return;
            }
            bool stock = level >= 2 && (_mainCategory == Overview || _mainCategory == Data)
                && Matches("库存 " + expansion.Stock.text, query);
            bool sell = actions && (_mainCategory == Overview || _mainCategory == Actions) && Matches("出售作物", query);
            bool buy = _workspace.IsMethodUnlocked(FarmMethod.BuyExpansion) && (_mainCategory == Overview || _mainCategory == Actions) && Matches("扩建田地", query);
            var storage = (RectTransform)expansion.Stock.transform.parent;
            storage.gameObject.SetActive(stock || sell || buy);
            Position(storage, 16, y);
            storage.sizeDelta = new Vector2(Mathf.Min(720, _desktop.ControlRoot.rect.width-32), 44);
            expansion.Stock.gameObject.SetActive(stock);
            expansion.Sell.gameObject.SetActive(sell);
            expansion.Expand.gameObject.SetActive(buy);
            Position(expansion.Sell, 8, stock ? 48 : 0);
            Position(expansion.Expand, sell ? 310 : 8, stock ? 48 : 0);
            if (stock) y += 48;
            if (sell || buy) y += 56;
            Results(MethodContent, MainEmpty, y, cards, level >= 2 && !(stock || sell || buy || cards));
        }

        private void RefreshObjectCatalog(bool drone, bool reference)
        {
            var id = _module.SelectedId;
            bool field = !drone && id.IsValid && id.Value.StartsWith("field_", StringComparison.Ordinal)
                && _workspace.IsFieldReferenceAvailable(id);
            bool connected = DroneConnected;
            bool conditions = field && connected && _workspace.IsMethodUnlocked(FarmMethod.IfReady);
            bool data = drone || field;
            float y = Filters(ObjectSearch, _objectFilters, ref _objectCategory, reference ? 152 : 54,
                drone && connected, conditions, data, false);
            string query = ObjectSearch.text.Trim();
            bool info = _objectCategory == Overview || _objectCategory == Data;
            if (drone)
            {
                Txt_DroneName.text = "无人机 01";
                Txt_DroneState.text = "状态：" + _module.DroneStatus;
                if (_workspace.TryGetDrone(new FarmId("drone_a"), out var state))
                    Txt_DronePosition.text = "位置：" + (state.LocationId.IsValid ? ObjectName(state.LocationId) : "尚未到达农田");
                info &= Matches(Txt_DroneName.text + Txt_DroneState.text + Txt_DronePosition.text, query);
            }
            else if (field)
                info &= Matches(Txt_PlotName.text + Txt_PlotState.text + Txt_PlotCrop.text + Txt_PlotGrowth.text +
                    Txt_PlotYield.text + (Txt_PlotPrice.gameObject.activeSelf ? Txt_PlotPrice.text : ""), query);
            else info = false;
            Cg_Drone.gameObject.SetActive(drone && info);
            Cg_Plot.gameObject.SetActive(field && info);
            if (info)
            {
                Position(drone ? Cg_Drone : Cg_Plot, 16, y);
                y += drone ? 114 : 244;
            }
            bool cards = false;
            foreach (var item in _inspectorMethods)
            {
                var card = (EUIFarmMethodItem)item.Logic;
                bool belongs = card.IsCondition ? conditions : drone && connected;
                if (belongs && card.IsCondition && _workspace.TryGetPlot(id, out var plot))
                    card.PreviewCondition(ObjectName(id), card.Method == FarmMethod.IfReady ? plot.Phase == FarmPlotPhase.Ready
                        : card.Method == FarmMethod.IfEmpty ? plot.Phase == FarmPlotPhase.Empty : !plot.IsWet);
                bool show = belongs && card.IsUnlocked && card.Matches(query)
                    && (_objectCategory == Overview || _objectCategory == (card.IsCondition ? Conditions : Actions));
                item.GameObject.SetActive(show);
                if (show) { card.Refresh(); cards = true; }
            }
            Results(_desktop.InspectorMethods, ObjectEmpty, y, cards, data && !info && !cards);
        }
    }
}
