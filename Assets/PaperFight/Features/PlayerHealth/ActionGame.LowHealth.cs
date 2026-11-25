// ============================================================================
// CHỨC NĂNG: MÁU, SÁT THƯƠNG VÀ PHẢN HỒI
// ============================================================================

using UnityEngine;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        ScreenVignetteGraphic lowHealthEdge;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị viền đỏ cảnh báo máu thấp.
        // Luồng xử lý: Game tạo lớp phủ toàn màn hình, đặt viền cảnh báo phía trên và ẩn nó cho đến khi cần; lớp này không cản thao tác.
        // Gọi Rect, Fill trong UiFactory.cs.
        void PrepareLowHealthEdge()
        {
            var rect = UiFactory.Rect("Low health red screen edge", canvas.transform, 0, 0, 1920, 1080);
            UiFactory.Fill(rect);
            var layer = rect.gameObject.AddComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingOrder = 500;
            lowHealthEdge = rect.gameObject.AddComponent<ScreenVignetteGraphic>();
            lowHealthEdge.raycastTarget = false;
            lowHealthEdge.enabled = false;
        }

        // Tổng quan: Bật và cập nhật viền cảnh báo khi máu người chơi thấp.
        // Luồng xử lý: Game chỉ hiện viền khi đang ở trận, người chơi còn sống nhưng có dưới 3 máu, và không phát cảnh chết hay chuyển cảnh. Khi hiện, độ đậm của viền thay đổi theo nhịp tim dựa trên thời gian thực.
        // Gọi HeartbeatStrength trong ScreenVignetteGraphic.cs.
        void AdvanceLowHealthEdge()
        {
            if (!lowHealthEdge)
                return;
            bool show = page == Page.Battle && battle != null && battle.Hp > 0 && battle.Hp < 3 && !deathActive && !cinematicActive;
            lowHealthEdge.enabled = show;
            if (show)
            {
                lowHealthEdge.Strength = ScreenVignetteGraphic.HeartbeatStrength(Time.unscaledTime);
                lowHealthEdge.SetVerticesDirty();
            }
        }
    }
}
