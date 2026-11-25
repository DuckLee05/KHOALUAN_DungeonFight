// ============================================================================
// CHỨC NĂNG: PHÒNG, HÀNH LANG VÀ TẦNG
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Gắn khu vực phòng và hành lang với trận hiện tại.
        // Luồng xử lý: Game lưu world và vị trí gốc origin để các bước khác xác định vị trí trong khu vực.
        public void SetWorld(RunWorldGeometry world, V2 origin)
        {
            World = world;
            WorldOrigin = origin;
        }

        // Tổng quan: Dừng chuyển động và đòn của người chơi khi vào trận.
        // Luồng xử lý: Game kết thúc cú lướt, xóa đường lướt, dừng đẩy lùi và lệnh di chuyển, rồi hủy các đòn đang xử lý hoặc chờ dùng.
        // Gọi CancelPlayerCast trong ArenaBattle.Casting.cs.
        public void StopAtEncounterEntry()
        {
            DashTime = 0;
            dashPath.Clear();
            KnockTime = 0;
            MoveInput = new V2();
            CancelPlayerCast();
        }

        // Tổng quan: Đặt hoặc bỏ rương trong phòng.
        // Luồng xử lý: Nếu present được chọn và có Room, game lấy vị trí rương theo loại boss rồi đặt vào phòng. Nếu không, game bỏ vật đó khỏi vị trí đang dùng.
        // Gọi Chest trong RoomGrid.cs.
        public void SetChest(bool present, bool boss = false)
        {
            SetStation(present && Room != null ? RoomStations.Chest(Room, boss) : null);
        }

        // Tổng quan: Đặt vật cản của trạm trong phòng và đưa người chơi ra khỏi chỗ bị chồng lấn.
        // Luồng xử lý: Game lưu solid; nếu không có vật cản hoặc người chơi không đứng chồng lên nó thì dừng. Nếu bị chồng, game tìm chỗ đứng hợp lệ từ gần ra xa và đưa người chơi đến đó; nếu không tìm được thì báo lỗi. Khi đã đưa ra ngoài, game dừng lướt, đẩy lùi và lệnh di chuyển.
        // Gọi Overlaps trong ActorFootprint.cs.
        // Gọi CanOccupy trong ArenaBattle.Collision.cs.
        // Gọi V2 trong ArenaTypes.cs.
        public void SetStation(ArenaObstacle solid)
        {
            chest = solid;
            if (chest == null || !PlayerFootprint.Overlaps(chest))
                return;
            var original = Player;
            bool found = false;
            for (int ring = 1; ring <= 120 && !found; ring++)
            {
                float radius = ring * .05f;
                int samples = Math.Max(16, (int)Math.Ceiling(radius * 80));
                for (int i = 0; i < samples; i++)
                {
                    float angle = (float)(i * Math.PI * 2 / samples);
                    var candidate = original + new V2((float)Math.Sin(angle) * radius, (float)Math.Cos(angle) * radius);
                    if (!CanOccupy(candidate, PlayerRadius, null, true))
                        continue;
                    Player = candidate;
                    found = true;
                    break;
                }
            }

            if (!found)
                throw new InvalidOperationException("No free player position beside the new room station.");
            DashTime = 0;
            dashPath.Clear();
            KnockTime = 0;
            MoveInput = new V2();
        }

        // Tổng quan: Chuyển trạng thái người chơi và các đòn đang diễn ra từ phòng trước sang phòng hiện tại.
        // Luồng xử lý: Nếu không có previous, game không làm gì. Nếu có, game điều chỉnh vị trí theo chênh lệch giữa previousOrigin và origin, giữ hướng, giáp, lướt, choáng, hồi chiêu và những trạng thái liên quan. Năng lượng chiêu cuối chỉ giữ khi chiêu cuối không đổi; từng ô hồi chiêu chỉ giữ khi lá ở ô đó không đổi. Nếu cả bộ lá giống nhau, game chuyển thêm tiến độ dãy đòn và các đòn đang xử lý hoặc chờ; chiêu cuối, vệt song đao và vùng đánh cũng được chuyển vị trí sang phòng mới.
        public void CarryPlayerFrom(ArenaBattle previous, V2 previousOrigin, V2 origin)
        {
            if (previous == null)
                return;
            var shift = previousOrigin - origin;
            Player = previous.Player + shift;
            Facing = previous.Facing;
            ManualAim = previous.ManualAim;
            MoveInput = previous.MoveInput;
            Shield = previous.Shield;
            BasicCooldown = previous.BasicCooldown;
            DashCooldown = previous.DashCooldown;
            DashTime = previous.DashTime;
            dashDirection = previous.dashDirection;
            dashStart = previous.dashStart + shift;
            dashTarget = previous.dashTarget + shift;
            dashPath.Clear();
            foreach (var point in previous.dashPath)
                dashPath.Add(point + shift);
            Stun = previous.Stun;
            KnockTime = previous.KnockTime;
            KnockVelocity = previous.KnockVelocity;
            PlayerHitFlash = previous.PlayerHitFlash;
            UltimateCharge = UltimateId == previous.UltimateId ? previous.UltimateCharge : 0;
            contactGrace = previous.contactGrace;
            enemyDamageRemainder = previous.enemyDamageRemainder;
            for (int i = 0; i < Cooldowns.Length; i++)
                Cooldowns[i] = Loadout[i] == previous.Loadout[i] ? previous.Cooldowns[i] : 0;
            if (Loadout.SequenceEqual(previous.Loadout))
            {
                Array.Copy(previous.ComboCooldowns, ComboCooldowns, 2);
                Array.Copy(previous.comboPositions, comboPositions, 2);
                Array.Copy(previous.comboResetTimes, comboResetTimes, 2);
                comboRuns.AddRange(previous.comboRuns);
                previous.comboRuns.Clear();
            }

            StormTime = previous.StormTime;
            stormStrikeWait = previous.stormStrikeWait;
            ultimateProtection = previous.ultimateProtection;
            pulsedUltimateRun = previous.pulsedUltimateRun;
            previous.pulsedUltimateRun = null;
            if (Loadout.SequenceEqual(previous.Loadout))
            {
                active = previous.active;
                concurrentCasts.AddRange(previous.concurrentCasts);
                previous.concurrentCasts.Clear();
                foreach (var cast in previous.pendingCasts)
                    pendingCasts.Enqueue(cast);
                previous.pendingCasts.Clear();
            }

            nextCastId = previous.nextCastId;
            nextSwingSequence = previous.nextSwingSequence;
            nextDualEffect = previous.nextDualEffect;
            playerGestureSequence = previous.playerGestureSequence;
            if (Loadout.SequenceEqual(previous.Loadout))
                dashResume = previous.dashResume;
            foreach (var effect in previous.DualEffects)
            {
                effect.Origin += shift;
                DualEffects.Add(effect);
            }

            previous.DualEffects.Clear();
            foreach (var area in previous.DamageAreas)
            {
                var translated = area;
                translated.Origin += shift;
                DamageAreas.Add(translated);
            }
        }

        // Tổng quan: Cho quái của một đợt xuất hiện ngay trong phòng.
        // Luồng xử lý: Game chọn những quái thuộc phase, tạo từng con và tìm chỗ đứng phù hợp tránh vật cản, người chơi và quái đã có. Sau đó game ghi nhận thông báo số đợt.
        // Gọi MakeEncounterFoe trong ArenaBattle.EnemyFactory.cs.
        // Gọi Kind trong EnemyRoster.cs.
        // Gọi Find trong RoomSpawnSafety.cs.
        // Gọi ScaledHealth trong ArenaBalance.cs.
        // Gọi ArenaEvent trong ArenaTypes.cs.
        void SpawnPhase(int phase)
        {
            foreach (var item in enemyBlueprint.Where(x => Math.Max(1, x.phase) == phase))
            {
                EnemyKind kind = EnemyRoster.Kind(item.kind);
                int hp = ArenaBalance.ScaledHealth(kind, roomContent.encounterTier);
                var foe = MakeEncounterFoe(item);
                foe.Position = RoomSpawnSafety.Find(foe, Room, Obstacles, Foes, Player);
                Foes.Add(foe);
            }

            Events.Add(new ArenaEvent(ArenaSignal.Phase, Room.Center, phase, "PHASE " + phase + " / " + PhaseCount));
        }
    }
}
