using System;
using Ember.Core;
using Game.FarmGameplay;
using TMPro;
using UnityEngine.UI;

namespace Game.UI
{
    public partial class EUIFarmSaveMenuItem
    {
        private Button[] _slots;
        private bool _newGame;
        private int _overwrite = -1;
        public override void OnInit()
        {
            base.OnInit();
            _slots = new[] { Btn_Slot0, Btn_Slot1, Btn_Slot2, Btn_Slot3, Btn_Slot4 };
            for (int i=0;i<_slots.Length;i++) { int slot=i; _slots[i].onClick.AddListener(() => Choose(slot)); }
            Btn_Continue.onClick.AddListener(Continue);
            Btn_Load.onClick.AddListener(() => Open(false));
            Btn_Close.onClick.AddListener(CloseModal);
            Btn_Confirm.onClick.AddListener(ConfirmOverwrite);
        }
        public override void OnShow() { base.OnShow(); RefreshMenu(); }
        public override void OnHide() { CloseModal(); base.OnHide(); }
        public void RefreshMenu()
        {
            bool hasSave = FarmSaveManager.LatestSlot >= 0;
            Btn_Continue.gameObject.SetActive(hasSave); Btn_Load.gameObject.SetActive(hasSave);
            CloseModal();
        }
        public void NewGame() { Open(true); }
        private void Open(bool newGame)
        {
            _newGame = newGame; _overwrite = -1;
            Txt_Title.text = newGame ? "新游戏 · 选择存档位置" : "读取存档";
            Btn_Confirm.gameObject.SetActive(false);
            Txt_Hint.text = "关键操作、返回主界面及每 5 分钟自动保存。";
            var store = FarmSaveManager.Store;
            for (int i=0;i<_slots.Length;i++)
            {
                bool readable = store.TryRead(i, out var save, out var error);
                var label = _slots[i].GetComponentInChildren<TMP_Text>(true);
                label.text = "存档 " + (i+1) + "   ·   " + (readable
                    ? new DateTime(save.savedUtcTicks,DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm")
                        + "\n游玩 " + Game.Farm.FarmInstructionFormatter.FormatDuration((decimal)save.playSeconds) + " · Lv." + System.Math.Max(1, save.automationLevel) + " · " + save.world.plots.Count + " 块田"
                    : store.Occupied(i) ? "无法读取 · 新游戏可覆盖" : "空存档");
                _slots[i].interactable = newGame || readable;
            }
            Cg_Modal.gameObject.SetActive(true); Cg_Modal.transform.SetAsLastSibling();
        }
        private void Choose(int slot)
        {
            if (!_newGame) { Load(slot); return; }
            if (FarmSaveManager.Store.Occupied(slot))
            {
                _overwrite = slot; Btn_Confirm.gameObject.SetActive(true);
                Txt_Hint.text = "将覆盖存档 " + (slot+1) + "。确认后开始新游戏；取消请关闭窗口。"; return;
            }
            StartNew(slot);
        }
        private void ConfirmOverwrite() { if (_newGame && _overwrite >= 0) StartNew(_overwrite); }
        private void StartNew(int slot) { FarmSaveManager.NewGame(slot); Enter(); }
        private void Continue() { int slot = FarmSaveManager.LatestSlot; if (slot >= 0) Load(slot); }
        private void Load(int slot)
        {
            if (FarmSaveManager.Load(slot)) Enter();
            else { Open(false); Txt_Hint.text = FarmSaveManager.LastError; }
        }
        private void Enter() { CloseModal(); GameLauncher.Instance.Fsm.TransitionTo<GameplayState>(); }
        public void CloseModal() { if (Cg_Modal) Cg_Modal.gameObject.SetActive(false); _overwrite = -1; }
        public override void OnDispose()
        {
            if (_slots != null) foreach (var slot in _slots) slot.onClick.RemoveAllListeners();
            Btn_Continue.onClick.RemoveAllListeners(); Btn_Load.onClick.RemoveAllListeners();
            Btn_Close.onClick.RemoveAllListeners(); Btn_Confirm.onClick.RemoveAllListeners(); base.OnDispose();
        }
    }
}
