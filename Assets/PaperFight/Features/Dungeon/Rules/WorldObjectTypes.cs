// ============================================================================
// CHỨC NĂNG: PHÒNG, HÀNH LANG VÀ TẦNG
// ============================================================================

using System;

namespace PaperFight.Realtime
{
    public sealed class ArenaObstacle
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public readonly RoomObjectKind Kind;

        public readonly V2 Position;

        public readonly float HalfWidth, HalfHeight;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chuẩn bị thông tin của một vật cản hình chữ nhật.
        // Luồng xử lý: Game lưu loại kind, vị trí position cùng nửa chiều rộng halfWidth và nửa chiều cao halfHeight để xét va chạm.
        public ArenaObstacle(RoomObjectKind kind, V2 position, float halfWidth, float halfHeight)
        {
            Kind = kind;
            Position = position;
            HalfWidth = halfWidth;
            HalfHeight = halfHeight;
        }

        // Tổng quan: Kiểm tra đường nối hai điểm có đi xuyên qua bên trong vật cản không.
        // Luồng xử lý: Game xét đoạn từ a đến b theo cả chiều ngang và chiều dọc, với một khoảng rất nhỏ ở mép. Nếu đoạn đi vào bên trong vật cản trên cả hai chiều cùng lúc, game báo đường bị cắt.
        public bool IntersectsSegment(V2 a, V2 b)
        {
            float enter = 0, leave = 1;
            var d = b - a;
            const float epsilon = .00001f;
            // Tổng quan: Kiểm tra đoạn đường có đi vào khoảng của vật cản trên một chiều không.
            // Luồng xử lý: Nếu gần như không di chuyển theo chiều đó, game kiểm tra điểm đầu có nằm bên trong khoảng không. Nếu có di chuyển, game tìm khoảng đi vào và đi ra, rồi so với khoảng đang xét ở chiều còn lại; khoảng giao phải đủ lớn mới được tính.
            bool Slab(float start, float delta, float low, float high)
            {
                if (Math.Abs(delta) < epsilon)
                    return start > low && start < high;
                float t0 = (low - start) / delta, t1 = (high - start) / delta;
                if (t0 > t1)
                {
                    float swap = t0;
                    t0 = t1;
                    t1 = swap;
                }

                enter = Math.Max(enter, t0);
                leave = Math.Min(leave, t1);
                return leave - enter > epsilon;
            }

            return Slab(a.X, d.X, Position.X - HalfWidth + epsilon, Position.X + HalfWidth - epsilon) && Slab(a.Y, d.Y, Position.Y - HalfHeight + epsilon, Position.Y + HalfHeight - epsilon);
        }

        // Tổng quan: Kiểm tra một vùng tròn có lấn vào vật cản không.
        // Luồng xử lý: Game tìm điểm trên vật cản gần p nhất rồi so khoảng cách với radius; nếu khoảng cách nhỏ hơn bán kính thì vùng tròn lấn vào vật cản.
        // Gọi Distance, V2 trong ArenaTypes.cs.
        public bool Blocks(V2 p, float radius)
        {
            float x = Math.Max(Position.X - HalfWidth, Math.Min(p.X, Position.X + HalfWidth));
            float y = Math.Max(Position.Y - HalfHeight, Math.Min(p.Y, Position.Y + HalfHeight));
            return V2.Distance(p, new V2(x, y)) < radius;
        }
    }
}
