// ============================================================================
// CHỨC NĂNG: ÁP SÁT KHI NỐI ĐÒN SONG ĐAO
// ============================================================================
using System;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {
        const float FollowWindow = .65f, FollowLimit = 1.35f, FollowStep = .035f;
        Foe lastMeleeTarget;
        float lastMeleeHitTime;

        // Tổng quan: Ghi nhớ quái còn sống vừa trúng đòn phi đâm.
        void RememberFollowTarget(Foe foe)
        {
            if (foe.Hp <= 0)
                return;
            lastMeleeTarget = foe;
            lastMeleeHitTime = Elapsed;
        }

        // Tổng quan: Chỉ gắn hỗ trợ vào lượt đánh mới được nhận ngay sau khi đánh trúng.
        Foe FollowTargetForCast()
        {
            var target = Elapsed - lastMeleeHitTime <= FollowWindow ? lastMeleeTarget : null;
            lastMeleeTarget = null;
            return target;
        }

        // Tổng quan: Chêm bước ngắn nhất đủ nối đòn, hoặc ở nguyên nếu không có đường.
        // Luồng xử lý: Chỉ thử với quái vừa đánh và khi chưa có mục tiêu trong
        // vùng đánh hiện tại. Dò từng bước nhỏ tới khi đủ tầm, không lách qua tường.
        // Gọi CanOccupy và ClearLine trong ArenaBattle.Collision.cs.
        void ApplyFollowStep(Cast cast)
        {
            var target = cast.FollowTarget;
            cast.FollowTarget = null;
            if (target == null || target.Hp <= 0 || target.BossHidden ||
                !Foes.Contains(target) || !ClearLine(PlayerFootprint.Center, target.Footprint.Center))
                return;

            var aim = (target.HurtCenter - PlayerHurtCenter).Normalized;
            bool rush = DualRush.IsSkill(cast.Skill);
            float reach = rush ? DualRush.Tip : cast.Skill.Reach;
            var region = new DamageArea(PlayerHurtCenter, Facing, cast.Skill.Shape, reach, cast.Skill.Arc);
            if (rush)
                region.HalfWidth = DualRush.HalfWidth;
            foreach (var foe in Foes)
                if (foe.Hp > 0 && !foe.BossHidden && region.Contains(foe.HurtCenter, foe.HurtRadius) &&
                    ClearLine(PlayerFootprint.Center, foe.Footprint.Center))
                    return;

            region.Direction = aim;
            for (float distance = FollowStep; distance <= FollowLimit; distance += FollowStep)
            {
                var offset = aim * distance;
                var point = Player + offset;
                if (!CanOccupy(point, PlayerRadius, null, true))
                    break;
                region.Origin = PlayerHurtCenter + offset;
                if (!region.Contains(target.HurtCenter, Math.Max(0, target.HurtRadius - .06f)) ||
                    !ClearLine(ActorFootprint.Player(point).Center, target.Footprint.Center))
                    continue;
                Player = point;
                Facing = aim;
                return;
            }
        }
    }
}