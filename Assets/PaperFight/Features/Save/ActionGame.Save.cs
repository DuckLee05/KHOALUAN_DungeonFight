// ============================================================================
// CHỨC NĂNG: LƯU VÀ TẢI LƯỢT CHƠI
// ============================================================================

using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using PaperFight.Realtime;
using UnityEngine;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        [Serializable]
        sealed class UpgradeSave
        {

            // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
            public string id;

            public int rank;
        }

        [Serializable]
        sealed class PlayerRunSave
        {

            // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
            public int version = 2;

            public uint seed, rollState, rewardState, shopState, roomState;

            public int entrySide = -1;

            public float worldTime;

            public int floor, room, hp, maxHp, gold, shield, unlockedSlots;

            public RunMap map;

            public List<string> cards;

            public string[] equipment;

            public string ability;

            public List<string> claimedUltimates;

            public List<UpgradeSave> upgrades;
        }

        // Tổng quan: Cho biết nơi lưu dữ liệu lượt chơi trên máy.
        // Luồng xử lý: Game đặt tên tệp lượt chơi trong thư mục dữ liệu lưu của ứng dụng.
        string RunSavePath => Path.Combine(Application.persistentDataPath, "dungeon-fight-player-run-v2.json");


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Kiểm tra trên máy có tệp lưu lượt chơi không.
        // Luồng xử lý: Game xem tại RunSavePath có tệp hay không; bước này chưa kiểm tra nội dung tệp.
        bool HasRunSave() => File.Exists(RunSavePath);

        // Tổng quan: Ghi lại trạng thái lượt chơi để có thể tiếp tục sau.
        // Luồng xử lý: Game không lưu khi chưa có bản đồ, đang ở hành lang hoặc ở màn hình chính, thắng hay thua. Nếu được lưu, game ghi tầng, phòng, bản đồ, máu, giáp, vàng, bài, trang bị, chiêu cuối đã nhận, nâng cấp và trạng thái chọn ngẫu nhiên; nếu ghi gặp lỗi, game ghi cảnh báo.
        // Gọi IsUltimate trong SkillCatalog.cs.
        // Gọi ClaimedUltimates trong ActionGame.ChestRewards.cs.
        void SaveRunCheckpoint()
        {
            if (runMap == null || inCorridor || page == Page.Menu || page == Page.Victory || page == Page.Defeat)
                return;
            try
            {
                var data = new PlayerRunSave
                {
                    seed = runSeed,
                    rollState = rollRng?.State ?? 1,
                    rewardState = rewardRng?.State ?? 1,
                    shopState = shopRng?.State ?? 1,
                    roomState = roomRng?.State ?? 1,
                    entrySide = entrySide.HasValue ? (int)entrySide.Value : -1,
                    worldTime = runWorld?.Time ?? 0,
                    floor = chainIndex,
                    room = runMap.current,
                    hp = battle?.Hp ?? hp,
                    maxHp = maxHp,
                    gold = gold,
                    shield = battle?.Shield ?? runShield,
                    unlockedSlots = unlockedSlots,
                    map = runMap,
                    cards = new List<string>(pool),
                    equipment = loadout,
                    ability = ultimate,
                    claimedUltimates = ClaimedUltimates().Where(Skills.IsUltimate).Distinct().ToList(),
                    upgrades = upgrades.Select(p => new UpgradeSave { id = p.Key, rank = p.Value }).ToList()
                };
                File.WriteAllText(RunSavePath, JsonUtility.ToJson(data));
            }
            catch (Exception e)
            {
                Debug.LogWarning(e.Message);
            }
        }

        // Tổng quan: Khôi phục từng lá và chuyển lượt lưu cũ từ mã loại sang mã bản sao.
        // Luồng xử lý: Ghép từng ô cũ với một lá chưa dùng. Cấp nâng cũ chỉ chuyển cho một lá
        // cùng loại, ưu tiên lá đã trang bị. Khôi phục các thẻ boss từng nhận từ lịch sử.
        void RestoreCardCopies(PlayerRunSave save)
        {
            pool.Clear();
            foreach (string id in save.cards)
            {
                var skill = Skills.Get(id);
                if (SupportPickup.IsPickup(skill))
                {
                    // Chuyển các lá hỗ trợ còn nằm trong lượt lưu cũ thành giáp/hồi máu ngay.
                    hp = Math.Min(maxHp, hp + skill.Heal);
                    runShield += skill.Shield;
                    continue;
                }
                pool.Add(Skills.BaseId(id) == id || pool.Contains(id) ? Skills.NewCopy(id) : id);
            }

            claimedUltimates.Clear();
            claimedUltimates.UnionWith((save.claimedUltimates ?? new List<string>()).Where(Skills.IsUltimate).Select(Skills.BaseId));
            claimedUltimates.UnionWith(runMap.nodes.Where(n => n.ultimateRewardClaimed && Skills.IsUltimate(n.ultimateRewardId)).Select(n => Skills.BaseId(n.ultimateRewardId)));
            if (Skills.IsUltimate(save.ability))
                claimedUltimates.Add(Skills.BaseId(save.ability));
            foreach (var id in claimedUltimates)
                if (!pool.Any(card => Skills.BaseId(card) == id))
                    pool.Add(Skills.NewCopy(id));

            ultimate = Skills.IsUltimate(save.ability)
                ? pool.FirstOrDefault(id => id == save.ability) ?? pool.FirstOrDefault(id => Skills.BaseId(id) == Skills.BaseId(save.ability))
                : null;
            var slots = save.equipment?.ToArray();
            var available = pool.Where(SkillEquipment.IsCard).ToList();
            if (slots != null)
                for (int i = 0; i < slots.Length; i++)
                {
                    string id = slots[i];
                    string copy = available.Contains(id) ? id
                        : Skills.BaseId(id) == id ? available.FirstOrDefault(card => Skills.BaseId(card) == id) : null;
                    slots[i] = copy;
                    available.Remove(copy);
                }
            loadout = SkillEquipment.Normalize(slots, pool, unlockedSlots);
            upgrades.Clear();
            foreach (var item in save.upgrades ?? new List<UpgradeSave>())
            {
                string id = item.id;
                if (!Skills.Exists(id))
                    continue;
                if (Skills.BaseId(id) == id)
                    id = loadout.Concat(new[] { ultimate }).Concat(pool).FirstOrDefault(card => Skills.BaseId(card) == id);
                if (id != null && pool.Contains(id))
                    upgrades[id] = item.rank;
            }
        }

        // Tổng quan: Khôi phục lượt chơi từ tệp đã lưu.
        // Luồng xử lý: Game đọc và kiểm tra dữ liệu chính; nếu hợp lệ, game khôi phục bản đồ, phòng, máu, vàng, bài, trang bị, chiêu cuối đã nhận, nâng cấp và trạng thái chọn ngẫu nhiên, rồi dựng lại phòng. Nếu đọc hoặc khôi phục gặp lỗi, game quay về màn hình chính và báo không thể khôi phục lượt chơi.
        // Gọi IsUltimate trong SkillCatalog.cs.
        // Gọi LoadTemplates, EnterCurrentRoom trong ActionGame.Run.cs.
        // Gọi ResetMoneyCounter trong ActionGame.GoldHud.cs.
        // Gọi RenderHud trong ActionGame.Hud.cs.
        // Gọi ShowMenu trong ActionGame.Menus.cs.
        // Gọi CancelPlayerDeath trong ActionGame.PlayerDeath.cs.
        // Gọi CancelCinematic trong ActionGame.CinematicLayer.cs.
        // Gọi Modal trong ActionGame.ScreenHelpers.cs.
        // Gọi ArenaRng trong ArenaTypes.cs.
        // Gọi Button trong UiFactory.cs.
        // Gọi Exists trong SkillCatalog.cs.
        // Gọi Normalize trong SkillEquipment.cs.
        void ContinueRun()
        {
            try
            {
                // Đọc được cả các mốc lưu trước khi đổi tên trường phần thưởng Ultimate.
                string json = File.ReadAllText(RunSavePath)
                    .Replace("\"claimedBossPowers\"", "\"claimedUltimates\"")
                    .Replace("\"bossPowerClaimed\"", "\"ultimateRewardClaimed\"")
                    .Replace("\"bossPowerRewardId\"", "\"ultimateRewardId\"");
                var d = JsonUtility.FromJson<PlayerRunSave>(json);
                if (d == null || d.version != 2 || d.map == null || d.map.nodes == null || d.room < 0 || d.room >= d.map.nodes.Count || d.cards == null || d.cards.Any(id => !Skills.Exists(id)) || !(d.unlockedSlots == 4 || d.unlockedSlots == 6 || d.unlockedSlots == 8))
                    throw new InvalidDataException("Invalid run save.");
                CancelCinematic();
                CancelPlayerDeath();
                runSeed = d.seed;
                chainIndex = d.floor;
                runMap = d.map;
                runMap.current = d.room;
                currentNode = runMap.Current;
                room = currentNode.id;
                hp = d.hp;
                maxHp = d.maxHp;
                gold = d.gold;
                runShield = d.shield;
                unlockedSlots = d.unlockedSlots;
                RestoreCardCopies(d);
                rollRng = new ArenaRng(d.rollState);
                rewardRng = new ArenaRng(d.rewardState);
                shopRng = new ArenaRng(d.shopState);
                roomRng = new ArenaRng(d.roomState);
                LoadTemplates();
                ResetMoneyCounter();
                entrySide = d.entrySide < 0 ? null : (DoorSide? )d.entrySide;
                arrivingPlayer = null;
                pendingWorldPosition = null;
                EnterCurrentRoom();
                runWorld.Time = d.worldTime;
                battle.Shield = runShield;
                RenderHud();
                // Rương đã mở nhưng chưa chọn cần hiện lại đúng phần thưởng đã lưu.
                if (currentNode.rewardDecisionPending && !currentNode.rewardClaimed)
                    OpenChest();
            }
            catch (Exception e)
            {
                Debug.LogWarning(e.Message);
                ShowMenu();
                var p = Modal("SAVE UNAVAILABLE", "COULD NOT RESTORE THIS RUN");
                UiFactory.Button(p, "MAIN MENU", 365, 490, 330, 72, ShowMenu, true, true);
            }
        }

        // Tổng quan: Xóa tệp lưu lượt chơi.
        // Luồng xử lý: Nếu tệp tại RunSavePath tồn tại, game xóa tệp đó.
        void ClearRunSave()
        {
            if (File.Exists(RunSavePath))
                File.Delete(RunSavePath);
        }
    }
}
