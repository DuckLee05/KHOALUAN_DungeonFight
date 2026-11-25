// ============================================================================
// CHỨC NĂNG: THOUSAND CUTS VÀ BLADE RAIN
// ============================================================================
using System;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {
        public const float ThousandCutsDuration = .4f, BladeRainImpactTime = .49f;
        const float CutTrailDuration = .42f, BladeRainDuration = 3f, RainWaveDuration = .68f;

        // Tổng quan: Xếp mười đường chém trong 0,4 giây. Vùng giữ nguyên tại chỗ tung để player tự do di chuyển.
        // Luồng xử lý: Lấy vị trí và hướng ngay lúc tung. Mỗi nhát có góc và lệch tâm riêng.
        // Gọi Rotate trong ArenaBattle.BossAttacks.cs và SpecialLanding trong ArenaBattle.SpecialCards.cs.
        void LaunchThousandCuts(Skill skill, int damage, V2 aim)
        {
            var origin = PlayerFootprint.Center;
            var center = SpecialLanding(origin, origin + aim * 2.14f, .14f);
            var across = new V2(-aim.Y, aim.X);
            for (int i = 0; i < skill.Hits; i++)
            {
                var direction = Rotate(aim, (combatRng.Next(251) - 125) * .012f);
                var offset = aim * ((combatRng.Next(77) - 38) * .023f) + across * ((combatRng.Next(85) - 42) * .027f);
                var middle = SpecialLanding(center, center + offset, .08f);
                float half = (1.18f + combatRng.Next(26) * .022f) * 1.5f;
                var from = SpecialLanding(middle, middle - direction * half, .08f);
                var to = SpecialLanding(middle, middle + direction * half, .08f);
                var cut = NewSpecialEffect(SpecialCardEffectKind.RapidCut, from, to, direction, CutTrailDuration, .59f, damage);
                cut.Age = -.02f - i * (ThousandCutsDuration / skill.Hits);
                if (StormTime > 0)
                    cut.StormOrigin = origin;
            }
        }

        // Tổng quan: Ulti ngắt các nhát Thousand Cuts chưa xuất hiện. Dư ảnh đã chém vẫn tự tan.
        void InterruptThousandCuts()
        {
            SpecialEffects.RemoveAll(effect => effect.Kind == SpecialCardEffectKind.RapidCut && !effect.Applied);
        }

        // Tổng quan: Đặt bốn đợt mưa ở vị trí con quái gần nhất lúc bấm.
        // Luồng xử lý: Cố định vùng trong ba giây. Mỗi đợt trừ máu một lần
        // cho mỗi quái còn đứng trong vùng khi mũi tên rơi tới sàn.
        void LaunchBladeRain(Skill skill, int damage, V2 aim)
        {
            var floor = PlayerFootprint.Center;
            var point = SpecialLanding(floor, floor + aim * 2.5f, .12f);
            float best = float.PositiveInfinity;
            foreach (var foe in Foes)
            {
                var target = foe.Footprint.Center;
                float distance = (target - floor).LengthSquared;
                if (foe.Hp <= 0 || foe.BossHidden || distance >= best)
                    continue;
                best = distance;
                point = target;
            }
            for (int i = 0; i < skill.Hits; i++)
            {
                var wave = NewSpecialEffect(SpecialCardEffectKind.BladeRain, point, point, aim, RainWaveDuration, skill.Reach, damage);
                wave.Age = -i * (BladeRainDuration - RainWaveDuration) / Math.Max(1, skill.Hits - 1);
            }
        }
    }
}
