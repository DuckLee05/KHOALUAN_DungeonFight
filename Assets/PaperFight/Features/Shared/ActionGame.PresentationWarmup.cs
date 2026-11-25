// ============================================================================
// CHỨC NĂNG: CÔNG CỤ DÙNG CHUNG
// ============================================================================

using PaperFight.Realtime;
using System.Collections;
using System.Linq;
using System;
using UnityEngine.UI;
using UnityEngine;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- HÀM VẼ DÙNG CHUNG ----------------
        // Tổng quan: Tải trước hình ảnh cần dùng cho chuyển cảnh và phần thưởng.
        // Luồng xử lý: Game lần lượt tải ảnh cửa, phần thưởng, cổng boss và rương, rồi chuẩn bị các phần hiển thị liên quan. Sau đó game tải trước ảnh kỹ năng cùng các hình nền độ hiếm và nhãn kỹ năng.
        // Dùng từ các thư mục GameLoop.
        // Gọi WarmAssets trong BossPortalView.cs.
        // Gọi EnsureCardRevealView trong ActionGame.CardAcquisition.cs.
        // Gọi EnsureDoorTransition trong ActionGame.Cinematics.cs.
        // Gọi Sprite trong RealtimeAssets.cs.
        IEnumerator WarmPresentationAssets()
        {
            foreach (var resource in new[]
            {
                "Realtime/World/transition-doors",
                "Realtime/UI/card-reward-burst",
                "Realtime/UI/skill-card-frame-clean",
                "Realtime/World/boss-portal-frame",
                "Realtime/World/boss-portal-door",
                "Realtime/Stations/chest-closed",
                "Realtime/Stations/chest-open"
            }

            )
                yield return Resources.LoadAsync<Texture2D>(resource);
            EnsureDoorTransition();
            EnsureCardRevealView();
            BossPortalView.WarmAssets();
            foreach (var skill in Skills.Catalog())
            {
                yield return Resources.LoadAsync<Texture2D>(RealtimeAssets.SkillIconPath(skill.Id));
                RealtimeAssets.SkillIcon(skill.Id);
            }

            foreach (var resource in new[]
            {
                "tier-common",
                "tier-rare",
                "tier-super-rare",
                "tier-unique",
                "skill-tag-melee",
                "skill-tag-support",
                "skill-tag-range",
                "skill-tag-magic",
                "skill-tag-ultimate"
            }

            )
            {
                yield return Resources.LoadAsync<Texture2D>("Realtime/UI/" + resource);
                RealtimeAssets.Sprite("Realtime/UI/" + resource);
            }
        }
    }
}
