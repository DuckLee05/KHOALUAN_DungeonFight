// ============================================================================
// CHỨC NĂNG: BẢN ĐỒ VÀ KHÁM PHÁ
// ============================================================================

using System.Collections.Generic;
using System;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        RectTransform minimapContent;

        Image minimapPlayer;

        RunMap minimapRun;

        int minimapStamp = int.MinValue;

        bool mapOpen;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Cho biết đường dẫn hình biểu tượng của một loại phòng.
        // Luồng xử lý: Game dùng tên type viết thường để tạo đường dẫn hình phòng tương ứng.
        static string RoomIcon(RoomType type) => "Realtime/UI/icon-" + type.ToString().ToLowerInvariant();

        // Tổng quan: Kiểm tra một phòng có được hiện trên bản đồ không.
        // Luồng xử lý: Game dựa vào thông tin khám phá của node trên runMap để quyết định.
        // Gọi Visible trong MapDiscovery.cs.
        bool MapKnown(RoomNode node) => MapDiscovery.Visible(runMap, node);

        // Tổng quan: Hiện bản đồ những phòng đã được khám phá.
        // Luồng xử lý: Game thực hiện bước vẽ bản đồ đã khám phá.
        void ShowRunMap()
        {
            DrawExploredMap();
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Vẽ một phòng trên bản đồ.
        // Luồng xử lý: Game tạo hình phòng tại center, đổi độ sáng tùy đã ghé và chọn biểu tượng loại phòng hoặc dấu chưa biết theo thông tin khám phá. Với bản đồ lớn, game còn ghi tên loại phòng khi đã biết.
        // Gọi TypeKnown trong MapDiscovery.cs.
        // Gọi Sprite trong RealtimeAssets.cs.
        // Gọi Rect, Panel, Label trong UiFactory.cs.
        void DrawMapNode(Transform parent, RoomNode node, Vector2 center, float width, float height, bool compact)
        {
            var host = UiFactory.Rect("Map node " + node.id, parent, center.x - width * .5f, center.y - height * .5f, width, height);
            var room = UiFactory.Panel("Map room " + node.id, host, 0, 0, width, height, node.visited ? Color.white : new Color(.42f, .44f, .43f, 1));
            room.sprite = RealtimeAssets.Sprite("Realtime/UI/map-room");
            room.raycastTarget = false;
            room.preserveAspect = true;
            room.rectTransform.pivot = new Vector2(.5f, .5f);
            room.rectTransform.anchoredPosition = new Vector2(width * .5f, -height * .5f);
            bool typeKnown = MapDiscovery.TypeKnown(runMap, node);
            string path = typeKnown ? RoomIcon(node.type) : "Realtime/UI/icon-unknown";
            var art = RealtimeAssets.Sprite(path);
            if (art)
            {
                float size = compact ? Mathf.Min(width, height) * .48f : Mathf.Min(width, height) * .46f;
                var icon = UiFactory.Panel("Map type icon", parent, center.x - size * .5f, center.y - size * .5f, size, size, node.visited ? Color.white : new Color(.78f, .78f, .78f, typeKnown ? 1 : .7f));
                icon.sprite = art;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
            }

            if (!compact && typeKnown)
                UiFactory.Label("Room type", parent, node.type.ToString().ToUpperInvariant(), center.x - 75, center.y + height * .57f, 150, 24, 16, Ink, TextAnchor.MiddleCenter);
        }

        // Tổng quan: Cập nhật bản đồ nhỏ quanh phòng hiện tại.
        // Luồng xử lý: Nếu thiếu bản đồ hoặc phòng hiện tại, game dừng. Khi bản đồ hoặc trạng thái khám phá thay đổi, game vẽ lại các phòng được thấy và đường nối; sau đó đặt dấu người chơi ở giữa và xoay theo hướng đang nhìn.
        // Gọi Doors, Neighbour trong RoomContent.cs.
        // Gọi Sprite trong RealtimeAssets.cs.
        // Gọi Clear, Line, Panel trong UiFactory.cs.
        void UpdateMinimap()
        {
            if (!minimapContent || runMap == null || currentNode == null)
                return;
            int stamp = runMap.current * 397;
            foreach (var n in runMap.nodes)
                stamp = unchecked(stamp * 31 + (n.visited ? 1 : 0) + (n.cleared ? 2 : 0));
            if (minimapRun != runMap || stamp != minimapStamp)
            {
                minimapRun = runMap;
                minimapStamp = stamp;
                UiFactory.Clear(minimapContent);
                minimapPlayer = null;
                // Tổng quan: Tìm vị trí một phòng trên bản đồ nhỏ.
                // Luồng xử lý: Game đặt n tương đối với currentNode, theo khoảng cách cố định giữa các phòng.
                Vector2 Point(RoomNode n) => new Vector2(107 + (n.x - currentNode.x) * 26, 62 + (n.y - currentNode.y) * 22);
                foreach (var n in runMap.nodes.Where(MapKnown))
                {
                    foreach (var side in n.Doors())
                    {
                        var next = runMap.Neighbour(n, side);
                        if (next == null || next.id < n.id || !MapKnown(next))
                            continue;
                        UiFactory.Line(minimapContent, Point(n), Point(next), new Color(Ink.r, Ink.g, Ink.b, .34f), 2);
                    }
                }

                foreach (var n in runMap.nodes.Where(MapKnown))
                    DrawMapNode(minimapContent, n, Point(n), 31, 25, true);
                minimapPlayer = UiFactory.Panel("Player direction", minimapContent, 0, 0, 22, 22, Color.white);
                minimapPlayer.sprite = RealtimeAssets.Sprite("Realtime/UI/icon-player");
                minimapPlayer.raycastTarget = false;
                minimapPlayer.preserveAspect = true;
                minimapPlayer.rectTransform.pivot = new Vector2(.5f, .5f);
            }

            if (!minimapPlayer || battle == null)
                return;
            minimapPlayer.rectTransform.anchoredPosition = new Vector2(107, -62);
            minimapPlayer.rectTransform.localRotation = Quaternion.Euler(0, 0, -90 - Mathf.Atan2(battle.Facing.Y, battle.Facing.X) * Mathf.Rad2Deg);
        }

        // Tổng quan: Mở bản đồ những phòng đã khám phá.
        // Luồng xử lý: Nếu chưa có bản đồ hoặc đang ở menu, game dừng. Nếu có, game tạm dừng, tạo bảng bản đồ và ghi số tầng, sắp các phòng được thấy vừa khung, vẽ đường nối và dấu hướng người chơi rồi thêm nút quay lại.
        // Gọi Doors, Neighbour trong RoomContent.cs.
        // Gọi Modal, ResumeScreen trong ActionGame.ScreenHelpers.cs.
        // Gọi Sprite trong RealtimeAssets.cs.
        // Gọi Clear, Line, Panel, Button trong UiFactory.cs.
        void DrawExploredMap()
        {
            if (runMap == null || page == Page.Menu)
                return;
            mapOpen = true;
            paused = true;
            UiFactory.Clear(overlay);
            var panel = Modal("EXPLORED MAP", "CHAIN " + (chainIndex + 1), 1350, 920);
            var known = runMap.nodes.Where(MapKnown).ToArray();
            int minX = known.Min(n => n.x), minY = known.Min(n => n.y), maxX = known.Max(n => n.x), maxY = known.Max(n => n.y);
            float scale = Mathf.Min(940f / Mathf.Max(2, maxX - minX + 2), 500f / Mathf.Max(2, maxY - minY + 2));
            // Tổng quan: Tìm vị trí một phòng trên bản đồ lớn.
            // Luồng xử lý: Game đặt n tương đối với vùng các phòng được biết và điều chỉnh khoảng cách theo scale để vừa bảng.
            Vector2 Point(RoomNode n) => new Vector2(675 + (n.x - (minX + maxX) * .5f) * scale, 460 + (n.y - (minY + maxY) * .5f) * scale);
            foreach (var node in known)
            {
                foreach (var side in node.Doors())
                {
                    var next = runMap.Neighbour(node, side);
                    if (next == null || next.id < node.id || !MapKnown(next))
                        continue;
                    UiFactory.Line(panel, Point(node), Point(next), new Color(Ink.r, Ink.g, Ink.b, .48f), 3);
                }
            }

            float iconSize = Mathf.Clamp(scale * .7f, 74, 110);
            foreach (var node in known)
                DrawMapNode(panel, node, Point(node), iconSize, iconSize * .78f, false);
            var mark = RealtimeAssets.Sprite("Realtime/UI/icon-player");
            if (mark && currentNode != null)
            {
                var center = Point(currentNode);
                var arrow = UiFactory.Panel("Player direction", panel, center.x - 17, center.y - 17, 34, 34, Color.white);
                arrow.sprite = mark;
                arrow.raycastTarget = false;
                arrow.preserveAspect = true;
                arrow.rectTransform.pivot = new Vector2(.5f, .5f);
                arrow.rectTransform.anchoredPosition = new Vector2(center.x, -center.y);
                if (battle != null)
                    arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, -90 - Mathf.Atan2(battle.Facing.Y, battle.Facing.X) * Mathf.Rad2Deg);
            }

            UiFactory.Button(panel, "BACK [M]", 520, 814, 310, 66, ResumeScreen);
        }
    }
}
