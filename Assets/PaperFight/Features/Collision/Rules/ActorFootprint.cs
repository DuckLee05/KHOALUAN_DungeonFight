// ============================================================================
// CHỨC NĂNG: VA CHẠM VÀ VÙNG TRÚNG
// ============================================================================

using System;

namespace PaperFight.Realtime
{
    public readonly struct ActorFootprint
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const float Aspect = .28f, PlayerHalfWidth = RoomGeometry.WallCellSize * .45f, PlayerOffsetY = -9f / 96;

        public readonly V2 Center;

        public readonly float HalfWidth, HalfHeight;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Tạo vùng chân để game xét chỗ đứng và va chạm.
        // Luồng xử lý: Game lưu center làm tâm, cùng halfWidth và halfHeight làm nửa chiều rộng và nửa chiều cao của vùng chân.
        public ActorFootprint(V2 center, float halfWidth, float halfHeight)
        {
            Center = center;
            HalfWidth = halfWidth;
            HalfHeight = halfHeight;
        }

        // Tổng quan: Xác định vùng chân của người chơi tại vị trí cần xét.
        // Luồng xử lý: Game lấy feet, dịch tâm theo PlayerOffsetY rồi tạo vùng chân với chiều rộng và chiều cao đã quy định cho người chơi.
        // Gọi V2 trong ArenaTypes.cs.
        public static ActorFootprint Player(V2 feet) => new ActorFootprint(feet + new V2(0, PlayerOffsetY), PlayerHalfWidth, PlayerHalfWidth * Aspect);

        // Tổng quan: Xác định vùng chân của quái tại vị trí cần xét.
        // Luồng xử lý: Game lấy feet, dịch tâm theo radius rồi dùng radius để xác định kích thước vùng chân.
        // Gọi V2 trong ArenaTypes.cs.
        public static ActorFootprint Enemy(V2 feet, float radius) => new ActorFootprint(feet + new V2(0, radius * .16f), radius, radius * Aspect);

        // Tổng quan: Dời vùng chân sang vị trí khác mà giữ nguyên kích thước.
        // Luồng xử lý: Game dịch tâm Center theo delta và giữ nguyên HalfWidth cùng HalfHeight.
        public ActorFootprint Shift(V2 delta) => new ActorFootprint(Center + delta, HalfWidth, HalfHeight);

        // Tổng quan: Kiểm tra vùng chân có lấn vào vật cản không.
        // Luồng xử lý: Game loại nhanh trường hợp hai vùng ở quá xa nhau. Nếu ở gần, game xét tiếp hình dạng vùng chân với cạnh của solid để biết chúng có thực sự chồng lên nhau không; chỉ chạm sát mép thì chưa tính là lấn vào.
        public bool Overlaps(ArenaObstacle solid)
        {
            if (Math.Abs(Center.X - solid.Position.X) >= HalfWidth + solid.HalfWidth || Math.Abs(Center.Y - solid.Position.Y) >= HalfHeight + solid.HalfHeight)
                return false;
            float x = Math.Max(0, Math.Abs(Center.X - solid.Position.X) - solid.HalfWidth) / HalfWidth;
            float y = Math.Max(0, Math.Abs(Center.Y - solid.Position.Y) - solid.HalfHeight) / HalfHeight;
            return x * x + y * y < 1;
        }

        // Tổng quan: Kiểm tra hai vùng chân có lấn vào nhau không.
        // Luồng xử lý: Game so khoảng cách giữa hai tâm theo chiều ngang và dọc với kích thước của cả hai vùng. Nếu chúng chồng lên nhau thì báo có vướng; chỉ chạm sát mép thì chưa tính là lấn vào.
        public bool Overlaps(ActorFootprint other)
        {
            float x = (Center.X - other.Center.X) / (HalfWidth + other.HalfWidth);
            float y = (Center.Y - other.Center.Y) / (HalfHeight + other.HalfHeight);
            return x * x + y * y < 1;
        }

        // Tổng quan: Kiểm tra toàn bộ vùng chân có nằm trong giới hạn cho trước không.
        // Luồng xử lý: Game so bốn mép của vùng chân với left, top, right và bottom; nếu không mép nào vượt ra ngoài thì chỗ đó nằm trong giới hạn.
        public bool Inside(float left, float top, float right, float bottom) => Center.X - HalfWidth >= left && Center.X + HalfWidth <= right && Center.Y - HalfHeight >= top && Center.Y + HalfHeight <= bottom;
    }
}
