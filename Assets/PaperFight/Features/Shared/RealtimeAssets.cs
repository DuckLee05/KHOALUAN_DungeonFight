// ============================================================================
// CHỨC NĂNG: CÔNG CỤ DÙNG CHUNG
// ============================================================================

using System.Collections.Generic;
using PaperFight.Realtime;
using UnityEngine;

namespace PaperFight.Unity
{

    // === RealtimeAssetEntry ===
    public sealed class RealtimeAssetEntry
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public readonly string Id, Label, Category, Resource, Note, Kind;

        public readonly bool Generated;

        // Tổng quan: Cho biết đường dẫn tệp ảnh tương ứng với mục hình ảnh.
        // Luồng xử lý: Game ghép thư mục Resources, Resource và đuôi .png thành đường dẫn.
        public string File => "Assets/PaperFight/Resources/" + Resource + ".png";


        // ---------------- HÀM DÙNG CHUNG VÀ CÁCH XỬ LÝ ----------------
        // Tổng quan: Lưu thông tin giới thiệu một hình ảnh được dùng trong game.
        // Luồng xử lý: Game ghi mã, tên, nhóm, đường dẫn, ghi chú, loại và thông tin hình được tạo sẵn theo dữ liệu được cung cấp.
        public RealtimeAssetEntry(string id, string label, string category, string resource, string note, string kind = "", bool generated = false)
        {
            Id = id;
            Label = label;
            Category = category;
            Resource = resource;
            Note = note;
            Kind = kind;
            Generated = generated;
        }
    }


    // === RealtimeAssets ===
    public static class RealtimeAssets
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public static readonly List<RealtimeAssetEntry> All = Create();

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        static readonly Dictionary<string, Sprite[]> FrameCache = new Dictionary<string, Sprite[]>();

        [System.Serializable]
        sealed class TrimEntry
        {
            public string resource;
            public float x, y, width, height;
        }

        [System.Serializable]
        sealed class TrimFile
        {
            public TrimEntry[] entries;
        }

        static Dictionary<string, TrimEntry> trimBounds;


        // ---------------- HÀM DÙNG CHUNG VÀ CÁCH XỬ LÝ ----------------
        // Tổng quan: Tạo danh sách thông tin hình ảnh của game.
        // Luồng xử lý: Game thêm các hình nhân vật, vật phẩm, giao diện và hiệu ứng đã khai báo; sau đó bổ sung các kiểu sàn, biểu tượng, hình quái và hình kỹ năng theo danh sách hiện có.
        // Gọi Foe trong Foe.cs.
        static List<RealtimeAssetEntry> Create()
        {
            var list = new List<RealtimeAssetEntry>
            {
                new RealtimeAssetEntry("fx.blood", "Blood Splatter Variants", "VFX", "Realtime/Hero/blood-splat-strip", "Three permanent red sketch splat decals for enemy deaths.", generated: true),
                new RealtimeAssetEntry("weapon.dual-blade", "Long Dual Blade", "Weapons", "Realtime/Weapons/LongDualBlade", "Long inked blade for the player floating weapon pair.", generated: true),
                new RealtimeAssetEntry("station.chest.closed", "Chest • Closed", "World", "Realtime/Stations/chest-closed", "Top-down closed chest; shared full canvas with the open variant.", generated: true),
                new RealtimeAssetEntry("station.chest.open", "Chest • Open", "World", "Realtime/Stations/chest-open", "Top-down open chest remains in the cleared room after claiming its reward.", generated: true),
                new RealtimeAssetEntry("station.shop", "Shop Stall", "World", "Realtime/Stations/shop-stall", "Top-down stall and shadow trader. Floor merchandise is placed separately.", generated: true),
                new RealtimeAssetEntry("station.forge", "Ink Smith • Hammer Frames", "World", "Realtime/Stations/forge-strip", "Four frames on a common canvas; talk once, then Space to open Forge.", generated: true),
                new RealtimeAssetEntry("item.healing", "Healing Vial", "World", "Realtime/Items/healing-vial", "Sketch glass vial with a red healing accent.", generated: true),
                new RealtimeAssetEntry("ui.aim", "Bold Aim Crosshair", "UI", "Realtime/UI/aim-crosshair-bold", "White-outlined ink aim reticle at the mouse position.", generated: true),
                new RealtimeAssetEntry("ui.player-health", "Player Health Frame", "UI", "Realtime/UI/player-health-frame", "Empty circle joined to the HP bar.", generated: true),
                new RealtimeAssetEntry("ui.health", "Boss / Enemy Health Frame", "UI", "Realtime/UI/health-frame", "Long bar; reused above enemies.", generated: true),
                new RealtimeAssetEntry("ui.skill", "Skill Button Ring", "UI", "Realtime/UI/skill-ring", "Shared ring for LMB, RMB, Q, E, F, C and R.", generated: true),
                new RealtimeAssetEntry("ui.skill-card", "Skill Card Frame", "UI", "Realtime/UI/skill-card-frame-clean", "Empty art window, black name band and lower description area.", generated: true),
                new RealtimeAssetEntry("ui.tag.melee", "Melee Tag", "UI", "Realtime/UI/skill-tag-melee", "Upper-left card category label.", generated: true),
                new RealtimeAssetEntry("ui.tag.support", "Support Tag", "UI", "Realtime/UI/skill-tag-support", "Upper-left card category label.", generated: true),
                new RealtimeAssetEntry("ui.tag.ultimate", "Ultimate Tag", "UI", "Realtime/UI/skill-tag-ultimate", "Upper-left card category label.", generated: true),
                new RealtimeAssetEntry("ui.pause", "Pause Button", "UI", "Realtime/UI/pause-button", "Top right pause control.", generated: true),
                new RealtimeAssetEntry("ui.map-room", "Map Room Frame", "UI", "Realtime/UI/map-room", "Room shape used by the live minimap and explored map.", generated: true),
                new RealtimeAssetEntry("ui.panel", "Ink Modal Frame", "UI", "Realtime/UI/ink-modal-frame", "Shared hand-ink frame for Pause, Map, menus and room dialogs.", generated: true),
                new RealtimeAssetEntry("world.floor", "Paper Background", "World", "Realtime/World/ink-floor", "Faint menu backdrop. Gameplay uses the six square floor-cell assets below.", "floor", true),
                new RealtimeAssetEntry("world.wall", "Ink Wall Cell", "World", "Realtime/World/ink-wall-cell", "One square wall cell; all room and corridor edges reuse it.", "wall", true),
                new RealtimeAssetEntry("world.gate.closed", "Raised Closed Gate Cell", "World", "Realtime/World/ink-gate-cell-closed", "One raised square cell; four cells block a doorway.", "gate", true),
                new RealtimeAssetEntry("ui.reward-burst", "Card Reward Light", "VFX", "Realtime/UI/card-reward-burst", "Golden rays, glow and sparks behind every new card reveal.", generated: true),
                new RealtimeAssetEntry("ui.card-back", "Unknown Skill Card", "UI", "Realtime/UI/card-back", "Face-down starting skill, revealed only after interaction.", generated: true),
                new RealtimeAssetEntry("ui.deck", "Reserve Card Stack", "UI", "Realtime/UI/deck-icon", "One transparent sprite with stacked sketch cards.", generated: true),
                new RealtimeAssetEntry("world.boss-portal", "Boss Portal Stone Frame", "World", "Realtime/World/boss-portal-frame", "Three-tile stone arch with opening doors and soft floor light.", generated: true),
                new RealtimeAssetEntry("world.boss-portal-door", "Boss Portal Door Leaf", "World", "Realtime/World/boss-portal-door", "Mirrored hinged leaves reveal the animated portal interior.", generated: true),
                new RealtimeAssetEntry("ui.coin", "Coin", "UI", "Realtime/UI/coin", "Shared currency icon for every price and money reward.", generated: true),
                new RealtimeAssetEntry("ui.boss-intro-glow", "Boss Intro Glow", "UI", "Realtime/UI/boss-intro-glow", "White glow behind the boss introduction.", generated: true),
                new RealtimeAssetEntry("ui.tier.common", "Common Background", "UI", "Realtime/UI/tier-common", "Dark blue illustration background.", generated: true),
                new RealtimeAssetEntry("ui.tier.rare", "Rare Background", "UI", "Realtime/UI/tier-rare", "Dark purple illustration background.", generated: true),
                new RealtimeAssetEntry("ui.tier.super-rare", "Super Rare Background", "UI", "Realtime/UI/tier-super-rare", "Dark gold illustration background.", generated: true),
                new RealtimeAssetEntry("ui.tier.unique", "Unique Background", "UI", "Realtime/UI/tier-unique", "Dark crimson backdrop for unique boss skills.", generated: true),
                new RealtimeAssetEntry("ui.money", "Money Frame", "UI", "Realtime/UI/money-bar-frame", "Empty ink frame next to Pause; number and separate coin are placed by Unity.", generated: true),
                new RealtimeAssetEntry("fx.arrow", "Enemy Projectile", "VFX", "Realtime/VFX/arrow", "Travelling shot; image points to the right.", "arrow", true),
                new RealtimeAssetEntry("fx.health-loss", "Health Loss Ink", "VFX", "Realtime/UI/health-loss-ink", "Animated at the edge of lost HP; visual only.", generated: true),
            };
            for (int i = 1; i <= RoomGrid.FloorVariants; i++)
                list.Add(new RealtimeAssetEntry("world.floor." + i, "Floor Cell • " + new[] { "Plain", "Small Crack", "Chipped Corner", "Branch Crack", "Broken Patch", "Multiple Cracks" }[i - 1], "World", "Realtime/World/Floors/floor-" + i, "One full square floor cell; same size as a wall block. Seeded variants span rooms and corridors.", "floor", true));
            foreach (var id in new[]
            {
                "start",
                "battle",
                "chest",
                "shop",
                "upgrade",
                "boss",
                "exit",
                "unknown",
                "player",
                "settings",
                "close",
            }

            )
                list.Add(new RealtimeAssetEntry("ui.icon." + id, "UI Icon • " + id, "UI", "Realtime/UI/icon-" + id, "Small hand-drawn HUD, map or button mark.", generated: true));
            foreach (EnemyKind kind in new[]
            {
                EnemyKind.Sweeper,
                EnemyKind.Runner,
                EnemyKind.Archer,
                EnemyKind.Mage,
                EnemyKind.GloomToad,
                EnemyKind.Boss
            }

            )
            {
                var foe = new Foe(kind, new V2(), 1);
                list.Add(new RealtimeAssetEntry("enemy." + kind, foe.Name, "Enemies", "Realtime/Enemies/Sketch/" + kind + "-sheet", "Monochrome hand-ink enemy. Shared-size run and attack frames are in Enemies/Sketch.", "enemy:" + kind, true));
            }

            foreach (var skill in Skills.Catalog())
                list.Add(new RealtimeAssetEntry("skill." + skill.Id, skill.Name, "Skills", SkillIconPath(skill.Id), "Transparent ability silhouette shared by cards and skill slots.", "skill:" + skill.Id, true));
            return list;
        }

        // Tổng quan: Xóa các hình và thông tin cắt ảnh đã lưu khi khởi tạo lại môi trường chạy.
        // Luồng xử lý: Game làm trống hình đơn, các bộ hình chuyển động và thông tin mép ảnh để lần sau lấy lại.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            Cache.Clear();
            FrameCache.Clear();
            trimBounds = null;
        }

        // Tổng quan: Tìm vùng cắt ảnh đã được chuẩn bị sẵn.
        // Luồng xử lý: Lần đầu cần dùng, game đọc danh sách vùng cắt nếu có. Nếu resource có thông tin, game đổi vùng đó theo kích thước texture, giới hạn mép phải và mép trên rồi kiểm tra vùng có chiều rộng, chiều cao lớn hơn 0; nếu không có thì báo không tìm thấy.
        static bool BakedBounds(string resource, Texture2D texture, out Rect bounds)
        {
            if (trimBounds == null)
            {
                trimBounds = new Dictionary<string, TrimEntry>();
                var file = Resources.Load<TextAsset>("Realtime/sprite-trim-bounds");
                if (file)
                {
                    var data = JsonUtility.FromJson<TrimFile>(file.text);
                    if (data?.entries != null)
                        foreach (var entry in data.entries)
                            trimBounds[entry.resource] = entry;
                }
            }

            if (trimBounds.TryGetValue(resource, out var crop))
            {
                int x = Mathf.FloorToInt(crop.x * texture.width), y = Mathf.FloorToInt(crop.y * texture.height);
                int right = Mathf.Min(texture.width, Mathf.CeilToInt((crop.x + crop.width) * texture.width));
                int top = Mathf.Min(texture.height, Mathf.CeilToInt((crop.y + crop.height) * texture.height));
                bounds = new Rect(x, y, right - x, top - y);
                return bounds.width > 0 && bounds.height > 0;
            }

            bounds = default;
            return false;
        }

        // Tổng quan: Tìm hình ảnh theo mã trong danh sách của game.
        // Luồng xử lý: Nếu không có mục id, game không trả hình. Nếu mục đó là hình quái và nhận diện được loại quái, game lấy hình đầu trong bộ chuyển động; những mục khác được lấy theo đường dẫn ảnh của chúng.
        // Dùng từ các thư mục ArenaView, Gold, Shared, Skills, Stations.
        // Gọi Get trong EnemyAnimationBank.cs.
        public static Sprite ById(string id)
        {
            var entry = All.Find(e => e.Id == id);
            if (entry == null)
                return null;
            if (entry.Kind.StartsWith("enemy:") && System.Enum.TryParse(entry.Kind.Substring(6), out EnemyKind kind))
                return EnemyAnimationBank.Get(kind)?.Sprites[0];
            return Sprite(entry.Resource);
        }

        // Tổng quan: Lấy toàn bộ một ảnh làm một hình.
        // Luồng xử lý: Game yêu cầu một hình từ resource; nếu có kết quả thì lấy hình đầu, nếu không thì không trả hình.
        // Dùng từ các thư mục Stations.
        public static Sprite FullSprite(string resource)
        {
            var frames = Frames(resource, 1);
            return frames.Length > 0 ? frames[0] : null;
        }

        // Tổng quan: Chia một ảnh thành các hình chuyển động và tùy chọn căn cùng kích thước.
        // Luồng xử lý: Game dùng lại bộ hình đã lưu nếu còn hợp lệ; nếu không tìm được ảnh hoặc columns không phù hợp thì trả danh sách trống. Game chia ảnh thành các phần bằng nhau; khi trimCommon được chọn và ảnh cho phép đọc, game tìm vùng nhìn thấy cùng vị trí chân của từng hình để căn chung, và dừng nếu có hình không có phần đủ rõ. Cuối cùng game tạo các hình và lưu lại.
        // Dùng từ các thư mục ArenaView, Stations.
        public static Sprite[] Frames(string resource, int columns, bool trimCommon = false)
        {
            string key = resource + "#" + columns + (trimCommon ? "#common" : "");
            if (FrameCache.TryGetValue(key, out var frames) && frames.Length > 0 && frames[0] && frames[0].texture)
                return frames;
            var texture = Resources.Load<Texture2D>(resource);
            if (!texture || columns < 1 || texture.width < columns)
                return System.Array.Empty<Sprite>();
            int cellWidth = texture.width / columns;
            var crops = new Rect[columns];
            for (int i = 0; i < columns; i++)
                crops[i] = new Rect(i * cellWidth, 0, cellWidth, texture.height);
            if (trimCommon && texture.isReadable)
            {
                var pixels = texture.GetPixels32();
                var feet = new Vector2[columns];
                float left = 0, right = 0, top = 0;
                for (int frame = 0; frame < columns; frame++)
                {
                    int minX = cellWidth, minY = texture.height, maxX = -1, maxY = -1;
                    for (int y = 0; y < texture.height; y++)
                        for (int x = 0; x < cellWidth; x++)
                            if (pixels[y * texture.width + frame * cellWidth + x].a > 160)
                            {
                                minX = Mathf.Min(minX, x);
                                maxX = Mathf.Max(maxX, x);
                                minY = Mathf.Min(minY, y);
                                maxY = Mathf.Max(maxY, y);
                            }

                    if (maxX < 0)
                        return System.Array.Empty<Sprite>();
                    int footLeft = cellWidth, footRight = 0;
                    for (int y = minY; y <= Mathf.Min(minY + 20, maxY); y++)
                        for (int x = minX; x <= maxX; x++)
                            if (pixels[y * texture.width + frame * cellWidth + x].a > 160)
                            {
                                footLeft = Mathf.Min(footLeft, x);
                                footRight = Mathf.Max(footRight, x);
                            }

                    feet[frame] = new Vector2((footLeft + footRight) * .5f, minY);
                    left = Mathf.Min(left, minX - feet[frame].x);
                    right = Mathf.Max(right, maxX - feet[frame].x + 1);
                    top = Mathf.Max(top, maxY - minY + 1);
                }

                for (int i = 0; i < columns; i++)
                    crops[i] = new Rect(i * cellWidth + feet[i].x + left, feet[i].y, right - left, top);
            }

            frames = new Sprite[columns];
            for (int i = 0; i < columns; i++)
                frames[i] = UnityEngine.Sprite.Create(texture, crops[i], new Vector2(.5f, 0), 100);
            FrameCache[key] = frames;
            return frames;
        }

        // Tổng quan: Lấy một hình ảnh và cắt bớt phần trong suốt khi có thể.
        // Luồng xử lý: Game dùng lại hình đã lưu nếu còn hợp lệ; nếu không có ảnh thì trả trống. Nếu có vùng cắt chuẩn bị sẵn, game dùng vùng đó; nếu ảnh không cho phép đọc thì dùng cả ảnh và ghi cảnh báo. Với ảnh đọc được, game tìm phần đủ rõ, cắt theo mép phần đó và lưu hình; nếu không có phần đủ rõ thì không trả hình.
        // Dùng từ các thư mục ArenaView, Boss, BossPortal, CardRewards, Dungeon, Hud, Map, Melee, Menus, PlayerMovement, Shared, Shop, Skills, Stations.
        // Tổng quan: Lấy icon nền trong từ mã kỹ năng, kể cả khi lá có mã bản sao nối sau.
        public static string SkillIconPath(string id) => "Realtime/SkillIcons/" + Skills.BaseId(id);

        public static Sprite SkillIcon(string id) =>
            FullSprite(SkillIconPath(id)) ?? Sprite("Realtime/Skills/" + Skills.BaseId(id));

        public static Sprite Sprite(string resource)
        {
            if (Cache.TryGetValue(resource, out var found))
            {
                if (found && found.texture)
                    return found;
                Cache.Remove(resource);
            }

            var texture = Resources.Load<Texture2D>(resource);
            if (!texture)
                return null;
            if (BakedBounds(resource, texture, out var crop))
            {
                found = UnityEngine.Sprite.Create(texture, crop, new Vector2(.5f, .5f), 100);
                Cache[resource] = found;
                return found;
            }

            if (!texture.isReadable)
            {
                found = UnityEngine.Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100);
                Cache[resource] = found;
                Debug.LogWarning("Unreadable asset uses untrimmed preview: " + resource);
                return found;
            }

            int minX = texture.width, minY = texture.height, maxX = -1, maxY = -1;
            var data = texture.GetPixels32();
            for (int y = 0; y < texture.height; y++)
                for (int x = 0; x < texture.width; x++)
                    if (data[y * texture.width + x].a > 24)
                    {
                        minX = Mathf.Min(minX, x);
                        minY = Mathf.Min(minY, y);
                        maxX = Mathf.Max(maxX, x);
                        maxY = Mathf.Max(maxY, y);
                    }

            if (maxX < 0)
                return null;
            found = UnityEngine.Sprite.Create(texture, new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1), new Vector2(.5f, .5f), 100);
            Cache[resource] = found;
            return found;
        }
    }
}
