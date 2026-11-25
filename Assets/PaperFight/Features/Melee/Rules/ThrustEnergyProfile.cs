// ============================================================================
// CHỨC NĂNG: ĐÁNH SONG ĐAO VÀ CHẠM ĐÒN
// ============================================================================

using System;

namespace PaperFight.Realtime
{
    public static class ThrustEnergyProfile
    {
        public const float DualWidth = .70f, DualOverhang = .20f;
        // Tổng quan: Xác định chiều rộng vệt năng lượng ở một điểm của đòn đâm.
        // Luồng xử lý: Game giữ phase trong khoảng từ 0 đến 1. Dọc theo vệt, chiều rộng tăng nhẹ, sau đó nở nhanh đến maximum rồi thu dần về 0 ở cuối.
        public static float Width(float phase, float maximum)
        {
            phase = Math.Max(0, Math.Min(1, phase));
            if (phase < .56f)
                return maximum * (.16f + .12f * phase / .56f);
            if (phase < .62f)
                return maximum * (.28f + .72f * (phase - .56f) / .06f);
            return maximum * (1 - phase) / .38f;
        }
    }
}
