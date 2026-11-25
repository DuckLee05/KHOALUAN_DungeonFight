// ============================================================================
// CÔNG CỤ KIỂM THỬ TRONG LƯỢT CHƠI
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {
        // ---------------- DỮ LIỆU CỦA BẢNG KIỂM THỬ ----------------
        readonly Dictionary<string, int> testingCards = new Dictionary<string, int>();
        RectTransform testingOverlay;
        bool testingInvulnerable, testingNoCooldown, testingFastMovement, testingUnlimitedGold;
        bool testingGoldAtOpen, testingInventoryChanged;

        int TestingAvailableGold => testingUnlimitedGold ? int.MaxValue : gold;

        // ---------------- PHÍM MỞ BẢNG VÀ LUỒNG XỬ LÝ ----------------
        // Xử lý phím trước những màn hình khác để F1 hoạt động cả khi trận đang tạm dừng.
        bool ReadTestingShortcut()
        {
            var keyboard = Keyboard.current;
            bool inRun = battle != null && (page == Page.Battle || page == Page.Reward) && !battle.Lost;
            if (testingOverlay)
            {
                if (!inRun || (keyboard != null && (keyboard.f1Key.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)))
                    CloseTestingPanel();
                return true;
            }

            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
            {
                if (inRun)
                    OpenTestingPanel();
                return true;
            }

            ApplyTestingRules();
            return false;
        }

        // Đặt lựa chọn vào trận hiện tại, kể cả khi vừa dựng trận mới sau khi qua cửa.
        void ApplyTestingRules()
        {
            if (battle == null)
                return;
            battle.SuppressPlayerDamage = testingInvulnerable;
            battle.SkipPlayerCooldowns = testingNoCooldown;
            battle.PlayerMoveSpeedMultiplier = testingFastMovement ? 6 : 1;
            if (!testingNoCooldown)
                return;

            battle.BasicCooldown = battle.DashCooldown = 0;
            Array.Clear(battle.Cooldowns, 0, battle.Cooldowns.Length);
            Array.Clear(battle.ComboCooldowns, 0, battle.ComboCooldowns.Length);
            if (battle.UltimateId != null && !battle.HasUltimateMotion)
                battle.UltimateCharge = battle.UltimateChargeRequired;
        }

        // Mở lớp riêng trên cùng để khi đóng vẫn trở về đúng màn hình hoặc bảng đang dùng.
        void OpenTestingPanel()
        {
            testingCards.Clear();
            testingGoldAtOpen = testingUnlimitedGold;
            testingInventoryChanged = false;
            testingOverlay = UiFactory.Rect("Testing overlay", root, 0, 0, 1920, 1080);
            UiFactory.Fill(testingOverlay);
            Cursor.visible = true;
            if (aimCursor)
                aimCursor.gameObject.SetActive(false);
            DrawTestingPanel();
        }

        // Bỏ bản chọn chưa nhận và cập nhật các bảng đang mở nếu tiền hoặc kho vừa thay đổi.
        void CloseTestingPanel()
        {
            testingOverlay.gameObject.SetActive(false);
            Destroy(testingOverlay.gameObject);
            testingOverlay = null;
            testingCards.Clear();
            if (page != Page.Battle)
                return;
            if (testingGoldAtOpen != testingUnlimitedGold && shopOpen)
                OpenShopItem(shopSelection);
            else if ((testingGoldAtOpen != testingUnlimitedGold || testingInventoryChanged) &&
                     forgeUpgradePanel && forgeUpgradePanel.gameObject.activeInHierarchy)
                ShowUpgradeRoom();
            else if (testingInventoryChanged && deckOpen)
                DrawDeck();
            RenderAimCursor();
        }

        // Thêm hoặc bớt một bản bài trong lượt chọn, giữ số bản từ 0 trở lên.
        int ChangeTestingCardCount(string skillId, int change)
        {
            testingCards.TryGetValue(skillId, out int current);
            int count = Mathf.Max(0, current + change);
            if (count == 0)
                testingCards.Remove(skillId);
            else
                testingCards[skillId] = count;
            return count;
        }

        // Tạo mã riêng cho từng bản và đưa chúng vào kho. Lá được xếp vào ô qua bảng Player.
        void ClaimTestingCards()
        {
            if (!testingOverlay || testingCards.Count == 0)
                return;

            foreach (var selection in testingCards)
                for (int copy = 0; copy < selection.Value; copy++)
                    pool.Add(Skills.NewCopy(selection.Key));

            testingInventoryChanged = true;
            SaveRunCheckpoint();
            CloseTestingPanel();
        }

        // ---------------- GIAO DIỆN CỦA BẢNG KIỂM THỬ ----------------
        // Dựng phần lựa chọn bài và các nút bật tắt ở phía trên danh mục.
        void DrawTestingPanel()
        {
            const float width = 1660, height = 945;
            var panel = Modal("CHOOSE SKILLS", "LEFT CLICK +1    ·    RIGHT CLICK −1", width, height, testingOverlay);
            TestingToggle(panel, "TAKE DAMAGE", 50, !testingInvulnerable, () => testingInvulnerable = !testingInvulnerable);
            TestingToggle(panel, "COOLDOWNS", 445, !testingNoCooldown, () => testingNoCooldown = !testingNoCooldown);
            TestingToggle(panel, "FAST MOVEMENT", 840, testingFastMovement, () => testingFastMovement = !testingFastMovement);
            TestingToggle(panel, "UNLIMITED GOLD", 1235, testingUnlimitedGold, () =>
            {
                testingUnlimitedGold = !testingUnlimitedGold;
                ResetMoneyCounter();
            });
            UiFactory.Button(panel, "CLOSE", 500, 858, 260, 54, CloseTestingPanel);
            var claim = UiFactory.Button(panel, "CLAIM", 795, 858, 363, 54, ClaimTestingCards, true, true);
            claim.interactable = false;

            const float viewportHeight = 603, rowHeight = 198;
            var cards = Skills.Catalog().Where(skill => skill.Id != Skills.Basic.Id && !SupportPickup.IsPickup(skill)).ToArray();
            var viewport = UiFactory.Panel("Skill viewport", panel, 50, 230, 1560, viewportHeight, Color.clear);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = UiFactory.Rect("Skill cards", viewport.transform, 0, 0, 1560,
                Mathf.Max(viewportHeight, Mathf.CeilToInt(cards.Length / 6f) * rowHeight));
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 120;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            for (int i = 0; i < cards.Length; i++)
                DrawTestingCard(content, cards[i], i % 6 * 263, i / 6 * rowHeight, claim);
        }

        // Đổi nhãn tại chỗ để lựa chọn bài và vị trí cuộn không bị đặt lại.
        void TestingToggle(Transform panel, string title, float x, bool enabled, Action change)
        {
            var button = UiFactory.Button(panel, ToggleLabel(), x, 163, 375, 55, null);
            var label = button.GetComponentInChildren<Text>();
            button.onClick.AddListener(() =>
            {
                change();
                enabled = !enabled;
                label.text = ToggleLabel();
                ApplyTestingRules();
            });

            string ToggleLabel() => title + " · " + (enabled ? "ON" : "OFF");
        }

        // Chuột trái cộng một bản, chuột phải bớt một bản và nhãn cho biết số bản đang chọn.
        void DrawTestingCard(Transform parent, Skill skill, float x, float y, Button claim)
        {
            var plate = UiFactory.Panel("Skill selection " + skill.Id, parent, x, y, 243, 185, TierColor(skill));
            var art = UiFactory.Rect("Skill icon", plate.transform, 55, 4, 133, 126);
            DrawAssetPreview(art, "skill:" + skill.Id, 133, 126);
            var label = UiFactory.Label("Selection label", plate.transform, skill.Name,
                6, 130, 231, 50, 22, Color.white, TextAnchor.MiddleCenter);
            label.raycastTarget = false;

            var edge = plate.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(.38f, .94f, .88f, .95f);
            edge.effectDistance = new Vector2(4, -4);
            edge.enabled = false;

            var trigger = plate.gameObject.AddComponent<EventTrigger>();
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(data =>
            {
                var button = ((PointerEventData)data).button;
                if (button != PointerEventData.InputButton.Left && button != PointerEventData.InputButton.Right)
                    return;
                int count = ChangeTestingCardCount(skill.Id, button == PointerEventData.InputButton.Left ? 1 : -1);
                label.text = count > 0 ? skill.Name + " ×" + count : skill.Name;
                edge.enabled = count > 0;
                claim.interactable = testingCards.Count > 0;
            });
            trigger.triggers.Add(click);
        }
    }
}
