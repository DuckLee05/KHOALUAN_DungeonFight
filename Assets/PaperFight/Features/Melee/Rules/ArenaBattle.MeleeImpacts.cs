// ============================================================================
// CHỨC NĂNG: ĐÁNH SONG ĐAO VÀ CHẠM ĐÒN
// ============================================================================

using System;
using System.Collections.Generic;

namespace PaperFight.Realtime
{

    // === MeleeImpact ===
    public sealed class MeleeImpact
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const float Lifetime = .28f;

        public int Id;

        public string SkillId;

        public Foe Target;

        public V2 Position, Offset;

        public float Age, Angle;

        // Tổng quan: Cho biết chiều dài hiệu ứng tại chỗ đánh trúng quái.
        // Luồng xử lý: Với boss, game dùng mức cố định 0,55 rồi nhân 6; với quái khác, game dùng bán kính cơ thể Target.HurtRadius rồi nhân 6.
        public float Length => (Target.IsBoss ? .55f : Target.HurtRadius) * 6;
    }


    // === ArenaBattle ===
    public sealed partial class ArenaBattle
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public readonly List<MeleeImpact> MeleeImpacts = new List<MeleeImpact>();

        ArenaRng impactRng;

        int nextImpactId;

        float lastImpactAngle = -1000;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Tạo dấu hiệu tại chỗ đòn đánh chạm quái.
        // Luồng xử lý: Nếu không có skill hoặc đó là kỹ năng tăng sức mạnh, game không tạo dấu. Nếu có, game chọn góc ngẫu nhiên và đổi góc nếu quá gần góc của dấu trước, rồi ghi vị trí contact cùng khoảng lệch so với thân target để dấu có thể theo quái.
        // Gọi Next trong ArenaTypes.cs.
        void CreateMeleeImpact(Foe target, Skill skill, V2 contact)
        {
            if (skill == null || skill.Shape == SkillShape.Buff)
                return;
            float angle = impactRng.Next(1800) * .1f;
            float difference = Math.Abs(angle - lastImpactAngle);
            difference = Math.Min(difference, 180 - difference);
            if (nextImpactId > 0 && difference < 18)
                angle = (angle + 53) % 180;
            lastImpactAngle = angle;
            MeleeImpacts.Add(new MeleeImpact { Id = ++nextImpactId, SkillId = skill.Id, Target = target, Position = contact, Offset = contact - target.HurtCenter, Angle = angle });
        }

        // Tổng quan: Cập nhật và xóa các dấu hiệu đánh trúng.
        // Luồng xử lý: Game tăng thời gian tồn tại của từng dấu; đủ 0,28 giây thì xóa. Khi quái còn sống, dấu tiếp tục theo vị trí thân quái với khoảng lệch ban đầu.
        void AdvanceMeleeImpacts(float dt)
        {
            for (int i = MeleeImpacts.Count - 1; i >= 0; i--)
            {
                var e = MeleeImpacts[i];
                e.Age += dt;
                if (e.Age >= MeleeImpact.Lifetime)
                {
                    MeleeImpacts.RemoveAt(i);
                    continue;
                }

                if (e.Target.Hp > 0)
                    e.Position = e.Target.HurtCenter + e.Offset;
            }
        }
    }
}
