// ============================================================================
// CHỨC NĂNG: QUÁI VÀ ĐỢT QUÁI
// ============================================================================

using System;
using System.Collections.Generic;

namespace PaperFight.Realtime
{
    public static class RoomSpawnSafety
    {
        static readonly int[] Dx =
        {
            1,
            0,
            -1,
            0
        }, Dy =
        {
            0,
            1,
            0,
            -1
        };
        // Tổng quan: Tìm vị trí phù hợp để quái xuất hiện trong phòng.
        // Luồng xử lý: Với quái thường, nếu vị trí đã chọn không vướng tường, người chơi hay quái khác thì game giữ nguyên. Nếu cần tìm tiếp, game xét các điểm trong phòng và chọn điểm phù hợp gần vị trí ban đầu; với boss, game còn yêu cầu điểm nối được với vùng gần giữa phòng, có đường di chuyển và tránh lối vào. Nếu vị trí ban đầu an toàn và nối được với điểm phù hợp ở gần, game có thể giữ vị trí đó. Nếu không tìm được chỗ, game báo lỗi.
        // Gọi Enemy, Inside, Overlaps, Player trong ActorFootprint.cs.
        // Gọi V2, Distance trong ArenaTypes.cs.
        public static V2 Find(Foe foe, RoomGeometry room, IReadOnlyList<ArenaObstacle> walls, IReadOnlyList<Foe> others, V2 player)
        {
            // Tổng quan: Kiểm tra quái có thể đứng tại một điểm mà không vướng tường hoặc mép phòng không.
            // Luồng xử lý: Game đặt vùng chân của foe tại p, kiểm tra vùng đó nằm trong giới hạn phòng có chừa một chút khoảng trống và không chồng lên vật cản nào trong walls.
            bool StaticFree(V2 p)
            {
                var foot = ActorFootprint.Enemy(p, foe.Radius);
                if (!foot.Inside(room.Left + .02f, room.Top + RoomGrid.FloorOffset + .02f, room.Right - .02f, room.Bottom + RoomGeometry.WallCellSize * .5f - .02f))
                    return false;
                foreach (var wall in walls)
                    if (foot.Overlaps(wall))
                        return false;
                return true;
            }

            // Tổng quan: Kiểm tra vị trí quái không chồng lên người chơi hoặc quái khác.
            // Luồng xử lý: Game xét vùng chân tại p so với người chơi và các quái còn sống khác. Nếu foe là boss, game còn tránh các vị trí gần lối vào của những cửa trong phòng.
            bool Unoccupied(V2 p)
            {
                var foot = ActorFootprint.Enemy(p, foe.Radius);
                if (foot.Overlaps(ActorFootprint.Player(player)))
                    return false;
                if (foe.IsBoss)
                    foreach (var side in room.Doors)
                    {
                        var c = room.Center;
                        const float entryMargin = .85f;
                        var entry = side == DoorSide.West ? new V2(room.Left + entryMargin, c.Y) : side == DoorSide.East ? new V2(room.Right - entryMargin, c.Y) : side == DoorSide.North ? new V2(c.X, room.Top + entryMargin) : new V2(c.X, room.Bottom - entryMargin);
                        if (foot.Overlaps(ActorFootprint.Player(entry)))
                            return false;
                    }

                foreach (var other in others)
                    if (other != foe && other.Hp > 0 && foot.Overlaps(other.Footprint))
                        return false;
                return true;
            }

            // Tổng quan: Kiểm tra đường giữa hai vị trí có đủ chỗ cho quái đi qua không.
            // Luồng xử lý: Game chia đường từ from đến to thành các đoạn nhỏ rồi kiểm tra từng điểm có nằm trong phòng và không vướng vật cản cố định. Nếu có điểm bị cản thì đường không đạt.
            bool PathFree(V2 from, V2 to)
            {
                int steps = Math.Max(1, (int)Math.Ceiling(V2.Distance(from, to) / .1f));
                for (int i = 1; i <= steps; i++)
                    if (!StaticFree(from + (to - from) * (i / (float)steps)))
                        return false;
                return true;
            }

            if (!foe.IsBoss && StaticFree(foe.Position) && Unoccupied(foe.Position))
                return foe.Position;
            float step = RoomGeometry.WallCellSize * .5f;
            int width = (int)Math.Ceiling((room.Right - room.Left) / step), height = (int)Math.Ceiling((room.Bottom - room.Top) / step);
            // Tổng quan: Tìm vị trí giữa một ô dùng khi tìm chỗ xuất hiện.
            // Luồng xử lý: Game dựa vào mép phòng, kích thước bước step và vị trí x, y của ô để lấy điểm ở giữa ô đó.
            V2 Point(int x, int y) => new V2(room.Left + (x + .5f) * step, room.Top + (y + .5f) * step);
            var free = new bool[width, height];
            var reachable = new bool[width, height];
            float nearest = float.MaxValue;
            int startX = -1, startY = -1;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    var p = Point(x, y);
                    free[x, y] = StaticFree(p);
                    float distance = (p - room.Center).LengthSquared;
                    if (free[x, y] && distance < nearest)
                    {
                        nearest = distance;
                        startX = x;
                        startY = y;
                    }
                }

            var queue = new Queue<(int x, int y)>();
            if (startX >= 0)
            {
                reachable[startX, startY] = true;
                queue.Enqueue((startX, startY));
            }

            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    int x = cell.x + Dx[i], y = cell.y + Dy[i];
                    if (x < 0 || y < 0 || x >= width || y >= height || !free[x, y] || reachable[x, y] || !PathFree(Point(cell.x, cell.y), Point(x, y)))
                        continue;
                    reachable[x, y] = true;
                    queue.Enqueue((x, y));
                }
            }

            V2 best = new V2();
            nearest = float.MaxValue;
            bool found = false;
            bool requestedFree = StaticFree(foe.Position) && Unoccupied(foe.Position);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    if (!free[x, y] || foe.IsBoss && !reachable[x, y])
                        continue;
                    var p = Point(x, y);
                    if (!Unoccupied(p))
                        continue;
                    if (foe.IsBoss)
                    {
                        bool mobile = false;
                        for (int i = 0; i < 4; i++)
                        {
                            int nx = x + Dx[i], ny = y + Dy[i];
                            if (nx >= 0 && ny >= 0 && nx < width && ny < height && reachable[nx, ny] && PathFree(p, Point(nx, ny)))
                            {
                                mobile = true;
                                break;
                            }
                        }

                        if (!mobile)
                            continue;
                    }

                    float distance = (p - foe.Position).LengthSquared;
                    if (requestedFree && distance <= step * step * 2.25f && PathFree(p, foe.Position))
                        return foe.Position;
                    if (distance < nearest)
                    {
                        nearest = distance;
                        best = p;
                        found = true;
                    }
                }

            if (!found)
                throw new InvalidOperationException("Room " + room.RoomIndex + " has no safe spawn for " + foe.Name + ". Enlarge the room or remove enclosing walls.");
            return best;
        }
    }
}
