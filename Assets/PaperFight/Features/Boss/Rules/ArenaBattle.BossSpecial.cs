// ============================================================================
// CHỨC NĂNG: BOSS VÀ GIỚI THIỆU
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using System;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        static readonly BossAttack[] BirdAttacks =
        {
            BossAttack.WingCleave,
            BossAttack.PrismBeam,
            BossAttack.StarRain,
            BossAttack.ShockNova,
            BossAttack.OrbitShards,
            BossAttack.FeatherDrive,
            BossAttack.FeatherDrive,
            BossAttack.GalePierce,
            BossAttack.GalePierce
        };


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chọn đòn tiếp theo cho boss chim.
        // Luồng xử lý: Game chọn ngẫu nhiên một đòn trong BirdAttacks. Nếu trùng đòn trước của foe, game tìm tiếp trong danh sách đến khi gặp đòn khác, rồi lưu đòn được chọn vào foe.BossSkill.
        // Gọi Next trong ArenaTypes.cs.
        void SelectRandomBossAttack(Foe foe)
        {
            var choices = BirdAttacks;
            int pick = combatRng.Next(choices.Length);
            if (choices[pick] == foe.LastBossSkill)
            {
                int start = pick;
                do
                {
                    pick = (pick + 1) % choices.Length;
                }
                while (choices[pick] == foe.LastBossSkill && pick != start);
            }

            foe.BossSkill = choices[pick];
        }

        // Tổng quan: Cho boss di chuyển lang thang và thỉnh thoảng đổi hướng.
        // Luồng xử lý: Game giảm thời gian còn lại trong foe.WanderTime; khi hết, game chọn hướng và thời gian đi mới một cách ngẫu nhiên. Sau đó boss tiếp tục đi theo hướng đã chọn.
        // Gọi Steer trong ArenaBattle.Enemies.cs.
        // Gọi Next, V2 trong ArenaTypes.cs.
        void WanderBoss(Foe foe, float dt)
        {
            foe.WanderTime -= dt;
            if (foe.WanderTime <= 0)
            {
                float a = combatRng.Next(360) * (float)Math.PI / 180;
                foe.WanderDirection = new V2((float)Math.Cos(a), (float)Math.Sin(a));
                foe.WanderTime = .65f + combatRng.Next(100) * .009f;
            }

            Steer(foe, foe.WanderDirection, dt * (.9f));
        }

        // Tổng quan: Cho boss lùi lại khi chuẩn bị một số đòn lao.
        // Luồng xử lý: Nếu foe là boss, đang chuẩn bị FeatherDrive hoặc GalePierce và đã đến gần lúc ra đòn, game cho boss lùi ngược hướng ngắm, có tính đến chỗ bị cản.
        // Gọi MoveBody trong ArenaBattle.Collision.cs.
        void MoveCastingBoss(Foe foe, float dt)
        {
            if (foe.Kind == EnemyKind.Boss && (foe.BossSkill == BossAttack.FeatherDrive || foe.BossSkill == BossAttack.GalePierce) && foe.Clock > foe.Windup - .28f)
                foe.Position = MoveBody(foe.Position, foe.Aim * -foe.Speed * 1.7f * dt, foe.Radius, foe);
        }

        // Tổng quan: Tìm chỗ an toàn để boss đáp xuống gần vị trí mong muốn.
        // Luồng xử lý: Game thử tìm chỗ gần desired theo phòng hiện tại. Nếu không có thông tin phòng, game thử các điểm từ gần ra xa quanh desired; nếu không tìm được chỗ hợp lệ thì giữ vị trí cũ. Trong lúc tìm, vị trí hiện tại của boss được khôi phục.
        // Gọi CanOccupy trong ArenaBattle.Collision.cs.
        // Gọi Find trong RoomSpawnSafety.cs.
        // Gọi V2 trong ArenaTypes.cs.
        V2 BossLanding(Foe foe, V2 desired)
        {
            var old = foe.Position;
            foe.Position = desired;
            if (Room != null)
            {
                var point = RoomSpawnSafety.Find(foe, Room, Obstacles, Foes, Player);
                foe.Position = old;
                return point;
            }

            foe.Position = old;
            for (int ring = 0; ring < 50; ring++)
                for (int i = 0; i < 16; i++)
                {
                    float a = i * (float)Math.PI / 8;
                    var p = desired + new V2((float)Math.Cos(a), (float)Math.Sin(a)) * ring * .10f;
                    if (CanOccupy(p, foe.Radius, foe))
                        return p;
                }

            return old;
        }

        // Tổng quan: Bắt đầu chuẩn bị chuỗi bổ nhào đặc biệt của boss.
        // Luồng xử lý: Game ghi nhận boss đã chạm mốc nửa máu, làm mới số lượt trong chuỗi, chọn bổ nhào và đặt thời gian chờ trước khi có thể dùng lại. Boss bắt đầu chuẩn bị trong 0,8 giây.
        void BeginBossSpecial(Foe foe)
        {
            foe.HalfHealthTriggered = true;
            foe.SpecialBeat = 0;
            foe.BossBeat = 0;
            foe.Special = BossSpecial.SkyDive;
            foe.SpecialCooldown = foe.Kind == EnemyKind.Boss ? 120 : 35;
            foe.SpecialClock = foe.Clock = .8f;
            foe.Winding = true;
            foe.AttackPoseTime = 0;
        }

        // Tổng quan: Kết thúc chuỗi đặc biệt và đưa boss trở lại trận.
        // Luồng xử lý: Game bỏ trạng thái đặc biệt, cho boss hiện ra và ngừng bay. Nếu vừa bổ nhào, boss được đưa đến chỗ an toàn gần giữa phòng; sau đó boss nghỉ theo foe.Recovery và ghi nhận đã dùng xong một lần.
        // Gọi V2 trong ArenaTypes.cs.
        void EndBossSpecial(Foe foe)
        {
            bool returnFromFlight = foe.Special == BossSpecial.SkyDive;
            foe.Special = BossSpecial.None;
            foe.BossHidden = false;
            foe.SpecialFlight = 0;
            foe.Winding = false;
            if (returnFromFlight)
                foe.Position = BossLanding(foe, Room?.Center ?? new V2(Width * .5f, Height * .5f));
            foe.Clock = foe.Recovery;
            foe.AttackPoseTime = .22f;
            foe.BossCastCount++;
        }

        // Tổng quan: Điều khiển chuỗi bổ nhào của boss từ lúc bắt đầu đến khi kết thúc.
        // Luồng xử lý: Khi boss còn trên nửa máu, đang chuẩn bị đòn, đang lao hoặc chưa hết thời gian chờ dùng lại, game chưa bắt đầu chuỗi. Khi đủ điều kiện, boss chuẩn bị rồi biến mất, báo hướng và bay xuyên qua vị trí người chơi đã đứng. Trong mỗi lượt bay, boss chỉ có thể gây một lần trúng; bay xong thì chuẩn bị lượt tiếp theo, đủ sáu lượt thì quay lại trận. Trong lúc chuỗi đang diễn ra, game báo rằng phần này vẫn đang được xử lý.
        // Gọi AttackSound trong ArenaBattle.AttackAudio.cs.
        // Gọi DamageArea trong DamageArea.cs.
        // Gọi Circle trong ProjectileCollision.cs.
        // Gọi EnemySpell trong EnemySpellEffect.cs.
        // Gọi HitPlayer trong ArenaBattle.PlayerDamage.cs.
        // Gọi EnemyDamage trong ArenaBalance.cs.
        bool AdvanceBossSpecial(Foe foe, float dt)
        {
            if (foe.Special == BossSpecial.None)
            {
                foe.SpecialCooldown = Math.Max(0, foe.SpecialCooldown - dt);
                if (foe.Hp * 2 > foe.MaxHp || foe.Winding || foe.LungeTime > 0 || foe.HalfHealthTriggered && foe.SpecialCooldown > 0)
                    return false;
                BeginBossSpecial(foe);
            }

            if (foe.SpecialFlight > 0)
            {
                var from = foe.HurtCenter;
                foe.FlightElapsed += dt;
                float progress = Math.Min(1, foe.FlightElapsed / foe.SpecialFlight);
                foe.Position = foe.FlightStart + (foe.FlightEnd - foe.FlightStart) * progress;
                if (foe.Special == BossSpecial.SkyDive)
                {
                    var dir = (foe.FlightEnd - foe.FlightStart).Normalized;
                    FlightNose(foe, dir);
                    if (!foe.FlightHit && ProjectileCollision.Circle(from, foe.HurtCenter, PlayerHurtCenter, .65f + PlayerHurtRadius) <= 1)
                    {
                        foe.FlightHit = true;
                        HitPlayer(ArenaBalance.EnemyDamage(foe.Kind, true) + foe.EncounterTier, foe.Position - dir, true);
                    }
                }

                if (progress < 1)
                    return true;
                foe.SpecialFlight = 0;
                foe.SpecialBeat++;
                foe.AttackCount++;
                foe.AttackPoseTime = .22f;
                {
                    foe.BossHidden = true;
                    if (foe.SpecialBeat >= 6)
                        EndBossSpecial(foe);
                    else
                        PrepareSkyDive(foe);
                }

                return true;
            }

            foe.SpecialClock -= dt;
            foe.Clock = Math.Max(0, foe.SpecialClock);
            if (foe.SpecialClock > 0)
            {
                return true;
            }

            if (!foe.BossHidden)
            {
                EnemySpell(foe, EnemySpellKind.Vanish, new DamageArea(foe.HurtCenter, foe.Aim, SkillShape.Ring, foe.Radius, 360), .45f);
                foe.BossHidden = true;
                PrepareSkyDive(foe);
            }
            else
            {
                AttackSound(foe);
                foe.BossHidden = false;
                foe.Winding = false;
                foe.SpecialFlight = .72f;
                foe.FlightElapsed = 0;
                foe.FlightHit = false;
            }

            return true;
        }

        // Tổng quan: Chọn đường bay và báo trước lượt bổ nhào tiếp theo của boss.
        // Luồng xử lý: Game chọn ngẫu nhiên một điểm ngoài mép phòng, hướng đường bay qua vị trí hiện tại của Player và kéo dài đến khi ra ngoài phía bên kia. Boss được đặt ở điểm bắt đầu, chuẩn bị trong 0,8 giây và tạo dấu báo ở mép phòng.
        // Gọi DamageArea trong DamageArea.cs.
        // Gọi EnemySpell trong EnemySpellEffect.cs.
        // Gọi Next, V2 trong ArenaTypes.cs.
        void PrepareSkyDive(Foe foe)
        {
            float left = Room?.Left ?? 0, right = Room?.Right ?? Width, top = Room?.Top ?? 0, bottom = Room?.Bottom ?? Height;
            var target = Player;
            int edge = combatRng.Next(4);
            V2 start;
            if (edge < 2)
                start = new V2(edge == 0 ? left - 2 : right + 2, top + 1 + (bottom - top - 2) * combatRng.Next(100) / 100f);
            else
                start = new V2(left + 1 + (right - left - 2) * combatRng.Next(100) / 100f, edge == 2 ? top - 2 : bottom + 2);
            var dir = (target - start).Normalized;
            float tx = Math.Abs(dir.X) < .0001f ? float.PositiveInfinity : ((dir.X > 0 ? right + 2 : left - 2) - start.X) / dir.X;
            float ty = Math.Abs(dir.Y) < .0001f ? float.PositiveInfinity : ((dir.Y > 0 ? bottom + 2 : top - 2) - start.Y) / dir.Y;
            float exit = Math.Min(tx, ty);
            foe.FlightStart = start;
            foe.FlightEnd = start + dir * exit;
            foe.Position = start;
            foe.Aim = dir;
            foe.Target = target;
            foe.SpecialClock = foe.Clock = .8f;
            foe.Winding = true;
            var cue = new V2(Math.Max(left + 1, Math.Min(right - 1, start.X)), Math.Max(top + 1, Math.Min(bottom - 1, start.Y)));
            EnemySpell(foe, EnemySpellKind.FlightCue, new DamageArea(cue, dir, SkillShape.Ring, .2f, 360), .8f);
        }

        // Tổng quan: Giữ dấu hiệu nguy hiểm ở phía trước boss khi bay.
        // Luồng xử lý: Nếu chưa có dấu hiệu phù hợp cho loại quái của foe, game tạo một dấu mới. Nếu đã có, game chuyển dấu đó theo vị trí, hướng và kích thước hiện tại của boss, đồng thời giữ dấu tiếp tục xuất hiện.
        // Gọi DamageArea trong DamageArea.cs.
        // Gọi EnemySpell trong EnemySpellEffect.cs.
        void FlightNose(Foe foe, V2 direction)
        {
            var e = EnemySpells.FirstOrDefault(x => x.Kind == EnemySpellKind.FlightNose && x.Owner == foe.Kind);
            if (e == null)
            {
                EnemySpell(foe, EnemySpellKind.FlightNose, new DamageArea(foe.HurtCenter, direction, SkillShape.Thrust, foe.Radius, 0), .14f);
                return;
            }

            e.Origin = foe.HurtCenter;
            e.Aim = direction;
            e.Reach = foe.Radius;
            e.Age = 0;
        }
    }
}
