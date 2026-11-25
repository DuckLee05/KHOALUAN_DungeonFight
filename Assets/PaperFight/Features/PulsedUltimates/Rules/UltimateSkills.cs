// ============================================================================
// CHỨC NĂNG: SỨC MẠNH BOSS
// ============================================================================

using System.Collections.Generic;
using System.Linq;

namespace PaperFight.Realtime
{
    public static class UltimateSkills
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public static readonly Skill[] All =
        {
            Power("boss_dive", "Phantom Dive", SkillShape.Thrust, 32, 9, 3),
            Power("boss_beam", "Prism Beam", SkillShape.Thrust, 20, 11, 3),
            Power("boss_nova", "Shock Nova", SkillShape.Ring, 24, 5.5f, 3)
        };


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chuẩn bị thông tin cho một chiêu cuối.
        // Luồng xử lý: Game tạo kỹ năng từ tên, hình dạng, sát thương, tầm, số lượt và góc được cung cấp; kỹ năng được đặt là chiêu cuối bậc 4, không có giá mua hoặc thời gian hồi trong thông tin này.
        // Gọi Skill trong SkillCatalog.cs.
        static Skill Power(string id, string name, SkillShape shape, int damage, float reach, int hits = 1, float arc = 360) => new Skill(id, name, shape, damage, reach, 0, hits: hits, ultimate: true, tier: 4, arc: arc, price: 0);

        // Tổng quan: Kiểm tra một mã có thuộc nhóm chiêu cuối không.
        // Luồng xử lý: Nếu id trống, game báo không phải. Nếu có, game lấy mã gốc và đối chiếu với những sức mạnh trong All.
        // Gọi BaseId trong SkillCatalog.cs.
        public static bool IsPulsedUltimate(string id) => !string.IsNullOrEmpty(id) && All.Any(s => s.Id == Skills.BaseId(id));

        // Tổng quan: Chọn câu mô tả cho chiêu cuối.
        // Luồng xử lý: Nếu id là boss_dive, game mô tả ba lượt lao; nếu là boss_beam, game mô tả ba tia sáng theo hướng ngắm. Các mã còn lại nhận mô tả ba vòng xung kích mở rộng.
        public static string Description(string id) => Skills.BaseId(id) == "boss_dive" ? "Three dives toward the nearest visible enemy." : Skills.BaseId(id) == "boss_beam" ? "Three wide beams toward the nearest enemy. Pierces walls and obstacles." : "Three expanding shock waves.";
    }
}
