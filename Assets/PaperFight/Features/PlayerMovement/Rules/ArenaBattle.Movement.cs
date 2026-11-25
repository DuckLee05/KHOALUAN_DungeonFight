// ============================================================================
// CHỨC NĂNG: DI CHUYỂN, NGẮM VÀ LƯỚT
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using System;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------

        public const float DashCooldownDuration = .70f;

        public const float DashDuration = .25f, DashDistance = 2.9f;

        V2 dashDirection, dashStart, dashTarget;

        readonly List<V2> dashPath = new List<V2>(65);


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Kiểm tra chỗ người chơi định kết thúc cú lướt có vướng quái không.
        // Luồng xử lý: Game xem vùng chân người chơi tại point, nới rộng vùng đó một chút rồi kiểm tra có chạm con quái còn sống và không bị ẩn nào không.
        // Gọi Player, ActorFootprint, Overlaps trong ActorFootprint.cs.
        bool CrowdedDashLanding(V2 point)
        {
            var foot = ActorFootprint.Player(point);
            var buffer = new ActorFootprint(foot.Center, foot.HalfWidth + .08f, foot.HalfHeight + .025f);
            return Foes.Any(f => f.Hp > 0 && !f.BossHidden && buffer.Overlaps(f.Footprint));
        }

        // Tổng quan: Cập nhật hướng ngắm của người chơi và chọn mục tiêu gần phù hợp.
        // Luồng xử lý: Nếu ManualAim đủ rõ, game dùng hướng đó trước. Sau đó game tìm quái còn sống gần nhất trong tầm reach có tính thêm khoảng cho phép và không bị che; nếu tìm được, người chơi quay về phía quái. Khi reach không lớn hơn 0, game dùng tầm của đòn cơ bản.
        // Gọi ClearLine trong ArenaBattle.Collision.cs.
        // Gọi Distance trong ArenaTypes.cs.
        // Gọi BasicFor trong SkillCatalog.cs.
        public void UpdateAim(float reach = 0)
        {
            if (ManualAim.LengthSquared > .001f)
                Facing = ManualAim.Normalized;
            if (reach <= 0)
                reach = Skills.BasicFor().Reach;
            Foe target = null;
            float closest = float.MaxValue;
            foreach (var foe in Foes)
            {
                if (foe.Hp <= 0)
                    continue;
                float distance = V2.Distance(PlayerHurtCenter, foe.HurtCenter);
                if (distance > reach + .70f + foe.HurtRadius || distance >= closest || !ClearLine(PlayerFootprint.Center, foe.Footprint.Center))
                    continue;
                closest = distance;
                target = foe;
            }

            if (target != null)
                Facing = (target.HurtCenter - PlayerHurtCenter).Normalized;
        }

        public V2 DashHeading => dashDirection;

        // Tổng quan: Thử bắt đầu một cú lướt của người chơi.
        // Luồng xử lý: Nếu đã thua, đã qua cửa, đang chờ hồi lướt, đang lướt, đang tung chiêu boss hoặc bị choáng, game từ chối. Nếu được, game chọn hướng theo MoveInput hoặc hướng đang nhìn, tìm đường lướt, đặt thời gian lướt và hồi, rồi tạm ngưng đòn đang đánh.
        public bool Dash()
        {
            if (Lost || ExitedDoor.HasValue || DashCooldown > 0 || DashTime > 0 || Stun > 0 || HasUltimateMotion)
                return false;
            dashDirection = MoveInput.LengthSquared > .001f ? MoveInput.Normalized : Facing;
            dashStart = Player;
            dashTarget = DashDestination();
            DashTime = DashDuration;
            DashCooldown = SkipPlayerCooldowns ? 0 : DashCooldownDuration;
            SuspendAttackForDash();
            return true;
        }

        // Tổng quan: Tìm đường lướt và điểm kết thúc phù hợp cho người chơi.
        // Luồng xử lý: Game thử tiến từng đoạn nhỏ theo hướng lướt. Nếu bị cản, game thử đi theo chiều ngang hoặc dọc, rồi thử các hướng lệch nếu cần; nếu không có đường thì dừng. Trên đường đó, game ghi nhớ điểm cuối có thể đứng bình thường và không quá sát quái, rồi bỏ phần đường sau điểm an toàn cuối cùng.
        // Gọi Rotate trong ArenaBattle.BossAttacks.cs.
        // Gọi CanOccupy trong ArenaBattle.Collision.cs.
        // Gọi V2, Dot trong ArenaTypes.cs.
        V2 DashDestination()
        {
            dashPath.Clear();
            dashPath.Add(Player);
            var point = Player;
            int safeEnd = 0;
            float length = DashDistance / 64;
            for (int step = 1; step <= 64; step++)
            {
                var next = point + dashDirection * length;
                if (!CanOccupy(next, PlayerRadius, null, true, true))
                {
                    var x = point + new V2(Math.Sign(dashDirection.X) * length, 0);
                    var y = point + new V2(0, Math.Sign(dashDirection.Y) * length);
                    bool canX = Math.Abs(dashDirection.X) > .001f && CanOccupy(x, PlayerRadius, null, true, true);
                    bool canY = Math.Abs(dashDirection.Y) > .001f && CanOccupy(y, PlayerRadius, null, true, true);
                    if (canX || canY)
                        next = canX && (!canY || Math.Abs(dashDirection.X) >= Math.Abs(dashDirection.Y)) ? x : y;
                    else
                    {
                        bool found = false;
                        V2 best = point;
                        float bestScore = float.MinValue;
                        for (int side = -1; side <= 1; side += 2)
                            for (int turn = 1; turn <= 6; turn++)
                            {
                                var direction = Rotate(dashDirection, side * turn * (float)Math.PI / 6);
                                var candidate = point + direction * length;
                                if (!CanOccupy(candidate, PlayerRadius, null, true, true))
                                    continue;
                                float score = V2.Dot(direction, dashDirection) + V2.Dot(direction, MoveInput.Normalized) * .01f;
                                if (score > bestScore)
                                {
                                    best = candidate;
                                    bestScore = score;
                                    found = true;
                                }
                            }

                        if (!found)
                            break;
                        next = best;
                    }
                }

                point = next;
                dashPath.Add(point);
                if (CanOccupy(point, PlayerRadius, null, true) && !CrowdedDashLanding(point))
                    safeEnd = dashPath.Count - 1;
            }

            if (safeEnd < dashPath.Count - 1)
                dashPath.RemoveRange(safeEnd + 1, dashPath.Count - safeEnd - 1);
            return dashPath[dashPath.Count - 1];
        }

        // Tổng quan: Di chuyển người chơi một bước trong trận.
        // Luồng xử lý: Game ưu tiên bị đẩy, rồi tới lướt, rồi di chuyển lơ lửng. Game giới hạn vị trí theo vật cản và chọn điểm dừng hợp lệ.
        // Gọi MoveBody, CanOccupy, ResolveDashLanding trong ArenaBattle.Collision.cs.
        // Gọi Distance trong ArenaTypes.cs.
        void AdvancePlayerMovement(float dt)
        {
            if (KnockTime > 0)
            {
                Player = MoveBody(Player, KnockVelocity * dt, PlayerRadius);
                KnockTime -= dt;
            }
            else if (DashTime > 0)
            {
                DashTime = Math.Max(0, DashTime - dt);
                float progress = 1 - DashTime / DashDuration;
                if (dashPath.Count > 1)
                {
                    float segment = progress * (dashPath.Count - 1);
                    int index = Math.Min(dashPath.Count - 2, (int)segment);
                    var destination = dashPath[index] + (dashPath[index + 1] - dashPath[index]) * (segment - index);
                    Player = MoveBody(Player, destination - Player, PlayerRadius, null, true);
                    if (V2.Distance(Player, destination) > .001f)
                        DashTime = 0;
                }
                else
                    Player = dashStart;
                if (DashTime <= 0)
                {
                    contactGrace = Math.Max(contactGrace, .12f);
                    if (!CanOccupy(Player, PlayerRadius, null, true))
                        ResolveDashLanding();
                }
            }
            else if (Stun <= 0 && MoveInput.LengthSquared > .001f)
            {
                var input = MoveInput.Length > 1 ? MoveInput.Normalized : MoveInput;
                if (active == null)
                    Facing = input.Normalized;
                var delta = input * PlayerSpeed * dt;
                for (int step = 0; step < PlayerMoveSpeedMultiplier; step++)
                    Player = MoveBody(Player, delta, PlayerRadius);
            }
        }
    }
}
