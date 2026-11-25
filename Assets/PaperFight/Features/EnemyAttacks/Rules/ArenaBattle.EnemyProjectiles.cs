// ============================================================================
// CHỨC NĂNG: VÙNG TẤN CÔNG VÀ ĐẠN CỦA QUÁI
// ============================================================================

using System;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Cho quái bắn một phát về vị trí đã ngắm.
        // Luồng xử lý: Game xác định hướng từ quái đến foe.Target và kiểm tra đường ra ngay trước mặt. Nếu bị tường chắn thì không bắn; nếu thông thoáng, game tạo phát bắn có sát thương của quái và ghi nhận tiếng hoặc hiệu ứng bắn.
        // Gọi ProjectileWallContact trong ArenaBattle.Collision.cs.
        // Gọi V2, ArenaEvent trong ArenaTypes.cs.
        void FireShot(Foe foe)
        {
            var direction = (foe.Target - foe.HurtCenter).Normalized;
            float offset = foe.Footprint.Center.Y - foe.HurtCenter.Y, radius = .12f;
            var spawn = foe.HurtCenter + direction * (foe.HurtRadius + .14f);
            if (ProjectileWallContact(foe.Footprint.Center, spawn + new V2(0, offset) + direction * (.40f), radius) <= 1)
                return;
            Shots.Add(new Shot { Id = ++nextShotId, Position = spawn, GroundOffset = offset, Velocity = direction * (10), Radius = radius, ArrowDamage = foe.Kind == EnemyKind.Archer, Damage = foe.Damage });
            Events.Add(new ArenaEvent(ArenaSignal.Shot, foe.Position));
        }

        // Tổng quan: Cho Gloom Toad bắn một loạt năm viên xòe trước mặt.
        // Luồng xử lý: Tách năm hướng quanh điểm đã ngắm; viên nào bị tường cản ngay lúc xuất phát thì bỏ qua.
        // Gọi ProjectileWallContact trong ArenaBattle.Collision.cs.
        void FireGloomFan(Foe foe)
        {
            var aim = (foe.Target - foe.HurtCenter).Normalized;
            float heading = (float)Math.Atan2(aim.Y, aim.X);
            float offset = foe.Footprint.Center.Y - foe.HurtCenter.Y;
            const float radius = .16f;
            for (int i = -2; i <= 2; i++)
            {
                float angle = heading + i * .20f;
                var direction = new V2((float)Math.Cos(angle), (float)Math.Sin(angle));
                var spawn = foe.HurtCenter + direction * (foe.HurtRadius + .18f);
                if (ProjectileWallContact(foe.Footprint.Center, spawn + new V2(0, offset), radius) <= 1)
                    continue;
                Shots.Add(new Shot { Id = ++nextShotId, Position = spawn, GroundOffset = offset, Velocity = direction * 4.2f, Radius = radius, Orb = true, Damage = foe.Damage });
            }
            Events.Add(new ArenaEvent(ArenaSignal.Shot, foe.HurtCenter, 0, "GLOOM FAN"));
        }

        // Tổng quan: Di chuyển các phát bắn và xử lý khi chúng hết thời gian, gặp tường hoặc trúng người chơi.
        // Luồng xử lý: Game lần lượt đưa từng phát bắn tiến lên và xem trên đường đi có gặp tường hay người chơi trước. Người chơi đang lướt không bị xét trúng trong bước này; phát bắn hết thời gian, chạm tường trước hoặc trúng người chơi sẽ bị bỏ đi. Nếu trận đã kết thúc, game dừng xử lý các phát còn lại.
        // Gọi ProjectileWallContact trong ArenaBattle.Collision.cs.
        // Gọi Circle trong ProjectileCollision.cs.
        // Gọi HitPlayer trong ArenaBattle.PlayerDamage.cs.
        // Gọi V2 trong ArenaTypes.cs.
        void AdvanceShots(float dt)
        {
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                var shot = Shots[i];
                shot.Life -= dt;
                var next = shot.Position + shot.Velocity * dt;
                var projection = new V2(0, shot.GroundOffset) + shot.Velocity.Normalized * (shot.Orb ? 0 : .40f);
                float wall = ProjectileWallContact(shot.Position + projection, next + projection, shot.Radius);
                float player = DashTime > 0 ? float.PositiveInfinity : ProjectileCollision.Circle(shot.Position, next, PlayerHurtCenter, PlayerHurtRadius + shot.Radius);
                float cut = ProjectileCutContact(shot, next);
                if (shot.Life > 0 && cut <= 1 && cut < wall && cut <= player)
                {
                    Events.Add(new ArenaEvent(ArenaSignal.ProjectileCut, shot.Position + (next - shot.Position) * cut)
                    {
                        Direction = shot.Velocity.Normalized
                    });
                    Shots.RemoveAt(i);
                    continue;
                }
                bool remove = shot.Life <= 0 || wall <= 1 && wall <= player;
                if (!remove && player <= 1)
                {
                    HitPlayer(shot.Damage, shot.Position - shot.Velocity, true, shot.ArrowDamage);
                    remove = true;
                }

                shot.Position = next;
                if (remove)
                    Shots.RemoveAt(i);
                if (Finished)
                    return;
            }
        }
    }
}
