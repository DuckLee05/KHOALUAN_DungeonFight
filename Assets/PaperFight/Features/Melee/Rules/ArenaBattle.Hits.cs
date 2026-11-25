// ============================================================================
// CHỨC NĂNG: ĐÁNH SONG ĐAO VÀ CHẠM ĐÒN
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Tiếp tục xử lý đòn đang hoạt động của người chơi.
        // Luồng xử lý: Game đưa đòn active cùng thời gian vừa qua dt sang phần xử lý tiến độ của đòn.
        void AdvanceCast(float dt) => AdvanceCast(active, dt);

        // Tổng quan: Kết thúc một đòn đã xử lý xong.
        // Luồng xử lý: Nếu cast là đòn đang hoạt động chính, game bỏ nó khỏi vị trí đó; nếu không, game bỏ nó khỏi những đòn đang xử lý đồng thời.
        void CompleteCast(Cast cast)
        {
            if (active == cast)
                active = null;
            else
                concurrentCasts.Remove(cast);
        }

        // Tổng quan: Tiến hành từng lượt đánh, chuyển động và kết thúc một đòn của người chơi.
        // Luồng xử lý: Game tăng thời gian của cast theo tốc độ của đòn. Nếu là đòn phi, game xử lý đường phi riêng; với các đòn còn lại, đến mỗi lượt game cập nhật hướng ngắm, ghi nhận động tác và cho người chơi tiến lên nếu đòn có phần di chuyển. Vệt đang hiện xét trúng cho đòn quét và xoay trong AdvanceDualEffects (ArenaBattle.DualEffects.cs). Đòn đâm tại chỗ xét trúng tại đây; game đếm lượt đã thực hiện, nếu người chơi thua thì dừng. Sau lượt cuối và thời gian hồi, game kết thúc đòn.
        // Gọi AdvanceDualRush trong ArenaBattle.DualRush.cs, AddDualEffect trong ArenaBattle.DualEffects.cs.
        // Gọi MoveBody trong ArenaBattle.Collision.cs.
        // Gọi UpdateAim trong ArenaBattle.Movement.cs.
        // Gọi ArenaEvent trong ArenaTypes.cs.
        void AdvanceCast(Cast cast, float dt)
        {
            cast.Time += dt * cast.PlaybackSpeed;
            var s = cast.Skill;
            if (s.Shape == SkillShape.Thrust && s.Advance > 0)
            {
                AdvanceDualRush(cast);
                return;
            }

            float start = s.Windup + cast.HitsDone * s.Gap;
            if (cast.HitsDone < s.Hits && !cast.Swing && cast.Time >= start)
            {
                UpdateAim(s.Reach);
                if (cast.HitsDone == 0) ApplyFollowStep(cast);
                cast.Aim = Facing;
                cast.Swing = true;
                cast.AdvanceDone = 0;
                cast.AdvanceStart = start;
                if (cast.Combo != null)
                    cast.Combo.Displayed = s.CopyId;
                bool sweeping = s.Motion == AttackMotion.Sweep || s.Motion == AttackMotion.Spin || s.Motion == AttackMotion.Auto && (s.Shape == SkillShape.Sweep || s.Shape == SkillShape.Ring);
                var stroke = new ArenaEvent(ArenaSignal.Swing, PlayerHurtCenter, 0, s.Id)
                {
                    Direction = cast.Aim,
                    Shape = s.Shape,
                    Motion = s.Motion,
                    Reach = s.Reach,
                    Arc = s.Arc,
                    Duration = s.Stroke / cast.PlaybackSpeed,
                    HitIndex = cast.HitsDone,
                    CastId = cast.Id,
                    SwingSequence = sweeping ? nextSwingSequence++ : -1
                };
                Events.Add(stroke);
                AddDualEffect(cast, stroke);
            }

            if (cast.AdvanceStart >= 0 && s.Advance > 0)
            {
                float progress = Math.Min(1, Math.Max(0, (cast.Time - cast.AdvanceStart) / s.Stroke));
                float desired = progress * s.Advance;
                if (desired > cast.AdvanceDone)
                    Player = MoveBody(Player, cast.Aim * (desired - cast.AdvanceDone), PlayerRadius);
                cast.AdvanceDone = desired;
            }

            if (cast.HitsDone < s.Hits && cast.Swing && cast.Time >= start + Math.Min(.05f, s.Stroke * .42f))
            {
                if (s.Shape != SkillShape.Sweep && s.Shape != SkillShape.Ring)
                    Strike(cast);
                cast.HitsDone++;
                cast.Swing = false;
                if (Lost)
                    return;
            }

            if (cast.HitsDone == s.Hits && cast.Time >= s.Windup + (s.Hits - 1) * s.Gap + s.Stroke + s.Recovery)
                CompleteCast(cast);
        }

        // Tổng quan: Kiểm tra một mục tiêu có nằm trong vùng đánh theo hình dạng cho trước không.
        // Luồng xử lý: Game loại mục tiêu quá xa trước. Nếu là vùng tròn hoặc mục tiêu chạm ngay điểm bắt đầu thì tính là nằm trong vùng; với đòn đâm, game xét khoảng trước sau và chiều rộng; các đòn còn lại được xét theo góc quét, có tính đến kích thước mục tiêu.
        // Gọi Dot trong ArenaTypes.cs.
        public static bool InShape(V2 origin, V2 aim, SkillShape shape, float reach, float arc, V2 target, float radius)
        {
            var offset = target - origin;
            float distance = offset.Length;
            if (distance > reach + radius)
                return false;
            if (shape == SkillShape.Ring || distance <= radius)
                return true;
            float along = V2.Dot(offset, aim), side = Math.Abs(offset.X * aim.Y - offset.Y * aim.X);
            if (shape == SkillShape.Thrust)
                return along >= -radius && along <= reach + radius && side <= ThrustHalfWidth + radius;
            float angle = (float)Math.Acos(Math.Max(-1, Math.Min(1, along / Math.Max(.001f, distance))));
            float allowance = (float)Math.Asin(Math.Min(1, radius / Math.Max(.001f, distance)));
            return angle <= arc * (float)Math.PI / 360 + allowance;
        }

        // Tổng quan: Tạo vùng đánh và xét quái trúng một lượt đòn của người chơi.
        // Luồng xử lý: Game tạo vùng theo kỹ năng và hướng của cast, rồi xét từng quái còn sống. Quái nằm trong vùng và không bị vật cản che sẽ nhận sát thương; nếu không có quái nào thỏa điều kiện, game ghi nhận một lượt đánh hụt.
        // Gọi ClearLine trong ArenaBattle.Collision.cs.
        // Gọi DamageArea, Contains trong DamageArea.cs.
        // Gọi ArenaEvent trong ArenaTypes.cs.
        // Gọi DamageAmount trong ArenaBattle.SkillProgress.cs.
        void Strike(Cast cast)
        {
            var s = cast.Skill;
            bool hit = false;
            var area = new DamageArea(PlayerHurtCenter, cast.Aim, s.Shape, s.Reach, s.Arc) { CutsProjectiles = true, CastId = cast.Id };
            DamageAreas.Add(area);
            foreach (var foe in Foes)
            {
                if (foe.Hp <= 0)
                    continue;
                if (!area.Contains(foe.HurtCenter, foe.HurtRadius) || !ClearLine(PlayerFootprint.Center, foe.Footprint.Center))
                    continue;
                hit = true;
                int damage = DamageAmount(s);
                var contact = foe.HurtCenter - (foe.HurtCenter - PlayerHurtCenter).Normalized * Math.Min(.16f, foe.HurtRadius);
                DamageFoe(foe, damage, s.Ultimate, s.ChargeBonus, cast.Aim, s, contact);
            }

            if (!hit)
                Events.Add(new ArenaEvent(ArenaSignal.Miss, Player));
        }

        // Tổng quan: Trừ máu quái và xử lý các hậu quả khi quái nhận đòn.
        // Luồng xử lý: Nếu quái đang ẩn, game bỏ qua đòn. Nếu nhận đòn, game trừ máu, tạo hiệu ứng khi có sát thương thực tế, cộng năng lượng chiêu cuối cho đòn không phải chiêu cuối và ghi nhận đòn trúng. Boss không bị đẩy; quái thường có thể bị đẩy và bị choáng bởi đòn không đến từ môi trường, thậm chí bị ngắt đòn đang chuẩn bị nếu đủ điều kiện. Khi quái chết, game ghi nhận cái chết; nếu không còn quái sống hoặc chờ xuất hiện, game chuẩn bị đợt tiếp theo hoặc ghi nhận chiến thắng và xóa các phát bắn.
        // Gọi SchedulePhase trong ArenaBattle.EnemyWaves.cs.
        // Gọi CreateMeleeImpact trong ArenaBattle.MeleeImpacts.cs.
        // Gọi ArenaEvent, Next trong ArenaTypes.cs.
        void DamageFoe(Foe foe, int damage, bool ultimate, float chargeBonus, V2 direction, Skill skill = null, V2? contact = null, bool environmental = false, bool arrowDamage = false)
        {
            if (foe.BossHidden)
                return;
            int dealt = Math.Min(foe.Hp, damage);
            foe.Hp = Math.Max(0, foe.Hp - damage);
            if (dealt > 0)
            {
                CreateMeleeImpact(foe, skill, contact ?? foe.HurtCenter);
                if (skill != null && DualRush.IsSkill(skill) && !environmental && !arrowDamage)
                    RememberFollowTarget(foe);
            }

            if (!ultimate)
                UltimateCharge = Math.Min(BaseUltimateCharge, UltimateCharge + dealt * .9f * chargeBonus);
            Events.Add(new ArenaEvent(ArenaSignal.Hit, foe.HurtCenter, damage) { ArrowDamage = arrowDamage, SkillId = skill?.Id, UltimateHit = ultimate && dealt > 0 });
            foe.HitFlash = .13f;
            if (foe.IsBoss)
            {
                foe.KnockVelocity = new V2();
                foe.KnockTime = 0;
            }
            else if (!environmental)
            {
                foe.KnockVelocity = direction.Normalized * 1.50f;
                foe.KnockTime = .16f;
            }

            bool stunned = !environmental && !foe.IsBoss && combatRng.Next(100) < EnemyStunChancePercent;
            if (stunned)
                foe.Stun = Math.Max(foe.Stun, .30f);
            if (stunned && foe.Winding && !foe.Unstoppable && foe.InterruptResist <= 0)
            {
                foe.Winding = false;
                foe.Clock = foe.Recovery;
                foe.InterruptResist = .85f;
                Events.Add(new ArenaEvent(ArenaSignal.Interrupted, foe.Position, 0, "INTERRUPTED"));
            }

            if (foe.Hp <= 0)
                Events.Add(new ArenaEvent(ArenaSignal.Death, foe.Position, 0, foe.Name) { EnemyKind = foe.Kind, Reach = foe.Radius });
            if (foe.Hp <= 0 && !Won && SpawnDrops.Count == 0 && Foes.All(e => e.Hp <= 0))
            {
                int next = enemyBlueprint.Where(e => e.phase > CurrentPhase).Select(e => e.phase).DefaultIfEmpty(0).Min();
                if (next > 0 && SpawnDrops.Count == 0)
                {
                    CurrentPhase = next;
                    SchedulePhase(next);
                }
                else
                {
                    Won = true;
                    Shots.Clear();
                    Events.Add(new ArenaEvent(ArenaSignal.Won, Player));
                }
            }
        }
    }
}
