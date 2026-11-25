// ============================================================================
// CHỨC NĂNG: VA CHẠM VÀ VÙNG TRÚNG
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Kiểm tra người chơi hoặc quái có thể đứng tại một vị trí không.
        // Luồng xử lý: Game tạo vùng chân tại p rồi kiểm tra rương, hàng trong cửa hàng, giới hạn phòng và vật cản theo đối tượng đang xét và khu vực hiện có. Tiếp theo game kiểm tra quái khác và người chơi. Khi người chơi đang lướt, game bỏ qua việc kiểm tra quái. Chỉ khi vượt qua các kiểm tra áp dụng, game mới cho đứng ở đó.
        // Gọi Player, Enemy, Overlaps, Shift, Inside trong ActorFootprint.cs.
        // Gọi FoeBlocksFoot trong ArenaBattle.CollisionGrid.cs.
        // Gọi AllowsFootprint trong RoomGeometry.cs.
        // Gọi Merchandise trong RoomGrid.cs.
        // Gọi ChestBlocks, AllowsPlayer trong RunWorldGeometry.cs.
        public bool CanOccupy(V2 p, float radius, Foe ignore = null, bool player = false, bool dash = false)
        {
            var foot = player || ignore == null ? ActorFootprint.Player(p) : ActorFootprint.Enemy(p, ignore.Radius);
            if (chest != null && foot.Overlaps(chest))
                return false;
            if (shopStation != null && shopStation.shopOffer != null)
                for (int i = 0; i < shopStation.shopOffer.Length; i++)
                    if ((shopStation.shopMask & (1 << i)) == 0 && foot.Overlaps(RoomStations.Merchandise(Room, shopStation.shopOffer.Length, i)))
                        return false;
            if (!player && World != null && World.ChestBlocks(foot.Shift(WorldOrigin)))
                return false;
            if (player && World != null)
            {
                if (!World.AllowsPlayer(WorldOrigin + p, radius))
                    return false;
                if (!Won && Room != null && !Room.AllowsFootprint(foot, false, true))
                    return false;
            }
            else
            {
                if (Room == null && player && (p.X < radius || p.X > Width - radius || p.Y < radius || p.Y > Height - radius))
                    return false;
                if (!foot.Inside(0, 0, Width, Height))
                    return false;
                if (Room != null && !Room.AllowsFootprint(foot, Won, player))
                    return false;
                foreach (var obstacle in Obstacles)
                    if (foot.Overlaps(obstacle))
                        return false;
            }

            if (!(player && dash) && FoeBlocksFoot(foot, ignore))
                return false;
            return player || ignore == null || !foot.Overlaps(PlayerFootprint);
        }

        // Tổng quan: Tìm chỗ trống cho người chơi nếu điểm kết thúc cú lướt đã bị quái chiếm.
        // Luồng xử lý: Game thử các vị trí từ gần đến xa quanh chỗ đang đứng và chuyển người chơi đến vị trí trống đầu tiên.
        // Gọi V2 trong ArenaTypes.cs.
        void ResolveDashLanding()
        {
            for (int ring = 1; ring <= 40; ring++)
                for (int i = 0; i < 16; i++)
                {
                    float angle = i * (float)Math.PI / 8;
                    var point = Player + new V2((float)Math.Cos(angle), (float)Math.Sin(angle)) * (ring * .05f);
                    if (CanOccupy(point, PlayerRadius, null, true))
                    {
                        Player = point;
                        return;
                    }
                }
        }

        // Tổng quan: Tìm vị trí có thể đi tới khi người chơi hoặc quái di chuyển.
        // Luồng xử lý: Game thử đi hết delta từ p. Nếu chỗ đó bị cản, game thử đi riêng theo chiều ngang trước, rồi thử chiều dọc từ vị trí đạt được; nhờ vậy nhân vật có thể trượt dọc vật cản nếu còn đường đi.
        // Gọi V2 trong ArenaTypes.cs.
        public V2 MoveBody(V2 p, V2 delta, float radius, Foe ignore = null, bool dash = false)
        {
            bool player = ignore == null;
            if (CanOccupy(p + delta, radius, ignore, player, dash))
                return p + delta;
            var x = p + new V2(delta.X, 0);
            if (CanOccupy(x, radius, ignore, player, dash))
                p = x;
            var y = p + new V2(0, delta.Y);
            if (CanOccupy(y, radius, ignore, player, dash))
                p = y;
            return p;
        }

        // Tổng quan: Kiểm tra đường giữa hai điểm có bị chắn khi xét đòn đánh không.
        // Luồng xử lý: Game xem đoạn từ a đến b có chạm vật cản hoặc phần chặn đòn của khu vực hay không. Chỉ khi không gặp thứ nào trong số đó, game mới xem đường là thông thoáng.
        // Gọi ClearDamageLine trong RunWorldGeometry.cs.
        // Gọi IntersectsSegment trong WorldObjectTypes.cs.
        public bool ClearLine(V2 a, V2 b)
        {
            foreach (var obstacle in Obstacles)
                if (obstacle.IntersectsSegment(a, b))
                    return false;
            if (World != null && !World.ClearDamageLine(a + WorldOrigin, b + WorldOrigin))
                return false;
            return true;
        }

        // Tổng quan: Tìm điểm va chạm đầu tiên của đường đạn với vật cản hoặc ranh giới.
        // Luồng xử lý: Game xét đường từ from đến to với kích thước radius, để tìm điểm gặp vật cản. Game cũng xét khu vực và ranh giới phòng theo tình trạng trận, rồi giữ kết quả va chạm gần điểm bắt đầu nhất; nếu không tìm thấy thì giữ kết quả không có va chạm.
        // Gọi Box, RoomBoundary, Bounds trong ProjectileCollision.cs.
        // Gọi ProjectileContact trong RunWorldGeometry.cs.
        float ProjectileWallContact(V2 from, V2 to, float radius)
        {
            float first = float.PositiveInfinity;
            foreach (var obstacle in Obstacles)
                first = Math.Min(first, ProjectileCollision.Box(from, to, obstacle, radius));
            if (World != null)
                first = Math.Min(first, World.ProjectileContact(from + WorldOrigin, to + WorldOrigin, radius));
            if (Room != null && (!Won || World == null))
                first = Math.Min(first, ProjectileCollision.RoomBoundary(from, to, Room, radius));
            else if (World == null)
                first = Math.Min(first, ProjectileCollision.Bounds(from, to, radius, radius, Width - radius, Height - radius));
            return first;
        }
    }
}
