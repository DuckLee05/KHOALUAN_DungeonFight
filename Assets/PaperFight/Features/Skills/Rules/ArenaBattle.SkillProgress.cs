// ============================================================================
// CHỨC NĂNG: BÀI VÀ DÃY KỸ NĂNG
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using System;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        readonly Dictionary<string, int> skillUpgrades;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Cho biết cấp nâng của một kỹ năng.
        // Luồng xử lý: Game tìm cấp đã lưu theo mã bản sao skill.CopyId; nếu chưa có thì dùng cấp 0.
        public int UpgradeLevel(Skill skill) => skillUpgrades.TryGetValue(skill.CopyId, out int level) ? level : 0;

        // Tổng quan: Ghi nhận cấp nâng của một kỹ năng.
        // Luồng xử lý: Nếu id thuộc kỹ năng có trong game, game lưu level và không để cấp nhỏ hơn 0. Nếu không tìm thấy kỹ năng thì không thay đổi.
        // Gọi Exists trong SkillCatalog.cs.
        public void SetSkillUpgrade(string id, int level)
        {
            if (Skills.Exists(id))
                skillUpgrades[id] = Math.Max(0, level);
        }

        // Tổng quan: Tính thời gian hồi của một kỹ năng.
        // Luồng xử lý: Game điều chỉnh thời gian hồi của skill theo cấp nâng, rồi tính tiếp theo AttackSpeedFactor.
        // Gọi UpgradeCooldown trong SkillCatalog.cs.
        public float CooldownDuration(Skill skill) => Skill.UpgradeCooldown(skill.Cooldown, UpgradeLevel(skill)) / AttackSpeedFactor;

        // Tổng quan: Tính lượng tác dụng của kỹ năng sau khi nâng cấp.
        // Luồng xử lý: Game lấy amount và điều chỉnh theo cấp nâng của skill.
        // Gọi UpgradeAmount trong SkillCatalog.cs.
        int UpgradedAmount(Skill skill, int amount)
        {
            return Skill.UpgradeAmount(amount, UpgradeLevel(skill));
        }

        // Tổng quan: Tính sát thương của một kỹ năng sau khi nâng cấp.
        // Luồng xử lý: Game lấy sát thương của skill và áp dụng cấp nâng tương ứng; cộng thêm sát thương của Bão Sét khi buff đang bật. Tia sét tự dùng mức sát thương riêng.
        public int DamageAmount(Skill skill)
        {
            return UpgradedAmount(skill, skill.Damage) + (skill.Damage > 0 && StormTime > 0 ? StormDamageBonus : 0);
        }
    }
}
