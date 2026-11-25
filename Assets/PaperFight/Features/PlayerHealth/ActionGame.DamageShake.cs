// ============================================================================
// CHỨC NĂNG: MÁU, SÁT THƯƠNG VÀ PHẢN HỒI
// ============================================================================

using UnityEngine;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        const float DamageShakeDuration = .16f;

        float damageShakeRemaining, damageShakePhase, damageShakeStrength = 1;

        Vector2 damageShakeOffset, cameraBasePosition;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Bắt đầu một lần rung màn hình do sát thương.
        // Luồng xử lý: Game đặt thời gian rung còn lại về 0,16 giây và đổi nhịp rung cho lần này.
        void PushDamageShake() => PushDamageShake(1);

        // Tổng quan: Cho đòn ulti trúng quái rung mạnh hơn mức xem thử trong Settings.
        void PushDamageShake(float strength)
        {
            // Giữ biên độ mạnh hơn nếu có đòn khác trúng cùng lúc với ulti.
            if (damageShakeRemaining > 0 && strength < damageShakeStrength)
                return;
            damageShakeStrength = strength;
            damageShakeRemaining = DamageShakeDuration;
            damageShakePhase += 1.73f;
        }

        // Tổng quan: Cập nhật độ rung và vị trí khung hiển thị.
        // Luồng xử lý: Game giảm thời gian còn lại, tính độ lệch theo mức rung đã cài và làm rung yếu dần đến khi dừng. Khung trận được dịch khi đang ở màn phù hợp và không có cảnh chuyển hoặc cảnh chết; phần cài đặt rung cũng được dịch khi đang mở đúng mục.
        void AdvanceDamageShake(float dt)
        {
            damageShakeRemaining = Mathf.Max(0, damageShakeRemaining - dt);
            float t = 1 - damageShakeRemaining / DamageShakeDuration;
            float strength = (preferences != null ? preferences.ShakePixels : 6) * damageShakeStrength * (1 - t) * (1 - t);
            damageShakeOffset = damageShakeRemaining > 0 ? new Vector2(Mathf.Sin(t * 29 + damageShakePhase), Mathf.Cos(t * 35 + damageShakePhase) * .65f) * strength : Vector2.zero;
            if (board && (page == Page.Battle || settingsOpen && settingsTab == 3) && !cinematicActive && !deathActive && !(deathLayer && deathLayer.gameObject.activeSelf))
                PlaceArenaCamera();
            if (overlay)
                overlay.anchoredPosition = settingsOpen && settingsTab == 3 ? damageShakeOffset : Vector2.zero;
        }

        // Tổng quan: Dừng và xóa độ lệch rung màn hình đang giữ.
        // Luồng xử lý: Game đưa thời gian và độ lệch rung về 0, đồng thời đưa lớp giao diện phủ về vị trí ban đầu nếu có.
        void ClearDamageShake()
        {
            damageShakeRemaining = 0;
            damageShakeOffset = Vector2.zero;
            if (overlay)
                overlay.anchoredPosition = Vector2.zero;
        }
    }
}
