// ============================================================================
// CHỨC NĂNG: PHÒNG, HÀNH LANG VÀ TẦNG
// ============================================================================

using System;
using System.Collections.Generic;

namespace PaperFight.Realtime
{
    public sealed class RunWorldGeometry
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public sealed class Region
        {

            // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
            public readonly RoomGeometry Geometry;

            public readonly V2 Origin;


            // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
            // Tổng quan: Lưu hình dạng và vị trí của một khu vực trên tầng.
            // Luồng xử lý: Game ghi geometry cùng khoảng dịch origin để xác định khu vực đó nằm ở đâu.
            public Region(RoomGeometry geometry, V2 origin)
            {
                Geometry = geometry;
                Origin = origin;
            }
        }

        public float Time;

        readonly RunMap map;

        readonly Dictionary<int, Region> rooms = new Dictionary<int, Region>();

        readonly Dictionary<int, ArenaObstacle> chests = new Dictionary<int, ArenaObstacle>();

        readonly Dictionary<(int, int), Region> corridors = new Dictionary<(int, int), Region>();

        readonly List<Region> floors = new List<Region>();

        readonly List<ArenaObstacle> obstacles = new List<ArenaObstacle>();

        readonly Dictionary<(int, int), ArenaObstacle> boundaryCells = new Dictionary<(int, int), ArenaObstacle>();

        readonly float[] xCuts;

        const float Epsilon = .00001f;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chuẩn bị hình dạng phòng, hành lang và vật cản của cả tầng.
        // Luồng xử lý: Game kiểm tra map và cách lấy mẫu phòng, rồi tạo từng phòng theo cửa và vị trí của nó, ghi vật cản cùng vị trí trạm. Game tạo hành lang giữa các phòng được nối, dựng biên tường có chừa cửa và ghi các mép phòng, hành lang để dùng khi kiểm tra chỗ đứng.
        // Gọi Doors, Geometry, WorldPosition, Neighbour trong RoomContent.cs.
        // Gọi Solid trong RoomGrid.cs.
        // Gọi Block trong RoomTerrain.cs.
        // Gọi RoomOffset, Corridor, CorridorOffset trong RunWorldLayout.cs.
        public RunWorldGeometry(RunMap map, Func<RoomNode, RoomTemplateData> templateFor)
        {
            if (map == null || templateFor == null)
                throw new ArgumentNullException();
            this.map = map;
            foreach (var node in map.nodes)
            {
                var template = templateFor(node);
                var doors = node.Doors();
                if (doors.Length == 0)
                    doors = new[]
                    {
                        DoorSide.East
                    };
                var region = new Region(template.Geometry(node.id, doors), RunWorldLayout.RoomOffset(node));
                rooms.Add(node.id, region);
                floors.Add(region);
                chests.Add(node.id, RoomStations.Solid(node, region.Geometry));
                foreach (var item in template.objects)
                {
                    if (item == null || item.IsEnemy)
                        continue;
                    var p = region.Origin + template.WorldPosition(item, region.Geometry);
                    if (item.kind == RoomObjectKind.Wall)
                        obstacles.Add(RoomTerrain.Block(p));
                    else
                        ;
                }
            }

            foreach (var node in map.nodes)
                foreach (var side in node.Doors())
                {
                    var other = map.Neighbour(node, side);
                    if (other == null || other.id < node.id)
                        continue;
                    var a = rooms[node.id];
                    var b = rooms[other.id];
                    var geometry = RunWorldLayout.Corridor(node, other, a.Geometry, b.Geometry);
                    var region = new Region(geometry, RunWorldLayout.CorridorOffset(node, other, a.Geometry, b.Geometry, geometry));
                    corridors.Add(Key(node.id, other.id), region);
                    floors.Add(region);
                }

            foreach (var region in rooms.Values)
                foreach (DoorSide side in Enum.GetValues(typeof(DoorSide)))
                    AddBoundary(region, side, true);
            foreach (var region in corridors.Values)
            {
                bool horizontal = region.Geometry.Right - region.Geometry.Left > region.Geometry.Bottom - region.Geometry.Top;
                AddBoundary(region, horizontal ? DoorSide.North : DoorSide.West, false);
                AddBoundary(region, horizontal ? DoorSide.South : DoorSide.East, false);
            }

            var cuts = new SortedSet<float>();
            foreach (var region in floors)
            {
                cuts.Add(region.Origin.X + region.Geometry.Left);
                cuts.Add(region.Origin.X + region.Geometry.Right);
            }

            xCuts = new float[cuts.Count];
            cuts.CopyTo(xCuts);
        }

