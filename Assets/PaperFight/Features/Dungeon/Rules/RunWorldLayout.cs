// ============================================================================
// CHỨC NĂNG: PHÒNG, HÀNH LANG VÀ TẦNG
// ============================================================================

using System;

namespace PaperFight.Realtime
{
    public static class RunWorldLayout
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const float RoomSpacingX = RoomGeometry.WallCellSize * 36, RoomSpacingY = RoomGeometry.WallCellSize * 24;

        // Gọi V2 trong ArenaTypes.cs.
        public static readonly V2 LocalCenter = new V2(ArenaBattle.Width * .5f, ArenaBattle.Height * .5f);


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Xác định tâm của một phòng trên tầng.
        // Luồng xử lý: Game dựa vào vị trí node.x, node.y trên bản đồ và khoảng cách quy định giữa các phòng để tính tâm phòng.
        // Gọi V2 trong ArenaTypes.cs.
        public static V2 Center(RoomNode node) => new V2(node.x * .5f * RoomSpacingX, node.y * .5f * RoomSpacingY);

        // Tổng quan: Xác định khoảng dịch để đặt phòng vào vị trí trên tầng.
        // Luồng xử lý: Game so tâm trên tầng của node với LocalCenter để biết cần dịch phòng bao xa.
        public static V2 RoomOffset(RoomNode node) => Center(node) - LocalCenter;

        // Tổng quan: Xác định khoảng dịch để đặt hành lang giữa hai phòng.
        // Luồng xử lý: Nếu a và b nằm cùng hàng, game tìm điểm giữa khoảng trống giữa mép trái và phải của hai phòng; nếu không, game làm tương tự theo chiều trên dưới. Sau đó game so điểm đó với tâm corridor để biết cần dịch bao xa.
        // Gọi V2 trong ArenaTypes.cs.
        public static V2 CorridorOffset(RoomNode a, RoomNode b, RoomGeometry roomA, RoomGeometry roomB, RoomGeometry corridor)
        {
            if (a.y == b.y)
            {
                var left = a.x < b.x ? a : b;
                var right = a.x < b.x ? b : a;
                var leftRoom = a.x < b.x ? roomA : roomB;
                var rightRoom = a.x < b.x ? roomB : roomA;
                float x = (Center(left).X + (leftRoom.Right - leftRoom.Left) * .5f + Center(right).X - (rightRoom.Right - rightRoom.Left) * .5f) * .5f;
                return new V2(x, Center(a).Y) - corridor.Center;
            }
            else
            {
                var top = a.y < b.y ? a : b;
                var bottom = a.y < b.y ? b : a;
                var topRoom = a.y < b.y ? roomA : roomB;
                var bottomRoom = a.y < b.y ? roomB : roomA;
                float y = (Center(top).Y + (topRoom.Bottom - topRoom.Top) * .5f + Center(bottom).Y - (bottomRoom.Bottom - bottomRoom.Top) * .5f) * .5f;
                return new V2(Center(a).X, y) - corridor.Center;
            }
        }

        // Tổng quan: Tạo hành lang nối hai phòng kề nhau.
        // Luồng xử lý: Game kiểm tra hai phòng và thông tin kích thước đều có, hai phòng kề nhau theo một chiều và khoảng trống giữa chúng đủ điều kiện; nếu không thì báo lỗi. Nếu hợp lệ, game tạo hành lang vừa khoảng trống, với cửa ở hai đầu theo chiều ngang hoặc dọc.
        // Gọi RoomGeometry trong RoomGeometry.cs.
        public static RoomGeometry Corridor(RoomNode a, RoomNode b, RoomGeometry roomA, RoomGeometry roomB)
        {
            if (a == null || b == null || roomA == null || roomB == null)
                throw new ArgumentNullException();
            bool horizontal = a.y == b.y && Math.Abs(a.x - b.x) == 2;
            bool vertical = a.x == b.x && Math.Abs(a.y - b.y) == 2;
            if (!horizontal && !vertical)
                throw new ArgumentException("Connected rooms must be adjacent on one world axis.");
            float distance = horizontal ? RoomSpacingX : RoomSpacingY;
            float extentA = horizontal ? roomA.Right - roomA.Left : roomA.Bottom - roomA.Top;
            float extentB = horizontal ? roomB.Right - roomB.Left : roomB.Bottom - roomB.Top;
            float gap = distance - (extentA + extentB) * .5f;
            if (gap <= 1 || gap >= 30)
                throw new ArgumentException("Room dimensions leave no traversable corridor.");
            const float half = RoomGeometry.DoorHalfWidth;
            return horizontal ? new RoomGeometry(-1, (ArenaBattle.Width - gap) * .5f, LocalCenter.Y - half, (ArenaBattle.Width + gap) * .5f, LocalCenter.Y + half, DoorSide.West, DoorSide.East) : new RoomGeometry(-1, LocalCenter.X - half, (ArenaBattle.Height - gap) * .5f, LocalCenter.X + half, (ArenaBattle.Height + gap) * .5f, DoorSide.North, DoorSide.South);
        }
    }
}
