// ============================================================================
// CHỨC NĂNG: NHẬN BÀI VÀ RƯƠNG
// ============================================================================

using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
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
        RectTransform preparedBossChest;

        Image preparedBossChestArt;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Tìm những chiêu cuối đã nhận trong lượt.
        // Luồng xử lý: Game dùng lịch sử đã lưu và ghép thêm các phần thưởng đã nhận trên tầng hiện tại.
        IEnumerable<string> ClaimedUltimates() => claimedUltimates.Concat(runMap.nodes
            .Where(node => node.ultimateRewardClaimed).Select(node => node.ultimateRewardId));

        // Tổng quan: Mở đúng phần thưởng của rương chưa nhận.
        // Luồng xử lý: Rương boss chỉ giữ một sức mạnh chưa sở hữu. Các rương khác giữ danh sách lá để chọn.
        // Gọi HasChest trong RoomGrid.cs, IsUltimate, DrawUltimateReward và RewardFor trong SkillCatalog.cs, SaveRunCheckpoint trong ActionGame.Save.cs.
        void OpenChest()
        {
            if (!RoomStations.HasChest(currentNode) || currentNode.rewardClaimed)
                return;
            if (currentNode.type == RoomType.Boss)
            {
                currentNode.rewardOffer = rewardOffer = null;
                if (!currentNode.ultimateRewardClaimed && (!Skills.IsUltimate(currentNode.ultimateRewardId) ||
                    ClaimedUltimates().Contains(currentNode.ultimateRewardId)))
                    currentNode.ultimateRewardId = Skills.DrawUltimateReward(rewardRng, ClaimedUltimates());
            }
            else
            {
                if (currentNode.rewardOffer == null || currentNode.rewardOffer.Length == 0 || currentNode.rewardOffer.Any(id => !Skills.Exists(id)))
                    currentNode.rewardOffer = Skills.RewardFor(pool, rewardRng);
                rewardOffer = currentNode.rewardOffer;
            }

            currentNode.rewardDecisionPending = true;
            page = Page.Reward;
            paused = true;
            DrawChestReward();
            if (page == Page.Reward)
                SaveRunCheckpoint();
        }

        // Tổng quan: Hoàn tất lựa chọn phần thưởng rương.
        // Luồng xử lý: Game chỉ xử lý khi bảng thưởng đang mở, rương chưa dùng và lựa chọn hợp lệ. Bỏ qua sẽ đánh dấu rương đã dùng như khi nhận. Nếu chọn lá, game áp dụng hỗ trợ ngay hoặc thêm lá vào bộ; phòng rương được cộng vàng. Sau đó game cập nhật trang bị, đánh dấu đã nhận, trở lại trận, lưu và hiện thẻ nếu có chọn lá.
        // Gọi ApplySupportPickup, ShowCardAcquisition trong ActionGame.CardAcquisition.cs.
        // Gọi RefreshWorldPreviews trong ActionGame.WorldRendering.cs.
        // Gọi RenderHud trong ActionGame.Hud.cs.
        // Gọi SaveRunCheckpoint trong ActionGame.Save.cs.
        // Gọi Clear trong UiFactory.cs.
        // Gọi SyncEquippedSkills trong ActionGame.SkillDeck.cs.
        // Gọi Get trong SkillCatalog.cs.
        // Gọi FillNewSlots trong SkillEquipment.cs.
        // Gọi DrawStation trong ActionGame.RoomInteractions.cs.
        void CommitChest(string id)
        {
            if (page != Page.Reward || currentNode == null || currentNode.rewardClaimed)
                return;
            if (id != null && (currentNode.type == RoomType.Boss || rewardOffer == null || !rewardOffer.Contains(id) || Skills.Get(id).Ultimate))
                return;
            if (id != null)
            {
                if (SupportPickup.IsPickup(Skills.Get(id)))
                    ApplySupportPickup(id);
                else
                    pool.Add(id = Skills.NewCopy(id));
            }

            if (currentNode.type == RoomType.Chest)
                gold += ChestGold;
            SkillEquipment.FillNewSlots(loadout, pool, 0, unlockedSlots);
            SyncEquippedSkills();
            currentNode.rewardDecisionPending = false;
            currentNode.rewardClaimed = true;
            page = Page.Battle;
            paused = false;
            UiFactory.Clear(overlay);
            RefreshWorldPreviews();
            DrawStation();
            RenderHud();
            SaveRunCheckpoint();
            if (id != null)
                ShowCardAcquisition(id);
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Hiện phần thưởng có thể nhận từ rương.
        // Luồng xử lý: Rương boss hiện Ultimate để nhận hoặc bỏ qua. Rương thường hiện các lá để chọn hoặc bỏ qua và hiện vàng khi có.
        // Gọi DrawUltimateReward trong ActionGame.UltimateRewards.cs.
        // Gọi MoneyReadout trong ActionGame.GoldHud.cs.
        // Gọi Modal trong ActionGame.ScreenHelpers.cs.
        // Gọi SkillCard trong ActionGame.SkillCard.cs.
        // Gọi Clear, Button trong UiFactory.cs.
        // Gọi Get trong SkillCatalog.cs.
        void DrawChestReward()
        {
            if (currentNode.type == RoomType.Boss)
            {
                if (UltimateRewardPending)
                    DrawUltimateReward();
                else
                    CommitChest(null);
                return;
            }

            float cardY = 240, bottom = 674;
            UiFactory.Clear(overlay);
            var panel = Modal("OPEN CHEST", "", 1190, 780);
            int amount = currentNode.type == RoomType.Chest ? ChestGold : 0;
            if (amount > 0)
                MoneyReadout(panel, "Chest money reward", amount, 485, 174, 220, 55);
            if (rewardOffer != null)
                for (int i = 0; i < rewardOffer.Length; i++)
                {
                    string id = rewardOffer[i];
                    var skill = Skills.Get(id);
                    float x = (1190 - (rewardOffer.Length * 230 + (rewardOffer.Length - 1) * 95)) * .5f + i * 325;
                    SkillCard(panel, skill, x, cardY, 230, 315);
                    UiFactory.Button(panel, "TAKE", x + 17, cardY + 325, 196, 54, () => CommitChest(id), true, true);
                }

            UiFactory.Button(panel, "SKIP SKILL", 430, bottom, 330, 62, () => CommitChest(null));
        }

        // Tổng quan: Hiện phần thưởng của rương.
        // Luồng xử lý: Game chuyển sang bước vẽ phần thưởng rương.
        void DrawReward()
        {
            DrawChestReward();
        }

        // Tổng quan: Chuẩn bị trước hình rương boss.
        // Luồng xử lý: Nếu rương của phòng hiện tại đã chuẩn bị, game giữ nguyên. Nếu chưa, game dọn rương cũ, tạo hình rương ở vị trí boss, ẩn nó rồi bắt đầu chuẩn bị trước phần thưởng.
        // Gọi Chest trong BossGateLayout.cs.
        // Gọi ScreenPoint trong ActionGame.WorldViewTools.cs.
        // Gọi Rect, Panel trong UiFactory.cs.
        // Gọi StationSize, StationSprite trong ActionGame.Stations.cs.
        void PrepareBossChest()
        {
            if (preparedBossChest && preparedBossChestNode == currentNode.id)
                return;
            ClearPreparedBossChest();
            preparedBossChestNode = currentNode.id;
            var p = ScreenPoint(BossGateLayout.Chest(roomGeometry));
            var size = StationSize(currentNode);
            preparedBossChest = UiFactory.Rect("Prepared boss chest", actors, p.x, p.y, 1, 1);
            preparedBossChestArt = UiFactory.Panel("Station", preparedBossChest, 0, 0, size.x, size.y, Color.white);
            preparedBossChestArt.rectTransform.pivot = new Vector2(.5f, 0);
            preparedBossChestArt.preserveAspect = true;
            preparedBossChestArt.raycastTarget = false;
            preparedBossChestArt.sprite = StationSprite(currentNode);
            preparedBossChest.gameObject.SetActive(false);
            StartCoroutine(WarmBossRewards());
        }

        // Tổng quan: Chuẩn bị trước hình cổng và rương boss để dùng khi cần.
        // Luồng xử lý: Game tạm bật cổng và rương với hình rương trong suốt, chờ hết khung hình. Nếu vẫn ở cùng phòng boss chưa dọn, game đưa cổng về ẩn, ẩn rương và khôi phục độ rõ của hình rương.
        // Gọi EnableForWarmup, PrepareHidden trong BossPortalView.cs.
        System.Collections.IEnumerator WarmBossRewards()
        {
            var node = currentNode;
            var gate = bossPortal;
            var chest = preparedBossChest;
            var art = preparedBossChestArt;
            if (gate)
                gate.EnableForWarmup();
            if (chest)
            {
                chest.gameObject.SetActive(true);
                var opacity = art.gameObject.AddComponent<CanvasGroup>();
                opacity.alpha = 0;
                opacity.blocksRaycasts = false;
                art.canvasRenderer.cullTransparentMesh = false;
            }

            yield return new WaitForEndOfFrame();
            if (currentNode == node && !node.cleared)
            {
                if (gate)
                    gate.PrepareHidden();
                if (chest)
                {
                    chest.gameObject.SetActive(false);
                    art.GetComponent<CanvasGroup>().alpha = 1;
                }
            }
        }

        // Tổng quan: Dọn hình rương boss đã chuẩn bị trước.
        // Luồng xử lý: Game xóa hình rương nếu có và bỏ thông tin rương cùng phòng đã lưu.
        void ClearPreparedBossChest()
        {
            if (preparedBossChest)
                Destroy(preparedBossChest.gameObject);
            preparedBossChest = null;
            preparedBossChestArt = null;
            preparedBossChestNode = -1;
        }
    }
}
