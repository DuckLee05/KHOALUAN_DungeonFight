// ============================================================================
// CHỨC NĂNG: PHÒNG, HÀNH LANG VÀ TẦNG
// ============================================================================

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        readonly Dictionary<Vector2Int, Image> bossGateFloorMarks = new Dictionary<Vector2Int, Image>();

        static readonly Color BossGateTint = new Color(1, .20f, .24f, 1);


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Cập nhật trạng thái các cửa trên bản đồ.
        // Luồng xử lý: Game xét từng phòng có hình cửa: cửa phòng hiện tại đang chiến đấu chưa dọn được đóng, còn các trường hợp khác mở. Nếu có cửa đổi trạng thái, game cập nhật lại mặt trước tường.
        // Gọi IsCombat trong RoomContent.cs.
        void RefreshWorldGates()
        {
            doorViews.Clear();
            if (runMap == null)
                return;
            bool changed = false;
            foreach (var node in runMap.nodes)
            {
                if (!allGateViews.TryGetValue(node.id, out var gates))
                    continue;
                bool open = node.id != currentNode.id || node.cleared || !RoomCombat.IsCombat(node.type);
                foreach (var pair in gates)
                {
                    foreach (var cell in pair.Value)
                        changed |= SetGateCell(cell, open);
                    if (node.id == currentNode.id && !inCorridor && pair.Value.Count > 0)
                        doorViews[pair.Key] = pair.Value[0];
                }
            }

            if (changed)
                RefreshWorldFronts();
        }

        // Tổng quan: Đổi hình một ô cửa theo trạng thái mở hoặc đóng.
        // Luồng xử lý: Nếu không tìm thấy cell hoặc thông tin của ô, game không đổi. Nếu có, game ẩn ô cửa khi mở, hiện dấu sàn boss tương ứng nếu có, và ghi lại trạng thái mới khi có thay đổi.
        bool SetGateCell(Image cell, bool open)
        {
            if (!cell || !gateCellKeys.TryGetValue(cell, out var key))
                return false;
            bool changed = cell.enabled == open;
            cell.enabled = !open;
            if (bossGateFloorMarks.TryGetValue(key, out var mark) && mark)
                mark.enabled = open;
            if (changed && renderedWorldCells.TryGetValue(key, out var spec))
            {
                spec.Open = open;
                renderedWorldCells[key] = spec;
            }

            return changed;
        }

        // Tổng quan: Lấy hình dạng của một phòng trên bản đồ.
        // Luồng xử lý: Nếu khu vực chung đã chuẩn bị cho bản đồ hiện tại, game dùng thông tin phòng đó. Nếu chưa, game lấy các cửa của node, dùng cửa Đông khi không có cửa, rồi tạo hình dạng từ mẫu phòng.
        // Gọi Template trong ActionGame.Run.cs.
        // Gọi Doors, Geometry trong RoomContent.cs.
        // Gọi Room trong RunWorldGeometry.cs.
        RoomGeometry NodeGeometry(RoomNode node)
        {
            if (runWorld != null && geometryMap == runMap)
                return runWorld.Room(node.id).Geometry;
            var doors = node.Doors();
            if (doors.Length == 0)
                doors = new[]
                {
                    DoorSide.East
                };
            return Template(node).Geometry(node.id, doors);
        }

        // Tổng quan: Vẽ các ô sàn đã chuẩn bị.
        // Luồng xử lý: Nếu không có ô sàn, game dừng. Nếu có, game chia các ô theo sáu kiểu, tạo hình tương ứng cho từng nhóm rồi yêu cầu vẽ lại.
        // Gọi Rect trong UiFactory.cs.
        void FlushFloors()
        {
            if (floorCells.Count == 0)
                return;
            int minX = floorCells.Keys.Min(k => k.x), minY = floorCells.Keys.Min(k => k.y);
            int width = floorCells.Keys.Max(k => k.x) - minX + 1, height = floorCells.Keys.Max(k => k.y) - minY + 1;
            for (int variant = 0; variant < RoomGrid.FloorVariants; variant++)
            {
                var host = UiFactory.Rect("Floor tile batch " + (variant + 1), roomLayer, minX * WallCellPixels, minY * WallCellPixels + WallFrontHeight, width * WallCellPixels, height * WallCellPixels);
                var mesh = host.gameObject.AddComponent<FloorTileGraphic>();
                mesh.raycastTarget = false;
                mesh.CellPixels = WallCellPixels;
                mesh.Texture = Resources.Load<Texture2D>("Realtime/World/Floors/floor-" + (variant + 1));
                foreach (var pair in floorCells)
                    if (pair.Value == variant)
                        mesh.Cells.Add(new Vector2((pair.Key.x - minX) * WallCellPixels, (pair.Key.y - minY) * WallCellPixels));
                mesh.SetVerticesDirty();
                mesh.SetMaterialDirty();
            }
        }

        // Tổng quan: Chuẩn bị các ô tường dọc theo một đoạn.
        // Luồng xử lý: Game chia đoạn từ start theo chiều dài và hướng horizontal, rồi ghi vị trí từng ô cùng thông tin đặt phía sau nhân vật.
        void InkWall(Vector2 start, float length, bool horizontal, bool behindActor)
        {
            int count = Mathf.RoundToInt(length / WallCellPixels);
            for (int i = 0; i < count; i++)
            {
                float along = (i + .5f) * WallCellPixels;
                var center = horizontal ? start + new Vector2(along, 0) : start + new Vector2(0, along);
                plannedWorldCells.Add(new WorldCellSpec { Center = center, NodeId = -1, BehindActor = behindActor });
            }
        }

        // Tổng quan: Tạo cách nhận diện một ô tường hoặc cửa theo vị trí.
        // Luồng xử lý: Game đổi center theo kích thước ô để các ô trùng vị trí có cùng thông tin nhận diện.
        static Vector2Int WorldCellKey(Vector2 center) => new Vector2Int(Mathf.RoundToInt(center.x / WallCellPixels * 1024), Mathf.RoundToInt(center.y / WallCellPixels * 1024));

        // Tổng quan: Dựng các ô tường, cửa và mặt trước từ những vị trí đã chuẩn bị.
        // Luồng xử lý: Game gom các ô trùng vị trí, ưu tiên ô cửa và cách đặt phía sau khi phù hợp, rồi vẽ từng ô. Với cửa boss, game thêm màu và dấu trên sàn; sau đó game tạo mặt trước ở những chỗ cần thiết, cập nhật lại trạng thái và xóa danh sách chuẩn bị.
        // Gọi Place trong ActionGame.WorldViewTools.cs.
        // Gọi Panel trong UiFactory.cs.
        void FlushWorldCells()
        {
            renderedWorldCells.Clear();
            renderedWorldFronts.Clear();
            gateCellKeys.Clear();
            bossGateFloorMarks.Clear();
            foreach (var spec in plannedWorldCells)
            {
                var key = WorldCellKey(spec.Center);
                if (!renderedWorldCells.TryGetValue(key, out var old) || spec.Gate && !old.Gate || spec.Gate == old.Gate && !old.BehindActor && spec.BehindActor)
                    renderedWorldCells[key] = spec;
            }

            foreach (var pair in renderedWorldCells.OrderBy(p => p.Value.Center.y).ThenBy(p => p.Value.Center.x))
            {
                var spec = pair.Value;
                var view = DrawWorldCell(spec.Gate ? "Gate cell " + spec.NodeId + " " + spec.Side : "Wall cell", spec.Center, spec.Gate ? gateClosed : wallTile, spec.BehindActor);
                if (!spec.Gate)
                    continue;
                if (runMap.nodes[spec.NodeId].type == RoomType.Boss)
                {
                    view.color = BossGateTint;
                    var mark = UiFactory.Panel("Boss gate red floor " + spec.Side, roomLayer, 0, 0, WallCellPixels, WallCellPixels, new Color(1, .08f, .12f, .45f));
                    mark.raycastTarget = false;
                    mark.rectTransform.pivot = new Vector2(.5f, .5f);
                    Place(mark.rectTransform, spec.Center + new Vector2(0, WallFrontHeight));
                    mark.enabled = spec.Open;
                    bossGateFloorMarks[pair.Key] = mark;
                }

                view.enabled = !spec.Open;
                gateCellKeys[view] = pair.Key;
                if (!allGateViews.TryGetValue(spec.NodeId, out var gates))
                    allGateViews[spec.NodeId] = gates = new Dictionary<DoorSide, List<Image>>();
                if (!gates.TryGetValue(spec.Side, out var group))
                    gates[spec.Side] = group = new List<Image>(GateCells);
                group.Add(view);
            }

            foreach (var pair in renderedWorldCells.OrderBy(p => p.Value.Center.y).ThenBy(p => p.Value.Center.x))
            {
                var spec = pair.Value;
                var below = WorldCellKey(spec.Center + new Vector2(0, WallCellPixels));
                if (renderedWorldCells.TryGetValue(below, out var neighbour) && !neighbour.Gate)
                    continue;
                var face = DrawWorldFace(spec.Center, spec.Gate ? gateClosedFront : wallFront, spec.BehindActor);
                if (spec.Gate && runMap.nodes[spec.NodeId].type == RoomType.Boss)
                    face.color = BossGateTint;
                renderedWorldFronts[pair.Key] = face;
            }

            RefreshWorldFronts();
            plannedWorldCells.Clear();
        }

        // Tổng quan: Cho biết một ô tường hoặc cửa có đang là phần đặc không.
        // Luồng xử lý: Tường luôn được tính là đặc; ô cửa chỉ đặc khi chưa mở.
        static bool IsSolid(WorldCellSpec spec) => !spec.Gate || !spec.Open;

        // Tổng quan: Cập nhật mặt trước của các ô tường và cửa.
        // Luồng xử lý: Game hiện mặt trước nếu ô đang đặc và không bị một ô đặc phía dưới che; các mặt còn lại được ẩn.
        void RefreshWorldFronts()
        {
            foreach (var pair in renderedWorldFronts)
            {
                var spec = renderedWorldCells[pair.Key];
                var below = WorldCellKey(spec.Center + new Vector2(0, WallCellPixels));
                bool covered = renderedWorldCells.TryGetValue(below, out var neighbour) && IsSolid(neighbour);
                if (pair.Value)
                    pair.Value.gameObject.SetActive(IsSolid(spec) && !covered);
            }
        }

        // Tổng quan: Cập nhật hình xem trước của các phòng.
        // Luồng xử lý: Game giữ lớp phòng được hiện, ẩn quái xem trước khi phòng đã dọn hoặc đang là phòng người chơi đang ở. Hình trạm được cập nhật và chỉ hiện khi phù hợp với trạng thái phòng và phần thưởng.
        // Gọi IsCombat trong RoomContent.cs.
        // Gọi StationSprite trong ActionGame.Stations.cs.
        void RefreshWorldPreviews()
        {
            if (runMap == null)
                return;
            foreach (var node in runMap.nodes)
            {
                bool liveRoom = !inCorridor && currentNode != null && node.id == currentNode.id;
                if (worldPreviewRooms.TryGetValue(node.id, out var room))
                    room.gameObject.SetActive(true);
                if (worldPreviewEnemies.TryGetValue(node.id, out var enemies))
                    enemies.gameObject.SetActive(!node.cleared && !liveRoom);
                if (worldPreviewStations.TryGetValue(node.id, out var station))
                {
                    var image = station.GetComponent<Image>();
                    var art = StationSprite(node);
                    if (art)
                        image.sprite = art;
                    station.SetActive(!liveRoom && (node.type != RoomType.Start || node.HasStarterCards) && (RoomCombat.IsCombat(node.type) ? node.cleared : true));
                }
            }
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Dựng hình sàn, tường, cửa và nội dung các phòng trên bản đồ.
        // Luồng xử lý: Nếu thiếu phòng hoặc bản đồ, game dừng. Nếu bản đồ đã được dựng, game chỉ làm mới cửa và hình xem trước; nếu chưa, game dọn hình cũ, chuẩn bị sàn và tường phòng cùng hành lang, vẽ các ô và nội dung xem trước, đặt lại vết máu rồi cập nhật cửa.
        // Gọi Doors, Neighbour trong RoomContent.cs.
        // Gọi Corridor trong RunWorldGeometry.cs.
        // Gọi RoomOffset, Corridor, CorridorOffset trong RunWorldLayout.cs.
        // Gọi Clear trong UiFactory.cs.
        void DrawRoom()
        {
            if (roomGeometry == null || runMap == null)
                return;
            if (renderedMap == runMap && roomLayer.childCount > 0)
            {
                RefreshWorldGates();
                RefreshWorldPreviews();
                return;
            }

            UiFactory.Clear(roomLayer);
            UiFactory.Clear(backWallLayer);
            UiFactory.Clear(worldPreviewLayer);
            UiFactory.Clear(wallLayer);
            worldPreviewRooms.Clear();
            worldPreviewEnemies.Clear();
            worldPreviewStations.Clear();
            doorViews.Clear();
            allGateViews.Clear();
            plannedWorldCells.Clear();
            floorCells.Clear();
            renderedWorldCells.Clear();
            renderedWorldFronts.Clear();
            gateCellKeys.Clear();
            foreach (var node in runMap.nodes)
                DrawFloor(NodeGeometry(node), RunWorldLayout.RoomOffset(node), false);
            foreach (var node in runMap.nodes)
                foreach (var side in node.Doors())
                {
                    var other = runMap.Neighbour(node, side);
                    if (other == null || other.id < node.id)
                        continue;
                    var roomA = NodeGeometry(node);
                    var roomB = NodeGeometry(other);
                    var cached = runWorld?.Corridor(node.id, other.id);
                    var hall = cached?.Geometry ?? RunWorldLayout.Corridor(node, other, roomA, roomB);
                    var offset = cached?.Origin ?? RunWorldLayout.CorridorOffset(node, other, roomA, roomB, hall);
                    DrawFloor(hall, offset, true);
                    DrawHallWalls(hall, offset);
                }

            foreach (var node in runMap.nodes)
            {
                var geometry = NodeGeometry(node);
                var offset = RunWorldLayout.RoomOffset(node);
                foreach (DoorSide side in new[]
                {
                    DoorSide.North,
                    DoorSide.East,
                    DoorSide.South,
                    DoorSide.West
                }

                )
                    DrawWallSide(node, geometry, offset, side);
            }

            FlushFloors();
            FlushWorldCells();
            DrawWorldPreviews();
            foreach (var node in runMap.nodes)
                if (node.bloodSpots != null)
                    for (int i = 0; i < node.bloodSpots.Count; i++)
                        DrawBloodDecal(node, node.bloodSpots[i], i);
            renderedMap = runMap;
            RefreshWorldGates();
            RefreshWorldPreviews();
        }

        // Tổng quan: Đặt một vết máu đã lưu trong phòng.
        // Luồng xử lý: Nếu chưa có hình máu hoặc lớp sàn, game dừng. Nếu có, game chọn hình theo node và variant rồi đặt tại localPosition sau khi đổi sang vị trí trên tầng.
        // Gọi RoomOffset trong RunWorldLayout.cs.
        // Gọi WorldPoint, Place trong ActionGame.WorldViewTools.cs.
        // Gọi Panel trong UiFactory.cs.
        void DrawBloodDecal(RoomNode node, V2 localPosition, int variant)
        {
            if (bloodFrames == null || bloodFrames.Length == 0 || roomLayer == null)
                return;
            var point = WorldPoint(RunWorldLayout.RoomOffset(node), localPosition);
            Image image;
            {
                image = UiFactory.Panel("Permanent blood splatter", roomLayer, 0, 0, 120, 64, Color.white);
            }

            image.raycastTarget = false;
            image.sprite = bloodFrames[(node.id + variant) % bloodFrames.Length];
            image.rectTransform.pivot = new Vector2(.5f, .5f);
            Place(image.rectTransform, point + new Vector2(0, 17));
        }

        // Tổng quan: Chuẩn bị các ô sàn của phòng hoặc hành lang.
        // Luồng xử lý: Game xác định khoảng ô theo geometry và offset, rồi chọn kiểu sàn cho từng ô dựa trên tầng và vị trí. corridor hiện không thay đổi cách chọn ô trong hàm này.
        // Gọi Index, FloorVariant trong RoomGrid.cs.
        void DrawFloor(RoomGeometry geometry, V2 offset, bool corridor)
        {
            int left = RoomGrid.Index(offset.X + geometry.Left), top = RoomGrid.Index(offset.Y + geometry.Top);
            int right = RoomGrid.Index(offset.X + geometry.Right), bottom = RoomGrid.Index(offset.Y + geometry.Bottom);
            for (int y = top; y < bottom; y++)
                for (int x = left; x < right; x++)
                    floorCells[new Vector2Int(x, y)] = RoomGrid.FloorVariant(runSeed, chainIndex, x, y);
        }

        // Tổng quan: Chuẩn bị tường hai bên hành lang.
        // Luồng xử lý: Game xem hall nằm ngang hay dọc, tính vị trí hai bên theo offset rồi chuẩn bị các đoạn tường tương ứng.
        // Gọi WorldPoint trong ActionGame.WorldViewTools.cs.
        // Gọi V2 trong ArenaTypes.cs.
        void DrawHallWalls(RoomGeometry hall, V2 offset)
        {
            float half = RoomGeometry.WallCellSize * .5f;
            if (hall.Right - hall.Left > hall.Bottom - hall.Top)
            {
                var top = WorldPoint(offset, new V2(hall.Left, hall.Top - half));
                var bottom = WorldPoint(offset, new V2(hall.Left, hall.Bottom + half));
                float length = (hall.Right - hall.Left) * Unit;
                InkWall(top, length, true, true);
                InkWall(bottom, length, true, false);
            }
            else
            {
                var left = WorldPoint(offset, new V2(hall.Left - half, hall.Top));
                var right = WorldPoint(offset, new V2(hall.Right + half, hall.Top));
                float length = (hall.Bottom - hall.Top) * Unit;
                InkWall(left, length, false, false);
                InkWall(right, length, false, false);
            }
        }

        // Tổng quan: Chuẩn bị một phía tường và cửa của phòng.
        // Luồng xử lý: Nếu phía side không có cửa, game chuẩn bị tường kín. Nếu có cửa, game chuẩn bị hai đoạn tường hai bên và bốn ô cửa ở giữa, với trạng thái mở hoặc đóng theo phòng hiện tại.
        // Gọi IsCombat trong RoomContent.cs.
        // Gọi HasDoor trong RoomGeometry.cs.
        // Gọi WorldPoint trong ActionGame.WorldViewTools.cs.
        // Gọi V2 trong ArenaTypes.cs.
        void DrawWallSide(RoomNode node, RoomGeometry geometry, V2 offset, DoorSide side)
        {
            bool horizontal = side == DoorSide.North || side == DoorSide.South;
            float size = RoomGeometry.WallCellSize, halfCell = size * .5f;
            var origin = horizontal ? new V2(geometry.Left - size, side == DoorSide.North ? geometry.Top - halfCell : geometry.Bottom + halfCell) : new V2(side == DoorSide.East ? geometry.Right + halfCell : geometry.Left - halfCell, geometry.Top - size);
            var start = WorldPoint(offset, origin);
            float length = ((horizontal ? geometry.Right - geometry.Left : geometry.Bottom - geometry.Top) + size * 2) * Unit;
            bool behindActor = side == DoorSide.North;
            if (!geometry.HasDoor(side))
            {
                InkWall(start, length, horizontal, behindActor);
                return;
            }

            float opening = GateCells * WallCellPixels, half = (length - opening) * .5f;
            InkWall(start, half, horizontal, behindActor);
            InkWall(horizontal ? start + new Vector2(half + opening, 0) : start + new Vector2(0, half + opening), half, horizontal, behindActor);
            bool open = node.id != currentNode.id || node.cleared || !RoomCombat.IsCombat(node.type);
            for (int i = 0; i < GateCells; i++)
            {
                float along = half + (i + .5f) * WallCellPixels;
                var center = horizontal ? start + new Vector2(along, 0) : start + new Vector2(0, along);
                plannedWorldCells.Add(new WorldCellSpec { Center = center, NodeId = node.id, Side = side, Gate = true, Open = open, BehindActor = behindActor });
            }
        }

        // Tổng quan: Tạo hình mặt trên của một ô tường hoặc cửa.
        // Luồng xử lý: Game đặt hình tại center, dùng sprite nếu có hoặc màu mực thay thế, rồi ghi vị trí để sắp trước sau với nhân vật. behindActor hiện không làm thay đổi cách tạo trong hàm này.
        // Gọi Place trong ActionGame.WorldViewTools.cs.
        // Gọi Panel trong UiFactory.cs.
        Image DrawWorldCell(string name, Vector2 center, Sprite sprite, bool behindActor)
        {
            var cell = UiFactory.Panel(name, actors, 0, 0, WallCellPixels + 1, WallCellPixels + 1, Color.white);
            cell.raycastTarget = false;
            cell.rectTransform.pivot = new Vector2(.5f, .5f);
            Place(cell.rectTransform, center);
            cell.sprite = sprite;
            if (!sprite)
                cell.color = Ink;
            wallDepth[cell.rectTransform] = center.y + WallCellPixels * .5f + WallFrontHeight;
            return cell;
        }

        // Tổng quan: Tạo hình mặt trước của một ô tường hoặc cửa.
        // Luồng xử lý: Game đặt mặt trước dưới ô tại center, dùng sprite nếu có hoặc màu thay thế, rồi ghi vị trí để sắp trước sau. behindActor hiện không làm thay đổi cách tạo trong hàm này.
        // Gọi Place trong ActionGame.WorldViewTools.cs.
        // Gọi Panel trong UiFactory.cs.
        Image DrawWorldFace(Vector2 center, Sprite sprite, bool behindActor)
        {
            float height = WallFrontHeight;
            var image = UiFactory.Panel("Wall front face", actors, 0, 0, WallCellPixels + 1, height + 1, new Color32(68, 68, 68, 255));
            image.raycastTarget = false;
            image.rectTransform.pivot = new Vector2(.5f, .5f);
            Place(image.rectTransform, center + new Vector2(0, WallCellPixels * .5f + height * .5f - .5f));
            if (sprite)
            {
                image.sprite = sprite;
                image.color = Color.white;
            }

            wallDepth[image.rectTransform] = center.y + WallCellPixels * .5f + height + .001f;
            return image;
        }

        // Tổng quan: Chuẩn bị hình xem trước nội dung các phòng.
        // Luồng xử lý: Game tạo lớp cho từng phòng, đặt hình quái của đợt đầu và các vật cản theo mẫu. Nếu phòng có thẻ đầu, rương, lò rèn hoặc cửa hàng, game chuẩn bị hình trạm tương ứng và hàng trên sàn khi đã có danh sách.
        // Gọi Chest trong BossGateLayout.cs.
        // Gọi Template trong ActionGame.Run.cs.
        // Gọi WorldPosition, IsCombat trong RoomContent.cs.
        // Gọi DepthPoint trong RoomGrid.cs.
        // Gọi Block trong RoomTerrain.cs.
        // Gọi RoomOffset trong RunWorldLayout.cs.
        // Gọi ArenaObstacle trong WorldObjectTypes.cs.
        // Gọi Apply trong EnemyAnimationBank.cs.
        // Gọi Kind trong EnemyRoster.cs.
        // Gọi Foe trong Foe.cs.
        // Gọi EnemyColor trong ActionGame.Assets.cs.
        // Gọi WorldPoint, Disc, Place trong ActionGame.WorldViewTools.cs.
        // Gọi Sprite trong RealtimeAssets.cs.
        // Gọi V2 trong ArenaTypes.cs.
        // Gọi Rect, Panel trong UiFactory.cs.
        // Gọi DrawFloorShop trong ActionGame.Shop.cs.
        // Gọi Exists trong SkillCatalog.cs.
        // Gọi StationSprite, StationSize trong ActionGame.Stations.cs.
        void DrawWorldPreviews()
        {
            foreach (var node in runMap.nodes)
            {
                var roomPreview = UiFactory.Rect("Cached room " + node.id, worldPreviewLayer, 0, 0, ArenaBattle.Width * Unit, ArenaBattle.Height * Unit);
                worldPreviewRooms[node.id] = roomPreview;
                var enemies = UiFactory.Rect("Cached enemies", roomPreview, 0, 0, ArenaBattle.Width * Unit, ArenaBattle.Height * Unit);
                worldPreviewEnemies[node.id] = enemies;
                var geometry = NodeGeometry(node);
                var offset = RunWorldLayout.RoomOffset(node);
                var template = Template(node);
                foreach (var item in template.objects.Where(o => o != null).OrderBy(o => template.WorldPosition(o, geometry).Y))
                {
                    if (item == null || item.IsEnemy && item.phase > 1)
                        continue;
                    var point = WorldPoint(offset, template.WorldPosition(item, geometry));
                    if (item.IsEnemy)
                    {
                        var kind = EnemyRoster.Kind(item.kind);
                        float diameter = new Foe(kind, new V2(), 1, item.size).Radius * Unit * 2;
                        var shadow = Disc("Cached enemy shadow", enemies, diameter, new Color(.14f, .14f, .14f, .25f));
                        shadow.rectTransform.localScale = new Vector3(1, ActorFootprint.Aspect, 1);
                        Place(shadow.rectTransform, point + new Vector2(0, diameter * .08f));
                        var body = UiFactory.Panel("Cached " + kind, enemies, 0, 0, diameter, diameter, EnemyColor(kind));
                        body.raycastTarget = false;
                        body.rectTransform.pivot = new Vector2(.5f, .5f);
                        Place(body.rectTransform, point + new Vector2(0, -diameter * .5f * Foe.BodyCenterOffset));
                        EnemyAnimationBank.Apply(body, kind, 0, diameter, point + new Vector2(0, diameter * .08f), false);
                    }
                    else
                    {
                        var obstacle = item.kind == RoomObjectKind.Wall ? RoomTerrain.Block(new V2()) : new ArenaObstacle(item.kind, new V2(), .38f * item.size, .38f * item.size);
                        DrawObstacle(roomPreview, obstacle, point);
                    }
                }

                string icon = node.HasStarterCards ? "card" : RoomStations.HasChest(node) || node.type == RoomType.Battle || RoomStations.CanHaveBossChest(node) ? "chest" : node.type == RoomType.Upgrade ? "upgrade" : node.type == RoomType.Shop ? "shop" : null;
                if (icon != null)
                {
                    var center = WorldPoint(offset, node.type == RoomType.Boss ? BossGateLayout.Chest(geometry) : geometry.Center + (icon == "card" ? new V2(1.7f, .8f) : new V2()));
                    var station = UiFactory.Panel("Cached room station", icon == "card" ? roomLayer : actors, 0, 0, 90, 90, Color.white);
                    station.raycastTarget = false;
                    station.rectTransform.pivot = new Vector2(.5f, .5f);
                    Place(station.rectTransform, center);
                    station.sprite = StationSprite(node) ?? RealtimeAssets.Sprite("Realtime/UI/icon-" + icon) ?? circle;
                    station.preserveAspect = true;
                    if (StationSprite(node))
                    {
                        station.rectTransform.sizeDelta = StationSize(node);
                        station.rectTransform.pivot = new Vector2(.5f, 0);
                    }

                    if (node.type == RoomType.Shop && node.shopOffer != null)
                        DrawFloorShop(node, geometry, offset, roomPreview);
                    if (icon == "card")
                    {
                        station.preserveAspect = false;
                        station.rectTransform.localRotation = Quaternion.Euler(0, 0, -10);
                    }
                    else
                        wallDepth[station.rectTransform] = WorldPoint(offset, RoomStations.DepthPoint(node, geometry)).y;
                    worldPreviewStations[node.id] = station.gameObject;
                }
            }
        }

        // Tổng quan: Vẽ hình một khối tường tại vị trí được cung cấp.
        // Luồng xử lý: Game tạo nhóm tường để sắp trước sau, rồi đặt hình mặt trên và mặt trước tại point. Nhóm được ghi theo parent để quản lý sau; obstacle hiện không làm thay đổi hình trong hàm này.
        // Gọi Rect, Panel trong UiFactory.cs.
        void DrawObstacle(Transform parent, ArenaObstacle obstacle, Vector2 point)
        {
            float size = WallCellPixels;
            var group = UiFactory.Rect("Depth sorted wall block", actors, 0, 0, ArenaBattle.Width * Unit, ArenaBattle.Height * Unit);
            wallDepth[group] = point.y + size * .5f;
            if (!obstacleGroups.TryGetValue(parent, out var groups))
                obstacleGroups[parent] = groups = new List<RectTransform>();
            groups.Add(group);
            var top = UiFactory.Panel("Wall block", group, point.x - size * .5f, point.y - WallFrontHeight - size * .5f, size, size, Color.white);
            top.sprite = wallTile;
            top.raycastTarget = false;
            var front = UiFactory.Panel("Wall block front", group, point.x - size * .5f, point.y - WallFrontHeight + size * .5f, size, WallFrontHeight, Color.white);
            front.sprite = wallFront;
            front.raycastTarget = false;
        }
    }
}
