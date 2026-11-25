// ============================================================================
// CHỨC NĂNG: QUÁI VÀ ĐỢT QUÁI
// ============================================================================

using System;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        static readonly float[] SteeringAngles =
        {
            0,
            35,
            -35,
            70,
            -70,
            110,
            -110
        };

        public const float BossStoneSpeed = 6.5f;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Điều khiển quái di chuyển, chuẩn bị và tung đòn trong trận.
        // Luồng xử lý: Trước hết game cập nhật thời gian choáng, bị hất và các dấu hiệu trúng đòn. Nếu boss đang dùng đòn đặc biệt hoặc quái đang lao, game ưu tiên xử lý việc đó. Nếu không, quái có thể bị hất, đứng yên vì choáng, hoặc hoàn thành đòn đã chuẩn bị: lao, đánh xuống đất, bắn hay đánh gần tùy loại. Khi chưa tấn công, boss đi lang thang rồi chọn đòn; quái khác đi lang thang, đuổi theo hoặc đi vòng quanh người chơi, sau đó ngắm và chuẩn bị đánh khi đủ điều kiện.
        // Gọi AttackSound trong ArenaBattle.AttackAudio.cs.
        // Gọi AdvanceLunge, ExecuteNewBossBeat, BeginLunge trong ArenaBattle.BossAttacks.cs.
        // Gọi AdvanceBossSpecial, MoveCastingBoss, WanderBoss, SelectRandomBossAttack trong ArenaBattle.BossSpecial.cs.
        // Gọi MoveBody, ClearLine trong ArenaBattle.Collision.cs.
        // Gọi DamageArea, Contains trong DamageArea.cs.
        // Gọi FireShot, FireGloomFan trong ArenaBattle.EnemyProjectiles.cs.
        // Gọi HitPlayer trong ArenaBattle.PlayerDamage.cs.
        // Gọi ArenaEvent, Distance, V2, Next trong ArenaTypes.cs.
        void AdvanceEnemy(Foe foe, float dt)
        {
            foe.InterruptResist = Math.Max(0, foe.InterruptResist - dt);
            foe.Stun = Math.Max(0, foe.Stun - dt);
            foe.HitFlash = Math.Max(0, foe.HitFlash - dt);
            foe.AttackPoseTime = Math.Max(0, foe.AttackPoseTime - dt);
            if (foe.IsBoss && AdvanceBossSpecial(foe, dt))
                return;
            if (foe.LungeTime > 0)
            {
                AdvanceLunge(foe, dt);
                return;
            }

            if (foe.KnockTime > 0)
            {
                foe.Position = MoveBody(foe.Position, foe.KnockVelocity * dt, foe.Radius, foe);
                foe.KnockTime -= dt;
            }

            if (foe.Stun > 0 && !(foe.Winding && foe.Unstoppable))
                return;
            foe.Clock -= dt;

            if (foe.Winding)
            {
                if (foe.IsBoss)
                    MoveCastingBoss(foe, dt);
                if (!foe.Ranged && !foe.IsBoss && foe.Kind != EnemyKind.Runner && !foe.SwingStarted && foe.Clock <= .1f)
                {
                    foe.SwingStarted = true;
                    AttackSound(foe);
                    Events.Add(new ArenaEvent(ArenaSignal.EnemySwing, foe.HurtCenter, 0, foe.Name) { Direction = foe.Aim, Shape = SkillShape.Sweep, Reach = foe.Reach, Arc = foe.Arc, Duration = .18f });
                }

                if (foe.Clock > .00001f)
                    return;
                if (foe.IsBoss)
                {
                    ExecuteNewBossBeat(foe);
                    return;
                }

                if (foe.Kind != EnemyKind.Sweeper)
                    AttackSound(foe);
                if (foe.Kind == EnemyKind.Runner)
                {
                    BeginLunge(foe);
                    return;
                }

                if (foe.GroundCast)
                {
                    float radius = foe.GroundRadius;
                    Events.Add(new ArenaEvent(ArenaSignal.EnemySwing, foe.Target, 0, "HEX") { Shape = SkillShape.Ring, Reach = radius, Duration = .18f });
                    var area = new DamageArea(foe.Target, foe.Aim, SkillShape.Ring, radius, 360, true);
                    DamageAreas.Add(area);
                    if (area.Contains(PlayerHurtCenter, PlayerHurtRadius))
                        HitPlayer(foe.Damage, foe.Position, true);
                }
                else if (foe.Kind == EnemyKind.GloomToad)
                    FireGloomFan(foe);
                else if (foe.Ranged)
                    FireShot(foe);
                else
                {
                    var area = new DamageArea(foe.HurtCenter, foe.Aim, SkillShape.Sweep, foe.Reach, foe.Arc, true);
                    DamageAreas.Add(area);
                    if (area.Contains(PlayerHurtCenter, PlayerHurtRadius) && ClearLine(foe.HurtCenter, PlayerHurtCenter))
                        HitPlayer(foe.Damage, foe.Position, true);
                }

                foe.Winding = false;
                foe.Clock = foe.Recovery;
                foe.AttackPoseTime = .22f;
                foe.AttackCount++;
                return;
            }

            if (foe.IsBoss)
            {
                if (foe.Clock > 0)
                {
                    WanderBoss(foe, dt);
                    return;
                }

                SelectRandomBossAttack(foe);
                foe.Aim = (PlayerHurtCenter - foe.HurtCenter).Normalized;
                foe.Target = PlayerHurtCenter;
                foe.Winding = true;
                foe.SwingStarted = false;
                foe.BossBeat = 0;
                foe.Clock = foe.Windup;
                return;
            }

            float distance = V2.Distance(foe.Position, Player);
            bool wanderer = foe.Ranged;
            float trigger = foe.Kind == EnemyKind.Runner ? 2.7f : foe.Reach + PlayerRadius;
            bool inRange = foe.Kind == EnemyKind.GloomToad ? distance <= foe.Reach : wanderer || distance <= trigger;
            bool canAttack = foe.IsBoss || inRange && ClearLine(foe.Footprint.Center, PlayerFootprint.Center);
            if (foe.Clock > 0 || !canAttack)
            {
                var toward = (Player - foe.Position).Normalized;
                float sign = ((int)foe.Kind + foe.AttackCount) % 2 == 0 ? 1 : -1;
                var tangent = new V2(-toward.Y * sign, toward.X * sign);
                if (wanderer)
                {
                    {
                        foe.WanderTime -= dt;
                        if (foe.WanderTime <= 0)
                        {
                            float angle = combatRng.Next(360) * (float)Math.PI / 180;
                            foe.WanderDirection = new V2((float)Math.Cos(angle), (float)Math.Sin(angle));
                            foe.WanderTime = .65f + combatRng.Next(100) * .009f;
                        }

                        Steer(foe, foe.WanderDirection, dt * .75f);
                    }
                }
                else if (distance > foe.Reach * .75f + PlayerRadius)
                {
                    if (foe.ChasePause > 0)
                        foe.ChasePause = Math.Max(0, foe.ChasePause - dt);
                    else
                    {
                        Steer(foe, toward, dt);
                        foe.ChaseTime -= dt;
                        if (foe.ChaseTime <= 0)
                        {
                            foe.ChasePause = foe.Kind == EnemyKind.Runner ? .25f : .35f;
                            foe.ChaseTime = 1.15f;
                        }
                    }
                }
                else
                    Steer(foe, tangent, dt * .85f);
            }

            if (foe.Clock > 0 || !canAttack)
                return;
            foe.Aim = (PlayerHurtCenter - foe.HurtCenter).Normalized;
            foe.Target = PlayerHurtCenter;
            foe.Winding = true;
            foe.SwingStarted = false;
            foe.BossBeat = 0;
            foe.Clock = foe.Windup;
        }

        // Tổng quan: Tìm hướng để quái di chuyển mà không đi vào chỗ bị cản.
        // Luồng xử lý: Game thử đi theo direction trước, rồi lần lượt thử các hướng lệch sang hai bên. Gặp hướng có chỗ đứng hợp lệ thì quái đi theo hướng đó; nếu mọi hướng đều bị cản thì quái đứng nguyên.
        // Gọi CanOccupy trong ArenaBattle.Collision.cs.
        // Gọi V2 trong ArenaTypes.cs.
        void Steer(Foe foe, V2 direction, float dt)
        {
            foreach (float degrees in SteeringAngles)
            {
                float angle = degrees * (float)Math.PI / 180;
                var candidate = new V2(direction.X * (float)Math.Cos(angle) - direction.Y * (float)Math.Sin(angle), direction.X * (float)Math.Sin(angle) + direction.Y * (float)Math.Cos(angle));
                var next = foe.Position + candidate * foe.Speed * dt;
                if (!CanOccupy(next, foe.Radius, foe))
                    continue;
                foe.Position = next;
                return;
            }
        }

        // Tổng quan: Chuyển boss sang lượt đánh tiếp theo hoặc cho boss nghỉ sau một chuỗi.
        // Luồng xử lý: Game ghi nhận lượt đánh vừa xong. Nếu chưa đủ ba lượt, boss ngắm lại người chơi và chuẩn bị lượt kế tiếp; nếu đã đủ, boss dừng chuỗi và chờ hồi sức.
        void FinishBossBeat(Foe foe)
        {
            foe.AttackCount++;
            foe.BossBeat++;
            foe.AttackPoseTime = .22f;
            if (foe.BossBeat < 3)
            {
                foe.Winding = true;
                foe.Clock = foe.Windup;
                {
                    foe.Target = PlayerHurtCenter;
                    foe.Aim = (PlayerHurtCenter - foe.HurtCenter).Normalized;
                }

                foe.SwingStarted = false;
            }
            else
            {
                foe.Winding = false;
                foe.Clock = foe.Recovery;
                foe.BossCastCount++;
            }
        }
    }
}
