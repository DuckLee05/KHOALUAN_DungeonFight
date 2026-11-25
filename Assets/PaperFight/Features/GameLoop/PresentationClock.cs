// ============================================================================
// CHỨC NĂNG: ĐIỀU HÀNH GAME
// ============================================================================

using UnityEngine;

namespace PaperFight.Unity
{
    public static class PresentationClock
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public static float WorldScale = 1;

        // Tổng quan: Cho biết khoảng thời gian dùng để cập nhật hình ảnh trong thế giới trận đấu.
        // Luồng xử lý: Game lấy thời gian thực vừa trôi qua nhân với WorldScale; khi WorldScale bằng 0, khoảng thời gian này bằng 0.
        public static float WorldDelta => Time.unscaledDeltaTime * WorldScale;


        // ---------------- TRÌNH TỰ ĐIỀU HÀNH ----------------
        // Tổng quan: Đưa tốc độ cập nhật hình ảnh về bình thường khi khởi tạo lại.
        // Luồng xử lý: Game đặt WorldScale về 1.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => WorldScale = 1;
    }
}
