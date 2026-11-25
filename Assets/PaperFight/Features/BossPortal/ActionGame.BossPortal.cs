// ============================================================================
// CHỨC NĂNG: CỔNG BOSS VÀ QUA TẦNG
// ============================================================================

using System.Collections;
using System.Linq;
using System;
using UnityEngine.UI;
using PaperFight.Realtime;
using UnityEngine;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        BossPortalView bossPortal;

        int portalNode = -1;

        // Tổng quan: Cho biết phòng hiện tại có cổng boss để đi tiếp không.
        // Luồng xử lý: Game chỉ tính là có cổng khi không ở hành lang và phòng hiện tại là phòng boss đã dọn.
        bool HasBossPortal => !inCorridor && currentNode != null && currentNode.type == RoomType.Boss && currentNode.cleared;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Kiểm tra người chơi có đứng gần cổng boss không.
        // Luồng xử lý: Game yêu cầu cổng đã có, có trận và người chơi cách vị trí cổng dưới 1 đơn vị.
        // Gọi Gate trong BossGateLayout.cs.
        // Gọi Distance trong ArenaTypes.cs.
        bool NearBossPortal() => HasBossPortal && battle != null && V2.Distance(battle.Player, BossGateLayout.Gate(roomGeometry)) < 1.0f;

        // Tổng quan: Kiểm tra cổng boss có phải nơi tương tác gần hơn không.
        // Luồng xử lý: Game yêu cầu người chơi ở gần cổng; nếu cũng gần trạm, cổng phải gần người chơi hơn trạm.
        // Gọi Gate trong BossGateLayout.cs.
        // Gọi Distance trong ArenaTypes.cs.
        // Gọi NearStation, StationPosition trong ActionGame.RoomInteractions.cs.
        bool PortalIsClosest() => NearBossPortal() && (!NearStation() || V2.Distance(battle.Player, BossGateLayout.Gate(roomGeometry)) < V2.Distance(battle.Player, StationPosition()));

        // Tổng quan: Chuẩn bị và hiện cổng trong phòng boss.
        // Luồng xử lý: Nếu không ở phòng boss cần chuẩn bị, game dọn cổng cũ. Nếu cổng của phòng hiện tại đã có, game cho cổng xuất hiện khi phòng đã dọn; nếu chưa có, game tạo cổng và ánh sáng trên sàn, giữ ẩn khi phòng chưa dọn.
        // Gọi Appear, Initialize, PrepareHidden trong BossPortalView.cs.
        // Gọi Gate trong BossGateLayout.cs.
        // Gọi ScreenPoint, Place trong ActionGame.WorldViewTools.cs.
        // Gọi Panel, Rect trong UiFactory.cs.
        void EnsureBossPortal()
        {
            bool preparing = !inCorridor && currentNode != null && currentNode.type == RoomType.Boss;
            if (!HasBossPortal && !preparing)
            {
                ClearBossPortal();
                return;
            }

            if (bossPortal && portalNode == currentNode.id)
            {
                if (HasBossPortal && (bossPortal.Warming || !bossPortal.gameObject.activeSelf))
                    bossPortal.Appear();
                return;
            }

            ClearBossPortal();
            portalNode = currentNode.id;
            float width = BossGateLayout.Width * Unit;
            var point = ScreenPoint(BossGateLayout.Gate(roomGeometry));
            var floor = UiFactory.Panel("Portal light across floor", roomLayer, 0, 0, width * 2.4f, width * .85f, Color.white);
            floor.raycastTarget = false;
            floor.rectTransform.pivot = new Vector2(.5f, .5f);
            Place(floor.rectTransform, point + new Vector2(0, width * .18f));
            var gate = UiFactory.Rect("Boss white light gate", actors, point.x, point.y, width, width * 1.2f);
            gate.pivot = new Vector2(.5f, 0);
            wallDepth[gate] = point.y + .10f * Unit;
            bossPortal = gate.gameObject.AddComponent<BossPortalView>();
            bossPortal.Initialize(width, floor);
            if (!HasBossPortal)
                bossPortal.PrepareHidden();
        }

        // Tổng quan: Dọn hình cổng boss hiện tại.
        // Luồng xử lý: Game bỏ thông tin thứ tự hiển thị, ẩn và xóa hình cổng nếu có, rồi đặt lại thông tin phòng của cổng.
        void ClearBossPortal()
        {
            if (bossPortal)
            {
                wallDepth.Remove(bossPortal.transform as RectTransform);
                bossPortal.gameObject.SetActive(false);
                Destroy(bossPortal.gameObject);
            }

            bossPortal = null;
            portalNode = -1;
        }

        // Tổng quan: Đi qua cổng boss khi đủ điều kiện.
        // Luồng xử lý: Nếu người chơi chưa đủ gần, chưa có hình cổng hoặc cổng chưa mở, game dừng. Nếu đủ điều kiện, game bắt đầu chuyển sang tầng tiếp theo.
        // Gọi AdvanceChain trong ActionGame.FloorProgression.cs.
        void InteractWithPortal()
        {
            if (!NearBossPortal() || !bossPortal || !bossPortal.Open)
                return;
            AdvanceChain();
        }

        // Tổng quan: Tìm vị trí cổng boss trên màn hình.
        // Luồng xử lý: Game đổi vị trí cổng trong phòng sang vị trí hiển thị, tính thêm vị trí khung trận và điều chỉnh theo chiều cao hình cổng nếu có.
        // Gọi Gate trong BossGateLayout.cs.
        // Gọi ScreenPoint trong ActionGame.WorldViewTools.cs.
        Vector2 PortalScreenCentre()
        {
            var p = ScreenPoint(BossGateLayout.Gate(roomGeometry));
            return new Vector2(p.x + board.anchoredPosition.x, p.y - board.anchoredPosition.y - (bossPortal ? bossPortal.GetComponent<RectTransform>().rect.height * .45f : 0));
        }
    }
}
