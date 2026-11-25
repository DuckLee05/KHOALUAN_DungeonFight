// ============================================================================
// CHỨC NĂNG: VA CHẠM VÀ VÙNG TRÚNG
// ============================================================================

namespace PaperFight.Realtime
{
    public struct DamageArea
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public V2 Origin, Direction;

        public SkillShape Shape;

        public float Reach, Arc, Remaining, HalfWidth, InnerRadius;

        public bool Enemy, CutsProjectiles;

        public int CastId;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chuẩn bị một vùng dùng để xét đòn đánh có chạm mục tiêu không.
        // Luồng xử lý: Game lưu điểm bắt đầu origin, hướng direction, hình dạng shape, tầm reach, góc arc và thông tin enemy cho biết vùng thuộc phía quái hay không. Vùng này ban đầu tồn tại 0,18 giây; thông tin chém đạn và mã lượt đánh được đưa về trạng thái ban đầu.
        public DamageArea(V2 origin, V2 direction, SkillShape shape, float reach, float arc, bool enemy = false)
        {
            Origin = origin;
            Direction = direction;
            Shape = shape;
            Reach = reach;
            Arc = arc;
            Enemy = enemy;
            CutsProjectiles = false;
            Remaining = .18f;
            HalfWidth = InnerRadius = 0;
            CastId = 0;
        }

        // Tổng quan: Kiểm tra vùng đánh có chạm mục tiêu tại centre với bán kính radius không.
        // Luồng xử lý: Nếu đòn có bề rộng hoặc vành trong riêng, dùng kích thước đó; nếu không, xét theo hình và tầm mặc định.
        // Gọi InShape trong ArenaBattle.Hits.cs.
        // Gọi Dot, Distance trong ArenaTypes.cs.
        public bool Contains(V2 centre, float radius)
        {
            if (Shape == SkillShape.Thrust && HalfWidth > 0)
            {
                var delta = centre - Origin;
                float forward = V2.Dot(delta, Direction);
                return forward >= -radius && forward <= Reach + radius && System.Math.Abs(delta.X * Direction.Y - delta.Y * Direction.X) <= HalfWidth + radius;
            }

            if (Shape == SkillShape.Ring && InnerRadius > 0)
            {
                float distance = V2.Distance(Origin, centre);
                return distance <= Reach + radius && distance + radius >= InnerRadius;
            }

            return ArenaBattle.InShape(Origin, Direction, Shape, Reach, Arc, centre, radius);
        }
    }
}
