// ============================================================================
// CHỨC NĂNG: HIỂN THỊ KHU VỰC VÀ NHÂN VẬT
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
        Image hero, heroWeapon, heroOffhandWeapon, heroShadow, heroFlash, aimCursor;

        Sprite heroSprite, circle, wallTile, wallFront, gateClosed, gateClosedFront, floorArt;

        Sprite[] bloodFrames;




        bool heroFacingLeft;

        RectTransform roomLayer, backWallLayer, worldPreviewLayer, wallLayer;

        RunMap renderedMap;

        readonly Dictionary<Vector2Int, int> floorCells = new Dictionary<Vector2Int, int>();

        readonly Dictionary<DoorSide, Image> doorViews = new Dictionary<DoorSide, Image>();

        readonly Dictionary<int, Dictionary<DoorSide, List<Image>>> allGateViews = new Dictionary<int, Dictionary<DoorSide, List<Image>>>();

        readonly List<WorldCellSpec> plannedWorldCells = new List<WorldCellSpec>();

        readonly Dictionary<Vector2Int, WorldCellSpec> renderedWorldCells = new Dictionary<Vector2Int, WorldCellSpec>();

        readonly Dictionary<Vector2Int, Image> renderedWorldFronts = new Dictionary<Vector2Int, Image>();

        readonly Dictionary<int, RectTransform> worldPreviewRooms = new Dictionary<int, RectTransform>();

        readonly Dictionary<int, RectTransform> worldPreviewEnemies = new Dictionary<int, RectTransform>();

        readonly Dictionary<int, GameObject> worldPreviewStations = new Dictionary<int, GameObject>();

        readonly Dictionary<Image, Vector2Int> gateCellKeys = new Dictionary<Image, Vector2Int>();

        struct WorldCellSpec
        {

            // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
            public Vector2 Center;

            public int NodeId;

            public DoorSide Side;

            public bool Gate, Open, BehindActor;
        }

        const int GateCells = 4;

        const float HeroWidth = 94, HeroHeight = 120, WallFrontHeight = HeroHeight * .4f;

        // Tổng quan: Cho biết kích thước hiển thị của một ô tường.
        // Luồng xử lý: Game lấy kích thước ô trong phòng nhân với Unit để đổi sang kích thước trên màn hình.
        static float WallCellPixels => RoomGeometry.WallCellSize * Unit;

        readonly Dictionary<Foe, RectTransform> foeViews = new Dictionary<Foe, RectTransform>();

        readonly Dictionary<Foe, Image> foeBodies = new Dictionary<Foe, Image>();

        readonly Dictionary<Foe, Image> foeFlashes = new Dictionary<Foe, Image>();

        readonly Dictionary<Foe, V2> foeLastPositions = new Dictionary<Foe, V2>();

        readonly List<RectTransform> actorDepthOrder = new List<RectTransform>();

        readonly List<RectTransform> actorDepthBuffer = new List<RectTransform>();

        readonly Dictionary<RectTransform, float> wallDepth = new Dictionary<RectTransform, float>();

        readonly Dictionary<Transform, List<RectTransform>> obstacleGroups = new Dictionary<Transform, List<RectTransform>>();

        System.Comparison<RectTransform> depthComparison;

        int actorDepthReorders;

        readonly Dictionary<int, Image> shotViews = new Dictionary<int, Image>();

        readonly List<int> expiredShotIds = new List<int>();


        readonly HashSet<int> liveProjectileIds = new HashSet<int>();

        readonly Stack<Image>[] enemyShotPools =
        {
            new Stack<Image>(),
            new Stack<Image>(),
            new Stack<Image>(),
            new Stack<Image>()
        };

        readonly Dictionary<int, int> shotKinds = new Dictionary<int, int>();


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị khu vực hiển thị trận đấu và các hình cơ bản.
        // Luồng xử lý: Game tạo các lớp sàn, tường, phòng lân cận, nhân vật và hiệu ứng. Sau đó game tải hình nhân vật, máu, sàn, tường và cửa, chuẩn bị vệt lướt cùng chuyển động boss và tải trước hình vũ khí, hiệu ứng.
        // Gọi PrepareBirdMotion trong ActionGame.BossMotion.cs.
        // Gọi WallTop, WallFront, ClosedTop, ClosedFront trong WorldBlockArt.cs.
        // Gọi PrepareDashTrail trong ActionGame.DashTrail.cs.
        // Gọi CircleSprite trong ActionGame.WorldViewTools.cs.
        // Gọi Frames, Sprite trong RealtimeAssets.cs.
        // Gọi Rect trong UiFactory.cs.
        void BuildArena()
        {
            _ = MeleeGlowGraphic.ContactTexture;
            board = UiFactory.Rect("Open arena", root, BoardX, BoardY, ArenaBattle.Width * Unit, ArenaBattle.Height * Unit);
            board.gameObject.AddComponent<Canvas>();
            roomLayer = UiFactory.Rect("Persistent floors and decals", board, 0, 0, ArenaBattle.Width * Unit, ArenaBattle.Height * Unit);
            roomLayer.gameObject.AddComponent<Canvas>();
            backWallLayer = UiFactory.Rect("North walls behind actors", board, 0, 0, ArenaBattle.Width * Unit, ArenaBattle.Height * Unit);
            worldPreviewLayer = UiFactory.Rect("Preloaded neighbouring room contents", board, 0, 0, ArenaBattle.Width * Unit, ArenaBattle.Height * Unit);
            worldPreviewLayer.gameObject.AddComponent<Canvas>();
            actors = UiFactory.Rect("Actors", board, 0, 0, ArenaBattle.Width * Unit, ArenaBattle.Height * Unit);
            actors.gameObject.AddComponent<Canvas>();
            wallLayer = UiFactory.Rect("Walls in front of actors", board, 0, 0, ArenaBattle.Width * Unit, ArenaBattle.Height * Unit);
            arenaFx = UiFactory.Rect("Arena FX", board, 0, 0, ArenaBattle.Width * Unit, ArenaBattle.Height * Unit);
            arenaFx.gameObject.AddComponent<Canvas>();
            circle = CircleSprite();
            bloodFrames = RealtimeAssets.Frames("Realtime/Hero/blood-splat-strip", 3);
            heroSprite = NinjaSprites.Get(NinjaSprites.Idle);
            floorArt = RealtimeAssets.Sprite("Realtime/World/ink-floor");
            wallTile = WorldBlockArt.WallTop();
            wallFront = WorldBlockArt.WallFront();
            gateClosed = WorldBlockArt.ClosedTop();
            gateClosedFront = WorldBlockArt.ClosedFront();
            PrepareDashTrail();
            PrepareBirdMotion();
            foreach (var entry in RealtimeAssets.All)
                if (entry.Category == "VFX" || entry.Category == "Weapons")
                    RealtimeAssets.Sprite(entry.Resource);
        }

        // Tổng quan: Dọn hình ảnh và thông tin hiển thị của trận trước khi dựng lại.
        // Luồng xử lý: Game dọn phản hồi, hiệu ứng, vệt lướt, trạm và thông tin nhân vật, đạn đang hiển thị. Nếu preserveWorld được chọn, game giữ lại các lớp phòng và chỉ dọn nhân vật tạm thời; nếu không, game còn xóa các lớp thế giới, hình quái được giữ lại và thông tin nhân vật để dựng mới.
        // Gọi ClearTransientActors trong ActionGame.ActorRendering.cs.
        // Gọi ClearBirdMotion trong ActionGame.BossMotion.cs.
        // Gọi ClearBossPortal trong ActionGame.BossPortal.cs.
        // Gọi ClearPreparedBossChest trong ActionGame.ChestRewards.cs.
        // Gọi ClearCombatFeedback trong ActionGame.CombatFeedback.cs.
        // Gọi ClearEnemyViewPool trong ActionGame.EnemyViewPool.cs.
        // Gọi ClearHealthLossInk trong ActionGame.Hud.cs.
        // Gọi ClearMeleeImpacts trong ActionGame.MeleeImpacts.cs.
        // Gọi ClearDashTrail trong ActionGame.DashTrail.cs.
        // Gọi Clear trong UiFactory.cs.
        // Gọi ClearPlayerFeedback trong ActionGame.PlayerFeedback.cs.
        void ClearPresentation(bool preserveWorld = false)
        {
            ResetUltimatePresentation();
            ClearPlayerFeedback(preserveWorld);
            ClearBossPortal();
            ClearPreparedBossChest();
            ClearCombatFeedback();
            ClearHealthLossInk();
            if (!preserveWorld)
                ClearEnemyViewPool();
            foreach (var pool in enemyShotPools)
                pool.Clear();
            shotKinds.Clear();
            ClearDashTrail();
            ClearBirdMotion();
            ClearDualBladeEffects();
            ClearMeleeImpacts();
            ClearSpecialCardViews();
            ResetShadowResidue();
            groundLootViews.Clear();
            if (stationRoot)
            {
                wallDepth.Remove(stationRoot);
                stationRoot.gameObject.SetActive(false);
                Destroy(stationRoot.gameObject);
            }

            stationRoot = null;
            stationArt = null;
            shopSelection = -1;
            forgeTalking = false;
            if (arenaFx)
                UiFactory.Clear(arenaFx);
            if (combatFx)
                UiFactory.Clear(combatFx);
            contactGlowLayer = contactBodyLayer = fxWeaponLayer = fxGlowLayer = fxBodyLayer = null;
            if (actors)
            {
                if (preserveWorld)
                    ClearTransientActors();
                else
                    UiFactory.Clear(actors);
            }

            if (!preserveWorld && roomLayer)
            {
                UiFactory.Clear(roomLayer);
                UiFactory.Clear(backWallLayer);
                UiFactory.Clear(worldPreviewLayer);
                UiFactory.Clear(wallLayer);
                renderedMap = null;
                shopFloorViews.Clear();
                allGateViews.Clear();
                plannedWorldCells.Clear();
                renderedWorldCells.Clear();
                renderedWorldFronts.Clear();
                gateCellKeys.Clear();
                worldPreviewRooms.Clear();
                worldPreviewEnemies.Clear();
                worldPreviewStations.Clear();
            }

            if (!preserveWorld)
            {
                wallDepth.Clear();
                obstacleGroups.Clear();
                hero = null;
                heroWeapon = null;
                heroOffhandWeapon = null;
                heroShadow = null;
                heroFlash = null;
            }

            if (!preserveWorld)
            {
            }

            foeViews.Clear();
            foeBodies.Clear();
            foeFlashes.Clear();
            foeLastPositions.Clear();
            actorDepthOrder.Clear();
            actorDepthBuffer.Clear();
            foeHealth.Clear();
            foeIntents.Clear();
            shotViews.Clear();
            expiredShotIds.Clear();
            doorViews.Clear();
        }
    }
}
