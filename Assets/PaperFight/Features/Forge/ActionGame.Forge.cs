// ============================================================================
// CHỨC NĂNG: LÒ RÈN
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        bool forgeTalking;
        RectTransform forgeUpgradePanel;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Cho biết cấp nâng của một kỹ năng tại lò rèn.
        // Luồng xử lý: Game tìm mã từng bản sao trong các nâng cấp đã lưu; nếu không có hoặc id trống thì dùng cấp 0.
        int ForgeLevel(string id) => (0) + (id != null && upgrades.TryGetValue(id, out int count) ? count : 0);

        // Tổng quan: Cho biết tên kỹ năng sau khi tính nâng cấp.
        // Luồng xử lý: Game lấy kỹ năng theo id và chọn tên tương ứng với cấp nâng hiện có.
        // Gọi UpgradedName, Get trong SkillCatalog.cs.
        string ForgedName(string id) => Skills.Get(id).UpgradedName(ForgeLevel(id));

        // Tổng quan: Giá nâng một lá theo tier đang hiện trên thẻ.
        static int ForgePrice(Skill skill)
        {
            switch (skill.Tier)
            {
                case 1: return 20;
                case 2: return 40;
                case 3: return 80;
                default: return 120;
            }
        }

        // Tổng quan: Hiện lò rèn và cho người chơi nâng cấp kỹ năng.
        // Luồng xử lý: Game tìm các kỹ năng sở hữu và chiêu cuối hợp lệ chưa nâng, rồi hiện giá cùng mức thay đổi sát thương hoặc hỗ trợ và thời gian hồi. Nếu đủ vàng và lá chưa nâng, người chơi có thể trả giá, nâng một cấp, cập nhật trận và lưu; nếu không còn lá phù hợp, game hiện thông báo đã nâng hết.
        // Gọi MoneyReadout trong ActionGame.GoldHud.cs.
        // Gọi RenderHud trong ActionGame.Hud.cs.
        // Gọi SaveRunCheckpoint trong ActionGame.Save.cs.
        // Gọi Modal, ResumeScreen trong ActionGame.ScreenHelpers.cs.
        // Gọi SkillCard trong ActionGame.SkillCard.cs.
        // Gọi Clear, Panel, Rect, Label, Button trong UiFactory.cs.
        // Gọi SetSkillUpgrade trong ArenaBattle.SkillProgress.cs.
        // Gọi Exists, Get, UpgradeAmount, UpgradeCooldown trong SkillCatalog.cs.
        void ShowUpgradeRoom()
        {
            var eligible = pool.Where(id => Skills.Exists(id) && !SupportPickup.IsPickup(Skills.Get(id)) && ForgeLevel(id) == 0).Distinct().ToArray();
            float height = eligible.Length > 5 ? 940 : 820;
            paused = true;
            UiFactory.Clear(overlay);
            var panel = forgeUpgradePanel = Modal("INK FORGE", "", 1500, height);
            var balance = MoneyReadout(panel, "Available gold", TestingAvailableGold, 635, 169, 230, 54);
            if (testingUnlimitedGold)
                balance.text = "∞";
            var viewport = UiFactory.Panel("Forge card viewport", panel, 35, 238, 1430, height - 355, Color.clear);
            viewport.gameObject.AddComponent<RectMask2D>();
            float rowHeight = 445;
            var content = UiFactory.Rect("Forge full cards", viewport.transform, 0, 0, 1430, Mathf.Max(height - 355, Mathf.CeilToInt(eligible.Length / 5f) * rowHeight));
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 170;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            for (int i = 0; i < eligible.Length; i++)
            {
                int rowCount = Mathf.Min(5, eligible.Length - (i / 5) * 5);
                string id = eligible[i];
                float x = (1430 - (rowCount * 240 + (rowCount - 1) * 42)) * .5f + (i % 5) * 282, y = 8 + (i / 5) * rowHeight;
                var card = SkillCard(content, Skills.Get(id), x, y, 240, 326);
                var skill = Skills.Get(id);
                int price = ForgePrice(skill);
                int before = skill.Shape == SkillShape.Buff ? Math.Max(skill.Shield, skill.Heal) : skill.Damage;
                int after = Skill.UpgradeAmount(before);
                UiFactory.Label("Upgrade preview", content, skill.Id == PlayerSkills.StormId ? "+" + ArenaBattle.StormDamageBonus + " DMG · 5s" : before + " → " + after + (skill.Hits > 1 ? " × " + skill.Hits : ""), x, y + 328, 240, 30, 20, Moss, TextAnchor.MiddleCenter);
                string recovery = skill.Ultimate ? ArenaBattle.BaseUltimateCharge.ToString("0") + " → " + Skill.UpgradeCooldown(ArenaBattle.BaseUltimateCharge, 1).ToString("0") + " CHARGE" : skill.Cooldown.ToString("0.00") + "s → " + Skill.UpgradeCooldown(skill.Cooldown, 1).ToString("0.00") + "s";
                UiFactory.Label("Forge recovery preview", content, recovery, x, y + 360, 240, 30, 18, Moss, TextAnchor.MiddleCenter);
                var button = UiFactory.Button(content, "UPGRADE · " + price + " GOLD", x + 12, y + 397, 216, 40, () =>
                {
                    if (TestingAvailableGold < price || ForgeLevel(id) > 0)
                        return;
                    if (!testingUnlimitedGold)
                        gold -= price;
                    upgrades[id] = 1;
                    battle?.SetSkillUpgrade(id, 1);
                    SaveRunCheckpoint();
                    RenderHud();
                    ShowUpgradeRoom();
                });
                button.interactable = TestingAvailableGold >= price;
            }

            if (eligible.Length == 0)
                UiFactory.Label("Forge empty", content, "ALL OWNED SKILLS ARE UPGRADED", 80, 220, 1270, 80, 30, Ink, TextAnchor.MiddleCenter);
            UiFactory.Button(panel, "BACK TO ROOM", 570, height - 90, 360, 60, ResumeScreen);
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Hiện lời chào của thợ rèn.
        // Luồng xử lý: Game tạm dừng và hiện lời giới thiệu, giá nâng cấp cùng lựa chọn mở lò rèn hoặc hủy.
        // Gọi MoneyReadout trong ActionGame.GoldHud.cs.
        // Gọi Label trong RealtimeBindings.cs.
        // Gọi Modal, ResumeScreen trong ActionGame.ScreenHelpers.cs.
        // Gọi Clear, Label, Button trong UiFactory.cs.
        void ShowForgeGreeting()
        {
            forgeTalking = true;
            paused = true;
            interactionOpenedFrame = Time.frameCount;
            UiFactory.Clear(overlay);
            var panel = Modal("THE INK SMITH", "A STRONGER EDGE FOR THE ROAD AHEAD", 740, 430);
            stationDialog = panel;
            UiFactory.Label("Forge greeting", panel, "Stronger stats and 15% faster recovery.\nIncludes all your boss powers · once per card.", 65, 185, 610, 100, 27, Ink, TextAnchor.MiddleCenter);
            UiFactory.Label("Forge tier prices", panel, "20 / 40 / 80 / 120 GOLD BY TIER", 65, 288, 610, 35, 20, Ink, TextAnchor.MiddleCenter);
            UiFactory.Button(panel, "FORGE [" + bindings.Label(ActionRole.Interact) + "]", 75, 333, 350, 60, () =>
            {
                forgeTalking = false;
                ShowUpgradeRoom();
            }, true, true);
            UiFactory.Button(panel, "CANCEL", 470, 333, 195, 60, ResumeScreen);
        }
    }
}
