// ============================================================================
// CHỨC NĂNG: VA CHẠM VÀ VÙNG TRÚNG
// ============================================================================

using System;

namespace PaperFight.Realtime
{
    public static class ProjectileCollision
    {

        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Tìm chỗ đường đi của đạn chạm một vùng tròn.
        // Luồng xử lý: Nếu điểm đầu a đã ở trong hoặc ngay trên vùng tròn thì báo chạm ngay. Nếu đường đi quá ngắn hoặc không cắt vùng tròn thì báo không chạm; nếu có cắt trong đoạn từ a đến b, game cho biết chỗ chạm đầu tiên theo tỉ lệ của đoạn đường.
        // Gọi Dot trong ArenaTypes.cs.
        public static float Circle(V2 a, V2 b, V2 centre, float radius)
        {
            var d = b - a;
            var offset = a - centre;
            float c = offset.LengthSquared - radius * radius;
            if (c <= 0)
                return 0;
            float length = d.LengthSquared;
            if (length < .000001f)
                return float.PositiveInfinity;
            float dot = V2.Dot(offset, d), disc = dot * dot - length * c;
            if (disc < 0)
                return float.PositiveInfinity;
            float t = (-dot - (float)Math.Sqrt(disc)) / length;
            return t >= 0 && t <= 1 ? t : float.PositiveInfinity;
        }

        // Tổng quan: Tìm chỗ đường đi của đạn chạm vật cản hình chữ nhật.
        // Luồng xử lý: Game mở rộng phạm vi của wall theo radius rồi xét đoạn từ a đến b theo cả chiều ngang và chiều dọc. Nếu đoạn đường đi vào được phạm vi trên cả hai chiều cùng lúc, game cho biết chỗ bắt đầu chạm; nếu không thì báo không chạm.
        public static float Box(V2 a, V2 b, ArenaObstacle wall, float radius)
        {
            float enter = 0, exit = 1;
            var delta = b - a;
            // Tổng quan: Kiểm tra đường đi có đi vào khoảng giới hạn trên một chiều không.
            // Luồng xử lý: Nếu gần như không di chuyển theo chiều đang xét, game chỉ kiểm tra điểm đầu có nằm trong khoảng đó không. Nếu có di chuyển, game tìm lúc đi vào và đi ra, rồi thu hẹp khoảng thời gian còn có thể va chạm; hai khoảng không còn gặp nhau thì báo không chạm.
            bool Slab(float start, float movement, float lo, float hi)
            {
                if (Math.Abs(movement) < .000001f)
                    return start >= lo && start <= hi;
                float t0 = (lo - start) / movement, t1 = (hi - start) / movement;
                if (t0 > t1)
                {
                    float swap = t0;
                    t0 = t1;
                    t1 = swap;
                }

                enter = Math.Max(enter, t0);
                exit = Math.Min(exit, t1);
                return enter <= exit;
            }

            if (!Slab(a.X, delta.X, wall.Position.X - wall.HalfWidth - radius, wall.Position.X + wall.HalfWidth + radius) || !Slab(a.Y, delta.Y, wall.Position.Y - wall.HalfHeight - radius, wall.Position.Y + wall.HalfHeight + radius))
                return float.PositiveInfinity;
            return enter >= 0 && enter <= 1 ? enter : float.PositiveInfinity;
        }

        // Tổng quan: Tìm chỗ đường đạn chạm ranh giới phòng.
        // Luồng xử lý: Game xác định các mép phòng có tính đến radius và phần sàn, tường; sau đó kiểm tra đoạn từ a đến b với các mép ấy.
        public static float RoomBoundary(V2 a, V2 b, RoomGeometry room, float radius)
        {
            float left = room.Left + radius, right = room.Right - radius, top = room.Top + RoomGrid.FloorOffset + radius, bottom = room.Bottom + RoomGeometry.WallCellSize * .5f - radius;
            return Bounds(a, b, left, top, right, bottom);
        }

        // Tổng quan: Tìm chỗ đường đi rời khỏi vùng giới hạn cho trước.
        // Luồng xử lý: Nếu a đã ở ngoài các giới hạn thì báo chạm ngay. Nếu b vượt ra ngoài, game xét những mép bị vượt và chọn chỗ gặp đầu tiên trên đường; nếu b vẫn ở trong thì báo không chạm.
        public static float Bounds(V2 a, V2 b, float left, float top, float right, float bottom)
        {
            if (a.X < left || a.X > right || a.Y < top || a.Y > bottom)
                return 0;
            var d = b - a;
            float hit = float.PositiveInfinity;
            if (b.X < left)
                hit = Math.Min(hit, (left - a.X) / d.X);
            if (b.X > right)
                hit = Math.Min(hit, (right - a.X) / d.X);
            if (b.Y < top)
                hit = Math.Min(hit, (top - a.Y) / d.Y);
            if (b.Y > bottom)
                hit = Math.Min(hit, (bottom - a.Y) / d.Y);
            return hit;
        }
    }
}
