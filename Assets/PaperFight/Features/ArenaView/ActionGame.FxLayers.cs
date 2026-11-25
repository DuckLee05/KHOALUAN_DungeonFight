// ============================================================================
// CHỨC NĂNG: HIỂN THỊ KHU VỰC VÀ NHÂN VẬT
// ============================================================================

using UnityEngine;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        RectTransform contactGlowLayer, contactBodyLayer, fxWeaponLayer, fxGlowLayer, fxBodyLayer;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị các lớp để hiển thị hiệu ứng chiến đấu.
        // Luồng xử lý: Nếu lớp hiệu ứng chính đã tồn tại và đang bật, game giữ nguyên. Nếu chưa, game tạo các lớp riêng cho ánh sáng, dấu va chạm, vũ khí và hình kỹ năng.
        void EnsureCombatFxLayers()
        {
            if (fxBodyLayer && fxBodyLayer.gameObject.activeSelf)
                return;
            contactGlowLayer = CombatFxLayer("Contact glow batch");
            contactBodyLayer = CombatFxLayer("Contact body batch");
            fxWeaponLayer = CombatFxLayer("Melee weapon layer");
            fxGlowLayer = CombatFxLayer("Skill glow batch");
            fxBodyLayer = CombatFxLayer("Skill body batch");
        }

        // Tổng quan: Tạo một lớp hiệu ứng trong khu vực trận.
        // Luồng xử lý: Game tạo lớp có tên name, kích thước theo khu vực trận và chuẩn bị lớp đó để hiển thị hình.
        // Gọi Rect trong UiFactory.cs.
        RectTransform CombatFxLayer(string name)
        {
            var layer = UiFactory.Rect(name, arenaFx, 0, 0, PaperFight.Realtime.ArenaBattle.Width * Unit, PaperFight.Realtime.ArenaBattle.Height * Unit);
            layer.gameObject.AddComponent<Canvas>();
            return layer;
        }
    }
}
