// ============================================================================
// CHỨC NĂNG: CÔNG CỤ DÙNG CHUNG
// ============================================================================

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {
        // Cỡ thẻ đặt trên sàn, dùng cho lá đầu và hàng trong cửa hàng.
        const float FloorCardWidth = 96, FloorCardHeight = 132;

        // ---------------- HÀM VẼ DÙNG CHUNG ----------------
        // Tổng quan: Tạo một thẻ kỹ năng để hiển thị trong giao diện.
        // Luồng xử lý: Game dựng thẻ vừa khung, chọn nền theo bậc và dùng ảnh kỹ năng nếu có. Nếu thiếu ảnh, game dùng hình boss hoặc hình minh họa thay thế; sau đó game thêm khung, tên và chỉ số. Lá tấn công hiện sát thương cùng thời gian hồi hoặc mức nạp. Lá dùng ngay chỉ ghi lượng giáp.
        // Dùng từ các thư mục PulsedUltimates, CardRewards, Forge, Shop, Skills.
        // Gọi IsPulsedUltimate trong UltimateSkills.cs.
        // Gọi ForgeLevel trong ActionGame.Forge.cs.
        // Gọi ShowSprite, DrawAssetPreview trong ActionGame.Assets.cs.
        // Gọi ById, Sprite trong RealtimeAssets.cs.
        // Gọi Rect, Panel, Label trong UiFactory.cs.
        // Gọi PlayerColor trong ActionGame.SkillDeck.cs.
        // Gọi UpgradedName trong SkillCatalog.cs.
        RectTransform SkillCard(Transform parent, Skill skill, float x, float y, float width, float height)
        {
            var host = UiFactory.Rect("Skill card " + skill.Id, parent, x, y, width, height);
            var frame = RealtimeAssets.ById("ui.skill-card");
            float artHeight = frame ? Mathf.Min(height, width * frame.rect.height / frame.rect.width) : height;
            float artWidth = frame ? artHeight * frame.rect.width / frame.rect.height : width;
            var card = UiFactory.Rect("Card artwork layout", host, (width - artWidth) * .5f, (height - artHeight) * .5f, artWidth, artHeight);
            width = artWidth;
            height = artHeight;
            string tier = skill.Ultimate ? "unique" : skill.Tier >= 3 ? "super-rare" : skill.Tier == 2 ? "rare" : "common";
            var rarity = UiFactory.Panel("Tier illustration background", card, width * .04f, height * .065f, width * .92f, height * .535f, Color.white);
            rarity.sprite = RealtimeAssets.Sprite("Realtime/UI/tier-" + tier);
            rarity.raycastTarget = false;
            var art = RealtimeAssets.SkillIcon(skill.Id);
            if (art)
                ShowSprite("Skill illustration", card, art, width * .09f, height * .095f, width * .82f, height * .465f);
            else if (UltimateSkills.IsPulsedUltimate(skill.Id) || skill.Shape == SkillShape.Special)
            {
                var window = UiFactory.Rect("Ultimate artwork", card, width * .09f, height * .095f, width * .82f, height * .465f);
                DrawAssetPreview(window, "skill:" + skill.Id, width * .82f, height * .465f);
            }
            else
            {
                var window = UiFactory.Rect("Skill art placeholder", card, width * .09f, height * .095f, width * .82f, height * .465f);
                var illustration = UiFactory.Rect("Sketch skill motif", window, 0, 0, width * .82f, height * .465f).gameObject.AddComponent<InkIllustration>();
                illustration.assetId = "SKILL_" + skill.Shape.ToString().ToUpperInvariant();
                illustration.wash = Moss;
                illustration.raycastTarget = false;
            }

            if (frame)
            {
                var border = ShowSprite("Sketch card frame", card, frame, 0, 0, width, height);
                border.color = PlayerColor();
                UiFactory.Panel("Description paper", card, width * .068f, height * .726f, width * .871f, height * .237f, Paper).raycastTarget = false;
            }
            else
            {
                var backing = UiFactory.Panel("Card fallback", card, 0, 0, width, height, Paper);
                backing.raycastTarget = false;
                UiFactory.Panel("Name band", card, 8, height * .59f, width - 16, height * .09f, Color.black).raycastTarget = false;
            }

            int forged = 0 + ForgeLevel(skill.CopyId);
            var name = UiFactory.Label("Skill name", card, skill.UpgradedName(forged), width * .08f, height * .606f, width * .84f, height * .09f, Mathf.RoundToInt(width * .1f), Color.white, TextAnchor.MiddleCenter);
            name.fontStyle = FontStyle.Bold;
            UiFactory.Label("Skill stats", card, SkillCardStats(skill, forged), width * .075f, height * .735f,
                width * .85f, height * .21f, Mathf.RoundToInt(width * .075f), Ink, TextAnchor.MiddleCenter);
            return host;
        }

        // Tổng quan: Viết thông tin ngắn ở cuối lá bài.
        // Luồng xử lý: Lá tăng giáp hiện lượng giáp. Các lá khác hiện sát thương, số nhát nếu có, và thời gian hồi hoặc mức năng lượng cần, tính cả cấp nâng forged.
        // Dùng từ các thư mục CardRewards.
        // Gọi UpgradeAmount, UpgradeCooldown trong SkillCatalog.cs.
        static string SkillCardStats(Skill skill, int forged)
        {
            if (skill.Shape == SkillShape.Special)
                return skill.UpgradedHint(forged) + "\n" + (skill.Ultimate ? Skill.UpgradeCooldown(ArenaBattle.BaseUltimateCharge, forged).ToString("0") + " CHARGE" : Skill.UpgradeCooldown(skill.Cooldown, forged).ToString("0.0") + "s CD");
            if (skill.Shape == SkillShape.Buff)
                return "SHIELD +" + Skill.UpgradeAmount(skill.Shield, forged);

            string amount = Skill.UpgradeAmount(skill.Damage, forged) + (skill.Hits > 1 ? " × " + skill.Hits : "") + " DMG";
            string timing = skill.Ultimate && skill.Cooldown <= 0
                ? Skill.UpgradeCooldown(ArenaBattle.BaseUltimateCharge, forged).ToString("0") + " CHARGE"
                : Skill.UpgradeCooldown(skill.Cooldown, forged).ToString("0.00") + "s CD";
            return amount + "\n" + timing;
        }
    }
}
