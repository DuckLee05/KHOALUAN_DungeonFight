// ============================================================================
// CHỨC NĂNG: PHÒNG, HÀNH LANG VÀ TẦNG
// ============================================================================

using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
using System;
using System.Collections.Generic;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        bool roomCleared;

        const int ChestGold = 40;

        ArenaRng lootRng;

        readonly Dictionary<string, RoomTemplateData> templates = new Dictionary<string, RoomTemplateData>();

        readonly Dictionary<string, int> upgrades = new Dictionary<string, int>();

        RunMap runMap;

        RoomNode currentNode;

        RoomTemplateData activeTemplate;

        int runShield;

        uint runSeed;

        int chainIndex, unlockedSlots = 4, maxHp = 26;

        bool inCorridor;

        int corridorSource, corridorTarget;

        DoorSide corridorDirection;

        DoorSide? entrySide;

        V2 sceneOrigin;

        V2? pendingWorldPosition;

        RunMap geometryMap;

        RunWorldGeometry runWorld;

        ArenaBattle arrivingPlayer;

        V2 arrivingOrigin;

        RectTransform stationRoot;

        Text interactionText;

        RunMap preparedMap;

        readonly Dictionary<int, RoomTemplateData> preparedTemplates = new Dictionary<int, RoomTemplateData>();


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chuẩn bị số ô kỹ năng và cách chọn vàng rơi cho trận hiện tại.
        // Luồng xử lý: Game đưa số ô đã mở vào battle và tạo nguồn chọn ngẫu nhiên vàng rơi theo thông tin phòng.
        // Gọi ArenaRng trong ArenaTypes.cs.
        void ConfigureEncounterProgression()
        {
            battle.UnlockedSkillSlots = unlockedSlots;
            lootRng = new ArenaRng(CombatSeedFor(room) ^ 0x243f6a88u);
        }

        // Tổng quan: Tải các mẫu phòng được chuẩn bị sẵn.
        // Luồng xử lý: Game xóa danh sách mẫu cũ rồi đọc từng mẫu trong thư mục phòng. Mẫu thiếu thông tin cần thiết hoặc trùng mã bị bỏ qua và ghi lỗi; mẫu hợp lệ được lưu để dùng.
        void LoadTemplates()
        {
            templates.Clear();
            foreach (var asset in Resources.LoadAll<TextAsset>("Realtime/Rooms"))
            {
                try
                {
                    var parsed = JsonUtility.FromJson<RoomTemplateData>(asset.text);
                    if (parsed == null || string.IsNullOrWhiteSpace(parsed.id) || parsed.objects == null || templates.ContainsKey(parsed.id))
                        throw new InvalidOperationException("Invalid or duplicate room ID");
                    templates.Add(parsed.id, parsed);
                }
                catch (Exception e)
                {
                    Debug.LogError("Room template " + asset.name + ": " + e.Message);
                }
            }
        }

        // Tổng quan: Lấy và chuẩn bị mẫu cho một phòng trên bản đồ hiện tại.
        // Luồng xử lý: Nếu bản đồ đã đổi, game bỏ các mẫu đã chuẩn bị trước đó. Nếu phòng node đã có mẫu chuẩn bị thì dùng lại; nếu không, game lấy mẫu theo mã hoặc dùng mẫu dự phòng, điều chỉnh quái theo tầng và chuẩn bị địa hình rồi ghi nhớ.
        // Gọi Fallback trong RoomContent.cs.
        // Gọi ForChain trong RoomGrid.cs.
        // Gọi Prepare trong RoomTerrain.cs.
        RoomTemplateData Template(RoomNode node)
        {
            if (preparedMap != runMap)
            {
                preparedMap = runMap;
                preparedTemplates.Clear();
            }

            if (preparedTemplates.TryGetValue(node.id, out var ready))
                return ready;
            var source = templates.TryGetValue(node.templateId ?? "", out var value) ? value : RoomTemplateData.Fallback(node.type);
            ready = RoomTerrain.Prepare(EncounterProgression.ForChain(source, node.chain, CombatSeedFor(node.id)), CombatSeedFor(node.id) ^ 0xa4093822u, true);
            preparedTemplates.Add(node.id, ready);
            return ready;
        }

        // Tổng quan: Tạo giá trị bắt đầu cho việc chọn ngẫu nhiên trong một phòng.
        // Luồng xử lý: Game kết hợp runSeed, chainIndex và roomId; cùng các thông tin này sẽ cho cùng kết quả.
        uint CombatSeedFor(int roomId) => runSeed ^ ((uint)chainIndex + 1) * 0x9e3779b9u ^ ((uint)roomId + 1) * 0x85ebca6bu;

        // Tổng quan: Chuẩn bị hình dạng chung của các phòng và hành lang trên bản đồ.
        // Luồng xử lý: Nếu chưa có bản đồ, game bỏ thông tin khu vực cũ. Nếu đã chuẩn bị cho đúng bản đồ hiện tại thì giữ lại; nếu chưa, game tạo lại khu vực từ bản đồ và các mẫu phòng.
        // Gọi RunWorldGeometry trong RunWorldGeometry.cs.
        void EnsureWorldGeometry()
        {
            if (runMap == null)
            {
                runWorld = null;
                geometryMap = null;
                return;
            }

            if (geometryMap == runMap && runWorld != null)
                return;
            runWorld = new RunWorldGeometry(runMap, Template);
            geometryMap = runMap;
        }

        // Tổng quan: Đặt người chơi vào khu vực mới và giữ trạng thái khi đi giữa các phòng.
        // Luồng xử lý: Game gắn khu vực chung vào trận. Nếu có người chơi từ phòng trước, game chuyển trạng thái và vị trí sang phòng mới; nếu không mà có vị trí đang chờ, game đặt người chơi theo vị trí đó.
        // Gọi SetWorld, CarryPlayerFrom trong ArenaBattle.Rooms.cs.
        void RestoreTraversal()
        {
            EnsureWorldGeometry();
            battle.SetWorld(runWorld, sceneOrigin);
            if (arrivingPlayer != null)
            {
                battle.CarryPlayerFrom(arrivingPlayer, arrivingOrigin, sceneOrigin);
                arrivingPlayer = null;
                pendingWorldPosition = null;
            }
            else if (pendingWorldPosition.HasValue)
            {
                battle.Player = pendingWorldPosition.Value - sceneOrigin;
                pendingWorldPosition = null;
            }
        }

        // Tổng quan: Chuẩn bị một lượt chơi mới.
        // Luồng xử lý: Game xóa trạng thái lượt cũ, đặt máu đầy, vàng và giáp về 0, mở bốn ô kỹ năng và bắt đầu tầng đầu. Sau đó game tạo cách chọn ngẫu nhiên, tải mẫu phòng, tạo bản đồ, chọn một lá khởi đầu rồi chuẩn bị giao diện trận.
        // Gọi ClearPresentation trong ActionGame.Presentation.cs.
        // Gọi HideCardRevealView trong ActionGame.CardAcquisition.cs.
        // Gọi Generate trong RoomContent.cs.
        // Gọi ResetMoneyCounter trong ActionGame.GoldHud.cs.
        // Gọi RenderHud trong ActionGame.Hud.cs.
        // Gọi SetGameplayVisible trong ActionGame.ScreenHelpers.cs.
        // Gọi ArenaRng, Next trong ArenaTypes.cs.
        // Gọi MaxHealth trong PlayerSkills.cs.
        // Gọi ForPlayer trong SkillCatalog.cs.
        // Gọi Initial trong SkillEquipment.cs.
        void NewActionRun()
        {
            cardAcquiring = false;
            cardRevealVersion++;
            HideCardRevealView();
            battle = null;
            loadout = null;
            ultimate = null;
            claimedUltimates.Clear();
            currentNode = null;
            inCorridor = false;
            arrivingPlayer = null;
            pool.Clear();
            upgrades.Clear();
            loadout = SkillEquipment.Initial(pool);
            deckSelectedSkill = null;
            hp = maxHp = PlayerSkills.MaxHealth();
            gold = 0;
            runShield = 0;
            ResetMoneyCounter();
            unlockedSlots = 4;
            chainIndex = 0;
            runSeed = (uint)DateTime.UtcNow.Ticks;
            pendingWorldPosition = null;
            rollRng = new ArenaRng(runSeed ^ 0x7f4a7c15u);
            rewardRng = new ArenaRng(runSeed ^ 0x9e3779b9u);
            shopRng = new ArenaRng(runSeed ^ 0x85ebca6bu);
            roomRng = new ArenaRng(runSeed ^ 0x6a09e667u);
            LoadTemplates();
            runMap = RunMapGenerator.Generate(runSeed, chainIndex, templates.Values.ToArray());
            EnsureWorldGeometry();
            page = Page.Battle;
            paused = false;
            transitioning = false;
            ClearPresentation();
            menuRoot.gameObject.SetActive(false);
            SetGameplayVisible(false);
            RenderHud();
        }

        // Tổng quan: Chuẩn bị để vào phòng hiện tại trên bản đồ.
        // Luồng xử lý: Game đóng các bảng liên quan, đánh dấu phòng đã ghé, lấy mẫu và hình dạng phòng, kiểm tra lại trang bị rồi bắt đầu phòng. Sau đó game ghi điểm lưu của lượt chơi.
        // Gọi ClearPresentation trong ActionGame.Presentation.cs.
        // Gọi NodeGeometry trong ActionGame.WorldRendering.cs.
        // Gọi IsCombat trong RoomContent.cs.
        // Gọi RoomOffset trong RunWorldLayout.cs.
        // Gọi SaveRunCheckpoint trong ActionGame.Save.cs.
        // Gọi SetGameplayVisible trong ActionGame.ScreenHelpers.cs.
        // Gọi Normalize, Initial trong SkillEquipment.cs.
        void EnterCurrentRoom()
        {
            menuRoot.gameObject.SetActive(false);
            SetGameplayVisible(true);
            flowVersion++;
            ClearPresentation(renderedMap == runMap);
            paused = false;
            transitioning = false;
            rolling = false;
            battle = null;
            settingsOpen = false;
            shopOpen = false;
            inCorridor = false;
            currentNode = runMap.Current;
            room = currentNode.id;
            currentNode.visited = true;
            activeTemplate = Template(currentNode);
            EnsureWorldGeometry();
            roomGeometry = NodeGeometry(currentNode);
            sceneOrigin = RunWorldLayout.RoomOffset(currentNode);
            bool firstFight = (RoomCombat.IsCombat(currentNode.type)) && !currentNode.cleared;
            roomCleared = currentNode.cleared || !firstFight;
            loadout = SkillEquipment.Normalize(loadout ?? SkillEquipment.Initial(pool), pool, unlockedSlots);
            StartCurrentRoom();
            SaveRunCheckpoint();
        }

        // Tổng quan: Tạo trận và hình ảnh của phòng hiện tại.
        // Luồng xử lý: Nếu rolling đang bật, game chưa bắt đầu. Nếu không, game chọn nhạc, tạo trận với máu và trang bị hiện có, đặt người chơi tại lối vào hoặc khôi phục trạng thái đi lại. Game đặt trạm nếu có, dựng phòng và nhân vật, cập nhật giao diện; phòng boss chưa dọn sẽ bắt đầu phần giới thiệu boss.
        // Gọi CreateActors, RenderArena trong ActionGame.ActorRendering.cs.
        // Gọi ClearPresentation trong ActionGame.Presentation.cs.
        // Gọi PlayMusic trong GameAudio.cs.
        // Gọi StartBossIntroIfNeeded trong ActionGame.BossIntro.cs.
        // Gọi DrawRoom trong ActionGame.WorldRendering.cs.
        // Gọi StopAtEncounterEntry, SetStation trong ArenaBattle.Rooms.cs.
        // Gọi IsCombat trong RoomContent.cs.
        // Gọi HasSolid, Solid trong RoomGrid.cs.
        // Gọi ArenaBattle trong ArenaBattle.cs.
        // Gọi RenderHud trong ActionGame.Hud.cs.
        // Gọi CancelPlayerDeath trong ActionGame.PlayerDeath.cs.
        // Gọi V2 trong ArenaTypes.cs.
        // Gọi Clear trong UiFactory.cs.
        // Gọi DrawStation trong ActionGame.RoomInteractions.cs.
        void StartCurrentRoom()
        {
            if (rolling)
                return;
            if (gameAudio)
                gameAudio.PlayMusic(currentNode.type == RoomType.Boss ? "boss" : "dungeon");
            CancelPlayerDeath();
            mapOpen = false;
            UiFactory.Clear(overlay);
            page = Page.Battle;
            paused = false;
            settingsOpen = false;
            shopOpen = false;
            transitioning = false;
            battle = new ArenaBattle(room, loadout, ultimate, hp, roomGeometry, activeTemplate, upgrades, maxHp, CombatSeedFor(room), currentNode.cleared);
            if (arrivingPlayer == null && !pendingWorldPosition.HasValue && entrySide.HasValue)
            {
                var c = roomGeometry.Center;
                const float margin = .85f;
                battle.Player = entrySide.Value == DoorSide.West ? new V2(roomGeometry.Left + margin, c.Y) : entrySide.Value == DoorSide.East ? new V2(roomGeometry.Right - margin, c.Y) : entrySide.Value == DoorSide.North ? new V2(c.X, roomGeometry.Top + margin) : new V2(c.X, roomGeometry.Bottom - margin);
            }

            battle.Shield = runShield;
            ConfigureEncounterProgression();
            RestoreTraversal();
            if (!currentNode.cleared && (RoomCombat.IsCombat(currentNode.type)))
                battle.StopAtEncounterEntry();
            if (RoomStations.HasSolid(currentNode))
                battle.SetStation(RoomStations.Solid(currentNode, roomGeometry));
            ClearPresentation(renderedMap == runMap);
            DrawRoom();
            CreateActors();
            DrawStation();
            RenderHud();
            RenderArena();
            if (currentNode.type == RoomType.Boss && !currentNode.cleared)
                StartBossIntroIfNeeded();
        }

        // Tổng quan: Đánh dấu phòng hiện tại đã dọn và chuẩn bị phần thưởng.
        // Luồng xử lý: Nếu đang ở hành lang, không có phòng hoặc phòng đã dọn thì game dừng. Với phòng boss, game mở thêm hai ô kỹ năng đến tối đa tám; sau đó game đánh dấu đã dọn, giữ máu hiện tại, đặt rương nếu phòng có thưởng rương, cập nhật hình và giao diện rồi chờ để lưu.
        // Gọi RefreshWorldPreviews trong ActionGame.WorldRendering.cs.
        // Gọi SetChest trong ArenaBattle.Rooms.cs.
        // Gọi RenderHud trong ActionGame.Hud.cs.
        // Gọi DrawStation trong ActionGame.RoomInteractions.cs.
        void CompleteCurrentRoom()
        {
            if (inCorridor || currentNode == null || currentNode.cleared)
                return;
            if (currentNode.type == RoomType.Boss)
            {
                unlockedSlots = Math.Min(8, unlockedSlots + 2);
                battle.UnlockedSkillSlots = unlockedSlots;
            }

            currentNode.cleared = true;
            roomCleared = true;
            if (RoomCombat.IsCombat(currentNode.type))
                ShowRoomClearNotice();
            hp = battle.Hp;
            battle.SetChest(RoomStations.HasChest(currentNode), currentNode.type == RoomType.Boss);
            RefreshWorldPreviews();
            DrawStation();
            RenderHud();
            StartCoroutine(SaveAfterRewardAppears(battle));
        }

        // Tổng quan: Lưu lượt chơi sau khi phần thưởng của phòng xuất hiện.
        // Luồng xử lý: Game chờ qua một khung hình rồi chỉ ghi điểm lưu nếu trận hiện tại vẫn là completedBattle.
        // Gọi SaveRunCheckpoint trong ActionGame.Save.cs.
        System.Collections.IEnumerator SaveAfterRewardAppears(ArenaBattle completedBattle)
        {
            yield return null;
            if (battle == completedBattle)
                SaveRunCheckpoint();
        }

        // Tổng quan: Bắt đầu xử lý khi phòng được dọn xong.
        // Luồng xử lý: Game chuyển sang bước hoàn tất phòng hiện tại.
        void OnRoomCleared()
        {
            CompleteCurrentRoom();
        }

        // Tổng quan: Bắt đầu một lượt chơi mới qua cảnh cửa.
        // Luồng xử lý: Game bắt đầu cảnh cửa đóng; khi đến bước đổi khu vực, game tạo lượt mới, xóa phía cửa đi vào và vào phòng đầu.
        // Gọi HideDefeatScreen trong ActionGame.Defeat.cs và StartDoorTransition trong ActionGame.Cinematics.cs.
        void NewRun()
        {
            HideDefeatScreen();
            StartDoorTransition(() =>
            {
                NewActionRun();
                entrySide = null;
                EnterCurrentRoom();
            }, new Vector2(960, 540));
        }
    }
}
