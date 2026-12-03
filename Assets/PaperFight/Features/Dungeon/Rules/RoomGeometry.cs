// ============================================================================
// CHỨC NĂNG: PHÒNG, HÀNH LANG VÀ TẦNG
// ============================================================================

using System;
using System.Collections.Generic;

namespace PaperFight.Realtime
{

    // === DoorSide ===
    public enum DoorSide
    {
        North = 0,
        East = 1,
        South = 2,
        West = 3
    }


    // === RoomGeometry ===
    public sealed class RoomGeometry
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const float WallCellSize = .825f, DoorHalfWidth = WallCellSize * 2;

        public readonly int RoomIndex;

        public readonly float Left, Top, Right, Bottom;

        public readonly DoorSide[] Doors;

        // Tổng quan: Xác định tâm của phòng.
        // Luồng xử lý: Game lấy điểm nằm giữa mép trái và phải, đồng thời giữa mép trên và dưới.
        // Gọi V2 trong ArenaTypes.cs.
        public V2 Center => new V2((Left + Right) * .5f, (Top + Bottom) * .5f);



        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chuẩn bị giới hạn và cửa của một phòng.
        // Luồng xử lý: Game kiểm tra mép phòng hợp lệ, có từ một đến bốn cửa và không có hai cửa cùng phía; nếu sai thì báo lỗi. Nếu hợp lệ, game lưu mã phòng, các mép và các phía cửa.
        public RoomGeometry(int roomIndex, float left, float top, float right, float bottom, params DoorSide[] doors)
        {
            if (right <= left || bottom <= top || doors == null || doors.Length < 1 || doors.Length > 4)
                throw new ArgumentException("A room needs valid bounds and one to four doors.");
            var seen = new HashSet<DoorSide>();
            foreach (var side in doors)
                if (!seen.Add(side))
                    throw new ArgumentException("Duplicate door side.");
            RoomIndex = roomIndex;
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
            Doors = (DoorSide[])doors.Clone();
        }


        // Tổng quan: Kiểm tra phòng có cửa ở một phía không.
        // Luồng xử lý: Game tìm side trong các phía cửa của phòng.
        public bool HasDoor(DoorSide side) => Array.IndexOf(Doors, side) >= 0;

        // Tổng quan: Kiểm tra vùng chân có được đứng trong phòng hoặc đi qua cửa không.
        // Luồng xử lý: Nếu foot nằm hoàn toàn trong giới hạn sàn thì được phép. Nếu vượt ra ngoài, chỉ người chơi khi cửa mở mới được xét tiếp; game không cho đi xuyên góc và chỉ cho qua phía có cửa khi toàn bộ vùng chân vừa khoảng cửa.
        // Gọi Inside trong ActorFootprint.cs.
        public bool AllowsFootprint(ActorFootprint foot, bool doorOpen, bool player)
        {
            float top = Top + RoomGrid.FloorOffset, bottom = Bottom + WallCellSize * .5f;
            if (foot.Inside(Left, top, Right, bottom))
                return true;
            if (!doorOpen || !player)
                return false;
            bool left = foot.Center.X - foot.HalfWidth < Left, right = foot.Center.X + foot.HalfWidth > Right;
            bool north = foot.Center.Y - foot.HalfHeight < top, south = foot.Center.Y + foot.HalfHeight > bottom;
            if ((left || right) && (north || south))
                return false;
            if (left || right)
                return HasDoor(left ? DoorSide.West : DoorSide.East) && foot.Center.Y - foot.HalfHeight >= Center.Y + RoomGrid.FloorOffset - DoorHalfWidth && foot.Center.Y + foot.HalfHeight <= Center.Y + WallCellSize * .5f + DoorHalfWidth;
            return HasDoor(north ? DoorSide.North : DoorSide.South) && Math.Abs(foot.Center.X - Center.X) <= DoorHalfWidth - foot.HalfWidth;
        }



        // Tổng quan: Xác định người chơi đã ra khỏi phòng qua cửa nào.
        // Luồng xử lý: Game kiểm tra p đã vượt mép phòng ở phía có cửa và còn nằm trong khoảng cửa đủ cho người chơi chưa. Nếu có thì cho biết phía cửa; nếu chưa thì không có phía ra.
        public DoorSide? PlayerExitAt(V2 p)
        {
            bool horizontal = p.Y >= Center.Y + RoomGrid.FloorOffset - DoorHalfWidth + ArenaBattle.PlayerTopWallClearance - .00001f && p.Y <= Center.Y + WallCellSize * .5f + DoorHalfWidth - ArenaBattle.PlayerBottomWallClearance + .00001f;
            bool vertical = Math.Abs(p.X - Center.X) <= DoorHalfWidth - ArenaBattle.PlayerWallClearance + .00001f;
            if (p.X < Left && HasDoor(DoorSide.West) && horizontal)
                return DoorSide.West;
            if (p.X > Right && HasDoor(DoorSide.East) && horizontal)
                return DoorSide.East;
            if (p.Y < Top + RoomGrid.FloorOffset && HasDoor(DoorSide.North) && vertical)
                return DoorSide.North;
            if (p.Y > Bottom + WallCellSize * .5f && HasDoor(DoorSide.South) && vertical)
                return DoorSide.South;
            return null;
        }
    }
}