        // Tổng quan: Tạo cách nhận diện chung cho hành lang giữa hai phòng.
        // Luồng xử lý: Game sắp mã a và b từ nhỏ đến lớn để tìm cùng một hành lang dù đưa hai phòng theo thứ tự nào.
        static (int, int) Key(int a, int b) => a < b ? (a, b) : (b, a);

        // Tổng quan: Lấy khu vực của một phòng trên tầng.
        // Luồng xử lý: Game tìm phòng theo id trong các phòng đã chuẩn bị.
        public Region Room(int id) => rooms[id];

        // Tổng quan: Lấy khu vực hành lang nối hai phòng.
        // Luồng xử lý: Game dùng mã a và b để tìm hành lang giữa hai phòng, bất kể thứ tự đưa vào.
        public Region Corridor(int a, int b) => corridors[Key(a, b)];

        // Tổng quan: Tạo các đoạn biên tường cho một phía của phòng hoặc hành lang.
        // Luồng xử lý: Game đi dọc phía side của region và đặt các đoạn tường theo kích thước ô. Với phòng có cửa ở phía đó, game chừa khoảng cửa; các đoạn trùng đã có được giữ theo cách xét hiện tại.
        // Gọi HasDoor trong RoomGeometry.cs.
        // Gọi WallFromVisualCenter trong RoomTerrain.cs.
        // Gọi V2 trong ArenaTypes.cs.
        void AddBoundary(Region region, DoorSide side, bool room)
        {
            var g = region.Geometry;
            float cell = RoomGeometry.WallCellSize;
            bool horizontal = side == DoorSide.North || side == DoorSide.South;
            float start = (horizontal ? g.Left : g.Top) - (room ? cell : 0);
            float length = (horizontal ? g.Right - g.Left : g.Bottom - g.Top) + (room ? cell * 2 : 0);
            for (int i = 0; i < (int)Math.Round(length / cell); i++)
            {
                float along = start + (i + .5f) * cell;
                var centre = region.Origin + (horizontal ? new V2(along, side == DoorSide.North ? g.Top - cell * .5f : g.Bottom + cell * .5f) : new V2(side == DoorSide.West ? g.Left - cell * .5f : g.Right + cell * .5f, along));
                var key = ((int)Math.Round(centre.X / cell * 1024), (int)Math.Round(centre.Y / cell * 1024));
                bool gap = room && g.HasDoor(side) && Math.Abs(along - (horizontal ? g.Center.X : g.Center.Y)) < RoomGeometry.DoorHalfWidth - .001f;
                if (gap)
                    boundaryCells[key] = null;
                else if (!boundaryCells.ContainsKey(key))
                    boundaryCells[key] = RoomTerrain.WallFromVisualCenter(centre);
            }
        }

        // Tổng quan: Kiểm tra đường đánh trên tầng có bị tường chắn không.
        // Luồng xử lý: Game xét các vật cản trong phòng và những đoạn tường biên gần đường từ a đến b. Nếu có tường cắt đường thì báo bị chắn; nếu không thì báo thông thoáng.
        // Gọi IntersectsSegment trong WorldObjectTypes.cs.
        public bool ClearDamageLine(V2 a, V2 b)
        {
            foreach (var wall in obstacles)
                if (wall.IntersectsSegment(a, b))
                    return false;
            float cell = RoomGeometry.WallCellSize;
            int minX = (int)Math.Floor(Math.Min(a.X, b.X) / cell) - 1, maxX = (int)Math.Floor(Math.Max(a.X, b.X) / cell) + 1;
            int minY = (int)Math.Floor(Math.Min(a.Y, b.Y) / cell) - 2, maxY = (int)Math.Floor(Math.Max(a.Y, b.Y) / cell) + 1;
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    var key = ((int)Math.Round((x + .5f) * 1024), (int)Math.Round((y + .5f) * 1024));
                    if (boundaryCells.TryGetValue(key, out var wall) && wall != null && wall.IntersectsSegment(a, b))
                        return false;
                }

