// ============================================================================
// CHỨC NĂNG: TRẠM VÀ TƯƠNG TÁC TRONG PHÒNG
// ============================================================================

using System.Collections.Generic;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        Image stationArt;

        int preparedBossChestNode = -1, stationNode = -1;

        Sprite[] forgeFrames;

        RectTransform stationDialog;

        // Tổng quan: Cho biết bảng đối thoại của trạm có đang hiện không.
        // Luồng xử lý: Game kiểm tra stationDialog tồn tại và đang hiển thị trong giao diện.
        bool StationDialogActive => stationDialog && stationDialog.gameObject.activeInHierarchy;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chọn hình phù hợp cho vật tương tác trong phòng.
        // Luồng xử lý: Game chọn mặt sau thẻ đầu, quầy hàng, hình lò rèn hoặc rương mở hay đóng theo loại phòng và trạng thái nhận thưởng. Nếu không có hình phù hợp, game trả trống.
        // Gọi IsCombat trong RoomContent.cs.
        // Gọi ById, Sprite, Frames, FullSprite trong RealtimeAssets.cs.
        Sprite StationSprite(RoomNode node)
        {
            if (node.HasStarterCards)
                return RealtimeAssets.ById("ui.card-back");
            if (node.type == RoomType.Shop)
                return RealtimeAssets.Sprite("Realtime/Stations/shop-stall");
            if (node.type == RoomType.Upgrade)
            {
                if (forgeFrames == null || forgeFrames.Length == 0)
                    forgeFrames = RealtimeAssets.Frames("Realtime/Stations/forge-strip", 4, true);
                return forgeFrames.Length > 0 ? forgeFrames[0] : null;
            }

            if (node.type == RoomType.Chest || RoomCombat.IsCombat(node.type))
                return RealtimeAssets.FullSprite("Realtime/Stations/chest-" + (node.rewardClaimed ? "open" : "closed"));
            return null;
        }

        // Tổng quan: Chọn kích thước hiển thị của vật tương tác theo loại phòng.
        // Luồng xử lý: Game dùng kích thước riêng cho thẻ đầu, cửa hàng và lò rèn; các trường hợp còn lại dùng kích thước rương.
        Vector2 StationSize(RoomNode node) => node.type == RoomType.Start ? new Vector2(64, 55) : node.type == RoomType.Shop ? new Vector2(330, 250) : node.type == RoomType.Upgrade ? new Vector2(180, 220) : new Vector2(250, 167);

        // Tổng quan: Cập nhật hình hàng hóa và trạm trong phòng.
        // Luồng xử lý: Game ẩn các món đã bán và làm nổi món gần người chơi trong cửa hàng hiện tại. Với lò rèn, game đổi hình theo thời gian; với rương, game chọn hình mở hoặc đóng theo trạng thái nhận thưởng và màn thưởng.
        // Gọi IsCombat trong RoomContent.cs.
        // Gọi FullSprite trong RealtimeAssets.cs.
        // Gọi NearestShopSlot trong ActionGame.Shop.cs.
        void RenderStationPresentation()
        {
            int near = page == Page.Battle && !paused ? NearestShopSlot() : -1;
            foreach (var pair in shopFloorViews)
            {
                var node = runMap != null && pair.Key < runMap.nodes.Count ? runMap.nodes[pair.Key] : currentNode;
                foreach (var view in pair.Value)
                {
                    if (!view.Root)
                        continue;
                    view.Root.gameObject.SetActive(node != null && (node.shopMask & (1 << view.Slot)) == 0);
                    view.Highlight.enabled = !inCorridor && currentNode != null && currentNode.id == pair.Key && view.Slot == near;
                }
            }

            if (stationArt && currentNode != null)
            {
                if (currentNode.type == RoomType.Upgrade && forgeFrames != null && forgeFrames.Length > 0)
                    stationArt.sprite = forgeFrames[(int)((battle?.Elapsed ?? 0) * 8) % forgeFrames.Length];
                else if (currentNode.type == RoomType.Chest || RoomCombat.IsCombat(currentNode.type))
                    stationArt.sprite = RealtimeAssets.FullSprite("Realtime/Stations/chest-" + (currentNode.rewardClaimed || page == Page.Reward ? "open" : "closed"));
            }
        }
    }
}
