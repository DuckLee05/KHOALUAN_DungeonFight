// ============================================================================
// CHỨC NĂNG: PHÒNG, HÀNH LANG VÀ TẦNG
// ============================================================================

using System;
using System.Linq;

namespace PaperFight.Realtime
{

    // === RoomGrid ===
    public static class RoomGrid
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const int FloorVariants = 6;

        public const float FloorOffset = .5f;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Đổi một khoảng cách trong phòng thành số ô tương ứng.
        // Luồng xử lý: Game chia world cho kích thước ô tường rồi làm tròn đến số nguyên gần nhất.
        public static int Index(float world) => (int)Math.Round(world / RoomGeometry.WallCellSize);

        // Tổng quan: Đặt một vị trí vào giữa ô sàn phù hợp trong phòng.
        // Luồng xử lý: Game tìm ô chứa p theo mép phòng g và độ lệch sàn, giữ ô được chọn trong giới hạn phòng rồi lấy vị trí giữa ô đó.
        // Gọi V2 trong ArenaTypes.cs.
        public static V2 Snap(V2 p, RoomGeometry g)
        {
            float cell = RoomGeometry.WallCellSize;
            int w = Index(g.Right - g.Left), h = Index(g.Bottom - g.Top);
            int x = Math.Max(0, Math.Min(w - 1, (int)Math.Floor((p.X - g.Left) / cell)));
            int y = Math.Max(0, Math.Min(h - 1, (int)Math.Floor((p.Y - g.Top - FloorOffset) / cell)));
            return new V2(g.Left + (x + .5f) * cell, g.Top + FloorOffset + (y + .5f) * cell);
        }

