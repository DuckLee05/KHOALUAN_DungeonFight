// ============================================================================
// CHỨC NĂNG: PHÒNG, HÀNH LANG VÀ TẦNG
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace PaperFight.Realtime
{
    public static class RoomTerrain
    {

        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Tạo vùng cản của một khối tường tại vị trí được cung cấp.
        // Luồng xử lý: Game điều chỉnh position theo độ lệch sàn rồi xác định vùng cản dựa trên tâm hình tường.
        // Gọi V2 trong ArenaTypes.cs.
        public static ArenaObstacle Block(V2 position) => WallFromVisualCenter(position - new V2(0, RoomGrid.FloorOffset));

        // Tổng quan: Tạo vùng cản theo tâm hình ảnh của tường.
        // Luồng xử lý: Game dùng centre cùng kích thước ô tường và độ lệch sàn để đặt tâm, chiều rộng và chiều cao của vùng cản.
        // Gọi ArenaObstacle trong WorldObjectTypes.cs.
        // Gọi V2 trong ArenaTypes.cs.
        public static ArenaObstacle WallFromVisualCenter(V2 centre)
        {
            float halfHeight = (RoomGeometry.WallCellSize * .5f + RoomGrid.FloorOffset) * .5f;
            return new ArenaObstacle(RoomObjectKind.Wall, centre + new V2(0, halfHeight), RoomGeometry.WallCellSize * .5f, halfHeight);
        }

        // Tổng quan: Chuẩn bị bản sao nội dung phòng và vị trí boss phù hợp với địa hình.
        // Luồng xử lý: Game sao chép thông tin phòng cùng các vật hợp lệ, đưa vật không phải quái về dạng tường. Nếu random được chọn và đây là phòng chiến đấu, game thêm địa hình theo seed. Sau đó game kiểm tra tường và tìm chỗ an toàn cho từng boss, rồi cập nhật vị trí boss trong bản sao.
        // Gọi RoomObjectData, IsCombat, Geometry, WorldPosition trong RoomContent.cs.
        // Gọi IsBoss, Kind trong EnemyRoster.cs.
        // Gọi Foe trong Foe.cs.
        // Gọi Find trong RoomSpawnSafety.cs.
        // Gọi ArenaRng trong ArenaTypes.cs.
        public static RoomTemplateData Prepare(RoomTemplateData source, uint seed, bool random = true)
        {
            var copy = new RoomTemplateData
            {
                id = source.id,
                displayName = source.displayName,
                type = source.type,
                encounterTier = source.encounterTier,
                width = source.width * (source.type == RoomType.Chest ? .65f : 1),
                height = source.height * (source.type == RoomType.Chest ? .65f : 1),
                allowedDoors = source.allowedDoors,
                objects = source.objects.Where(o => o != null).Select(o => new RoomObjectData(o.IsEnemy ? o.kind : RoomObjectKind.Wall, o.x, o.y, o.phase, o.IsEnemy ? o.size : 1)).ToList()
            };
            // Phòng thường tầng một giữ tối đa hai khối; tầng hai bớt một phần tường so với tầng ba.
            if (copy.type == RoomType.Battle && copy.encounterTier == 0)
            {
                int wallsKept = 0;
                copy.objects.RemoveAll(o => !o.IsEnemy && ++wallsKept > 2);
            }
            if (random && (RoomCombat.IsCombat(copy.type)))
                Populate(copy, new ArenaRng(seed));
            var g = copy.Geometry(0, DoorSide.North, DoorSide.East, DoorSide.South, DoorSide.West);
            var walls = copy.objects.Where(o => o.kind == RoomObjectKind.Wall).Select(o => Block(copy.WorldPosition(o, g))).ToArray();
            foreach (var item in copy.objects.Where(o => o.IsEnemy && EnemyRoster.IsBoss(EnemyRoster.Kind(o.kind))))
            {
                var foe = new Foe(EnemyRoster.Kind(item.kind), copy.WorldPosition(item, g), 1, item.size);
                var safe = RoomSpawnSafety.Find(foe, g, walls, Array.Empty<Foe>(), g.Center);
                float margin = Math.Max(Math.Max(.9f, item.size * .6f), foe.Radius + .1f);
                item.x = (safe.X - g.Left - margin) / (g.Right - g.Left - margin * 2);
                item.y = (safe.Y - g.Top - margin) / (g.Bottom - g.Top - margin * 2);
            }

            return copy;
        }

        // Tổng quan: Sắp xếp và thêm tường vào phòng chiến đấu.
        // Luồng xử lý: Game xác định các ô, loại tường trùng vị trí và bớt tường nếu vượt giới hạn hoặc khiến phòng không đủ chỗ đi. Sau đó game thử đặt những nhóm tường ngẫu nhiên, tránh khu vực gần giữa phòng, quái và cửa; mỗi nhóm phải giữ được đường đi và chỗ phù hợp cho boss. Game dừng khi đạt số tường mong muốn hoặc hết số lần thử.
        // Gọi Geometry, WorldPosition, RoomObjectData trong RoomContent.cs.
        // Gọi Index trong RoomGrid.cs.
        // Gọi IsBoss, Kind trong EnemyRoster.cs.
        // Gọi Foe trong Foe.cs.
        // Gọi Find trong RoomSpawnSafety.cs.
        // Gọi V2, Distance, Next trong ArenaTypes.cs.
        public static void Populate(RoomTemplateData room, ArenaRng rng)
        {
            var g = room.Geometry(0, DoorSide.East);
            float cell = RoomGeometry.WallCellSize;
            int w = RoomGrid.Index(g.Right - g.Left), h = RoomGrid.Index(g.Bottom - g.Top);
            // Tổng quan: Tìm vị trí giữa một ô sàn trong phòng.
            // Luồng xử lý: Game lấy mép phòng g, kích thước cell và vị trí ô x, y để xác định điểm giữa ô.
            V2 Position(int x, int y) => new V2(g.Left + (x + .5f) * cell, g.Top + RoomGrid.FloorOffset + (y + .5f) * cell);
            var occupied = new HashSet<(int, int)>();
            room.objects.RemoveAll(o => false);
            int budget = Math.Max(0, (int)Math.Ceiling(w * h * .05f) - 1);
            if (room.type == RoomType.Battle)
                budget = room.encounterTier == 0 ? Math.Min(budget, 2)
                    : room.encounterTier == 1 ? (int)Math.Ceiling(budget * .8f) : budget;
            // Giữ lối né và khoảng trống quanh boss khi thu gọn sàn đấu.
            if (room.type == RoomType.Boss)
                budget = Math.Min(budget, 4);
            room.objects.RemoveAll(o => !o.IsEnemy && !occupied.Add(CellOf(o)));
            while (occupied.Count > budget)
            {
                var last = room.objects.FindLast(o => !o.IsEnemy);
                occupied.Remove(CellOf(last));
                room.objects.Remove(last);
            }

            while (!Comfortable(room))
            {
                var last = room.objects.FindLast(o => !o.IsEnemy);
                if (last == null)
                    break;
                occupied.Remove(CellOf(last));
                room.objects.Remove(last);
            }

            // Tổng quan: Tìm ô sàn chứa một vật trong phòng.
            // Luồng xử lý: Game đổi vị trí của o sang vị trí trong phòng rồi xác định ô tương ứng theo kích thước cell.
            (int, int) CellOf(RoomObjectData o)
            {
                var p = room.WorldPosition(o, g);
                return ((int)Math.Floor((p.X - g.Left) / cell), (int)Math.Floor((p.Y - g.Top - RoomGrid.FloorOffset) / cell));
            }

            var enemies = room.objects.Where(o => o.IsEnemy).Select(o => room.WorldPosition(o, g)).ToArray();
            var mobilityRoom = room.Geometry(0, DoorSide.North, DoorSide.East, DoorSide.South, DoorSide.West);
            var bosses = room.objects.Where(o => o.IsEnemy && EnemyRoster.IsBoss(EnemyRoster.Kind(o.kind))).Select(o => new Foe(EnemyRoster.Kind(o.kind), room.WorldPosition(o, g), 1, o.size)).ToArray();
            // Tổng quan: Kiểm tra một ô có thể dùng để đặt tường mới không.
            // Luồng xử lý: Game từ chối ô quá gần mép phòng, đã có vật, gần giữa phòng, gần quái hoặc gần khoảng cửa. Những ô còn lại được phép thử đặt tường.
            bool Available(int x, int y)
            {
                if (x < 2 || x >= w - 2 || y < 2 || y >= h - 2 || occupied.Contains((x, y)))
                    return false;
                var p = Position(x, y);
                if (V2.Distance(p, g.Center) < (room.type == RoomType.Boss ? 2.2f : 1.35f) || enemies.Any(e => V2.Distance(p, e) < 1.3f))
                    return false;
                if ((x < 3 || x >= w - 3) && Math.Abs(p.Y - g.Center.Y - RoomGrid.FloorOffset) < RoomGeometry.DoorHalfWidth + cell)
                    return false;
                if ((y < 3 || y >= h - 3) && Math.Abs(p.X - g.Center.X) < RoomGeometry.DoorHalfWidth + cell)
                    return false;
                return true;
            }

            // Tổng quan: Thử đặt một nhóm tường và kiểm tra phòng vẫn đi lại được.
            // Luồng xử lý: Game kiểm tra giới hạn số tường và từng ô dự định dùng, rồi tạm đặt nhóm tường. Nếu phòng không đủ chỗ đi, các vùng không thông nhau hoặc boss không tìm được chỗ phù hợp, game bỏ nhóm vừa đặt; nếu đạt, game ghi nhận các ô đã dùng.
            bool Group(int x, int y, int dx, int dy, int length, RoomObjectKind kind)
            {
                if (occupied.Count + length > budget)
                    return false;
                var cells = new List<(int x, int y)>(length);
                for (int i = 0; i < length; i++)
                {
                    var p = (x + i * dx, y + i * dy);
                    if (!Available(p.Item1, p.Item2))
                        return false;
                    cells.Add(p);
                }

                int start = room.objects.Count;
                foreach (var c in cells)
                {
                    var p = Position(c.x, c.y);
                    room.objects.Add(new RoomObjectData(kind, (p.X - g.Left) / (g.Right - g.Left), (p.Y - g.Top) / (g.Bottom - g.Top)));
                }

                if (kind == RoomObjectKind.Wall && (!Comfortable(room) || !Connected(room)))
                {
                    room.objects.RemoveRange(start, length);
                    return false;
                }

                if (kind == RoomObjectKind.Wall && bosses.Length > 0)
                {
                    var walls = room.objects.Where(o => !o.IsEnemy).Select(o => Block(room.WorldPosition(o, g))).ToArray();
                    try
                    {
                        foreach (var boss in bosses)
                            RoomSpawnSafety.Find(boss, mobilityRoom, walls, Array.Empty<Foe>(), g.Center);
                    }
                    catch (InvalidOperationException)
                    {
                        room.objects.RemoveRange(start, length);
                        return false;
                    }
                }

                foreach (var c in cells)
                {
                    occupied.Add(c);
                }

                return true;
            }

            int wallGoal = Math.Min(budget, (int)(w * h * ((room.type == RoomType.Boss ? .015f : .018f) + rng.Next(3) * .003f)));
            if (room.type == RoomType.Battle && room.encounterTier == 1)
                wallGoal = (int)Math.Ceiling(wallGoal * .8f);
            for (int attempt = 0; attempt < 100 && room.objects.Count(o => !o.IsEnemy) < wallGoal; attempt++)
            {
                int direction = rng.Next(4), dx = direction == 1 ? 0 : 1, dy = direction == 0 ? 0 : direction == 3 ? -1 : 1;
                int length = rng.Next(5) == 0 ? 1 : 2 + rng.Next(4);
                Group(1 + rng.Next(Math.Max(1, w - 2)), 1 + rng.Next(Math.Max(1, h - 2)), dx, dy, length, RoomObjectKind.Wall);
            }
        }

        // Tổng quan: Kiểm tra phòng có đủ khoảng trống rộng và các khoảng đó nối liền nhau không.
        // Luồng xử lý: Game tìm các vùng trống rộng hai ô nhân hai ô. Nếu có ô trống nào không thuộc vùng như vậy hoặc không có vùng nào, phòng không đạt; sau đó game kiểm tra các vùng rộng có nối liền nhau không.
        // Gọi Geometry, WorldPosition trong RoomContent.cs.
        // Gọi Index trong RoomGrid.cs.
        public static bool Comfortable(RoomTemplateData room)
        {
            var g = room.Geometry(0, DoorSide.East);
            float c = RoomGeometry.WallCellSize;
            int w = RoomGrid.Index(g.Right - g.Left), h = RoomGrid.Index(g.Bottom - g.Top);
            var blocked = new HashSet<(int, int)>();
            foreach (var o in room.objects.Where(o => !o.IsEnemy))
            {
                var p = room.WorldPosition(o, g);
                blocked.Add(((int)Math.Floor((p.X - g.Left) / c), (int)Math.Floor((p.Y - g.Top - RoomGrid.FloorOffset) / c)));
            }

            var squares = new HashSet<(int x, int y)>();
            var covered = new HashSet<(int, int)>();
            for (int y = 0; y < h - 1; y++)
                for (int x = 0; x < w - 1; x++)
                    if (!blocked.Contains((x, y)) && !blocked.Contains((x + 1, y)) && !blocked.Contains((x, y + 1)) && !blocked.Contains((x + 1, y + 1)))
                    {
                        squares.Add((x, y));
                        covered.Add((x, y));
                        covered.Add((x + 1, y));
                        covered.Add((x, y + 1));
                        covered.Add((x + 1, y + 1));
                    }

            if (covered.Count != w * h - blocked.Count || squares.Count == 0)
                return false;
            var queue = new Queue<(int x, int y)>();
            var seen = new HashSet<(int, int)>();
            var first = squares.First();
            queue.Enqueue(first);
            seen.Add(first);
            int[] dx =
            {
                1,
                0,
                -1,
                0
            }, dy =
            {
                0,
                1,
                0,
                -1
            };
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    var n = (p.x + dx[i], p.y + dy[i]);
                    if (squares.Contains(n) && seen.Add(n))
                        queue.Enqueue(n);
                }
            }

            return seen.Count == squares.Count;
        }

        // Tổng quan: Kiểm tra các khoảng trống trong phòng có nối liền nhau không.
        // Luồng xử lý: Game đánh dấu các ô có vật cản rồi kiểm tra những ô trống có thể nối với nhau. Sau đó game xét thêm vùng chân người chơi tại từng ô và kiểm tra các ô đứng được cũng nối liền; nếu không có chỗ đứng hoặc có vùng bị tách, phòng không đạt.
        // Gọi Overlaps, Player trong ActorFootprint.cs.
        // Gọi Geometry, WorldPosition trong RoomContent.cs.
        // Gọi Index trong RoomGrid.cs.
        // Gọi V2 trong ArenaTypes.cs.
        public static bool Connected(RoomTemplateData room)
        {
            var g = room.Geometry(0, DoorSide.East);
            float cell = RoomGeometry.WallCellSize;
            int w = RoomGrid.Index(g.Right - g.Left), h = RoomGrid.Index(g.Bottom - g.Top);
            var blocked = new HashSet<(int, int)>();
            foreach (var o in room.objects.Where(o => o != null && !o.IsEnemy))
            {
                var p = room.WorldPosition(o, g);
                blocked.Add(((int)Math.Floor((p.X - g.Left) / cell), (int)Math.Floor((p.Y - g.Top - RoomGrid.FloorOffset) / cell)));
            }

            var seen = new HashSet<(int, int)>();
            var queue = new Queue<(int x, int y)>();
            for (int y = 0; y < h && queue.Count == 0; y++)
                for (int x = 0; x < w; x++)
                    if (!blocked.Contains((x, y)))
                    {
                        queue.Enqueue((x, y));
                        seen.Add((x, y));
                        break;
                    }

            int[] dx =
            {
                1,
                0,
                -1,
                0
            }, dy =
            {
                0,
                1,
                0,
                -1
            };
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    var n = (p.x + dx[i], p.y + dy[i]);
                    if (n.Item1 >= 0 && n.Item1 < w && n.Item2 >= 0 && n.Item2 < h && !blocked.Contains(n) && seen.Add(n))
                        queue.Enqueue(n);
                }
            }

            if (seen.Count != w * h - blocked.Count)
                return false;
            var walls = blocked.Select(p => Block(new V2(g.Left + (p.Item1 + .5f) * cell, g.Top + RoomGrid.FloorOffset + (p.Item2 + .5f) * cell))).ToArray();
            var walkable = new HashSet<(int, int)>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var centre = new V2(g.Left + (x + .5f) * cell, g.Top + RoomGrid.FloorOffset + (y + .5f) * cell);
                    if (!walls.Any(wall => ActorFootprint.Player(centre).Overlaps(wall)))
                        walkable.Add((x, y));
                }

            seen.Clear();
            queue.Clear();
            if (walkable.Count == 0)
                return false;
            var first = walkable.First();
            seen.Add(first);
            queue.Enqueue(first);
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    var n = (p.x + dx[i], p.y + dy[i]);
                    if (walkable.Contains(n) && seen.Add(n))
                        queue.Enqueue(n);
                }
            }

            return seen.Count == walkable.Count;
        }
    }
}
