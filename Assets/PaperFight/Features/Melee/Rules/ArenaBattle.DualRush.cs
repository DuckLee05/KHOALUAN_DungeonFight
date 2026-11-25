// ============================================================================
// CHỨC NĂNG: PHI SONG ĐAO
// ============================================================================
using System;
using System.Collections.Generic;

namespace PaperFight.Realtime
{
    public static class DualRush
    {
        public const float Tail = .75f, Tip = 1.10f, HalfWidth = .55f;

        // Tổng quan: Chỉ nhận đòn đâm có di chuyển về trước làm đòn phi.
        public static bool IsSkill(Skill skill) => skill.Shape == SkillShape.Thrust && skill.Advance > 0;
    }

    public sealed partial class ArenaBattle
    {
        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Phi theo hướng nhắm và xét trúng từng đoạn đường.
        // Luồng xử lý: Sau lúc lấy đà, khóa hướng, tạo vệt rồi chia đường phi
        // thành các đoạn ngắn. Có thể lướt xuyên quái, nhưng dừng ở tường.
        // Gọi UpdateAim trong ArenaBattle.Movement.cs, MoveBody, ResolveDashLanding,
        // CanOccupy và ProjectileWallContact trong ArenaBattle.Collision.cs.
        // Gọi AddDualEffect trong ArenaBattle.DualEffects.cs và CompleteCast trong ArenaBattle.Hits.cs.
        void AdvanceDualRush(Cast cast)
        {
            var skill = cast.Skill;
            if (cast.Time < skill.Windup)
                return;

            if (!cast.Swing && cast.HitsDone == 0)
            {
                UpdateAim(skill.Reach);
                ApplyFollowStep(cast);
                cast.Aim = Facing;
                cast.Swing = true;
                cast.RushHits = new HashSet<Foe>();
                var stroke = new ArenaEvent(ArenaSignal.Swing, PlayerHurtCenter, 0, skill.Id)
                {
                    Direction = cast.Aim, Shape = skill.Shape, Motion = skill.Motion,
                    Reach = skill.Reach, Arc = skill.Arc,
                    Duration = skill.Stroke / cast.PlaybackSpeed, CastId = cast.Id
                };
                Events.Add(stroke);
                AddDualEffect(cast, stroke);
                HitDualRushSegment(cast, PlayerHurtCenter, PlayerHurtCenter);
            }

            float progress = Math.Min(1, Math.Max(0, (cast.Time - skill.Windup) / skill.Stroke));
            float desired = skill.Advance * progress;
            float travel = desired - cast.AdvanceDone;
            if (travel > 0)
            {
                int steps = Math.Max(1, (int)Math.Ceiling(travel / .07f));
                for (int i = 0; i < steps; i++)
                {
                    var from = PlayerHurtCenter;
                    var delta = cast.Aim * (travel / steps);
                    float wall = ProjectileWallContact(PlayerFootprint.Center, PlayerFootprint.Center + delta, ActorFootprint.PlayerHalfWidth);
                    if (wall <= 1)
                        delta *= Math.Max(0, wall - .001f);
                    Player = MoveBody(Player, delta, PlayerRadius, null, true);
                    HitDualRushSegment(cast, from, PlayerHurtCenter);
                }
                cast.AdvanceDone = desired;
            }

            if (progress >= 1 && cast.HitsDone == 0)
            {
                cast.HitsDone = 1;
                if (!CanOccupy(Player, PlayerRadius, null, true))
                    ResolveDashLanding();
                if (cast.RushHits.Count == 0)
                    Events.Add(new ArenaEvent(ArenaSignal.Miss, Player));
            }
            if (cast.Time >= skill.Windup + skill.Stroke + skill.Recovery)
                CompleteCast(cast);
        }

        // Tổng quan: Đánh quái và chém đạn trên đoạn vừa phi qua.
        // Luồng xử lý: Tạo vùng chém tồn tại ngắn quanh đoạn. Quái chưa bị đòn
        // này đánh, nằm đủ gần và không bị vật cản che sẽ nhận sát thương một lần.
        // Gọi Circle trong ProjectileCollision.cs, ClearLine trong ArenaBattle.Collision.cs,
        // DamageAmount trong ArenaBattle.SkillProgress.cs và DamageFoe trong ArenaBattle.Hits.cs.
        void HitDualRushSegment(Cast cast, V2 from, V2 to)
        {
            var start = from - cast.Aim * DualRush.Tail;
            var end = to + cast.Aim * DualRush.Tip;
            DamageAreas.Add(new DamageArea(start, cast.Aim, SkillShape.Thrust, V2.Distance(start, end), 0)
            {
                HalfWidth = DualRush.HalfWidth, CutsProjectiles = true, CastId = cast.Id, Remaining = .05f
            });

            foreach (var foe in Foes)
            {
                if (foe.Hp <= 0 || cast.RushHits.Contains(foe) || foe.BossHidden ||
                    ProjectileCollision.Circle(start, end, foe.HurtCenter, DualRush.HalfWidth + foe.HurtRadius) > 1 ||
                    !ClearLine(PlayerFootprint.Center, foe.Footprint.Center))
                    continue;
                cast.RushHits.Add(foe);
                DamageFoe(foe, DamageAmount(cast.Skill), cast.Skill.Ultimate, cast.Skill.ChargeBonus, cast.Aim, cast.Skill, foe.HurtCenter);
            }
        }
    }
}