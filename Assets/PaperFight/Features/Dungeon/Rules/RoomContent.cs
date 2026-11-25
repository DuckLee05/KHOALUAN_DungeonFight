// ============================================================================
// CHỨC NĂNG: PHÒNG, HÀNH LANG VÀ TẦNG
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace PaperFight.Realtime
{

    // === RoomType ===
    public enum RoomType
    {
        Start = 0,
        Battle = 1,
        Chest = 2,
        Shop = 3,
        Upgrade = 4,
        Boss = 7,
        Corridor = 9
    }


    // === RoomCombat ===
    public static class RoomCombat
    {
        // Tổng quan: Cho biết một loại phòng có phải phòng chiến đấu không.
        // Luồng xử lý: Game tính phòng Battle và Boss là phòng chiến đấu; các loại khác không thuộc nhóm này.
        public static bool IsCombat(RoomType type) => type == RoomType.Battle || type == RoomType.Boss;
    }


    // === RoomObjectKind ===
    public enum RoomObjectKind
    {
        Wall = 1,
        Sweeper = 5,
        Runner = 6,
        Archer = 7,
        Mage = 8,
        Boss = 13,
        GloomToad = 14
    }


    // === RoomObjectData ===
    [Serializable]
    public sealed class RoomObjectData
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public RoomObjectKind kind;

        public float x = .5f, y = .5f;

        public int phase = 1;

        public float size = 1;

        // Tổng quan: Cho biết vật trong phòng có được tính là quái không.
        // Luồng xử lý: Game xem giá trị của kind; những loại từ Sweeper trở lên được tính là quái theo cách sắp xếp hiện tại.
        public bool IsEnemy => kind >= RoomObjectKind.Sweeper;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chuẩn bị thông tin ban đầu cho một vật trong phòng.
        // Luồng xử lý: Game giữ các giá trị ban đầu đã quy định cho vị trí, đợt và kích thước; thông tin cụ thể có thể được điền sau.
        public RoomObjectData()
        {
        }

        // Tổng quan: Tạo thông tin bố trí cho một vật trong phòng.
        // Luồng xử lý: Game lưu loại kind, vị trí x và y, đợt phase cùng kích thước size được cung cấp.
        public RoomObjectData(RoomObjectKind kind, float x, float y, int phase = 1, float size = 1)
        {
            this.kind = kind;
            this.x = x;
            this.y = y;
            this.phase = phase;
            this.size = size;
        }
    }


    // === RoomTemplateData ===
    [Serializable]
    public sealed class RoomTemplateData
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public string id = "room";

        public string displayName = "Room";

        public RoomType type = RoomType.Battle;

        public float width = 16, height = 8;

        public int encounterTier;

        public float healthScale = 1, damageScale = 1;

        public int gridColumns, gridRows;

        public int allowedDoors = 15;

        public List<RoomObjectData> objects = new List<RoomObjectData>();


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Kiểm tra mẫu phòng có cho phép cửa ở phía được chọn không.
        // Luồng xử lý: Game xem phía side có được ghi trong allowedDoors hay không.
        public bool Allows(DoorSide side) => (allowedDoors & (1 << (int)side)) != 0;

        // Tổng quan: Tìm vị trí trong phòng cho một vật đã được bố trí.
        // Luồng xử lý: Với quái, game tính vị trí theo item và chừa khoảng cách tới mép phòng dựa trên kích thước. Với vật không phải quái, game đổi vị trí theo phòng rồi đặt sát vào ô phù hợp.
        // Gọi Snap trong RoomGrid.cs.
        // Gọi Kind trong EnemyRoster.cs.
        // Gọi Foe trong Foe.cs.
        // Gọi V2 trong ArenaTypes.cs.
        public V2 WorldPosition(RoomObjectData item, RoomGeometry geometry)
        {
            float margin = Math.Max(.9f, item.size * .6f);
            if (item.IsEnemy)
            {
                EnemyKind enemy = EnemyRoster.Kind(item.kind);
                margin = Math.Max(margin, new Foe(enemy, new V2(), 1, item.size).Radius + .1f);
            }

            var point = new V2(geometry.Left + margin + (geometry.Right - geometry.Left - margin * 2) * item.x, geometry.Top + margin + (geometry.Bottom - geometry.Top - margin * 2) * item.y);
            if (item.IsEnemy)
                return point;
            return RoomGrid.Snap(new V2(geometry.Left + (geometry.Right - geometry.Left) * item.x, geometry.Top + (geometry.Bottom - geometry.Top) * item.y), geometry);
        }

        // Tổng quan: Tạo kích thước, vị trí và các cửa của phòng.
        // Luồng xử lý: Game điều chỉnh kích thước theo loại phòng và giới hạn cho phép, trong đó phòng boss có cách tính riêng. Nếu đã cho số cột và hàng, game dùng kích thước theo ô; nếu không, game đặt phòng theo kích thước đã tính quanh giữa khu vực trận.
        // Gọi RoomGeometry trong RoomGeometry.cs.
        public RoomGeometry Geometry(int index, params DoorSide[] doors)
        {
            float snap = RoomGeometry.WallCellSize * 2;
            float w = (float)Math.Round(Math.Max(type == RoomType.Upgrade ? 8.4f : 11, Math.Min(type == RoomType.Upgrade ? 10.8f : 25, width * 1.35f)) / snap) * snap;
            float h = (float)Math.Round(Math.Max(type == RoomType.Upgrade ? 5.6f : 7, Math.Min(type == RoomType.Upgrade ? 7 : 14, height * 1.45f)) / snap) * snap;
            if (type == RoomType.Boss)
            {
                w = (float)Math.Round(Math.Max(22f, Math.Min(25f, width * 1.35f)) / snap) * snap;
                h = (float)Math.Round(Math.Max(13.2f, Math.Min(15.5f, height * 1.45f)) / snap) * snap;
            }

            if (gridColumns > 0 && gridRows > 0)
            {
                w = gridColumns * RoomGeometry.WallCellSize;
                h = gridRows * RoomGeometry.WallCellSize;
                float left = ArenaBattle.Width * .5f - (float)Math.Ceiling(gridColumns * .5f) * RoomGeometry.WallCellSize;
                float top = ArenaBattle.Height * .5f - (float)Math.Ceiling(gridRows * .5f) * RoomGeometry.WallCellSize;
                return new RoomGeometry(index, left, top, left + w, top + h, doors);
            }

            return new RoomGeometry(index, (ArenaBattle.Width - w) * .5f, (ArenaBattle.Height - h) * .5f, (ArenaBattle.Width + w) * .5f, (ArenaBattle.Height + h) * .5f, doors);
        }

        // Tổng quan: Tạo mẫu phòng dự phòng theo loại phòng.
        // Luồng xử lý: Game đặt tên và loại phòng theo type. Nếu là phòng chiến đấu, game thêm hai đợt quái cùng một bức tường; nếu là phòng boss, game thêm một boss. Các loại khác được để trống trong phần này.
        public static RoomTemplateData Fallback(RoomType type)
        {
            var t = new RoomTemplateData
            {
                id = "default_" + type.ToString().ToLowerInvariant(),
                displayName = type + " Room",
                type = type
            };
            if (type == RoomType.Battle)
            {
                for (int phase = 1; phase <= 2; phase++)
                    for (int i = 0; i < 6; i++)
                        t.objects.Add(new RoomObjectData((RoomObjectKind)(5 + i % 4), .23f + .27f * (i % 3), i < 3 ? .25f : .75f, phase));
                t.objects.Add(new RoomObjectData(RoomObjectKind.Wall, .46f, .32f, 1, .65f));
            }
            else if (type == RoomType.Boss)
                t.objects.Add(new RoomObjectData(RoomObjectKind.Boss, .68f, .5f, 1, 1.5f));
            return t;
        }
    }


    // === RoomNode ===
    [Serializable]
    public sealed class RoomNode
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public int id, x, y, chain;

        public RoomType type;

        public string templateId;

        public int north = -1, east = -1, south = -1, west = -1;

        public bool visited, cleared, rewardClaimed, rewardDecisionPending;


        public string ultimateRewardId;

        public bool ultimateRewardClaimed;

        public int starterCardMask;
        // Bit mới lưu lá úp. Giữ sáu bit cũ để không làm mất trạng thái trong file lưu.
        const int StarterRewardClaimedBit = 1 << 6;
        public bool StarterCardsClaimed => (starterCardMask & StarterRewardClaimedBit) != 0;

        // Tổng quan: Ghi nhận việc đã mở lá úp để không hiện lại sau khi tải lượt chơi.
        public void MarkStarterCardClaimed() => starterCardMask |= StarterRewardClaimedBit;

        // Tổng quan: Chỉ phòng mở đầu tầng một có các lá phi chưa nhặt.
        public bool HasStarterCards => type == RoomType.Start && chain == 0 && !StarterCardsClaimed;

        public int shopMask;

        public string[] rewardOffer, shopOffer;

        public List<V2> bloodSpots = new List<V2>();

        public List<GroundLoot> loot = new List<GroundLoot>();


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Cho biết phòng được nối ở một phía.
        // Luồng xử lý: Game lấy thông tin phòng nối theo side; nếu side không phải Bắc, Đông hoặc Nam, phần này lấy phía Tây.
        public int Link(DoorSide side) => side == DoorSide.North ? north : side == DoorSide.East ? east : side == DoorSide.South ? south : west;

        // Tổng quan: Ghi phòng được nối ở một phía.
        // Luồng xử lý: Game lưu value vào phía Bắc, Đông, Nam hoặc Tây tương ứng với side.
        public void SetLink(DoorSide side, int value)
        {
            switch (side)
            {
                case DoorSide.North:
                    north = value;
                    break;
                case DoorSide.East:
                    east = value;
                    break;
                case DoorSide.South:
                    south = value;
                    break;
                case DoorSide.West:
                    west = value;
                    break;
            }
        }

        // Tổng quan: Cho biết những phía có cửa nối sang phòng khác.
        // Luồng xử lý: Game xem bốn phía và chỉ giữ lại những phía đã có thông tin phòng nối hợp lệ.
        public DoorSide[] Doors() => new[]
        {
            DoorSide.North,
            DoorSide.East,
            DoorSide.South,
            DoorSide.West
        }.Where(s => Link(s) >= 0).ToArray();
    }


    // === RunMap ===
    [Serializable]
    public sealed class RunMap
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public int chain;

        public uint seed;

        public int current;

        public List<RoomNode> nodes = new List<RoomNode>();

        // Tổng quan: Cho biết phòng hiện tại trên bản đồ.
        // Luồng xử lý: Game lấy phòng ở vị trí current trong nodes.
        public RoomNode Current => nodes[current];


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Tìm phòng nối với một phòng theo phía cửa.
        // Luồng xử lý: Game lấy thông tin nối của node theo side; nếu chưa có phòng nối thì trả về trống, nếu có thì lấy phòng tương ứng trong bản đồ.
        public RoomNode Neighbour(RoomNode node, DoorSide side)
        {
            int id = node.Link(side);
            return id < 0 ? null : nodes[id];
        }
    }


    // === RunMapGenerator ===
    public static class RunMapGenerator
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const int ChainCount = 3;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Tạo bản đồ một tầng gồm đường đến boss và các phòng phụ.
        // Luồng xử lý: Game kiểm tra chain, dùng seed để tạo cách sắp xếp rồi tìm đường từ phòng đầu qua ba phòng chiến đấu đến boss. Game tìm thêm một đường vòng và hai nhánh cho phòng rương, cửa hàng, nâng cấp; nếu không tìm được bố cục phù hợp thì báo lỗi. Sau khi nối các phòng, game chọn mẫu phù hợp với loại phòng và cửa, dùng mẫu dự phòng khi cần, rồi đánh dấu phòng đầu đã đến và đã dọn.
        // Gọi ArenaRng, Next trong ArenaTypes.cs.
        public static RunMap Generate(uint seed, int chain, IReadOnlyList<RoomTemplateData> templates)
        {
            if (chain < 0 || chain >= ChainCount)
                throw new ArgumentOutOfRangeException(nameof(chain));
            var rng = new ArenaRng(seed ^ (uint)(0x9e3779b9u * (chain + 1)));
            var map = new RunMap
            {
                chain = chain,
                seed = seed
            };
            var occupied = new HashSet<(int x, int y)>
            {
                (0, 0)
            };
            var path = new List<(int x, int y)>
            {
                (0, 0)
            };
            (int before, int after, int x, int y) plannedLoop = default;
            List<(int parent, int x, int y)> plannedBranches = null;
            int[] dx =
            {
                0,
                2,
                0,
                -2
            }, dy =
            {
                -2,
                0,
                2,
                0
            };
            // Tổng quan: Kiểm tra một vị trí có thể đặt phòng mới trong lúc tạo đường đi không.
            // Luồng xử lý: Game từ chối nếu vị trí đã có phòng hoặc nằm cạnh một phòng đã có khác ngoài phòng nối trực tiếp. Nếu không vướng các điều kiện đó, vị trí được phép thử.
            bool Free(int x, int y, int parentX, int parentY)
            {
                if (occupied.Contains((x, y)))
                    return false;
                for (int side = 0; side < 4; side++)
                {
                    int nx = x + dx[side], ny = y + dy[side];
                    if ((nx != parentX || ny != parentY) && occupied.Contains((nx, ny)))
                        return false;
                }

                return true;
            }

            // Tổng quan: Xáo thứ tự các lựa chọn khi tạo bản đồ.
            // Luồng xử lý: Game dùng rng đổi chỗ các mục trong values để thứ tự thử thay đổi.
            void Shuffle(int[] values)
            {
                for (int i = values.Length - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1), swap = values[i];
                    values[i] = values[j];
                    values[j] = swap;
                }
            }

            // Tổng quan: Tìm vị trí có thể tạo một đường vòng trên đường chính.
            // Luồng xử lý: Game xét đoạn rẽ ở vị trí được chọn trên path, tìm chỗ nối thay thế giữa hai phòng và kiểm tra chỗ đó không bị chiếm hoặc kề phòng khác ngoài hai đầu nối. Những vị trí phù hợp được giữ lại để thử.
            List<(int before, int after, int x, int y)> LoopOptions()
            {
                var result = new List<(int before, int after, int x, int y)>();
                for (int middle = 2; middle <= 2 && middle + 1 < path.Count; middle++)
                {
                    var a = path[middle - 1];
                    var b = path[middle];
                    var c = path[middle + 1];
                    if (a.x == c.x || a.y == c.y)
                        continue;
                    int x = a.x + c.x - b.x, y = a.y + c.y - b.y;
                    if (occupied.Contains((x, y)))
                        continue;
                    bool clear = true;
                    for (int side = 0; side < 4; side++)
                    {
                        int nx = x + dx[side], ny = y + dy[side];
                        if (occupied.Contains((nx, ny)) && (nx != a.x || ny != a.y) && (nx != c.x || ny != c.y))
                        {
                            clear = false;
                            break;
                        }
                    }

                    if (clear)
                        result.Add((middle - 1, middle + 1, x, y));
                }

                return result;
            }

            // Tổng quan: Tìm đường chính từ phòng đầu đến phòng boss.
            // Luồng xử lý: Game thử các hướng theo thứ tự đã xáo, chỉ thêm vị trí được phép. Nếu đi tiếp không tạo được đường và nhánh phù hợp, game bỏ lựa chọn vừa thử để tìm hướng khác; khi đủ phòng, game chuyển sang lập các nhánh.
            bool GrowMain(int remaining)
            {
                if (remaining == 0)
                    return PlanBranches();
                var parent = path[path.Count - 1];
                var directions = new[]
                {
                    0,
                    1,
                    2,
                    3
                };
                Shuffle(directions);
                foreach (int side in directions)
                {
                    int x = parent.x + dx[side], y = parent.y + dy[side];
                    if (!Free(x, y, parent.x, parent.y))
                        continue;
                    occupied.Add((x, y));
                    path.Add((x, y));
                    if (GrowMain(remaining - 1))
                        return true;
                    path.RemoveAt(path.Count - 1);
                    occupied.Remove((x, y));
                }

                return false;
            }

            // Tổng quan: Tìm một đường vòng và hai nhánh phòng phụ phù hợp.
            // Luồng xử lý: Game lần lượt thử các vị trí đường vòng, tạm giữ chỗ đó rồi tìm hai nhánh. Sau mỗi lần thử, game bỏ các chỗ giữ tạm; nếu tìm đủ, game ghi lại kế hoạch đường vòng và nhánh để tạo phòng.
            bool PlanBranches()
            {
                foreach (var loop in LoopOptions())
                {
                    occupied.Add((loop.x, loop.y));
                    var branches = new List<(int parent, int x, int y)>();
                    // Tổng quan: Tìm đủ số nhánh phòng phụ còn thiếu.
                    // Luồng xử lý: Game tìm các vị trí trống cạnh những phòng giữa trên đường chính, xáo thứ tự rồi thử từng chỗ. Nếu một lựa chọn không dẫn đến đủ nhánh, game bỏ lựa chọn đó và thử chỗ khác; khi remaining về 0 thì đã tìm đủ.
                    bool Fill(int remaining)
                    {
                        if (remaining == 0)
                            return true;
                        var choices = new List<(int parent, int x, int y)>();
                        for (int parent = 1; parent <= path.Count - 2; parent++)
                            for (int side = 0; side < 4; side++)
                            {
                                var p = path[parent];
                                int x = p.x + dx[side], y = p.y + dy[side];
                                if (Free(x, y, p.x, p.y))
                                    choices.Add((parent, x, y));
                            }

                        if (choices.Count < remaining)
                            return false;
                        for (int i = choices.Count - 1; i > 0; i--)
                        {
                            int j = rng.Next(i + 1);
                            var c = choices[i];
                            choices[i] = choices[j];
                            choices[j] = c;
                        }

                        foreach (var choice in choices)
                        {
                            occupied.Add((choice.x, choice.y));
                            branches.Add(choice);
                            if (Fill(remaining - 1))
                                return true;
                            branches.RemoveAt(branches.Count - 1);
                            occupied.Remove((choice.x, choice.y));
                        }

                        return false;
                    }

                    bool success = Fill(2);
                    foreach (var branch in branches)
                        occupied.Remove((branch.x, branch.y));
                    occupied.Remove((loop.x, loop.y));
                    if (success)
                    {
                        plannedLoop = loop;
                        plannedBranches = branches;
                        return true;
                    }
                }

                return false;
            }

            const int battleRooms = 3;
            if (!GrowMain(battleRooms + 1))
                throw new InvalidOperationException("Could not generate a route to the boss.");
            // Tổng quan: Thêm một phòng mới vào bản đồ đang tạo.
            // Luồng xử lý: Game ghi vị trí x, y, loại type và chain, đặt mã phòng theo thứ tự hiện có rồi thêm phòng vào map.
            RoomNode Add(int x, int y, RoomType type)
            {
                var node = new RoomNode
                {
                    id = map.nodes.Count,
                    x = x,
                    y = y,
                    chain = chain,
                    type = type
                };
                map.nodes.Add(node);
                return node;
            }

            var mainTypes = new[]
            {
                RoomType.Start
            }.Concat(Enumerable.Repeat(RoomType.Battle, battleRooms)).Concat(new[] { RoomType.Boss }).ToArray();
            for (int i = 0; i < mainTypes.Length; i++)
            {
                var node = Add(path[i].x, path[i].y, mainTypes[i]);
                if (i > 0)
                    Connect(map.nodes[i - 1], node);
            }

            var branchTypes = new[]
            {
                RoomType.Chest,
                RoomType.Shop,
                RoomType.Upgrade
            };
            for (int i = branchTypes.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var swap = branchTypes[i];
                branchTypes[i] = branchTypes[j];
                branchTypes[j] = swap;
            }

            var loop = plannedLoop;
            occupied.Add((loop.x, loop.y));
            var alternate = Add(loop.x, loop.y, branchTypes[0]);
            Connect(map.nodes[loop.before], alternate);
            Connect(alternate, map.nodes[loop.after]);
            for (int i = 0; i < plannedBranches.Count; i++)
            {
                var choice = plannedBranches[i];
                var branch = Add(choice.x, choice.y, branchTypes[i + 1]);
                Connect(map.nodes[choice.parent], branch);
            }

            foreach (var node in map.nodes)
            {
                var templateType = node.type;
                var eligible = templates?.Where(t => t != null && t.type == templateType && node.Doors().All(t.Allows)).ToArray();
                node.templateId = eligible != null && eligible.Length > 0 ? eligible[rng.Next(eligible.Length)].id : RoomTemplateData.Fallback(node.type).id;
            }

            map.nodes[0].visited = true;
            map.nodes[0].cleared = true;
            map.current = 0;
            return map;
        }

        // Tổng quan: Nối cửa giữa hai phòng kề nhau.
        // Luồng xử lý: Game kiểm tra a và b có ở hai vị trí kề nhau không, xác định phía cửa của mỗi phòng và từ chối nếu cửa đó đã nối nơi khác. Nếu hợp lệ, hai phòng được ghi nối qua lại.
        static void Connect(RoomNode a, RoomNode b)
        {
            if (Math.Abs(a.x - b.x) + Math.Abs(a.y - b.y) != 2)
                throw new ArgumentException("Connected rooms must occupy neighbouring grid cells.");
            DoorSide side = a.x < b.x ? DoorSide.East : a.x > b.x ? DoorSide.West : a.y < b.y ? DoorSide.South : DoorSide.North;
            DoorSide reverse = Opposite(side);
            if (a.Link(side) >= 0 || b.Link(reverse) >= 0)
                throw new InvalidOperationException("Map rooms have overlapping exits.");
            a.SetLink(side, b.id);
            b.SetLink(reverse, a.id);
        }

        // Tổng quan: Tìm phía đối diện của một cửa.
        // Luồng xử lý: Game đổi side sang phía đối diện: Bắc với Nam, Đông với Tây.
        public static DoorSide Opposite(DoorSide side) => (DoorSide)(((int)side + 2) % 4);
    }
}