            var delta = b - a;
            float length = delta.LengthSquared;

            return true;
        }

        // Tổng quan: Tìm va chạm đầu tiên của đường đạn với vật cản trên tầng.
        // Luồng xử lý: Game xét đường từ a đến b với radius, kiểm tra vật cản trong phòng và các đoạn tường biên gần đường đi, rồi giữ vị trí chạm đầu tiên; nếu không chạm thì giữ kết quả không có va chạm.
        // Gọi Box trong ProjectileCollision.cs.
        public float ProjectileContact(V2 a, V2 b, float radius)
        {
            float first = float.PositiveInfinity;
            foreach (var obstacle in obstacles)
                first = Math.Min(first, ProjectileCollision.Box(a, b, obstacle, radius));
            float cell = RoomGeometry.WallCellSize;
            int minX = (int)Math.Floor((Math.Min(a.X, b.X) - radius) / cell) - 1, maxX = (int)Math.Floor((Math.Max(a.X, b.X) + radius) / cell) + 1;
            int minY = (int)Math.Floor((Math.Min(a.Y, b.Y) - radius) / cell) - 2, maxY = (int)Math.Floor((Math.Max(a.Y, b.Y) + radius) / cell) + 1;
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    var key = ((int)Math.Round((x + .5f) * 1024), (int)Math.Round((y + .5f) * 1024));
                    if (boundaryCells.TryGetValue(key, out var wall) && wall != null)
                        first = Math.Min(first, ProjectileCollision.Box(a, b, wall, radius));
                }

            return first;
        }

        // Tổng quan: Kiểm tra người chơi có thể đứng tại một vị trí trên tầng không.
        // Luồng xử lý: Game tạo vùng chân tại position, kiểm tra các phần của vùng chân đều được sàn phòng hoặc hành lang phủ. Sau đó game xét vật cản, tường biên, rương, trạm và hàng chưa bán; nếu vướng thì không cho đứng. radius hiện không làm thay đổi vùng chân được dùng ở đây.
        // Gọi Player, Overlaps trong ActorFootprint.cs.
        public bool AllowsPlayer(V2 position, float radius)
        {
            var foot = ActorFootprint.Player(position);
            float left = foot.Center.X - foot.HalfWidth, right = foot.Center.X + foot.HalfWidth, start = left;
            foreach (float cut in xCuts)
            {
                if (cut <= left + Epsilon)
                    continue;
                if (cut >= right - Epsilon)
                    break;
                if (!CoversEllipseSlab(foot, start, cut))
                    return false;
                start = cut;
            }

            if (!CoversEllipseSlab(foot, start, right))
                return false;
            foreach (var obstacle in obstacles)
                if (foot.Overlaps(obstacle))
                    return false;
            float cell = RoomGeometry.WallCellSize;
            int minX = (int)Math.Floor((foot.Center.X - foot.HalfWidth) / cell), maxX = (int)Math.Floor((foot.Center.X + foot.HalfWidth) / cell);
            int minY = (int)Math.Floor((foot.Center.Y - foot.HalfHeight) / cell) - 2, maxY = (int)Math.Floor((foot.Center.Y + foot.HalfHeight) / cell);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    var key = ((int)Math.Round((x + .5f) * 1024), (int)Math.Round((y + .5f) * 1024));
                    if (boundaryCells.TryGetValue(key, out var wall) && wall != null && foot.Overlaps(wall))
                        return false;
                }

            if (ChestBlocks(foot))
                return false;
            return true;
        }

        // Tổng quan: Kiểm tra một phần vùng chân có được sàn phủ đủ không.
        // Luồng xử lý: Game xét chiều cao của vùng chân trong khoảng từ left đến right rồi kiểm tra phần đó có được sàn phủ từ trên xuống dưới không.
        bool CoversEllipseSlab(ActorFootprint foot, float left, float right)
        {
            float closest = Math.Max(left, Math.Min(foot.Center.X, right));
            float dx = (closest - foot.Center.X) / foot.HalfWidth;
            float height = foot.HalfHeight * (float)Math.Sqrt(Math.Max(0, 1 - dx * dx));
            return CoversVertical((left + right) * .5f, foot.Center.Y - height, foot.Center.Y + height);
        }

        // Tổng quan: Kiểm tra vùng chân có vướng rương, trạm hoặc hàng chưa bán không.
        // Luồng xử lý: Game lần lượt xét các phòng có vật cản của trạm, đổi foot về vị trí trong phòng rồi kiểm tra rương hoặc trạm. Với cửa hàng, game kiểm tra thêm từng món còn bày bán.
        // Gọi Shift, Overlaps trong ActorFootprint.cs.
        // Gọi HasSolid, Merchandise trong RoomGrid.cs.
        public bool ChestBlocks(ActorFootprint foot)
        {
            foreach (var node in map.nodes)
            {
                if (!RoomStations.HasSolid(node))
                    continue;
                var region = rooms[node.id];
                var local = foot.Shift(region.Origin * -1);
                if (local.Overlaps(chests[node.id]))
                    return true;
                if (node.type == RoomType.Shop && node.shopOffer != null)
                    for (int i = 0; i < node.shopOffer.Length; i++)
                        if ((node.shopMask & (1 << i)) == 0 && local.Overlaps(RoomStations.Merchandise(region.Geometry, node.shopOffer.Length, i)))
                            return true;
            }

            return false;
        }

        // Tổng quan: Kiểm tra một vùng tròn có vướng rương, trạm hoặc hàng chưa bán không.
        // Luồng xử lý: Game xét từng phòng có vật cản của trạm, dùng position và radius kiểm tra rương hoặc trạm; với cửa hàng, game kiểm tra thêm các món chưa bán.
        // Gọi HasSolid, Merchandise trong RoomGrid.cs.
        // Gọi Blocks trong WorldObjectTypes.cs.
        public bool ChestBlocks(V2 position, float radius)
        {
            foreach (var node in map.nodes)
            {
                if (!RoomStations.HasSolid(node))
                    continue;
                var region = rooms[node.id];
                if (chests[node.id].Blocks(position - region.Origin, radius))
                    return true;
                if (node.type == RoomType.Shop && node.shopOffer != null)
                    for (int i = 0; i < node.shopOffer.Length; i++)
                        if ((node.shopMask & (1 << i)) == 0 && RoomStations.Merchandise(region.Geometry, node.shopOffer.Length, i).Blocks(position - region.Origin, radius))
                            return true;
            }

            return false;
        }

        // Tổng quan: Kiểm tra sàn có phủ liên tục một đoạn theo chiều dọc không.
        // Luồng xử lý: Tại vị trí x, game tìm các phần sàn có thể nối từ top xuống bottom. Nếu phủ đến hết đoạn thì đạt; nếu có khoảng trống không nối tiếp được thì không đạt.
        bool CoversVertical(float x, float top, float bottom)
        {
            float covered = top;
            for (int step = 0; step <= floors.Count; step++)
            {
                float next = covered;
                foreach (var region in floors)
                {
                    var g = region.Geometry;
                    var o = region.Origin;
                    if (x < o.X + g.Left - Epsilon || x > o.X + g.Right + Epsilon || o.Y + g.Top + RoomGrid.FloorOffset > covered + Epsilon)
                        continue;
                    next = Math.Max(next, o.Y + g.Bottom + RoomGrid.FloorOffset);
                }

                if (next >= bottom - Epsilon)
                    return true;
                if (next <= covered + Epsilon)
                    return false;
                covered = next;
            }

            return false;
        }
    }
}
