// ============================================================================
// CHỨC NĂNG: NHẬN BÀI VÀ RƯƠNG
// ============================================================================

using System;

namespace PaperFight.Realtime
{
    public static class SupportPickup
    {
        // Tổng quan: Lá trợ lực hồi máu hoặc cộng giáp ngay khi nhận, không nằm trong bộ trang bị.
        public static bool IsPickup(Skill skill) => skill.Shape == SkillShape.Buff;

        // Tổng quan: Áp dụng tác dụng hồi máu và giáp của vật phẩm hỗ trợ cho người nhận.
        // Luồng xử lý: Nếu skill không phải loại hỗ trợ Buff, game báo lỗi. Nếu đúng, game cộng lượng hồi máu nhưng không vượt quá máu tối đa của receiver, rồi cộng thêm giáp.
        public static void Apply(Skill skill, ShopBuyer receiver)
        {
            if (!IsPickup(skill))
                throw new ArgumentException("Support required");
            receiver.Hp = Math.Min(receiver.MaxHp, receiver.Hp + skill.Heal);
            receiver.Shield += skill.Shield;
        }
    }
}
