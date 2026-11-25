// ============================================================================
// CHỨC NĂNG: BÃO SÉT TỪ ĐÒN KIẾM
// ============================================================================
using System;
using System.Collections.Generic;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {
        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const float StormDuration = 5;
        public const int StormDamageBonus = 2;
        const float StormStrikeCooldown = .05f;
        const float StormWallClearance = 1.18f;
        const float StormBoltStep = 1.31f, StormLaneAngleDegrees = 20f;
        const float StormBoltRadius = 1.08f, StormBoltLifetime = .41f;
        const int StormLanes = 3, StormBoltsPerLane = 3, StormBoltDamage = 1;
        float stormStrikeWait;
        public float StormTime { get; private set; }
        readonly V2?[] stormImpactSlots = new V2?[StormLanes * StormBoltsPerLane];
        readonly List<V2> stormSafePoints = new List<V2>(55);

        // ---------------- ĐIỀU KIỆN VÀ LOGIC CHÍNH ----------------
        // Tổng quan: Gọi một đợt sét cho nhát Thousand Cuts đã bật buff lúc bắt đầu chiêu.
        void StrikeStormForSpecialHit(SpecialCardEffect effect)
        {
            if (effect.StormOrigin.HasValue)
                QueueStormStrike(effect.StormOrigin.Value, effect.Aim);
        }

        // Tổng quan: Mỗi đợt luôn có chín tia, cách đợt trước tối thiểu 0,05 giây.
        // Luồng xử lý: Lấy điểm trống của ba dãy -20°, 0°, +20° trước. Các điểm vướng tường
        // được dời sang sàn trống gần vị trí mong muốn. Có thể dùng chung điểm nếu thiếu chỗ.
        // Gọi Rotate trong ArenaBattle.BossAttacks.cs và NewSpecialEffect trong ArenaBattle.SpecialCards.cs.
        void QueueStormStrike(V2 from, V2 aim, float attackReach = 0)
        {
            if (stormStrikeWait > .00001f)
                return;
            stormStrikeWait = StormStrikeCooldown;
            float first = Math.Max(2.35f, attackReach + .72f);
            float farthest = first + (StormBoltsPerLane - 1) * StormBoltStep;
            const float laneAngle = StormLaneAngleDegrees * (float)Math.PI / 180;
            bool needsFallback = false;

            for (int lane = 0; lane < StormLanes; lane++)
            {
                var direction = Rotate(aim, (lane - 1) * laneAngle);
                float free = StormOpenDistance(from, direction, farthest);
                for (int i = 0; i < StormBoltsPerLane; i++)
                {
                    int slot = lane * StormBoltsPerLane + i;
                    float distance = first + i * StormBoltStep;
                    var point = from + direction * distance;
                    bool safe = distance <= free && StormGroundIsClear(point, StormWallClearance);
                    stormImpactSlots[slot] = safe ? point : (V2?)null;
                    needsFallback |= !safe;
                }
            }

            float fallbackGroundScale = needsFallback ? FindStormFallbackPoints(from, aim, farthest) : 1;
            for (int lane = 0; lane < StormLanes; lane++)
            {
                var direction = Rotate(aim, (lane - 1) * laneAngle);
                for (int i = 0; i < StormBoltsPerLane; i++)
                {
                    int slot = lane * StormBoltsPerLane + i;
                    var original = stormImpactSlots[slot];
                    var desired = from + direction * (first + i * StormBoltStep);
                    var point = original ?? ClosestStormFallback(desired, from);
                    stormImpactSlots[slot] = point;
                    var bolt = NewSpecialEffect(SpecialCardEffectKind.Lightning, point, point, direction, StormBoltLifetime, StormBoltRadius, StormBoltDamage);
                    bolt.GroundScale = original.HasValue ? 1 : fallbackGroundScale;
                    bolt.Age = -.035f - .061f * i - .022f * Math.Abs(lane - 1);
                }
            }
        }

        // Tổng quan: Tìm độ xa có thể đặt tia theo một hướng mà không xuyên qua vật cản.
        // Gọi ProjectileWallContact trong ArenaBattle.Collision.cs.
        float StormOpenDistance(V2 from, V2 direction, float reach)
        {
            float wall = ProjectileWallContact(from, from + direction * reach, .06f);
            return wall > 1 ? reach : Math.Max(0, wall * reach - .08f);
        }

        // Tổng quan: Kiểm tra cả khoảng sát chân tia, kể cả tường biên và khối cản giữa phòng.
        // Gọi ProjectileWallContact trong ArenaBattle.Collision.cs.
        bool StormGroundIsClear(V2 point, float clearance) => ProjectileWallContact(point, point, clearance) > 1;

        // Tổng quan: Dò các hướng tiến và lệch bên trước. Nếu sàn quá hẹp, thu nhỏ
        // quầng chạm đất để đặt được tia. Cuối cùng thử vòng sát player khi bị ép vào góc.
        float FindStormFallbackPoints(V2 from, V2 aim, float reach)
        {
            stormSafePoints.Clear();
            CollectStormFallbackPoints(from, aim, reach, StormWallClearance, (float)Math.PI / 10);
            if (stormSafePoints.Count > 0)
                return 1;
            const float narrowClearance = .58f;
            CollectStormFallbackPoints(from, aim, reach, narrowClearance, (float)Math.PI / 10);
            if (stormSafePoints.Count > 0)
                return narrowClearance / StormWallClearance;
            const float tightClearance = .22f;
            CollectStormFallbackPoints(from, aim, Math.Min(reach, 2), tightClearance, (float)Math.PI / 4);
            return stormSafePoints.Count > 0 ? tightClearance / StormWallClearance : 0;
        }

        // Tổng quan: Ghi các điểm sàn trống theo chín hướng, mỗi hướng dừng trước tường.
        // Gọi Rotate trong ArenaBattle.BossAttacks.cs.
        void CollectStormFallbackPoints(V2 from, V2 aim, float reach, float clearance, float angleStep)
        {
            const int samplesPerDirection = 6;
            if (StormGroundIsClear(from, clearance))
                stormSafePoints.Add(from);
            for (int lane = -4; lane <= 4; lane++)
            {
                var direction = Rotate(aim, lane * angleStep);
                float free = StormOpenDistance(from, direction, reach);
                if (free < .1f)
                    continue;
                for (int i = 1; i <= samplesPerDirection; i++)
                {
                    var point = from + direction * (free * i / samplesPerDirection);
                    if (StormGroundIsClear(point, clearance))
                        stormSafePoints.Add(point);
                }
            }
        }

        // Tổng quan: Chọn sàn trống gần điểm dự định, ưu tiên dạt khỏi điểm đã có tia.
        // Nếu không còn khoảng trống cho quầng đất, vẫn phát thân tia tại chỗ player.
        V2 ClosestStormFallback(V2 desired, V2 from)
        {
            V2 best = from;
            float bestScore = float.PositiveInfinity;
            foreach (var point in stormSafePoints)
            {
                float score = (point - desired).LengthSquared;
                foreach (var placed in stormImpactSlots)
                    if (placed.HasValue && (point - placed.Value).LengthSquared < .55f * .55f)
                        score += 1.65f;
                if (score >= bestScore)
                    continue;
                bestScore = score;
                best = point;
            }
            return best;
        }
    }
}
