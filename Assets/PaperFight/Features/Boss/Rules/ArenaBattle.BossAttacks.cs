// ============================================================================
// CHỨC NĂNG: BOSS VÀ GIỚI THIỆU
// ============================================================================

using System;
using System.Collections.Generic;

namespace PaperFight.Realtime
{

    // === Foe ===
    public sealed partial class Foe
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        // Gọi DamageArea trong DamageArea.cs.
        public DamageArea NewBossDangerArea
        {
            // Tổng quan: Xác định vùng nguy hiểm phù hợp với đòn boss đang dùng.
            // Luồng xử lý: Game xem BossSkill: đòn lao dùng vùng dài phía trước, tia sáng dùng vùng thẳng dài, vòng xung kích mở rộng theo BossBeat, còn mảnh bay quanh dùng vùng tròn. Các đòn còn lại dùng vùng quét phía trước theo hướng của lượt đánh.
            get
            {
                switch (BossSkill)
                {
                    case BossAttack.FeatherDrive:
                    case BossAttack.GalePierce:
                        return new DamageArea(HurtCenter, Aim, SkillShape.Thrust, 2.8f + .35f + HurtRadius * .65f, 0, true)
                        {
                            HalfWidth = HurtRadius * .65f
                        };
                    case BossAttack.PrismBeam:
                        return new DamageArea(HurtCenter, Aim, SkillShape.Thrust, 18, 0, true)
                        {
                            HalfWidth = .24f
                        };
                    case BossAttack.ShockNova:
                        float radius = 2.4f + BossBeat * 1.8f;
                        return new DamageArea(HurtCenter, Aim, SkillShape.Ring, radius, 360, true)
                        {
                            InnerRadius = 0
                        };
                    case BossAttack.OrbitShards:
                        return new DamageArea(HurtCenter, Aim, SkillShape.Ring, 6, 360, true);
                    default:
                        return new DamageArea(HurtCenter, BossBeatAim, SkillShape.Sweep, Reach * SizeScale, 80, true);
                }
            }
        }
    }


    // === ArenaBattle ===
    public sealed partial class ArenaBattle
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const float RunnerPounceDistance = 1.55f;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Tính một hướng mới sau khi xoay hướng ban đầu.
        // Luồng xử lý: Game xoay direction theo góc radians rồi đưa ra hướng mới để dùng cho chuyển động hoặc hướng tấn công.
        // Gọi V2 trong ArenaTypes.cs.
        static V2 Rotate(V2 direction, float radians) => new V2(direction.X * (float)Math.Cos(radians) - direction.Y * (float)Math.Sin(radians), direction.X * (float)Math.Sin(radians) + direction.Y * (float)Math.Cos(radians));

        // Tổng quan: Cho biết boss sẽ lao xa bao nhiêu với từng đòn.
        // Luồng xử lý: Nếu attack là GalePierce, quãng lao là 5,2; với các đòn còn lại, quãng lao là 4,4.
        static float BossLungeDistance(BossAttack attack) => attack == BossAttack.GalePierce ? 5.2f : 4.4f;

        // Tổng quan: Bắt đầu một cú lao của quái hoặc boss.
        // Luồng xử lý: Game kết thúc phần chuẩn bị, ghi nhớ nơi bắt đầu và hướng lao, đồng thời bỏ trạng thái choáng và bị hất. Cú lao của boss kéo dài 0,30 giây, còn quái thường là 0,24 giây; với quái thường, game cũng ghi nhận lượt đánh và bắt đầu thời gian hồi.
        void BeginLunge(Foe foe, bool boss = false)
        {
            foe.Winding = false;
            foe.LungeTime = boss ? .30f : .24f;
            foe.LungeElapsed = 0;
            foe.LungeStart = foe.Position;
            foe.LungeDirection = foe.Aim;
            foe.LungeHit = false;
            foe.LungeBoss = boss;
            foe.KnockTime = 0;
            foe.Stun = 0;
            if (!boss)
            {
                foe.AttackCount++;
                foe.Clock = foe.Recovery;
            }


        }

        // Tổng quan: Cho quái hoặc boss lao tới và kiểm tra có trúng người chơi không.
        // Luồng xử lý: Game chia quãng đi thành những bước nhỏ để di chuyển và xét va chạm; mỗi cú lao chỉ gây một lần trúng nếu đường đến người chơi không bị chắn. Khi boss lao, game còn giữ dấu hiệu nguy hiểm phía trước. Hết thời gian lao, quái dừng lại; nếu là boss thì chuyển sang lượt đánh kế tiếp hoặc nghỉ.
        // Gọi FlightNose trong ArenaBattle.BossSpecial.cs.
        // Gọi MoveBody, ClearLine trong ArenaBattle.Collision.cs.
        // Gọi Circle trong ProjectileCollision.cs.
        // Gọi FinishBossBeat trong ArenaBattle.Enemies.cs.
        // Gọi HitPlayer trong ArenaBattle.PlayerDamage.cs.
        void AdvanceLunge(Foe foe, float dt)
        {
            float step = Math.Min(dt, foe.LungeTime - foe.LungeElapsed), distance = foe.LungeBoss ? BossLungeDistance(foe.BossSkill) : RunnerPounceDistance;
            float duration = foe.LungeTime;
            int steps = Math.Max(1, (int)Math.Ceiling(step / .01f));
            for (int i = 0; i < steps; i++)
            {
                var from = foe.HurtCenter;
                foe.Position = MoveBody(foe.Position, foe.LungeDirection * (distance / duration * step / steps), foe.Radius, foe);
                var nose = foe.HurtCenter + foe.LungeDirection * .35f;
                if (!foe.LungeHit && ProjectileCollision.Circle(from, nose, PlayerHurtCenter, foe.HurtRadius * .65f + PlayerHurtRadius) <= 1 && ClearLine(foe.Footprint.Center, PlayerFootprint.Center))
                {
                    foe.LungeHit = true;
                    HitPlayer(foe.Damage, foe.Position, true);
                }
            }

            if (foe.LungeBoss)
                FlightNose(foe, foe.LungeDirection);

            foe.LungeElapsed += step;
            if (!foe.LungeBoss)
                foe.Clock = Math.Max(0, foe.Clock - step);
            if (foe.LungeElapsed < foe.LungeTime - .0001f)
                return;
            foe.LungeTime = 0;
            foe.AttackPoseTime = .22f;
            if (foe.LungeBoss)
                FinishBossBeat(foe);
        }

        // Tổng quan: Xác định những vùng cần báo nguy hiểm cho đòn của quái hoặc boss.
        // Luồng xử lý: Quái thường được báo vùng đánh xuống đất, đường lao hoặc vùng quét tùy loại; quái bắn xa và quái khiên không được thêm vùng trong phần này. Với boss, game điều chỉnh vùng theo đòn: tia sáng có ba hướng, mưa sao có ba vùng tròn, các đòn khác dùng vùng tương ứng của chúng.
        // Gọi DamageArea trong DamageArea.cs.
        // Gọi BeamArea trong EnemySpellEffect.cs.
        // Gọi V2 trong ArenaTypes.cs.
        public IEnumerable<DamageArea> WarningAreas(Foe foe)
        {
            if (!foe.IsBoss)
            {
                if (foe.GroundCast)
                    yield return new DamageArea(foe.Target, foe.Aim, SkillShape.Ring, foe.GroundRadius, 360, true);
                else if (foe.Kind == EnemyKind.Runner)
                    yield return new DamageArea(foe.HurtCenter, foe.Aim, SkillShape.Thrust, RunnerPounceDistance + .35f + foe.HurtRadius * .65f, 0, true)
                    {
                        HalfWidth = foe.HurtRadius * .65f
                    };
                else if (!foe.Ranged)
                    yield return new DamageArea(foe.HurtCenter, foe.Aim, SkillShape.Sweep, foe.Reach, foe.Arc, true);
                yield break;
            }

            var area = foe.BossDangerArea;
            if (foe.BossSkill == BossAttack.FeatherDrive || foe.BossSkill == BossAttack.GalePierce)
                area.Reach = BossLungeDistance(foe.BossSkill) + .35f + foe.HurtRadius * .65f;
            if (foe.BossSkill == BossAttack.PrismBeam)
            {
                for (int i = -1; i <= 1; i++)
                    yield return BeamArea(foe.HurtCenter, foe.Footprint.Center, Rotate(foe.Aim, i * .22f), 18, .24f);
            }
            else if (foe.BossSkill == BossAttack.StarRain)
            {
                var side = new V2(-foe.Aim.Y, foe.Aim.X);
                for (int i = -1; i <= 1; i++)
                    yield return new DamageArea(foe.Target + side * i * 1.8f + (foe.BossSkill == BossAttack.StarRain ? foe.Aim * (Math.Abs(i) * .8f) : new V2()), foe.Aim, SkillShape.Ring, 1.05f, 360, true);
            }
            else
                yield return area;
        }

        // Tổng quan: Cho boss tung một lượt trong chuỗi tấn công.
        // Luồng xử lý: Game ghi nhận âm thanh và đòn boss vừa dùng. Đòn lao cho boss lao tới, đòn mảnh bay tạo các phát bắn, còn vòng xung kích tạo hiệu ứng riêng; những đòn khác tạo vùng đánh và dấu hiệu tương ứng, rồi kiểm tra người chơi có bị trúng mà không bị vật cản che không. Sau đó boss chuyển lượt hoặc nghỉ; riêng đòn lao hoàn tất lượt sau khi lao xong.
        // Gọi AttackSound trong ArenaBattle.AttackAudio.cs.
        // Gọi ClearLine trong ArenaBattle.Collision.cs.
        // Gọi Contains trong DamageArea.cs.
        // Gọi FinishBossBeat trong ArenaBattle.Enemies.cs.
        // Gọi EnemySpell trong EnemySpellEffect.cs.
        // Gọi HitPlayer trong ArenaBattle.PlayerDamage.cs.
        // Gọi ArenaEvent trong ArenaTypes.cs.
        void ExecuteNewBossBeat(Foe foe)
        {
            AttackSound(foe);
            foe.LastBossSkill = foe.BossSkill;
            if (foe.BossSkill == BossAttack.FeatherDrive || foe.BossSkill == BossAttack.GalePierce)
            {
                BeginLunge(foe, true);
                return;
            }

            if (foe.BossSkill == BossAttack.OrbitShards)
            {
                FireNewBossShots(foe);
                FinishBossBeat(foe);
                return;
            }

            if (foe.BossSkill == BossAttack.ShockNova)
            {
                EnemySpell(foe, EnemySpellKind.ShockRing, foe.NewBossDangerArea, .65f);
                FinishBossBeat(foe);
                return;
            }

            bool hit = false;
            foreach (var area in WarningAreas(foe))
            {
                DamageAreas.Add(area);
                bool beam = area.Shape == SkillShape.Thrust;
                if (area.Shape != SkillShape.Sweep)
                    EnemySpell(foe, beam ? EnemySpellKind.Beam : EnemySpellKind.GroundBurst, area, beam ? .42f : .65f);
                if (area.Shape == SkillShape.Sweep)
                    Events.Add(new ArenaEvent(ArenaSignal.EnemySwing, area.Origin, 0, foe.BossSkill.ToString()) { Direction = area.Direction, Shape = area.Shape, Reach = area.Reach, Arc = area.Arc, Duration = .24f, SwingSequence = foe.BossBeat });
                hit |= area.Contains(PlayerHurtCenter, PlayerHurtRadius) && ClearLine(foe.Footprint.Center, PlayerFootprint.Center);
            }

            if (hit)
                HitPlayer(foe.Damage, foe.Position, true);
            FinishBossBeat(foe);
        }

        // Tổng quan: Tạo các phát bắn của boss theo hướng đã chọn.
        // Luồng xử lý: Với OrbitShards, game bắn tỏa quanh boss và tăng số phát theo tầng trong giới hạn; các trường hợp khác bắn thành một chùm phía trước. Phát nào có đường ra bị tường chắn thì không được tạo; cuối cùng game ghi nhận sự kiện bắn.
        // Gọi ProjectileWallContact trong ArenaBattle.Collision.cs.
        // Gọi V2, ArenaEvent trong ArenaTypes.cs.
        void FireNewBossShots(Foe foe)
        {
            bool radial = foe.BossSkill == BossAttack.OrbitShards;
            int count = radial ? 8 + Math.Min(2, foe.EncounterTier) * 2 : 3 + foe.BossBeat;
            float heading = (float)Math.Atan2(foe.Aim.Y, foe.Aim.X), offset = foe.Footprint.Center.Y - foe.HurtCenter.Y;
            for (int i = 0; i < count; i++)
            {
                float angle = heading + (radial ? foe.BossBeat * .4f + i * (float)Math.PI * 2 / count : (i - (count - 1) * .5f) * .25f);
                var aim = new V2((float)Math.Cos(angle), (float)Math.Sin(angle));
                var spawn = foe.HurtCenter + aim * (foe.HurtRadius + .20f);
                if (ProjectileWallContact(foe.Footprint.Center, spawn + new V2(0, offset), .20f) <= 1)
                    continue;
                Shots.Add(new Shot { Id = ++nextShotId, Position = spawn, Velocity = aim * (radial ? 5.5f : 7), GroundOffset = offset, Radius = .20f, Damage = foe.Damage, Orb = true });
            }

            Events.Add(new ArenaEvent(ArenaSignal.Shot, foe.HurtCenter, 0, foe.BossSkill.ToString()));
        }
    }
}
