// ============================================================================
// CHỨC NĂNG: CHÉM ĐẠN VÀ MŨI TÊN
// ============================================================================
using System;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {
        // Tổng quan: Tìm điểm đầu tiên đạn hoặc mũi tên chạm vùng chém còn hiệu lực.
        // Luồng xử lý: Lấy các điểm trên quãng đường viên đạn vừa đi. Bỏ vùng
        // của quái và chỗ bị tường che. Kết quả là phần quãng đường đã đi tới điểm chạm.
        // Gọi Contains trong DamageArea.cs, BladeTrailTouches trong ArenaBattle.DualEffects.cs và ClearLine trong ArenaBattle.Collision.cs.
        float ProjectileCutContact(Shot shot, V2 next)
        {
            float nearest = float.PositiveInfinity;
            int samples = Math.Max(1, (int)Math.Ceiling(V2.Distance(shot.Position, next) / .035f));
            var travel = next - shot.Position;
            var ground = new V2(0, shot.GroundOffset);
            var playerFoot = PlayerFootprint.Center;
            foreach (var area in DamageAreas)
            {
                if (!area.CutsProjectiles || area.Enemy || area.Remaining <= 0)
                    continue;
                for (int i = 0; i <= samples; i++)
                {
                    float t = i / (float)samples;
                    if (t >= nearest)
                        break;
                    var contact = shot.Position + travel * t;
                    if (!area.Contains(contact, shot.Radius) || !ClearLine(playerFoot, contact + ground))
                        continue;
                    nearest = t;
                    break;
                }
            }
            foreach (var effect in DualEffects)
            {
                if (!effect.HasCuttingTrail || effect.Detached)
                    continue;
                var trail = effect.Geometry();
                for (int i = 0; i <= samples; i++)
                {
                    float t = i / (float)samples;
                    if (t >= nearest)
                        break;
                    var contact = shot.Position + travel * t;
                    if (!BladeTrailTouches(trail, contact, shot.Radius) || !ClearLine(playerFoot, contact + ground))
                        continue;
                    nearest = t;
                    break;
                }
            }
            return nearest;
        }
    }
}