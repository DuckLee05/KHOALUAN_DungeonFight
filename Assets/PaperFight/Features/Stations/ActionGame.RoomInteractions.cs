// ============================================================================
// CHỨC NĂNG: TRẠM VÀ TƯƠNG TÁC TRONG PHÒNG
// ============================================================================

using System.Collections;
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
        Text worldInteractionPrompt;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Xác định vị trí tương tác chính trong phòng.
        // Luồng xử lý: Phòng boss dùng vị trí rương boss; phòng bắt đầu dùng vị trí lệch khỏi tâm, còn các phòng khác dùng tâm phòng.
        // Gọi Chest trong BossGateLayout.cs.
        // Gọi V2 trong ArenaTypes.cs.
        V2 StationPosition()
        {
            if (currentNode.type == RoomType.Boss)
                return BossGateLayout.Chest(roomGeometry);
            if (currentNode.type == RoomType.Start)
                return StarterCardPosition;
            return roomGeometry.Center;
        }

        // Tổng quan: Kiểm tra người chơi có đủ gần một trạm đang tương tác được hay không.
        // Luồng xử lý: Cửa hàng và phòng đầu kiểm tra món gần nhất; rương cần tồn tại và chưa nhận.
        // Gọi HasChest trong RoomGrid.cs, NearestShopSlot trong ActionGame.Shop.cs và NearStarterCard trong ActionGame.CardAcquisition.cs.
        bool NearStation()
        {
            if (battle == null || roomGeometry == null || currentNode == null)
                return false;
            if (currentNode.type == RoomType.Shop)
                return NearestShopSlot() >= 0;
            if (currentNode.type == RoomType.Start)
                return NearStarterCard();
            bool available = currentNode.type == RoomType.Upgrade || RoomStations.HasChest(currentNode) && !currentNode.rewardClaimed;
            return available && V2.Distance(battle.Player, StationPosition()) < 1.65f;
        }

        // Tổng quan: Thực hiện tương tác phù hợp với phòng hiện tại.
        // Luồng xử lý: Nếu không ở màn trận, đang ở hành lang, chưa có phòng hoặc chưa đủ gần, game dừng. Nếu hợp lệ, phòng bắt đầu nhận lá đầu, cửa hàng mở món gần nhất, phòng nâng cấp mở lời chào, còn rương hoặc phòng chiến đấu đã dọn mở rương. fromClick hiện không thay đổi lựa chọn này.
        // Gọi ClaimStarterCard trong ActionGame.CardAcquisition.cs.
        // Gọi OpenChest trong ActionGame.ChestRewards.cs.
        // Gọi ShowForgeGreeting trong ActionGame.Forge.cs.
        // Gọi OpenShopItem, NearestShopSlot trong ActionGame.Shop.cs.
        void TryInteract(bool fromClick = false)
        {
            if (page != Page.Battle || inCorridor || currentNode == null || !NearStation())
                return;
            switch (currentNode.type)
            {
                case RoomType.Start:
                    ClaimStarterCard();
                    break;
                case RoomType.Shop:
                    OpenShopItem(NearestShopSlot());
                    break;
                case RoomType.Upgrade:
                    ShowForgeGreeting();
                    break;
                case RoomType.Chest:
                case RoomType.Battle when currentNode.cleared:
                case RoomType.Boss when currentNode.cleared:
                    OpenChest();
                    break;
            }
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Dựng hình vật tương tác trong phòng.
        // Luồng xử lý: Game chuẩn bị cổng boss, dọn trạm cũ khi cần rồi chọn hình lá đầu, cửa hàng, lò rèn hoặc rương theo phòng và trạng thái. Với rương boss đã chuẩn bị sẵn, game đưa hình ra và chạy hiệu ứng xuất hiện; với cửa hàng, game chuẩn bị hàng và vẽ các món trên sàn.
        // Gọi EnsureBossPortal trong ActionGame.BossPortal.cs.
        // Gọi Initialize trong RewardArrivalView.cs.
        // Gọi PrepareBossChest trong ActionGame.ChestRewards.cs.
        // Gọi HasChest, CanHaveBossChest và DepthPoint trong RoomGrid.cs.
        // Gọi ScreenPoint trong ActionGame.WorldViewTools.cs.
        // Gọi ById, Sprite trong RealtimeAssets.cs.
        // Gọi Rect, Panel trong UiFactory.cs.
        // Gọi EnsureShopStock, DrawFloorShop trong ActionGame.Shop.cs.
        // Gọi SetShopStation trong ArenaBattle.ShopStation.cs.
        // Gọi StationSize, StationSprite trong ActionGame.Stations.cs.
        void DrawStation()
        {
            EnsureBossPortal();
            shopSelection = -1;
            forgeTalking = false;
            if (stationRoot && stationNode == currentNode?.id && stationArt && currentNode.cleared && RoomStations.HasChest(currentNode))
                return;
            if (stationRoot)
            {
                wallDepth.Remove(stationRoot);
                Destroy(stationRoot.gameObject);
            }

            stationRoot = null;
            if (inCorridor || currentNode == null || roomGeometry == null)
                return;
            string label = currentNode.HasStarterCards ? "CARD" : currentNode.type == RoomType.Shop ? "SHOP" : currentNode.type == RoomType.Upgrade ? "FORGE" : RoomStations.HasChest(currentNode) ? "CHEST" : null;
            if (label == "CARD")
            {
                stationRoot = UiFactory.Rect("Starter room interactions", roomLayer, 0, 0, 1, 1);
                DrawStarterCard(stationRoot);
                return;
            }
            if (label == null)
            {
                if (RoomStations.CanHaveBossChest(currentNode))
                    PrepareBossChest();
                return;
            }

            stationNode = currentNode.id;
            if (label == "CHEST" && preparedBossChest && preparedBossChestNode == currentNode.id)
            {
                stationRoot = preparedBossChest;
                stationArt = preparedBossChestArt;
                preparedBossChest = null;
                preparedBossChestArt = null;
                preparedBossChestNode = -1;
                wallDepth[stationRoot] = ScreenPoint(RoomStations.DepthPoint(currentNode, roomGeometry)).y;
                stationRoot.gameObject.SetActive(true);
                stationRoot.gameObject.AddComponent<RewardArrivalView>().Initialize(stationArt, StationSize(currentNode).x);
                return;
            }

            var p = ScreenPoint(StationPosition());
            stationRoot = UiFactory.Rect("Room interaction", label == "CARD" ? roomLayer : actors, p.x, p.y, 1, 1);
            if (label != "CARD")
                wallDepth[stationRoot] = ScreenPoint(RoomStations.DepthPoint(currentNode, roomGeometry)).y;
            var size = StationSize(currentNode);
            var icon = UiFactory.Panel("Station", stationRoot, 0, 0, size.x, size.y, Color.white);
            icon.rectTransform.pivot = new Vector2(.5f, 0);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            stationArt = icon;
            string stationIcon = label == "GATE" ? "exit" : label.ToLowerInvariant();
            icon.sprite = StationSprite(currentNode) ?? RealtimeAssets.Sprite("Realtime/UI/icon-" + stationIcon) ?? circle;
            if (label == "CHEST" && currentNode.cleared)
                stationRoot.gameObject.AddComponent<RewardArrivalView>().Initialize(icon, size.x);
            if (currentNode.type == RoomType.Shop)
            {
                EnsureShopStock();
                battle.SetShopStation(currentNode);
                var parent = worldPreviewRooms.TryGetValue(currentNode.id, out var preview) ? preview : roomLayer;
                DrawFloorShop(currentNode, roomGeometry, sceneOrigin, parent);
            }
        }

        // Tổng quan: Hiện lời nhắc tương tác gần cổng hoặc trạm.
        // Luồng xử lý: Game tạo dòng nhắc nếu chưa có, rồi chỉ hiện khi đang chơi, không tạm dừng hoặc chuyển cảnh, không ở hành lang và ở gần cổng hay trạm. Nội dung và vị trí thay đổi theo nơi tương tác; dòng nhắc cho biết phím và thao tác hiện có.
        // Gọi PortalIsClosest trong ActionGame.BossPortal.cs.
        // Gọi Gate trong BossGateLayout.cs.
        // Gọi Label trong RealtimeBindings.cs.
        // Gọi ScreenPoint trong ActionGame.WorldViewTools.cs.
        // Gọi Label trong UiFactory.cs.
        // Gọi ShopFloorPosition, NearestShopSlot trong ActionGame.Shop.cs.
        // Gọi StationSize trong ActionGame.Stations.cs.
        void UpdateInteractionPrompt()
        {
            if (!worldInteractionPrompt)
            {
                worldInteractionPrompt = UiFactory.Label("World interaction prompt", root, "", 0, 0, 460, 62, 20, Color.white, TextAnchor.MiddleCenter);
                var edge = worldInteractionPrompt.gameObject.AddComponent<Outline>();
                edge.effectColor = Color.black;
                edge.effectDistance = new Vector2(2, -2);
            }

            bool portal = PortalIsClosest();
            bool visible = page == Page.Battle && !paused && !cinematicActive && !inCorridor && (portal || stationRoot && NearStation());
            worldInteractionPrompt.gameObject.SetActive(visible);
            if (!visible)
                return;
            var point = portal ? ScreenPoint(BossGateLayout.Gate(roomGeometry)) : currentNode.type == RoomType.Shop ? ScreenPoint(ShopFloorPosition(currentNode, roomGeometry, NearestShopSlot())) : ScreenPoint(StationPosition());
            var position = new Vector2(board.anchoredPosition.x + point.x, board.anchoredPosition.y - point.y + (portal ? bossPortal.GetComponent<RectTransform>().rect.height + 30 : currentNode.type == RoomType.Shop ? 185 : StationSize(currentNode).y + 30));
            worldInteractionPrompt.rectTransform.anchoredPosition = position + new Vector2(-230, 0);
            worldInteractionPrompt.text = "[" + bindings.Label(ActionRole.Interact) + "] " + (portal ? "ENTER" : "INTERACT");
        }
    }
}