        // Tổng quan: Chọn kiểu ô sàn theo vị trí và tầng.
        // Luồng xử lý: Game kết hợp seed, chain, x và y để chọn một trong sáu kiểu. Cùng những thông tin đầu vào sẽ cho cùng kết quả.
        public static int FloorVariant(uint seed, int chain, int x, int y)
        {
            unchecked
            {
                uint hash = seed ^ (uint)x * 0x85ebca6bu ^ (uint)y * 0xc2b2ae35u ^ (uint)(chain + 1) * 0x9e3779b9u;
                hash ^= hash >> 16;
                hash *= 0x7feb352du;
                hash ^= hash >> 15;
                return (int)(hash % FloorVariants);
            }
        }
    }


    // === EncounterProgression ===
    public static class EncounterProgression
    {
        // Tổng quan: Điều chỉnh quái trong mẫu phòng theo tầng đang chơi.
        // Luồng xử lý: Với phòng boss, game giữ các vật không phải quái và đặt một boss theo tầng tại vị trí, kích thước boss cũ hoặc dùng vị trí dự phòng. Với phòng thường không chiến đấu, game giữ nguyên mẫu. Với phòng chiến đấu, game tạo một, hai hoặc ba đợt theo chain, chọn số quái và vị trí theo tầng. Tầng đầu thêm một quái; tầng hai thay một quái bằng ếch. Hai tầng đầu thu gọn phòng, tầng ba giữ bố cục cũ.
        // Gọi RoomObjectData trong RoomContent.cs.
        // Gọi IsBoss, Kind, BossForFloor trong EnemyRoster.cs.
        // Gọi ArenaRng, Next trong ArenaTypes.cs.
        public static RoomTemplateData ForChain(RoomTemplateData source, int chain, uint seed = 1)
        {
            if (source.type == RoomType.Boss)
            {
                var boss = source.objects.FirstOrDefault(o => o != null && o.IsEnemy && EnemyRoster.IsBoss(EnemyRoster.Kind(o.kind))) ?? new RoomObjectData(RoomObjectKind.Boss, .68f, .5f, 1, 1.5f);
                var objects = source.objects.Where(o => o != null && !o.IsEnemy).ToList();
                objects.Add(new RoomObjectData(EnemyRoster.BossForFloor(chain), boss.x, boss.y, 1, boss.size));
                return new RoomTemplateData
                {
                    id = source.id,
                    displayName = source.displayName,
                    type = source.type,
                    encounterTier = chain,
                    healthScale = source.healthScale,
                    damageScale = source.damageScale,
                    width = source.width,
                    height = source.height,
                    allowedDoors = source.allowedDoors,
                    objects = objects
                };
            }

            if (source.type != RoomType.Battle)
                return source;
            int phases = chain == 0 ? 1 : chain == 1 ? 2 : 3;
            var rng = new ArenaRng(seed ^ (uint)(chain + 1) * 0x85ebca6bu);
            var kinds = new[]
            {
                RoomObjectKind.Sweeper,
                RoomObjectKind.Sweeper,
                RoomObjectKind.Runner,
                RoomObjectKind.Runner,
                RoomObjectKind.Archer,
                RoomObjectKind.Archer,
                RoomObjectKind.Mage
            };
            var seeds = source.objects.Where(o => o != null && o.IsEnemy).ToArray();
            var objectsBattle = source.objects.Where(o => o != null && !o.IsEnemy).ToList();
            for (int phase = 1; phase <= phases; phase++)
            {
                // Tầng đầu thêm đúng một quái. Tầng ba giữ số lượng và lượt chọn cũ.
                int count = 3 + Math.Max(0, Math.Min(2, chain)) + rng.Next(3) + (chain == 0 ? 1 : 0);
                var cells = Enumerable.Range(0, 9).ToArray();
                for (int i = cells.Length - 1; i > 0; i--)
                {
                    int other = rng.Next(i + 1), cell = cells[i];
                    cells[i] = cells[other];
                    cells[other] = cell;
                }

                for (int i = 0; i < count; i++)
                {
                    var authored = seeds.Length > 0 ? seeds[i % seeds.Length] : new RoomObjectData((RoomObjectKind)(5 + i % 4), .5f, .5f);
                    float x = .20f + .30f * (cells[i] % 3) + (rng.Next(5) - 2) * .01f;
                    float y = .25f + .25f * (cells[i] / 3) + (rng.Next(5) - 2) * .01f;
                    var kind = kinds[rng.Next(kinds.Length)];
                    if (chain == 1 && phase == 1 && i == 0)
                        kind = RoomObjectKind.GloomToad;
                    objectsBattle.Add(new RoomObjectData(kind, x, y, phase, authored.size));
                }
            }

            return new RoomTemplateData
            {
                id = source.id,
                displayName = source.displayName,
                type = source.type,
                encounterTier = chain,
                healthScale = source.healthScale,
                damageScale = source.damageScale,
                width = source.width * (chain == 0 ? .80f : chain == 1 ? .90f : 1),
                height = source.height * (chain == 0 ? .80f : chain == 1 ? .90f : 1),
                allowedDoors = source.allowedDoors,
                objects = objectsBattle
            };
        }
    }


    // === RoomStations ===
    public static class RoomStations
    {

        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Xác định vị trí dùng để xét độ sâu của rương hoặc trạm trong phòng.
        // Luồng xử lý: Với phòng rương hoặc phòng chiến đấu, game lấy vị trí rương tương ứng; các phòng khác dùng vị trí vật cản của trạm.
        // Gọi IsCombat trong RoomContent.cs.
        public static V2 DepthPoint(RoomNode node, RoomGeometry room) => node.type == RoomType.Chest || RoomCombat.IsCombat(node.type) ? Chest(room, node.type == RoomType.Boss).Position : Solid(node, room).Position;

        // Tổng quan: Cho biết phòng boss có thể chuẩn bị rương trước trận hay không.
        // Luồng xử lý: Hai tầng đầu có rương; phòng boss cuối chỉ có cổng sau trận.
        public static bool CanHaveBossChest(RoomNode node) =>
            node.type == RoomType.Boss && node.chain < RunMapGenerator.ChainCount - 1;

        // Tổng quan: Cho biết phòng có rương để vẽ, tương tác và đặt vật cản hay không.
        // Luồng xử lý: Phòng rương có sẵn. Phòng quái và hai phòng boss đầu chỉ có rương sau khi dọn xong.
        public static bool HasChest(RoomNode node) => node.type == RoomType.Chest ||
            node.cleared && (node.type == RoomType.Battle || CanHaveBossChest(node));

        // Tổng quan: Cho biết phòng có rương hoặc vật cản của trạm không.
        // Luồng xử lý: Game tính là có nếu phòng có rương, hoặc là cửa hàng hay phòng nâng cấp.
        public static bool HasSolid(RoomNode node) => HasChest(node) || node.type == RoomType.Shop || node.type == RoomType.Upgrade;

        // Tổng quan: Xác định vật cản của rương hoặc trạm trong phòng.
        // Luồng xử lý: Nếu node có rương, game dùng vật cản của rương. Nếu không, game đặt vật cản quanh tâm room và chọn kích thước, độ lệch theo loại trạm.
        // Gọi ArenaObstacle trong WorldObjectTypes.cs.
        // Gọi V2 trong ArenaTypes.cs.
        public static ArenaObstacle Solid(RoomNode node, RoomGeometry room)
        {
            if (HasChest(node))
                return Chest(room, node.type == RoomType.Boss);
            return new ArenaObstacle(RoomObjectKind.Wall, room.Center + new V2(0, node.type == RoomType.Shop ? -.48f : -.28f), node.type == RoomType.Shop ? 1.45f : node.type == RoomType.Upgrade ? .65f : .55f, node.type == RoomType.Shop ? .42f : .28f);
        }

        // Tổng quan: Xác định vị trí của một món hàng trong phòng cửa hàng.
        // Luồng xử lý: Game xếp món ở slot theo hàng quanh tâm room, dựa vào tổng số món count và khoảng cách giữa các món.
        // Gọi V2 trong ArenaTypes.cs.
        public static V2 MerchandisePosition(RoomGeometry room, int count, int slot) => room.Center + new V2((slot - (count - 1) * .5f) * 1.7f, 1.6f);

        // Tổng quan: Tạo vùng cản tại vị trí của một món hàng.
        // Luồng xử lý: Game lấy vị trí món hàng theo room, count và slot rồi đặt vùng cản có kích thước cố định tại đó.
        // Gọi ArenaObstacle trong WorldObjectTypes.cs.
        public static ArenaObstacle Merchandise(RoomGeometry room, int count, int slot) => new ArenaObstacle(RoomObjectKind.Wall, MerchandisePosition(room, count, slot), .26f, .20f);

        // Tổng quan: Tạo vùng cản của rương trong phòng.
        // Luồng xử lý: Nếu boss được chọn, game dùng vị trí rương phòng boss; nếu không, game dùng tâm room. Sau đó game dịch vị trí một chút và tạo vùng cản với kích thước cố định.
        // Gọi Chest trong BossGateLayout.cs.
        // Gọi ArenaObstacle trong WorldObjectTypes.cs.
        // Gọi V2 trong ArenaTypes.cs.
        public static ArenaObstacle Chest(RoomGeometry room, bool boss = false) => new ArenaObstacle(RoomObjectKind.Wall, (boss ? BossGateLayout.Chest(room) : room.Center) + new V2(0, -.43f), .73f, .26f);
    }
}
