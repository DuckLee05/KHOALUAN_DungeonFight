// ============================================================================
// CHỨC NĂNG: VÀNG VÀ NHẶT ĐỒ
// ============================================================================

using System.Collections.Generic;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        readonly Dictionary<GroundLoot, Image> groundLootViews = new Dictionary<GroundLoot, Image>();

        ArenaRng lootVisualRng;

        float lootSaveTimer;

        bool lootSavePending;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Tạo vàng rơi khi một con quái chết.
        // Luồng xử lý: Nếu không có phòng, đang ở hành lang hoặc phòng đã dọn, game không tạo vàng. Nếu hợp lệ, game chọn lượng vàng theo loại quái, chia thành các phần rơi tại vị trí death và ghi rằng cần lưu lượt chơi.
        // Gọi KillGold, Scatter trong GroundLoot.cs.
        // Gọi ArenaRng trong ArenaTypes.cs.
        void SpawnDeathLoot(ArenaEvent death)
        {
            if (currentNode == null || inCorridor || currentNode.cleared)
                return;
            if (currentNode.loot == null)
                currentNode.loot = new List<GroundLoot>();
            int money = LootEconomy.KillGold(death.EnemyKind, lootRng);
            if (lootVisualRng == null)
                lootVisualRng = new ArenaRng(runSeed ^ 0xb7e15162u);
            currentNode.loot.AddRange(LootEconomy.Scatter(death.Position, money, lootVisualRng));
            lootSavePending = true;
        }

        // Tổng quan: Cập nhật vàng rơi, nhặt vàng và lưu thay đổi.
        // Luồng xử lý: Nếu chưa có bản đồ hoặc trận, game dừng. Game xét vàng trong các phòng, cho vàng di chuyển và cộng vào gold khi người chơi nhặt; các phần gần người chơi được tạo hoặc cập nhật hình hiển thị. Khi có thay đổi cần lưu, game chờ hơn 0,4 giây rồi ghi lại lượt chơi.
        // Gọi RoomOffset trong RunWorldLayout.cs.
        // Gọi Advance trong GroundLoot.cs.
        // Gọi RenderHud trong ActionGame.Hud.cs.
        // Gọi SaveRunCheckpoint trong ActionGame.Save.cs.
        // Gọi Place, WorldPoint trong ActionGame.WorldViewTools.cs.
        // Gọi ById trong RealtimeAssets.cs.
        // Gọi Distance, V2 trong ArenaTypes.cs.
        // Gọi Panel trong UiFactory.cs.
        void UpdateGroundLoot(float dt)
        {
            if (runMap == null || battle == null)
                return;
            var player = sceneOrigin + battle.Player;
            bool collected = false;
            foreach (var node in runMap.nodes)
            {
                if (node.loot == null)
                    continue;
                var origin = RunWorldLayout.RoomOffset(node);
                for (int i = node.loot.Count - 1; i >= 0; i--)
                {
                    var drop = node.loot[i];
                    if (dt > 0 && LootEconomy.Advance(drop, player - origin, dt, 1))
                    {
                        gold += drop.Amount;
                        node.loot.RemoveAt(i);
                        collected = true;
                        if (groundLootViews.TryGetValue(drop, out var old) && old)
                            Destroy(old.gameObject);
                        groundLootViews.Remove(drop);
                        continue;
                    }

                    var world = origin + drop.Position;
                    if (V2.Distance(world, player) > 23)
                        continue;
                    if (!groundLootViews.TryGetValue(drop, out var image) || !image)
                    {
                        image = UiFactory.Panel("Gold pickup", arenaFx, 0, 0, 20, 20, Color.white);
                        image.raycastTarget = false;
                        image.rectTransform.pivot = new Vector2(.5f, .5f);
                        image.sprite = RealtimeAssets.ById("ui.coin");
                        image.preserveAspect = true;
                        groundLootViews[drop] = image;
                    }

                    float height = drop.Age < .45f ? Mathf.Sin(drop.Age / .45f * Mathf.PI) * .55f : 0;
                    Place(image.rectTransform, WorldPoint(origin, drop.Position + new V2(0, -height)));
                }
            }

            if (collected)
            {
                lootSavePending = true;
                RenderHud();
            }

            if (lootSavePending && dt > 0)
            {
                lootSaveTimer += dt;
                if (lootSaveTimer > .4f)
                {
                    SaveRunCheckpoint();
                    lootSavePending = false;
                    lootSaveTimer = 0;
                }
            }
        }
    }
}
